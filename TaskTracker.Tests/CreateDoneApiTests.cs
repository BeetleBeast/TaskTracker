using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using TaskTracker.Api.Dtos;
using TaskTracker.Api.Model;

namespace TaskTracker.Tests;

/// <summary>
/// Creating a task in any status, Done included (its own completedAt and createdAt, one completion, a log entry
/// only with a date), and correcting those times later with PUT /api/tasks/{id}/history. Real HTTP requests into
/// the real app and a real SQL Server.
/// </summary>
public class CreateDoneApiTests : IClassFixture<ApiFixture>
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    // 2026-11-24 09:00, the fixture's clock.
    private static readonly DateTime T0 = new(2026, 11, 24, 9, 0, 0);

    private readonly ApiFixture _api;
    private readonly HttpClient _http;

    public CreateDoneApiTests(ApiFixture api)
    {
        _api = api;
        _http = api.CreateClient();
        _api.Clock.Now = T0;
    }

    // ---- helpers -------------------------------------------------------------------

    private Task<HttpResponseMessage> Send(HttpMethod method, string url, object? body = null, string? ifMatch = null)
    {
        var request = new HttpRequestMessage(method, url);
        if (body is string text) request.Content = new StringContent(text, System.Text.Encoding.UTF8, "application/json");
        else if (body is not null) request.Content = JsonContent.Create(body, options: Json);
        if (ifMatch is not null) request.Headers.TryAddWithoutValidation("If-Match", ifMatch);
        return _http.SendAsync(request);
    }

    private static async Task<T> Body<T>(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<T>(Json))!;

    private Task<HttpResponseMessage> Post(object body) => Send(HttpMethod.Post, "/api/tasks", body);

    private async Task<TaskResponse> Create(object body)
    {
        var response = await Post(body);
        Assert.True(response.StatusCode == HttpStatusCode.Created, await response.Content.ReadAsStringAsync());
        return await Body<TaskResponse>(response);
    }

    private async Task<TaskResponse> Get(int id) =>
        (await _http.GetFromJsonAsync<TaskResponse>($"/api/tasks/{id}", Json))!;

    private async Task<CompletionListResponse> Log(int id) =>
        (await _http.GetFromJsonAsync<CompletionListResponse>($"/api/tasks/{id}/completions", Json))!;

    private Task<HttpResponseMessage> History(int id, string body, string? ifMatch = null) =>
        Send(HttpMethod.Put, $"/api/tasks/{id}/history", body, ifMatch);

    private static async Task<string[]> Errors(HttpResponseMessage response, string field)
    {
        var text = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == HttpStatusCode.BadRequest, text);
        using var document = JsonDocument.Parse(text);
        JsonElement messages = default;
        Assert.True(document.RootElement.TryGetProperty("errors", out var errors) && errors.TryGetProperty(field, out messages), text);
        return messages.EnumerateArray().Select(e => e.GetString()!).ToArray();
    }

    private static string Quoted(string version) => $"\"{version}\"";

    private async Task<(string Version, DateTime CreatedAt, DateTime? CompletedAt)> Snapshot(int id)
    {
        var task = await Get(id);
        return (task.Version, task.CreatedAt, task.CompletedAt);
    }

    // ---- creating a Done task --------------------------------------------------------

    [Fact]
    public async Task A_task_created_as_Done_with_a_completedAt_keeps_its_dates_and_gets_one_log_entry()
    {
        var created = await Create(new
        {
            title = "Released v0.2",
            status = "Done",
            createdAt = "2025-02-01T10:00:00",
            completedAt = "2025-03-01T17:30:00",
            dueDate = "2025-03-01T00:00:00",
        });

        Assert.Equal(StatusType.Done, created.Status);
        Assert.Equal(1, created.CompletionCount);
        Assert.Equal(new DateTime(2025, 2, 1, 10, 0, 0), created.CreatedAt);
        Assert.Equal(new DateTime(2025, 3, 1, 17, 30, 0), created.CompletedAt);
        Assert.Equal(T0, created.UpdatedAt);
        Assert.Equal(created.Version, (await Get(created.Id)).Version);

        var log = await Log(created.Id);
        var entry = Assert.Single(log.Items);
        Assert.Equal(new DateTime(2025, 3, 1, 17, 30, 0), entry.CompletedAt);
        Assert.False(entry.Skipped);
        Assert.Null(entry.Note);
        Assert.Equal(new DateTime(2025, 3, 1), entry.DueDate);
        Assert.Equal(created.Id, entry.TaskId);
    }

    [Fact]
    public async Task A_task_created_as_Done_without_a_completedAt_leaves_it_empty_and_logs_nothing()
    {
        var created = await Create(new { title = "Released v0.1", status = "Done" });

        Assert.Equal(StatusType.Done, created.Status);
        Assert.Equal(1, created.CompletionCount);
        Assert.Null(created.CompletedAt); // not "now": the date isn't known
        Assert.Equal(T0, created.CreatedAt);
        Assert.Empty((await Log(created.Id)).Items);
    }

    [Fact]
    public async Task Without_a_createdAt_a_Done_task_is_created_when_it_was_completed()
    {
        var created = await Create(new { title = "old", status = "Done", completedAt = "2025-03-01T17:30:00" });

        Assert.Equal(new DateTime(2025, 3, 1, 17, 30, 0), created.CreatedAt);
    }

    [Fact]
    public async Task A_task_created_as_Done_is_locked_like_any_Done_task()
    {
        var created = await Create(new { title = "done", status = "Done" });

        var put = await Send(HttpMethod.Put, $"/api/tasks/{created.Id}", new { title = "edited", status = "ToDo" });
        var start = await Send(HttpMethod.Post, $"/api/tasks/{created.Id}/start");
        var complete = await Send(HttpMethod.Post, $"/api/tasks/{created.Id}/complete");

        Assert.Equal(HttpStatusCode.Conflict, put.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, start.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, complete.StatusCode);

        // Reopening and completing it again counts on from its one completion.
        Assert.Equal(HttpStatusCode.OK, (await Send(HttpMethod.Post, $"/api/tasks/{created.Id}/reopen")).StatusCode);
        var again = await Body<TaskResponse>(await Send(HttpMethod.Post, $"/api/tasks/{created.Id}/complete"));
        Assert.Equal(2, again.CompletionCount);
        Assert.Equal(T0, again.CompletedAt);
    }

    [Fact]
    public async Task A_repeating_task_cannot_be_created_as_Done()
    {
        var response = await Post(new { title = "weekly", status = "Done", dueDate = "2026-11-30T09:00:00", recurrence = "FREQ=WEEKLY" });

        Assert.Contains("repeating task can't be created as Done", Assert.Single(await Errors(response, "Status")));
    }

    [Fact]
    public async Task CompletedAt_on_a_task_that_is_not_created_Done_is_a_400()
    {
        var response = await Post(new { title = "open", completedAt = "2025-03-01T17:30:00" });

        await Errors(response, "CompletedAt");
    }

    [Fact]
    public async Task CreatedAt_and_completedAt_cannot_be_in_the_future()
    {
        var response = await Post(new { title = "later", status = "Done", createdAt = "2026-11-24T23:00:01", completedAt = "2026-11-25T00:00:00" });

        Assert.Equal(["CreatedAt can't be in the future."], await Errors(response, "CreatedAt"));
        Assert.Equal(["CompletedAt can't be in the future."], await Errors(response, "CompletedAt"));
        Assert.Equal(HttpStatusCode.Created, (await Post(new { title = "now", status = "Done", createdAt = "2026-11-24T09:00:00", completedAt = "2026-11-24T09:00:00" })).StatusCode);
    }

    // The dates are wall-clock values with no zone: a user up to 14 hours ahead of the server (UTC+14) can mean "just now".
    [Fact]
    public async Task A_date_up_to_14_hours_past_the_servers_clock_is_accepted_and_one_second_more_is_a_400()
    {
        _api.Clock.Now = T0; // 09:00, so the limit is 23:00

        var atTheLimit = await Create(new { title = "just now in Auckland", status = "Done", createdAt = "2026-11-24T22:00:00", completedAt = "2026-11-24T23:00:00" });
        Assert.Equal(new DateTime(2026, 11, 24, 23, 0, 0), atTheLimit.CompletedAt);
        Assert.Equal(new DateTime(2026, 11, 24, 22, 0, 0), atTheLimit.CreatedAt);

        Assert.Equal(["CreatedAt can't be in the future."], await Errors(await Post(new { title = "late", createdAt = "2026-11-24T23:00:01" }), "CreatedAt"));
        Assert.Equal(["CompletedAt can't be in the future."], await Errors(await Post(new { title = "late", status = "Done", completedAt = "2026-11-24T23:00:01" }), "CompletedAt"));

        // The same rule on the history endpoint, relative to the clock as it is then.
        _api.Clock.Now = T0.AddHours(-9); // 00:00, so the limit is 14:00
        Assert.Equal(HttpStatusCode.OK, (await History(atTheLimit.Id, """{ "createdAt": "2026-11-24T14:00:00", "completedAt": "2026-11-24T14:00:00" }""")).StatusCode);
        Assert.Equal(["CompletedAt can't be in the future."], await Errors(await History(atTheLimit.Id, """{ "completedAt": "2026-11-24T14:00:01" }"""), "CompletedAt"));
    }

    [Fact]
    public async Task CreatedAt_after_completedAt_is_a_400()
    {
        var response = await Post(new { title = "backwards", status = "Done", createdAt = "2025-03-02T00:00:00", completedAt = "2025-03-01T00:00:00" });

        Assert.Contains("on or before CompletedAt", Assert.Single(await Errors(response, "CreatedAt")));
    }

    [Fact]
    public async Task Any_task_may_be_given_its_createdAt()
    {
        var created = await Create(new { title = "noted long ago", createdAt = "2024-06-01T08:00:00" });

        Assert.Equal(new DateTime(2024, 6, 1, 8, 0, 0), created.CreatedAt);
        Assert.Equal(T0, created.UpdatedAt);
        Assert.Equal(0, created.CompletionCount);
        Assert.Null(created.CompletedAt);
    }

    [Theory]
    [InlineData("InProgress")]
    [InlineData("InReview")]
    [InlineData("Cancelled")]
    [InlineData("Backlog")]
    public async Task A_task_can_be_created_in_any_open_or_closed_status(string status)
    {
        var created = await Create(new { title = status, status });

        Assert.Equal(Enum.Parse<StatusType>(status), created.Status);
        Assert.Equal(0, created.CompletionCount);
    }

    [Fact]
    public async Task A_task_created_as_Waiting_keeps_its_wait()
    {
        var created = await Create(new { title = "quote", status = "Waiting", waitingOn = " Sam ", followUpDate = "2026-12-01T09:00:00" });

        Assert.Equal(StatusType.Waiting, created.Status);
        Assert.Equal("Sam", created.WaitingOn);
        Assert.Equal(new DateTime(2026, 12, 1, 9, 0, 0), created.FollowUpDate);
    }

    [Fact]
    public async Task A_Done_task_can_go_under_a_Done_parent_but_an_open_one_cannot()
    {
        var parent = await Create(new { title = "v0.1", status = "Done" });

        var done = await Create(new { title = "fix", status = "Done", parentId = parent.Id });
        var open = await Post(new { title = "more", parentId = parent.Id });

        Assert.Equal(parent.Id, done.ParentId);
        await Errors(open, "ParentId");
    }

    [Fact]
    public async Task A_Done_task_may_be_created_blocked_by_an_open_task_as_history_but_an_InProgress_one_may_not()
    {
        var blocker = await Create(new { title = "open blocker" });

        var done = await Create(new { title = "done anyway", status = "Done", blockedBy = new[] { blocker.Id } });
        var started = await Post(new { title = "started", status = "InProgress", blockedBy = new[] { blocker.Id } });
        var startedFree = await Create(new { title = "started", status = "InProgress", blockedBy = new[] { done.Id } });

        Assert.True(done.Blocked);
        Assert.Contains($"blocked by open tasks: {blocker.Id}", Assert.Single(await Errors(started, "Status")));
        Assert.Equal(StatusType.InProgress, startedFree.Status);
    }

    // ---- PUT /api/tasks/{id}/history ---------------------------------------------------

    [Fact]
    public async Task History_changes_a_Done_tasks_times_leaving_updatedAt_alone_and_moving_its_version()
    {
        var created = await Create(new { title = "v0.3", status = "Done", completedAt = "2025-05-01T12:00:00" });
        _api.Clock.Now = T0.AddHours(1);

        var response = await History(created.Id, """{ "createdAt": "2025-04-01T09:00:00", "completedAt": "2025-05-02T12:00:00" }""");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var changed = await Body<TaskResponse>(response);
        Assert.Equal(new DateTime(2025, 4, 1, 9, 0, 0), changed.CreatedAt);
        Assert.Equal(new DateTime(2025, 5, 2, 12, 0, 0), changed.CompletedAt);
        Assert.Equal(created.UpdatedAt, changed.UpdatedAt);
        Assert.NotEqual(created.Version, changed.Version);
        Assert.Equal(Quoted(changed.Version), response.Headers.ETag!.Tag);
        Assert.Equal(StatusType.Done, changed.Status);
        Assert.Equal(1, changed.CompletionCount);
        Assert.Equal((changed.Version, changed.CreatedAt, changed.CompletedAt), await Snapshot(created.Id));

        // The log is history: its entry keeps the time it was written with.
        Assert.Equal(new DateTime(2025, 5, 1, 12, 0, 0), Assert.Single((await Log(created.Id)).Items).CompletedAt);
    }

    [Fact]
    public async Task History_is_a_merge_patch_left_out_keeps_and_null_clears_completedAt()
    {
        var created = await Create(new { title = "v0.4", status = "Done", createdAt = "2025-01-01T00:00:00", completedAt = "2025-02-01T00:00:00" });

        var onlyCreated = await Body<TaskResponse>(await History(created.Id, """{ "createdAt": "2025-01-15T00:00:00" }"""));
        Assert.Equal(new DateTime(2025, 2, 1), onlyCreated.CompletedAt);

        var cleared = await Body<TaskResponse>(await History(created.Id, """{ "completedAt": null }"""));
        Assert.Null(cleared.CompletedAt);
        Assert.Equal(new DateTime(2025, 1, 15), cleared.CreatedAt);
        Assert.Equal(StatusType.Done, cleared.Status);

        var nothing = await History(created.Id, "{}");
        Assert.Equal(HttpStatusCode.OK, nothing.StatusCode);
        Assert.Equal(new DateTime(2025, 1, 15), (await Body<TaskResponse>(nothing)).CreatedAt);
    }

    [Fact]
    public async Task History_honours_If_Match()
    {
        var created = await Create(new { title = "v0.5", status = "Done" });

        var stale = await History(created.Id, """{ "createdAt": "2025-01-01T00:00:00" }""", Quoted("0000000000000001"));
        Assert.Equal(HttpStatusCode.PreconditionFailed, stale.StatusCode);
        Assert.Equal((created.Version, created.CreatedAt, created.CompletedAt), await Snapshot(created.Id));

        var current = await History(created.Id, """{ "createdAt": "2025-01-01T00:00:00" }""", Quoted(created.Version));
        Assert.Equal(HttpStatusCode.OK, current.StatusCode);

        // The version it had is stale now.
        var again = await History(created.Id, """{ "createdAt": "2025-01-02T00:00:00" }""", Quoted(created.Version));
        Assert.Equal(HttpStatusCode.PreconditionFailed, again.StatusCode);
    }

    [Fact]
    public async Task History_works_on_an_open_task_that_was_completed_before()
    {
        var task = await Create(new { title = "weekly", createdAt = "2026-11-01T00:00:00", dueDate = "2026-11-30T09:00:00", recurrence = "FREQ=WEEKLY" });
        var completed = await Body<TaskResponse>(await Send(HttpMethod.Post, $"/api/tasks/{task.Id}/complete"));
        Assert.Equal(StatusType.ToDo, completed.Status);

        var changed = await Body<TaskResponse>(await History(task.Id, """{ "completedAt": "2026-11-24T08:00:00" }"""));

        Assert.Equal(new DateTime(2026, 11, 24, 8, 0, 0), changed.CompletedAt);
        Assert.Equal(completed.UpdatedAt, changed.UpdatedAt);
    }

    [Fact]
    public async Task History_validation()
    {
        var never = await Create(new { title = "never completed", createdAt = "2025-01-01T00:00:00" });
        var done = await Create(new { title = "done", status = "Done", createdAt = "2025-01-01T00:00:00", completedAt = "2025-02-01T00:00:00" });

        Assert.Contains("can't be cleared", Assert.Single(await Errors(await History(done.Id, """{ "createdAt": null }"""), "CreatedAt")));
        Assert.Contains("never been completed", Assert.Single(await Errors(await History(never.Id, """{ "completedAt": "2025-02-01T00:00:00" }"""), "CompletedAt")));
        Assert.Equal(["CreatedAt can't be in the future."], await Errors(await History(never.Id, """{ "createdAt": "2026-11-24T23:00:01" }"""), "CreatedAt"));
        Assert.Equal(["CompletedAt can't be in the future."], await Errors(await History(done.Id, """{ "completedAt": "2026-11-25T00:00:00" }"""), "CompletedAt"));
        // A problem can come from the field left out: the kept completedAt is before the new createdAt.
        Assert.Contains("on or before CompletedAt", Assert.Single(await Errors(await History(done.Id, """{ "createdAt": "2025-03-01T00:00:00" }"""), "CreatedAt")));

        // Clearing a completedAt is fine on any task, and nothing above was saved.
        Assert.Equal(HttpStatusCode.OK, (await History(never.Id, """{ "completedAt": null }""")).StatusCode);
        Assert.Equal(new DateTime(2025, 1, 1), (await Get(done.Id)).CreatedAt);
        Assert.Equal(new DateTime(2025, 2, 1), (await Get(done.Id)).CompletedAt);
    }

    [Fact]
    public async Task History_with_only_a_createdAt_later_than_the_stored_completedAt_is_a_400_and_changes_nothing()
    {
        var done = await Create(new { title = "done", status = "Done", createdAt = "2025-01-01T00:00:00", completedAt = "2025-02-01T00:00:00" });

        var response = await History(done.Id, """{ "createdAt": "2025-02-02T00:00:00" }""");

        Assert.Contains("on or before CompletedAt", Assert.Single(await Errors(response, "CreatedAt")));
        Assert.Equal((done.Version, done.CreatedAt, done.CompletedAt), await Snapshot(done.Id));
    }

    [Fact]
    public async Task History_with_a_createdAt_later_than_the_first_completion_log_entry_is_a_400()
    {
        // Done on 2025-02-01 (the log's one entry), then its completedAt is corrected to a later day: the log keeps its entry.
        var done = await Create(new { title = "done", status = "Done", createdAt = "2025-01-01T00:00:00", completedAt = "2025-02-01T00:00:00" });
        Assert.Equal(HttpStatusCode.OK, (await History(done.Id, """{ "completedAt": "2025-06-01T00:00:00" }""")).StatusCode);
        var before = await Snapshot(done.Id);

        // After the logged completion, though before the corrected completedAt: refused, and nothing is saved.
        var response = await History(done.Id, """{ "createdAt": "2025-03-01T00:00:00" }""");

        var message = Assert.Single(await Errors(response, "CreatedAt"));
        Assert.Contains("first entry of the task's completion log (2025-02-01T00:00:00)", message);
        Assert.Equal(before, await Snapshot(done.Id));

        // Clearing completedAt doesn't lift it: the log is still there.
        Assert.Equal(HttpStatusCode.OK, (await History(done.Id, """{ "completedAt": null }""")).StatusCode);
        Assert.Single(await Errors(await History(done.Id, """{ "createdAt": "2025-03-01T00:00:00" }"""), "CreatedAt"));

        // On or before the entry is fine, and so is any date for a task whose log is empty (created Done without a date).
        Assert.Equal(HttpStatusCode.OK, (await History(done.Id, """{ "createdAt": "2025-02-01T00:00:00" }""")).StatusCode);
        var undated = await Create(new { title = "undated", status = "Done" });
        Assert.Equal(HttpStatusCode.OK, (await History(undated.Id, """{ "createdAt": "2026-11-01T00:00:00" }""")).StatusCode);

        // A correction that leaves createdAt alone is never refused over it (an older task may disagree with its log).
        Assert.Equal(HttpStatusCode.OK, (await History(done.Id, """{ "completedAt": null }""")).StatusCode);
    }

    [Fact]
    public async Task History_of_an_unknown_task_is_a_404() =>
        Assert.Equal(HttpStatusCode.NotFound, (await History(987654, """{ "createdAt": "2025-01-01T00:00:00" }""")).StatusCode);
}
