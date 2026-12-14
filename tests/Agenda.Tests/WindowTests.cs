using System.Runtime.ExceptionServices;
using Agenda.App;
using Agenda.Core;

namespace Agenda.Tests;

public sealed class WindowTests
{
    [Fact]
    public void RefreshAndErrorsClearOldAppointmentsAndAllDayEventsHaveNoFakeTime() => RunSta(() =>
    {
        using var window = new AgendaWindow();
        var week = WeekRange.Current(DateTimeOffset.Now, TimeZoneInfo.Local);
        var list = Assert.IsType<AgendaList>(Assert.Single(window.Controls.Find("Appointments", true)));
        var status = Assert.IsType<Label>(Assert.Single(window.Controls.Find("Status", true)));
        var appointment = new Appointment("1", "Calendar", "Conference",
            week.Start.AddDays(1), week.Start.AddDays(2), true, "Venue");

        window.BeginRefresh(week, demo: true);
        window.ShowAppointments([appointment], DateTime.Now);
        Assert.Equal(2, list.Entries.Count);
        Assert.True(list.Entries[0].IsHeader);
        Assert.Equal("All day", list.Entries[1].Detail);
        Assert.Equal("Conference", list.Entries[1].Title);
        window.BeginRefresh(week, demo: true);
        Assert.Empty(list.Entries);
        Assert.Contains("Refreshing", status.Text);
        window.ShowAppointments([appointment], DateTime.Now);
        window.ShowError("Could not refresh");
        Assert.Empty(list.Entries);
        Assert.Equal("Could not refresh", status.Text);
        window.ShowAppointments([], DateTime.Now);
        Assert.Contains("No upcoming appointments this week.", status.Text);
        var yesterday = DateTime.Now.AddDays(-1);
        window.ShowAppointments([], yesterday);
        Assert.EndsWith($"Updated {yesterday:ddd t}", status.Text);
    });

    [Fact]
    public void WindowIsCompactAndStaysOnTop() => RunSta(() =>
    {
        using var window = new AgendaWindow();
        Assert.True(window.TopMost);
        Assert.False(window.ShowInTaskbar);
        Assert.True(window.Width <= 420 && window.Height <= 560);
    });

    [Fact]
    public void OvernightAppointmentsShowTheEndDateAndFullTime() => RunSta(() =>
    {
        using var window = new AgendaWindow();
        var start = new DateTimeOffset(2026, 12, 14, 23, 0, 0,
            TimeZoneInfo.Local.GetUtcOffset(new DateTime(2026, 12, 14)));
        var end = start.AddHours(2);
        window.ShowAppointments([new("overnight", "Work", "Maintenance", start, end, false, "")], DateTime.Now);
        var list = Assert.IsType<AgendaList>(Assert.Single(window.Controls.Find("Appointments", true)));
        Assert.Equal($"{start:t} - {end:MMM d}, {end:t}", list.Entries[1].Detail);
    });

    private static void RunSta(Action action)
    {
        ExceptionDispatchInfo? failure = null;
        var thread = new Thread(() =>
        {
            try { action(); }
            catch (Exception ex) { failure = ExceptionDispatchInfo.Capture(ex); }
        }) { IsBackground = true };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        Assert.True(thread.Join(TimeSpan.FromSeconds(20)), "Windows Forms test timed out.");
        failure?.Throw();
    }
}
