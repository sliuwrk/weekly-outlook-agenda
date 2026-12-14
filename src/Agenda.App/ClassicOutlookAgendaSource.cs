using System.Globalization;
using System.Runtime.InteropServices;
using Microsoft.CSharp.RuntimeBinder;
using Agenda.Core;

namespace Agenda.App;

internal sealed class OutlookAgendaException(string message, Exception? innerException = null)
    : Exception(message, innerException);

internal sealed class ClassicOutlookAgendaSource : IAgendaSource
{
    private const int OlFolderCalendar = 9;
    private const int OlAppointmentItem = 1;
    private const int OlAppointmentClass = 26;
    private const int OlMeetingCanceled = 5;
    private const int OlMeetingReceivedAndCanceled = 7;
    private const int MapiFolderNotFound = unchecked((int)0x8004010F);
    private const int MkEUnavailable = unchecked((int)0x800401E3);
    private static readonly SemaphoreSlim ComGate = new(1, 1);

    [DllImport("oleaut32.dll", PreserveSig = true)]
    private static extern int GetActiveObject(
        ref Guid classId,
        IntPtr reserved,
        [MarshalAs(UnmanagedType.IUnknown)] out object? activeObject);

    public async Task<IReadOnlyList<Appointment>> GetAppointmentsAsync(
        WeekRange week, CancellationToken cancellationToken)
    {
        await ComGate.WaitAsync(cancellationToken);
        try
        {
            return await RunOnStaAsync(() => ReadAppointments(week, cancellationToken));
        }
        finally
        {
            ComGate.Release();
        }
    }

    private static Task<IReadOnlyList<Appointment>> RunOnStaAsync(
        Func<IReadOnlyList<Appointment>> read)
    {
        var completion = new TaskCompletionSource<IReadOnlyList<Appointment>>(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                completion.SetResult(read());
            }
            catch (Exception ex)
            {
                completion.SetException(ex);
            }
        })
        {
            IsBackground = true,
            Name = "Classic Outlook calendar reader"
        };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        return completion.Task;
    }

    private static IReadOnlyList<Appointment> ReadAppointments(
        WeekRange week, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var outlookType = Type.GetTypeFromProgID("Outlook.Application");
        if (outlookType is null)
            throw new OutlookAgendaException(
                "Classic Outlook is not installed. Install and configure classic Outlook, then try Refresh.");

        object application;
        bool ownsApplication;
        try
        {
            application = GetOutlookApplication(outlookType, out ownsApplication);
        }
        catch (COMException ex)
        {
            throw CreateReadException(ex);
        }

        dynamic? session = null;
        dynamic? stores = null;
        var results = new List<Appointment>();
        try
        {
            dynamic outlook = application;
            session = outlook.GetNamespace("MAPI");
            session.Logon("", "", false, false);
            stores = session.Stores;
            var storeCount = (int)stores.Count;
            for (var index = 1; index <= storeCount; index++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                dynamic? store = null;
                dynamic? calendar = null;
                try
                {
                    store = stores.Item(index);
                    try
                    {
                        calendar = store.GetDefaultFolder(OlFolderCalendar);
                    }
                    catch (COMException ex) when (ex.HResult == MapiFolderNotFound)
                    {
                        continue;
                    }
                    ReadCalendar(calendar, week, results, cancellationToken);
                }
                finally
                {
                    Release(calendar);
                    Release(store);
                }
            }
        }
        catch (COMException ex)
        {
            throw CreateReadException(ex);
        }
        catch (RuntimeBinderException ex)
        {
            throw new OutlookAgendaException(
                "Classic Outlook returned an unexpected calendar response. Open Outlook and try Refresh again.", ex);
        }
        finally
        {
            Release(stores);
            Release(session);
            if (ownsApplication)
            {
                try
                {
                    ((dynamic)application).Quit();
                }
                finally
                {
                    Release(application);
                }
            }
            else
            {
                Release(application);
            }
        }

        return results.OrderBy(item => item.Start).ThenByDescending(item => item.IsAllDay)
            .ThenBy(item => item.Subject, StringComparer.CurrentCultureIgnoreCase).ToArray();
    }

    private static object GetOutlookApplication(Type outlookType, out bool ownsApplication)
    {
        var classId = outlookType.GUID;
        var result = GetActiveObject(ref classId, IntPtr.Zero, out var activeObject);
        if (result >= 0 && activeObject is not null)
        {
            ownsApplication = false;
            return activeObject;
        }

        if (result != MkEUnavailable)
            Marshal.ThrowExceptionForHR(result);

        ownsApplication = true;
        return Activator.CreateInstance(outlookType)
            ?? throw new COMException("Classic Outlook could not be started.");
    }

    private static void ReadCalendar(
        dynamic calendar, WeekRange week, List<Appointment> results, CancellationToken cancellationToken)
    {
        ReadCalendarItems(calendar, week, results, cancellationToken);

        dynamic? folders = null;
        try
        {
            folders = calendar.Folders;
            var count = (int)folders.Count;
            for (var index = 1; index <= count; index++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                dynamic? child = null;
                try
                {
                    child = folders.Item(index);
                    if ((int)child.DefaultItemType == OlAppointmentItem)
                        ReadCalendar(child, week, results, cancellationToken);
                }
                finally
                {
                    Release(child);
                }
            }
        }
        finally
        {
            Release(folders);
        }
    }

    private static void ReadCalendarItems(
        dynamic calendar, WeekRange week, List<Appointment> results, CancellationToken cancellationToken)
    {
        dynamic? items = null;
        dynamic? matchingItems = null;
        dynamic? item = null;
        try
        {
            items = calendar.Items;
            items.IncludeRecurrences = true;
            items.Sort("[Start]");
            matchingItems = items.Restrict(CreateDateFilter(week));
            item = matchingItems.GetFirst();
            while (item is not null)
            {
                cancellationToken.ThrowIfCancellationRequested();
                try
                {
                    if ((int)item.Class == OlAppointmentClass)
                    {
                        var start = (DateTime)item.Start;
                        var end = (DateTime)item.End;
                        if (start >= week.End.ToLocalTime().DateTime)
                            break;

                        if (end > week.Start.ToLocalTime().DateTime && start < week.End.ToLocalTime().DateTime)
                        {
                            var meetingStatus = (int)item.MeetingStatus;
                            if (meetingStatus is not OlMeetingCanceled and not OlMeetingReceivedAndCanceled)
                            {
                                var subject = (string?)item.Subject;
                                var entryId = (string?)item.EntryID;
                                var calendarName = (string)calendar.Name;
                                results.Add(new(
                                    $"{calendarName}:{entryId}:{start.Ticks}",
                                    calendarName,
                                    string.IsNullOrWhiteSpace(subject) ? "(No subject)" : subject,
                                    ToLocalOffset(start),
                                    ToLocalOffset(end),
                                    (bool)item.AllDayEvent,
                                    (string?)item.Location ?? ""));
                            }
                        }
                    }
                }
                finally
                {
                    Release(item);
                    item = null;
                }

                item = matchingItems.GetNext();
            }
        }
        finally
        {
            Release(item);
            Release(matchingItems);
            Release(items);
        }
    }

    private static string CreateDateFilter(WeekRange week)
    {
        var start = week.Start.ToLocalTime().DateTime.ToString("g", CultureInfo.CurrentCulture);
        var end = week.End.ToLocalTime().DateTime.ToString("g", CultureInfo.CurrentCulture);
        return $"[Start] < '{end}' AND [End] > '{start}'";
    }

    private static DateTimeOffset ToLocalOffset(DateTime value)
    {
        var local = DateTime.SpecifyKind(value, DateTimeKind.Unspecified);
        return new DateTimeOffset(local, TimeZoneInfo.Local.GetUtcOffset(local));
    }

    private static OutlookAgendaException CreateReadException(COMException exception) =>
        new("Could not read the classic Outlook calendar. Open classic Outlook, finish any profile or sign-in prompts, and try Refresh again.",
            exception);

    private static void Release(object? value)
    {
        if (value is not null && Marshal.IsComObject(value))
            Marshal.FinalReleaseComObject(value);
    }
}
