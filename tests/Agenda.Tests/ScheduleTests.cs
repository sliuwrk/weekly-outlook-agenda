using Agenda.Core;

namespace Agenda.Tests;

public sealed class ScheduleTests
{
    [Fact]
    public void ShowsAtEightOnlyOnceAndHidesAtEightThirty()
    {
        var schedule = new AgendaSchedule();
        Assert.Equal(ScheduleAction.None, schedule.Tick(new(2026, 12, 14, 7, 59, 59)));
        Assert.False(schedule.IsVisible);
        Assert.Equal(ScheduleAction.Show, schedule.Tick(new(2026, 12, 14, 8, 0, 0)));
        Assert.True(schedule.IsVisible);
        Assert.Equal(ScheduleAction.None, schedule.Tick(new(2026, 12, 14, 8, 29, 59)));
        Assert.Equal(ScheduleAction.Hide, schedule.Tick(new(2026, 12, 14, 8, 30, 0)));
        Assert.False(schedule.IsVisible);
        Assert.Equal(ScheduleAction.None, schedule.Tick(new(2026, 12, 14, 9, 0, 0)));
    }

    [Theory]
    [InlineData(14)]
    [InlineData(19)]
    [InlineData(20)]
    public void LaunchOrResumeWithinWindowShowsEvenOnWeekends(int day)
    {
        var schedule = new AgendaSchedule();
        Assert.Equal(ScheduleAction.Show, schedule.Tick(new(2026, 12, day, 8, 15, 0)));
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
    public void ManualReopeningAfterDismissalStillHidesAtEightThirty()
    {
        var schedule = new AgendaSchedule(new(2026, 12, 14));
        schedule.ShowManually(new(2026, 12, 14, 8, 20, 0));
        Assert.True(schedule.IsVisible);
        Assert.Equal(ScheduleAction.Hide, schedule.Tick(new(2026, 12, 14, 8, 30, 0)));
    }

    [Fact]
    public void ResumeAfterTheWindowHidesWithoutReopening()
    {
        var schedule = new AgendaSchedule();
        schedule.Tick(new(2026, 12, 14, 8, 5, 0));
        Assert.Equal(ScheduleAction.Hide, schedule.Tick(new(2026, 12, 14, 9, 0, 0)));
        Assert.Equal(ScheduleAction.None, schedule.Tick(new(2026, 12, 14, 9, 0, 1)));
        Assert.Equal(ScheduleAction.None, new AgendaSchedule().Tick(new(2026, 12, 14, 8, 30, 0)));
    }

    [Fact]
    public void OnDemandViewingOutsideWindowStaysOpenUntilDismissed()
    {
        var schedule = new AgendaSchedule();
        schedule.ShowManually(new(2026, 12, 14, 10, 0, 0));
        Assert.Equal(ScheduleAction.None, schedule.Tick(new(2026, 12, 14, 11, 0, 0)));
        Assert.True(schedule.IsVisible);
        schedule.Dismiss(new(2026, 12, 14, 11, 1, 0));
        Assert.False(schedule.IsVisible);
    }

    [Fact]
    public void ManualWindowOpenedBeforeEightJoinsTheMorningSchedule()
    {
        var schedule = new AgendaSchedule();
        schedule.ShowManually(new(2026, 12, 14, 7, 50, 0));
        Assert.Equal(ScheduleAction.None, schedule.Tick(new(2026, 12, 14, 8, 0, 0)));
        Assert.Equal(ScheduleAction.Hide, schedule.Tick(new(2026, 12, 14, 8, 30, 0)));
    }
}
