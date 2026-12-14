using Agenda.Core;

namespace Agenda.Tests;

public sealed class ScheduleTests
{
    [Fact]
    public void ShowsAtStartTimeOnceAndNeverAutoHides()
    {
        var schedule = new AgendaSchedule();
        Assert.Equal(ScheduleAction.None, schedule.Tick(new(2026, 12, 14, 7, 59, 59)));
        Assert.False(schedule.IsVisible);
        Assert.Equal(ScheduleAction.Show, schedule.Tick(new(2026, 12, 14, 8, 0, 0)));
        Assert.True(schedule.IsVisible);
        Assert.Equal(ScheduleAction.None, schedule.Tick(new(2026, 12, 14, 8, 30, 0)));
        Assert.Equal(ScheduleAction.None, schedule.Tick(new(2026, 12, 14, 17, 0, 0)));
        Assert.True(schedule.IsVisible);
    }

    [Fact]
    public void ConfiguredStartTimeControlsWhenItAppears()
    {
        var schedule = new AgendaSchedule(startTime: new TimeOnly(9, 15));
        Assert.Equal(ScheduleAction.None, schedule.Tick(new(2026, 12, 14, 8, 30, 0)));
        Assert.Equal(ScheduleAction.None, schedule.Tick(new(2026, 12, 14, 9, 14, 59)));
        Assert.Equal(ScheduleAction.Show, schedule.Tick(new(2026, 12, 14, 9, 15, 0)));
        schedule.StartTime = new TimeOnly(6, 0);
        schedule.Dismiss(new(2026, 12, 14, 9, 20, 0));
        Assert.Equal(ScheduleAction.Show, schedule.Tick(new(2026, 12, 15, 6, 0, 0)));
    }

    [Theory]
    [InlineData(14)]
    [InlineData(19)]
    [InlineData(20)]
    public void LaunchAfterStartTimeShowsEvenOnWeekends(int day)
    {
        var schedule = new AgendaSchedule();
        Assert.Equal(ScheduleAction.Show, schedule.Tick(new(2026, 12, day, 13, 15, 0)));
    }

    [Fact]
    public void DismissalSurvivesRestartButNotTheNextDay()
    {
        var schedule = new AgendaSchedule();
        var now = new DateTime(2026, 12, 14, 8, 10, 0);
        schedule.Tick(now);
        schedule.Dismiss(now);
        Assert.False(schedule.IsVisible);
        Assert.Equal(ScheduleAction.None, schedule.Tick(now.AddMinutes(1)));
        var restarted = new AgendaSchedule(schedule.DismissedOn);
        Assert.Equal(ScheduleAction.None, restarted.Tick(now.AddMinutes(2)));
        Assert.Equal(ScheduleAction.Show, restarted.Tick(now.AddDays(1)));
    }

    [Fact]
    public void OnDemandViewingStaysOpenUntilDismissedAndDoesNotRepeat()
    {
        var schedule = new AgendaSchedule();
        schedule.ShowManually(new(2026, 12, 14, 10, 0, 0));
        Assert.Equal(ScheduleAction.None, schedule.Tick(new(2026, 12, 14, 11, 0, 0)));
        Assert.True(schedule.IsVisible);
        schedule.Dismiss(new(2026, 12, 14, 11, 1, 0));
        Assert.False(schedule.IsVisible);
    }

    [Fact]
    public void ManualViewBeforeStartTimeStillShowsAtStartTime()
    {
        var schedule = new AgendaSchedule();
        schedule.ShowManually(new(2026, 12, 14, 7, 50, 0));
        Assert.Equal(ScheduleAction.Show, schedule.Tick(new(2026, 12, 14, 8, 0, 0)));
    }

    [Fact]
    public void StillOpenFromYesterdayIsRefreshedAtTodaysStartTime()
    {
        var schedule = new AgendaSchedule();
        schedule.Tick(new(2026, 12, 14, 8, 0, 0));
        Assert.Equal(ScheduleAction.Show, schedule.Tick(new(2026, 12, 15, 8, 0, 0)));
    }
}
