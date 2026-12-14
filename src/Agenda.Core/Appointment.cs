namespace Agenda.Core;

public sealed record Appointment(
    string Id, string Calendar, string Subject,
    DateTimeOffset Start, DateTimeOffset End, bool IsAllDay, string Location);

public interface IAgendaSource
{
    Task<IReadOnlyList<Appointment>> GetAppointmentsAsync(
        WeekRange week, CancellationToken cancellationToken);
}
