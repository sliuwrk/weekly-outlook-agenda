using System.Security;
using Agenda.Core;

namespace Agenda.App;

internal sealed class AgendaApplicationContext : ApplicationContext
{
    private readonly SettingsStore _store;
    private readonly bool _demo;
    private AppSettings _settings;
    private readonly AgendaSchedule _schedule;
    private readonly AgendaWindow _window = new();
    private readonly NotifyIcon _tray;
    private readonly System.Windows.Forms.Timer _timer = new() { Interval = 1000 };
    private CancellationTokenSource? _refresh;
    private bool _initialized;
    private bool _configuring;

    public AgendaApplicationContext(SettingsStore store, AppSettings settings, bool demo)
    {
        _store = store;
        _settings = settings;
        _demo = demo;
        _schedule = new(settings.DismissedOn);
        var menu = new ContextMenuStrip();
        menu.Items.Add("Show this week", null, async (_, _) => await ShowAsync());
        menu.Items.Add("Options", null, (_, _) => Configure());
        menu.Items.Add("Dismiss for today", null, (_, _) => Dismiss());
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Exit", null, (_, _) => ExitThread());
        _tray = new NotifyIcon
        {
            Icon = SystemIcons.Application, Text = demo ? "Weekly Outlook Agenda (demo)" : "Weekly Outlook Agenda",
            ContextMenuStrip = menu, Visible = true
        };
        _tray.DoubleClick += async (_, _) => await ShowAsync();
        _window.RefreshRequested += async (_, _) => await RefreshAsync();
        _window.OptionsRequested += (_, _) => Configure();
        _window.DismissRequested += (_, _) => Dismiss();
        _timer.Tick += async (_, _) => await TickAsync();
        _timer.Start();
    }

    private async Task TickAsync()
    {
        if (!_initialized)
        {
            _initialized = true;
            if (_demo)
                await ShowAsync();
        }
        switch (_schedule.Tick(DateTime.Now))
        {
            case ScheduleAction.Show:
                await ShowAsync();
                break;
            case ScheduleAction.Hide:
                Hide();
                break;
        }
    }

    private async Task ShowAsync()
    {
        _schedule.ShowManually(DateTime.Now);
        if (_window.WindowState == FormWindowState.Minimized)
            _window.WindowState = FormWindowState.Normal;
        _window.Show();
        await RefreshAsync();
    }

    private void Hide()
    {
        _refresh?.Cancel();
        _window.Hide();
        _window.ClearAppointments();
    }

    private void Dismiss()
    {
        _schedule.Dismiss(DateTime.Now);
        Hide();
        _settings = _settings with { DismissedOn = _schedule.DismissedOn };
        if (_demo)
            return;
        try
        {
            _store.Save(_settings);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            _tray.ShowBalloonTip(10000, "Dismissal could not be saved",
                $"Hidden for this session, but it may reappear if restarted today. {ex.Message}",
                ToolTipIcon.Error);
        }
    }

    private void Configure()
    {
        if (_demo || _configuring)
            return;
        _configuring = true;
        try
        {
            using var dialog = new SetupWindow(StartupRegistration.IsEnabled());
            if (dialog.ShowDialog() != DialogResult.OK)
                return;
            StartupRegistration.SetEnabled(dialog.StartWithWindows);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or SecurityException)
        {
            MessageBox.Show($"Cannot finish saving setup. {ex.Message}", "Weekly Outlook Agenda",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            _configuring = false;
        }
    }

    private async Task RefreshAsync()
    {
        _refresh?.Cancel();
        using var cancellation = new CancellationTokenSource();
        _refresh = cancellation;
        var week = WeekRange.Current(DateTimeOffset.Now, TimeZoneInfo.Local);
        _window.BeginRefresh(week, _demo);
        try
        {
            IReadOnlyList<Appointment> appointments;
            if (_demo)
            {
                appointments = DemoAppointments(week);
            }
            else
            {
                appointments = await new ClassicOutlookAgendaSource()
                    .GetAppointmentsAsync(week, cancellation.Token);
            }
            if (!cancellation.IsCancellationRequested && _window.Visible)
                _window.ShowAppointments(appointments, DateTime.Now);
        }
        catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
        {
            // Hiding, exiting, or a newer refresh invalidates this result.
        }
        catch (Exception ex) when (ex is OutlookAgendaException or OperationCanceledException)
        {
            if (!cancellation.IsCancellationRequested && _window.Visible)
            {
                var message = ex switch
                {
                    OperationCanceledException => "Outlook took too long to respond. Try Refresh.",
                    _ => ex.Message
                };
                _window.ShowError(message);
            }
        }
        finally
        {
            if (ReferenceEquals(_refresh, cancellation))
                _refresh = null;
        }
    }

    private static Appointment[] DemoAppointments(WeekRange week) =>
    [
        new("demo-1", "Work", "Weekly planning (sample)", week.Start.AddHours(9), week.Start.AddHours(9.5), false, "Teams"),
        new("demo-2", "Personal", "Focus day (sample)", week.Start.AddDays(1), week.Start.AddDays(2), true, ""),
        new("demo-3", "Work", "Project check-in (sample)", week.Start.AddDays(3).AddHours(14), week.Start.AddDays(3).AddHours(15), false, "Room 204")
    ];

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _timer.Stop();
            _timer.Dispose();
            _refresh?.Cancel();
            _tray.Visible = false;
            _tray.ContextMenuStrip?.Dispose();
            _tray.Dispose();
            _window.IsExiting = true;
            _window.Dispose();
        }
        base.Dispose(disposing);
    }
}
