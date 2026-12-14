namespace Agenda.Core;

public sealed record WeekRange(DateTimeOffset Start, DateTimeOffset End)
{
    public static WeekRange Current(DateTimeOffset now, TimeZoneInfo zone)
    {
        var localDate = TimeZoneInfo.ConvertTime(now, zone).Date;
        var monday = localDate.AddDays(-((7 + (int)localDate.DayOfWeek - (int)DayOfWeek.Monday) % 7));
        var nextMonday = monday.AddDays(7);
        // Resolve each boundary separately: a week containing a DST change is not always 168 hours.
        return new(
            new DateTimeOffset(monday, zone.GetUtcOffset(monday)),
            new DateTimeOffset(nextMonday, zone.GetUtcOffset(nextMonday)));
    }
}
