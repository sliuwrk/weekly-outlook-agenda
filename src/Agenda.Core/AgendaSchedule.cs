namespace Agenda.Core;

public enum ScheduleAction { None, Show }

public sealed class AgendaSchedule(DateOnly? dismissedOn = null, TimeOnly? startTime = null)
{
    public static readonly TimeOnly DefaultStartTime = new(8, 0);

    public DateOnly? DismissedOn { get; private set; } = dismissedOn;
    public TimeOnly StartTime { get; set; } = startTime ?? DefaultStartTime;
    public bool IsVisible { get; private set; }
    private DateOnly? _shownOn;

    // The agenda appears once per day at the start time (or when the app starts later that day)
    // and stays until it is dismissed.
    public ScheduleAction Tick(DateTime localNow)
    {
        var today = DateOnly.FromDateTime(localNow);
        if (TimeOnly.FromDateTime(localNow) < StartTime || _shownOn == today || DismissedOn == today)
            return ScheduleAction.None;
        ShowManually(localNow);
        return ScheduleAction.Show;
    }

    public void ShowManually(DateTime localNow)
    {
        IsVisible = true;
        if (TimeOnly.FromDateTime(localNow) >= StartTime)
            _shownOn = DateOnly.FromDateTime(localNow);
    }

    public void Dismiss(DateTime localNow)
    {
        DismissedOn = DateOnly.FromDateTime(localNow);
        IsVisible = false;
        _shownOn = null;
    }
}
