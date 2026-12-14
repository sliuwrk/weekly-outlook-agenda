using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Agenda.Core;

public sealed class GraphRequestException(HttpStatusCode statusCode, string message) : Exception(message)
{
    public HttpStatusCode StatusCode { get; } = statusCode;
}

public sealed class GraphAgendaSource(HttpClient http, IAccessTokenProvider tokens) : IAgendaSource
{
    private const string Root = "https://graph.microsoft.com/v1.0/";
    private static readonly JsonSerializerOptions JsonOptions = new() { RespectNullableAnnotations = true };

    public async Task<IReadOnlyList<Appointment>> GetAppointmentsAsync(
        WeekRange week, CancellationToken cancellationToken)
    {
        var token = await tokens.GetAccessTokenAsync(cancellationToken);
        var calendars = await ReadAllAsync<GraphCalendar>(
            Root + "me/calendars?$select=id,name&$top=100", token, cancellationToken);
        var results = new List<Appointment>();
        var start = Uri.EscapeDataString(week.Start.ToString("O", CultureInfo.InvariantCulture));
        var end = Uri.EscapeDataString(week.End.ToString("O", CultureInfo.InvariantCulture));

        foreach (var calendar in calendars.DistinctBy(c => c.Id))
        {
            if (string.IsNullOrWhiteSpace(calendar.Id))
                throw new JsonException("Outlook returned a calendar without an ID.");
            var url = Root + $"me/calendars/{Uri.EscapeDataString(calendar.Id)}/calendarView" +
                $"?startDateTime={start}&endDateTime={end}" +
                "&$select=id,subject,start,end,isAllDay,isCancelled,location&$top=100";
            var events = await ReadAllAsync<GraphEvent>(url, token, cancellationToken);
            foreach (var item in events.DistinctBy(e => e.Id).Where(e => !e.IsCancelled))
            {
                var eventStart = ParseTime(item.Start);
                var eventEnd = ParseTime(item.End);
                if (eventEnd < eventStart)
                    throw new JsonException("Outlook returned an appointment ending before it starts.");
                if (eventStart >= week.End || eventEnd <= week.Start)
                    continue;
                results.Add(new(item.Id, calendar.Name, item.Subject ?? "(No subject)",
                    eventStart, eventEnd, item.IsAllDay, item.Location?.DisplayName ?? ""));
            }
        }

        return results.OrderBy(e => e.Start).ThenByDescending(e => e.IsAllDay)
            .ThenBy(e => e.Subject, StringComparer.CurrentCultureIgnoreCase).ToArray();
    }

    private async Task<List<T>> ReadAllAsync<T>(
        string firstUrl, string token, CancellationToken cancellationToken)
    {
        var result = new List<T>();
        var visited = new HashSet<string>(StringComparer.Ordinal);
        string? next = firstUrl;
        while (next is not null)
        {
            if (!Uri.TryCreate(next, UriKind.Absolute, out var uri) ||
                uri.Scheme != Uri.UriSchemeHttps || uri.Host != "graph.microsoft.com" ||
                !uri.IsDefaultPort || uri.UserInfo.Length != 0 ||
                !uri.AbsolutePath.StartsWith("/v1.0/", StringComparison.Ordinal))
                throw new JsonException("Outlook returned an unexpected pagination address.");
            if (!visited.Add(next))
                throw new JsonException("Outlook returned a repeated page.");

            using var request = new HttpRequestMessage(HttpMethod.Get, uri);
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            request.Headers.Add("Prefer", "outlook.timezone=\"UTC\"");
            using var response = await http.SendAsync(request, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                var explanation = response.StatusCode switch
                {
                    HttpStatusCode.Unauthorized => "Sign in again; Outlook authorization expired.",
                    HttpStatusCode.Forbidden => "Calendar access was denied. Check consent or contact your Microsoft 365 administrator.",
                    HttpStatusCode.TooManyRequests => "Outlook is busy (rate limited). Wait a minute, then refresh.",
                    _ => "Unable to load Outlook calendars. Check your connection and try Refresh."
                };
                throw new GraphRequestException(response.StatusCode,
                    $"{explanation} (HTTP {(int)response.StatusCode})");
            }

            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            var page = await JsonSerializer.DeserializeAsync<GraphPage<T>>(
                stream, JsonOptions, cancellationToken)
                ?? throw new JsonException("Outlook returned an empty response.");
            if (page.Value is null)
                throw new JsonException("Outlook returned a response without a calendar list.");
            if (page.Value.Any(item => item is null))
                throw new JsonException("Outlook returned a null calendar item.");
            result.AddRange(page.Value);
            next = page.NextLink;
        }
        return result;
    }

    private static DateTimeOffset ParseTime(GraphTime time)
    {
        var local = DateTime.Parse(time.DateTime, CultureInfo.InvariantCulture, DateTimeStyles.None);
        var zone = TimeZoneInfo.FindSystemTimeZoneById(time.TimeZone);
        return new DateTimeOffset(DateTime.SpecifyKind(local, DateTimeKind.Unspecified),
            zone.GetUtcOffset(local));
    }

    private sealed record GraphPage<T>(
        [property: JsonPropertyName("value")] List<T>? Value,
        [property: JsonPropertyName("@odata.nextLink")] string? NextLink);

    private sealed class GraphCalendar
    {
        [JsonPropertyName("id")] public required string Id { get; init; }
        [JsonPropertyName("name")] public required string Name { get; init; }
    }

    private sealed class GraphEvent
    {
        [JsonPropertyName("id")] public required string Id { get; init; }
        [JsonPropertyName("subject")] public string? Subject { get; init; }
        [JsonPropertyName("start")] public required GraphTime Start { get; init; }
        [JsonPropertyName("end")] public required GraphTime End { get; init; }
        [JsonPropertyName("isAllDay")] public bool IsAllDay { get; init; }
        [JsonPropertyName("isCancelled")] public bool IsCancelled { get; init; }
        [JsonPropertyName("location")] public GraphLocation? Location { get; init; }
    }

    private sealed class GraphTime
    {
        [JsonPropertyName("dateTime")] public required string DateTime { get; init; }
        [JsonPropertyName("timeZone")] public required string TimeZone { get; init; }
    }

    private sealed record GraphLocation(
        [property: JsonPropertyName("displayName")] string? DisplayName);
}
