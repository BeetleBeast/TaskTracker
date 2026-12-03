using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Ical.Net.CalendarComponents;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TaskTracker.Api.Data;
using TaskTracker.Api.Dtos;
using IcalCalendar = Ical.Net.Calendar;

namespace TaskTracker.Tests;

/// <summary>The calendar feed, its secret address and the one-task file: real HTTP into the real app and SQL Server.</summary>
public class CalendarApiTests(ApiFixture api) : IClassFixture<ApiFixture>
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    private readonly HttpClient _http = api.CreateClient();

    private async Task<TaskResponse> Create(object body)
    {
        var response = await _http.PostAsJsonAsync("/api/tasks", body, Json);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<TaskResponse>(Json))!;
    }

    private async Task<CalendarTokenResponse> NewToken()
    {
        var response = await _http.PostAsync("/api/calendar/token", null);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<CalendarTokenResponse>(Json))!;
    }

    private async Task<CalendarFeedResponse> Status() =>
        (await _http.GetFromJsonAsync<CalendarFeedResponse>("/api/calendar", Json))!;

    private async Task<string> Feed(string token, string query = "") =>
        await _http.GetStringAsync($"/api/calendar/feed/{token}.ics{query}");

    /// <summary>The feed's events for tasks whose title holds <paramref name="marker"/>, by summary.</summary>
    private static Dictionary<string, CalendarEvent> Events(string ics, string marker) =>
        IcalCalendar.Load(ics)!.Events.Where(e => e.Summary!.Contains(marker)).ToDictionary(e => e.Summary!);

    private static string Marker() => "m" + Guid.NewGuid().ToString("N")[..10];

    [Fact]
    public async Task A_new_address_works_until_it_is_replaced_or_switched_off()
    {
        await _http.DeleteAsync("/api/calendar/token");
        Assert.False((await Status()).Enabled);

        var first = await NewToken();
        Assert.EndsWith($"/api/calendar/feed/{first.Token}.ics", first.Url);
        Assert.True(first.Token.Length >= 40);
        var status = await Status();
        Assert.True(status.Enabled);
        Assert.Equal(first.CreatedAt, status.CreatedAt);

        var response = await _http.GetAsync(first.Url);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/calendar", response.Content.Headers.ContentType?.MediaType);

        var second = await NewToken();
        Assert.NotEqual(first.Token, second.Token);
        Assert.Equal(HttpStatusCode.NotFound, (await _http.GetAsync(first.Url)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await _http.GetAsync(second.Url)).StatusCode);

        Assert.Equal(HttpStatusCode.NoContent, (await _http.DeleteAsync("/api/calendar/token")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _http.GetAsync(second.Url)).StatusCode);
        Assert.False((await Status()).Enabled);
    }

    [Fact]
    public async Task A_wrong_address_finds_nothing()
    {
        await NewToken();

        Assert.Equal(HttpStatusCode.NotFound, (await _http.GetAsync("/api/calendar/feed/not-the-token.ics")).StatusCode);
    }

    [Fact]
    public async Task Only_a_hash_of_the_token_is_stored()
    {
        var made = await NewToken();

        using var scope = api.Services.CreateScope();
        var stored = await scope.ServiceProvider.GetRequiredService<TaskDbContext>().CalendarFeeds.SingleAsync();
        Assert.Equal(SHA256.HashData(Encoding.UTF8.GetBytes(made.Token)), stored.TokenHash);
    }

    [Fact]
    public async Task The_feed_holds_the_dates_of_open_tasks_subtasks_included()
    {
        var m = Marker();
        var parent = await Create(new { title = $"{m} both", dueDate = "2026-12-04T00:00:00", scheduledDate = "2026-12-02T14:30:00" });
        await Create(new { title = $"{m} sub", parentId = parent.Id, dueDate = "2026-12-05T23:59:00" });
        await Create(new { title = $"{m} done", status = "Done", dueDate = "2026-12-04T00:00:00" });
        await Create(new { title = $"{m} cancelled", status = "Cancelled", dueDate = "2026-12-04T00:00:00" });
        await Create(new { title = $"{m} undated" });
        var token = (await NewToken()).Token;

        var ics = await Feed(token);
        var events = Events(ics, m);

        Assert.Equal([$"Due: {m} both", $"Due: {m} sub", $"{m} both"], events.Keys.Order(StringComparer.Ordinal));
        // Midnight and 23:59 mean the day; any other time lasts half an hour, without a time zone.
        Assert.False(events[$"Due: {m} both"].Start!.HasTime);
        Assert.Equal(new DateTime(2026, 12, 4), events[$"Due: {m} both"].Start!.Value);
        Assert.False(events[$"Due: {m} sub"].Start!.HasTime);
        Assert.Equal(new DateTime(2026, 12, 5), events[$"Due: {m} sub"].Start!.Value);
        var timed = events[$"{m} both"];
        Assert.Equal(new DateTime(2026, 12, 2, 14, 30, 0), timed.Start!.Value);
        Assert.Null(timed.Start.TzId);
        Assert.Contains("DTSTART:20261202T143000\r\n", ics);
        Assert.Contains("DTEND:20261202T150000\r\n", ics);
        Assert.Contains("DTSTART;VALUE=DATE:20261204\r\n", ics);
        // The same event keeps its id from one read to the next, so calendars update rather than add.
        Assert.Equal(timed.Uid, Events(await Feed(token), m)[$"{m} both"].Uid);
        Assert.NotEqual(timed.Uid, events[$"Due: {m} both"].Uid);
    }

    [Fact]
    public async Task The_feed_carries_the_description_and_place()
    {
        var m = Marker();
        await Create(new { title = $"{m} visit", dueDate = "2026-12-04T10:00:00", description = "Bring keys; and, a map", location = "Gent", latitude = 51.05, longitude = 3.72 });

        var ics = await Feed((await NewToken()).Token);
        var visit = Events(ics, m)[$"Due: {m} visit"];

        Assert.Equal("Bring keys; and, a map", visit.Description);
        Assert.Equal("Gent", visit.Location);
        Assert.Equal(51.05, visit.GeographicLocation!.Latitude, 6);
        Assert.Equal(3.72, visit.GeographicLocation.Longitude, 6);
    }

    [Theory]
    [InlineData("Due", "Due: {0} two")]
    [InlineData("Scheduled", "{0} two")]
    public async Task The_feed_can_be_narrowed_to_one_of_the_dates(string dates, string expected)
    {
        var m = Marker();
        await Create(new { title = $"{m} two", dueDate = "2026-12-09T00:00:00", scheduledDate = "2026-12-08T00:00:00" });

        var events = Events(await Feed((await NewToken()).Token, $"?dates={dates}"), m);

        Assert.Equal(string.Format(expected, m), Assert.Single(events.Keys));
    }

    [Fact]
    public async Task An_unknown_choice_of_dates_is_refused()
    {
        var token = (await NewToken()).Token;

        Assert.Equal(HttpStatusCode.BadRequest, (await _http.GetAsync($"/api/calendar/feed/{token}.ics?dates=Never")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await _http.GetAsync($"/api/calendar/feed/{token}.ics?dates=7")).StatusCode);
    }

    [Fact]
    public async Task One_task_downloads_as_a_calendar_file()
    {
        var m = Marker();
        var task = await Create(new { title = $"{m} one", status = "Done", dueDate = "2026-12-10T09:00:00" });

        var response = await _http.GetAsync($"/api/tasks/{task.Id}/calendar.ics");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/calendar", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal($"task-{task.Id}.ics", response.Content.Headers.ContentDisposition?.FileName);
        Assert.Equal($"Due: {m} one", Assert.Single(IcalCalendar.Load(await response.Content.ReadAsStringAsync())!.Events).Summary);
    }

    [Fact]
    public async Task A_task_without_dates_or_that_does_not_exist_has_no_file()
    {
        var task = await Create(new { title = "no dates" });

        Assert.Equal(HttpStatusCode.NotFound, (await _http.GetAsync($"/api/tasks/{task.Id}/calendar.ics")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _http.GetAsync("/api/tasks/999999/calendar.ics")).StatusCode);
    }
}

/// <summary>With a key required, the feed's address is its own credential; everything else needs the key.</summary>
public class CalendarWithAuthTests(CalendarWithAuthTests.Factory api) : IClassFixture<CalendarWithAuthTests.Factory>
{
    private const string Key = "calendar-test-key";

    public sealed class Factory() : HardenedApiFactory(new() { ["Auth:ApiKeys:0"] = Key });

    private static HttpRequestMessage Request(HttpMethod method, string path, string? key)
    {
        var request = new HttpRequestMessage(method, path);
        if (key is not null) request.Headers.Add("X-Api-Key", key);
        return request;
    }

    [Fact]
    public async Task Managing_the_feed_needs_the_key_and_reading_it_does_not()
    {
        var http = api.CreateClient();
        foreach (var (method, path) in new[]
        {
            (HttpMethod.Get, "/api/calendar"), (HttpMethod.Post, "/api/calendar/token"),
            (HttpMethod.Delete, "/api/calendar/token"), (HttpMethod.Get, "/api/tasks/1/calendar.ics"),
        })
            Assert.Equal(HttpStatusCode.Unauthorized, (await http.SendAsync(Request(method, path, null))).StatusCode);

        var made = await http.SendAsync(Request(HttpMethod.Post, "/api/calendar/token", Key));
        var token = (await made.Content.ReadFromJsonAsync<CalendarTokenResponse>())!.Token;

        Assert.Equal(HttpStatusCode.OK, (await http.GetAsync($"/api/calendar/feed/{token}.ics")).StatusCode);
    }
}
