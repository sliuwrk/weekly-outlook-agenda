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
        var grid = Assert.IsType<DataGridView>(Assert.Single(window.Controls.Find("Appointments", true)));
        var status = Assert.IsType<Label>(Assert.Single(window.Controls.Find("Status", true)));
        var appointment = new Appointment("1", "Calendar", "Conference",
            week.Start.AddDays(1), week.Start.AddDays(2), true, "Venue");

        window.BeginRefresh(week, demo: true);
        window.ShowAppointments([appointment], DateTime.Now);
        Assert.Single(grid.Rows.Cast<DataGridViewRow>());
        Assert.Equal("All day", grid.Rows[0].Cells[1].Value);
        Assert.Equal("Conference", grid.Rows[0].Cells[2].Value);
        window.BeginRefresh(week, demo: true);
        Assert.Empty(grid.Rows.Cast<DataGridViewRow>());
        Assert.Contains("Refreshing", status.Text);
        window.ShowAppointments([appointment], DateTime.Now);
        window.ShowError("Could not refresh");
        Assert.Empty(grid.Rows.Cast<DataGridViewRow>());
        Assert.Equal("Could not refresh", status.Text);
        window.ShowAppointments([], DateTime.Now);
        Assert.Contains("No appointments this week.", status.Text);
    });

    [Fact]
    public void OvernightAppointmentsShowTheEndDateAndFullTime() => RunSta(() =>
    {
        using var window = new AgendaWindow();
        var start = new DateTimeOffset(2026, 12, 14, 23, 0, 0,
            TimeZoneInfo.Local.GetUtcOffset(new DateTime(2026, 12, 14)));
        var end = start.AddHours(2);
        window.ShowAppointments([new("overnight", "Work", "Maintenance", start, end, false, "")], DateTime.Now);
        var grid = Assert.IsType<DataGridView>(Assert.Single(window.Controls.Find("Appointments", true)));
        Assert.Equal($"{start:t} - {end:MMM d}, {end:t}", grid.Rows[0].Cells[1].Value);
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
