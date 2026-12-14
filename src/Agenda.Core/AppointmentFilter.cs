namespace Agenda.Core;

public static class AppointmentFilter
{
    // Keeps appointments that have not finished yet, so ongoing and later items remain.
    public static IReadOnlyList<Appointment> Upcoming(IEnumerable<Appointment> appointments, DateTimeOffset now) =>
        appointments.Where(a => a.End > now).ToList();
}
