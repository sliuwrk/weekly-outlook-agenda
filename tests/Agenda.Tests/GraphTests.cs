using System.Net;
using System.Text;
using System.Text.Json;
using Agenda.Core;

namespace Agenda.Tests;

public sealed class GraphTests
{
    private static readonly WeekRange Week = new(
        new(2026, 12, 14, 0, 0, 0, TimeSpan.FromHours(-6)),
        new(2026, 12, 21, 0, 0, 0, TimeSpan.FromHours(-6)));

    [Fact]
    public async Task LoadsEveryCalendarAndEventPageWithRecurringInstancesAndLocalBoundaries()
    {
        using var handler = new StubHandler(
            Page([new { id = "work/id", name = "Work" }], "https://graph.microsoft.com/v1.0/me/calendars?$skip=1"),
            Page([new { id = "personal", name = "Personal" }]),
            Page([Event("recurring-1", "2026-12-15T15:00:00", "2026-12-15T16:00:00")],
                "https://graph.microsoft.com/v1.0/me/calendars/work%2Fid/calendarView?$skip=1"),
            Page([
                Event("recurring-2", "2026-12-17T15:00:00", "2026-12-17T16:00:00"),
                Event("cancelled", "2026-12-18T15:00:00", "2026-12-18T16:00:00", cancelled: true),
                Event("outside", "2026-12-21T06:00:00", "2026-12-21T07:00:00")]),
            Page([Event("all-day", "2026-12-14T06:00:00", "2026-12-15T06:00:00", allDay: true)]));
        using var http = new HttpClient(handler);
        var events = await new GraphAgendaSource(http, new StubTokens()).GetAppointmentsAsync(Week, default);

        Assert.Equal(["all-day", "recurring-1", "recurring-2"], events.Select(e => e.Id));
        Assert.Equal("Personal", events[0].Calendar);
        Assert.True(events[0].IsAllDay);
        Assert.Equal(TimeSpan.Zero, events[1].Start.Offset);
        Assert.Equal(5, handler.Urls.Count);
        Assert.Contains("work%2Fid/calendarView", handler.Urls[2]);
        var query = Uri.UnescapeDataString(handler.Urls[2]);
        Assert.Contains("startDateTime=2026-12-14T00:00:00.0000000-06:00", query);
        Assert.Contains("endDateTime=2026-12-21T00:00:00.0000000-06:00", query);
    }

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized)]
    [InlineData(HttpStatusCode.Forbidden)]
    [InlineData(HttpStatusCode.TooManyRequests)]
    [InlineData(HttpStatusCode.ServiceUnavailable)]
    public async Task FailureNeverLooksLikeAnEmptySuccessfulCalendar(HttpStatusCode status)
    {
        using var handler = new StubHandler(new HttpResponseMessage(status));
        using var http = new HttpClient(handler);
        var error = await Assert.ThrowsAsync<GraphRequestException>(() =>
            new GraphAgendaSource(http, new StubTokens()).GetAppointmentsAsync(Week, default));
        Assert.Equal(status, error.StatusCode);
        Assert.Contains($"HTTP {(int)status}", error.Message);
    }

    [Fact]
    public async Task FailureOnALaterCalendarDoesNotReturnAnIncompleteWeek()
    {
        using var handler = new StubHandler(
            Page([new { id = "one", name = "One" }, new { id = "two", name = "Two" }]),
            Page([Event("first", "2026-12-15T15:00:00", "2026-12-15T16:00:00")]),
            new HttpResponseMessage(HttpStatusCode.Forbidden));
        using var http = new HttpClient(handler);
        await Assert.ThrowsAsync<GraphRequestException>(() =>
            new GraphAgendaSource(http, new StubTokens()).GetAppointmentsAsync(Week, default));
    }

    [Theory]
    [InlineData("https://example.com/steal")]
    [InlineData("http://graph.microsoft.com/v1.0/me/calendars")]
    [InlineData("https://graph.microsoft.com:444/v1.0/me/calendars")]
    [InlineData("https://graph.microsoft.com/v1.0/me/calendars?$select=id,name&$top=100")]
    public async Task InvalidOrCyclicPaginationIsRejectedBeforeSendingToken(string next)
    {
        using var handler = new StubHandler(Page(Array.Empty<object>(), next));
        using var http = new HttpClient(handler);
        await Assert.ThrowsAsync<JsonException>(() =>
            new GraphAgendaSource(http, new StubTokens()).GetAppointmentsAsync(Week, default));
        Assert.Single(handler.Urls);
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("{\"value\":null}")]
    [InlineData("{\"value\":[null]}")]
    [InlineData("{\"value\":[{\"id\":null,\"name\":\"Broken\"}]}")]
    public async Task MalformedResponsesAreExplicitFailures(string json)
    {
        using var handler = new StubHandler(new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json")
        });
        using var http = new HttpClient(handler);
        await Assert.ThrowsAsync<JsonException>(() =>
            new GraphAgendaSource(http, new StubTokens()).GetAppointmentsAsync(Week, default));
    }

    [Fact]
    public async Task CancellationStopsTheCalendarRead()
    {
        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();
        using var handler = new StubHandler(Page(Array.Empty<object>()));
        using var http = new HttpClient(handler);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            new GraphAgendaSource(http, new StubTokens()).GetAppointmentsAsync(Week, cancellation.Token));
        Assert.Empty(handler.Urls);
    }

    private static object Event(string id, string start, string end, bool cancelled = false, bool allDay = false) => new
    {
        id, subject = id,
        start = new { dateTime = start, timeZone = "UTC" },
        end = new { dateTime = end, timeZone = "UTC" },
        isCancelled = cancelled, isAllDay = allDay,
        location = new { displayName = "Room 1" }
    };

    private static HttpResponseMessage Page<T>(T[] values, string? next = null) => new(HttpStatusCode.OK)
    {
        Content = new StringContent(JsonSerializer.Serialize(new Dictionary<string, object?>
        {
            ["value"] = values, ["@odata.nextLink"] = next
        }), Encoding.UTF8, "application/json")
    };

    private sealed class StubTokens : IAccessTokenProvider
    {
        public Task<string> GetAccessTokenAsync(CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult("test-only-placeholder");
        }
    }

    private sealed class StubHandler(params HttpResponseMessage[] pages) : HttpMessageHandler
    {
        public List<string> Urls { get; } = [];
        private readonly Queue<HttpResponseMessage> _pages = new(pages);

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            Assert.Equal("Bearer", request.Headers.Authorization?.Scheme);
            Assert.Equal("test-only-placeholder", request.Headers.Authorization?.Parameter);
            Assert.Equal("outlook.timezone=\"UTC\"", Assert.Single(request.Headers.GetValues("Prefer")));
            Urls.Add(request.RequestUri!.AbsoluteUri);
            return Task.FromResult(_pages.Dequeue());
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                foreach (var page in _pages)
                    page.Dispose();
            base.Dispose(disposing);
        }
    }
}
