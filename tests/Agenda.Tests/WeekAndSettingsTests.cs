using System.Text.Json;
using Agenda.Core;

namespace Agenda.Tests;

public sealed class WeekAndSettingsTests
{
    [Fact]
    public void SundayBelongsToTheWeekStartingThePreviousMonday()
    {
        var zone = TimeZoneInfo.FindSystemTimeZoneById("Pacific Standard Time");
        var week = WeekRange.Current(new(2026, 12, 21, 2, 0, 0, TimeSpan.Zero), zone);
        Assert.Equal(new DateTimeOffset(2026, 12, 14, 0, 0, 0, TimeSpan.FromHours(-8)), week.Start);
        Assert.Equal(new DateTimeOffset(2026, 12, 21, 0, 0, 0, TimeSpan.FromHours(-8)), week.End);
    }

    [Theory]
    [InlineData(3, 8, 167)]
    [InlineData(11, 1, 169)]
    public void EachWeekBoundaryUsesItsOwnDstOffset(int month, int day, int hours)
    {
        var zone = TimeZoneInfo.FindSystemTimeZoneById("Eastern Standard Time");
        var week = WeekRange.Current(new(2026, month, day, 18, 0, 0, TimeSpan.Zero), zone);
        Assert.Equal(hours, (week.End - week.Start).TotalHours);
        Assert.Equal(DayOfWeek.Monday, week.Start.DayOfWeek);
        Assert.Equal(DayOfWeek.Monday, week.End.DayOfWeek);
    }

    [Fact]
    public void OnlyAppointmentsThatHaveNotEndedAreKept()
    {
        var now = new DateTimeOffset(2026, 12, 16, 12, 0, 0, TimeSpan.Zero);
        Appointment At(string id, int startHour, int endHour) =>
            new(id, "c", id, now.AddHours(startHour - 12), now.AddHours(endHour - 12), false, "");
        var kept = AppointmentFilter.Upcoming(
            [At("past", 8, 9), At("ended", 10, 12), At("ongoing", 11, 13), At("later", 15, 16)], now);
        Assert.Equal(["ongoing", "later"], kept.Select(a => a.Id));
    }

    [Fact]
    public void DismissalIsPersistedAndCorruptSettingsAreNotSilentlyReset()
    {
        var directory = Path.Combine(Path.GetTempPath(), "AgendaTests-" + Guid.NewGuid());
        Directory.CreateDirectory(directory);
        var path = Path.Combine(directory, "settings.json");
        try
        {
            var store = new SettingsStore(directory);
            var settings = new AppSettings { DismissedOn = new(2026, 12, 14), StartTime = new(9, 30) };
            store.Save(settings);
            Assert.Equal(settings, new SettingsStore(directory).Load());
            Assert.False(File.Exists(path + ".tmp"));
            File.WriteAllText(path, """{"DismissedOn":"2026-12-14"}""");
            Assert.Equal(new TimeOnly(8, 0), store.Load().StartTime);
            File.WriteAllText(path, """{"DismissedOn":"not a date"}""");
            Assert.Throws<JsonException>(() => store.Load());
        }
        finally
        {
            File.Delete(path);
            Directory.Delete(directory);
        }
    }
}
