namespace Agenda.Core;

public enum ScheduleAction { None, Show, Hide }

public sealed class AgendaSchedule(DateOnly? dismissedOn = null)
{
    public DateOnly? DismissedOn { get; private set; } = dismissedOn;
    public bool IsVisible { get; private set; }
    private DateOnly? _scheduledDate;

    public static bool IsDisplayTime(DateTime localNow) =>
        localNow.TimeOfDay >= TimeSpan.FromHours(8) &&
        localNow.TimeOfDay < TimeSpan.FromHours(8.5);

    public ScheduleAction Tick(DateTime localNow)
    {
        var today = DateOnly.FromDateTime(localNow);
        if (IsVisible && _scheduledDate.HasValue &&
            (_scheduledDate != today || !IsDisplayTime(localNow)))
        {
            IsVisible = false;
            _scheduledDate = null;
            return ScheduleAction.Hide;
        }

        if (!IsDisplayTime(localNow))
            return ScheduleAction.None;

        if (IsVisible)
        {
            _scheduledDate = today;
            return ScheduleAction.None;
        }

        if (DismissedOn == today)
            return ScheduleAction.None;

        ShowManually(localNow);
        return ScheduleAction.Show;
    }

    public void ShowManually(DateTime localNow)
    {
        IsVisible = true;
        _scheduledDate = IsDisplayTime(localNow) ? DateOnly.FromDateTime(localNow) : null;
    }

    public void Dismiss(DateTime localNow)
    {
        DismissedOn = DateOnly.FromDateTime(localNow);
        IsVisible = false;
        _scheduledDate = null;
    }
}
