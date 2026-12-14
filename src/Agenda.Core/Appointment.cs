namespace Agenda.Core;

public sealed record Appointment(
    string Id, string Calendar, string Subject,
    DateTimeOffset Start, DateTimeOffset End, bool IsAllDay, string Location);

public interface IAccessTokenProvider
{
    Task<string> GetAccessTokenAsync(CancellationToken cancellationToken);
}

public interface IAgendaSource
{
    Task<IReadOnlyList<Appointment>> GetAppointmentsAsync(
        WeekRange week, CancellationToken cancellationToken);
}

public sealed class SignInRequiredException()
    : Exception("Use Sign in to connect your Outlook account.");
