using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TaskTracker.Api.Data;
using TaskTracker.Api.Dtos;
using TaskTracker.Api.Model;

namespace TaskTracker.Tests;

/// <summary>
/// End-to-end tests for the completion log (GET /api/tasks/{id}/completions), the optional note on
/// complete, and skipping an occurrence of a repeating task. Real HTTP requests into the real app
/// and a real SQL Server.
/// </summary>
public class CompletionsApiTests : IClassFixture<ApiFixture>
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    private readonly ApiFixture _api;
    private readonly HttpClient _http;

    public CompletionsApiTests(ApiFixture api)
    {
        _api = api;
        _http = api.CreateClient();
        _api.Clock.Now = new DateTime(2026, 11, 24, 9, 0, 0); // a Tuesday
    }

    // ---- helpers -------------------------------------------------------------------

    private async Task<TaskResponse> Create(object body)
    {
        var response = await _http.PostAsJsonAsync("/api/tasks", body, Json);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<TaskResponse>(Json))!;
    }

    private async Task<TaskResponse> Get(int id) =>
        (await _http.GetFromJsonAsync<TaskResponse>($"/api/tasks/{id}", Json))!;

    // POST .../complete or .../skip, with a JSON body when one is given and no body at all otherwise.
    private async Task<HttpResponseMessage> Post(int id, string action, object? body = null, string? ifMatch = null)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, $"/api/tasks/{id}/{action}");
        if (body is not null) request.Content = JsonContent.Create(body, options: Json);
        if (ifMatch is not null) request.Headers.TryAddWithoutValidation("If-Match", ifMatch);
        return await _http.SendAsync(request);
    }

    private async Task<TaskResponse> PostOk(int id, string action, object? body = null)
    {
        var response = await Post(id, action, body);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<TaskResponse>(Json))!;
    }

    private async Task<CompletionListResponse> Log(int id, string query = "") =>
        (await _http.GetFromJsonAsync<CompletionListResponse>($"/api/tasks/{id}/completions{query}", Json))!;

    private static string Quoted(TaskResponse task) => $"\"{task.Version}\"";

    private static void AssertSame(TaskResponse expected, TaskResponse actual) =>
        Assert.Equal(JsonSerializer.Serialize(expected, Json), JsonSerializer.Serialize(actual, Json));

    private static async Task AssertConflict(HttpResponseMessage response, string title)
    {
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal(title, (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("title").GetString());
    }

    private static async Task AssertBadRequestOnNote(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        var errors = JsonDocument.Parse(body).RootElement.GetProperty("errors");
        Assert.True(errors.EnumerateObject().Any(p => string.Equals(p.Name, "Note", StringComparison.OrdinalIgnoreCase)), body);
    }

    // ---- complete writes the log ---------------------------------------------------

    [Fact]
    public async Task Completing_a_one_off_task_logs_one_entry_with_the_same_time_as_the_task()
    {
        var task = await Create(new { title = "Book the dentist", dueDate = "2026-11-27T17:00:00", scheduledDate = "2026-11-25T09:00:00" });
        _api.Clock.Now = new DateTime(2026, 11, 25, 15, 30, 0);

        var done = await PostOk(task.Id, "complete");

        var log = await Log(task.Id);
        var entry = Assert.Single(log.Items);
        Assert.Equal(1, log.Total);
        Assert.Equal(task.Id, entry.TaskId);
        Assert.Equal(done.CompletedAt, entry.CompletedAt);
        Assert.Equal(_api.Clock.Now, entry.CompletedAt);
        Assert.False(entry.Skipped);
        Assert.Null(entry.Note);
        Assert.Equal(new DateTime(2026, 11, 27, 17, 0, 0), entry.DueDate);
        Assert.Equal(new DateTime(2026, 11, 25, 9, 0, 0), entry.ScheduledDate);
    }

    [Fact]
    public async Task Complete_takes_an_optional_note_which_is_trimmed_and_blank_means_none()
    {
        var withNote = await Create(new { title = "a" });
        var blank = await Create(new { title = "b" });
        var emptyObject = await Create(new { title = "c" });

        await PostOk(withNote.Id, "complete", new { note = "  Took longer than planned.  " });
        await PostOk(blank.Id, "complete", new { note = "   " });
        await PostOk(emptyObject.Id, "complete", new { });

        Assert.Equal("Took longer than planned.", Assert.Single((await Log(withNote.Id)).Items).Note);
        Assert.Null(Assert.Single((await Log(blank.Id)).Items).Note);
        Assert.Null(Assert.Single((await Log(emptyObject.Id)).Items).Note);
    }

    [Fact]
    public async Task Complete_still_works_with_no_body_or_an_empty_json_body()
    {
        var noBody = await Create(new { title = "a" });
        var emptyJson = await Create(new { title = "b" });

        Assert.Equal(StatusType.Done, (await PostOk(noBody.Id, "complete")).Status);

        var response = await _http.PostAsync($"/api/tasks/{emptyJson.Id}/complete", new StringContent("", Encoding.UTF8, "application/json"));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(StatusType.Done, (await Get(emptyJson.Id)).Status);

        Assert.Single((await Log(noBody.Id)).Items);
        Assert.Single((await Log(emptyJson.Id)).Items);
    }

    [Theory]
    [InlineData("complete")]
    [InlineData("skip")]
    public async Task A_note_over_4000_characters_is_a_400_and_nothing_changes(string action)
    {
        var task = await Create(new { title = "Weekly review", dueDate = "2026-11-23T09:00:00", recurrence = "FREQ=WEEKLY;BYDAY=MO" });

        await AssertBadRequestOnNote(await Post(task.Id, action, new { note = new string('x', 4001) }));

        AssertSame(task, await Get(task.Id));
        Assert.Equal(0, (await Log(task.Id)).Total);

        // The limit counts after trimming, so surrounding spaces don't push it over.
        await PostOk(task.Id, action, new { note = "  " + new string('x', 4000) + "  " });
        Assert.Equal(4000, Assert.Single((await Log(task.Id)).Items).Note!.Length);
    }

    [Fact]
    public async Task A_refused_completion_logs_nothing()
    {
        var parent = await Create(new { title = "parent" });
        await Create(new { title = "open", parentId = parent.Id });

        await AssertConflict(await Post(parent.Id, "complete"), "Task has open subtasks");

        Assert.Equal(0, (await Log(parent.Id)).Total);
    }

    [Fact]
    public async Task The_log_does_not_move_the_task_version_or_updatedAt_beyond_what_complete_does()
    {
        var task = await Create(new { title = "x" });
        _api.Clock.Now = new DateTime(2026, 11, 25, 12, 0, 0);

        var response = await Post(task.Id, "complete", new { note = "done" });
        var done = (await response.Content.ReadFromJsonAsync<TaskResponse>(Json))!;

        Assert.Equal(_api.Clock.Now, done.UpdatedAt);
        Assert.Equal(Quoted(done), response.Headers.ETag!.Tag);

        _api.Clock.Now = new DateTime(2026, 11, 26, 12, 0, 0);
        await Log(task.Id);
        AssertSame(done, await Get(task.Id)); // reading the log changes nothing either
    }

    // ---- a recurring task's history ------------------------------------------------

    [Fact]
    public async Task A_recurring_task_logs_each_occurrence_newest_first()
    {
        // Every Monday; the first one, Nov 23, is already past.
        var task = await Create(new { title = "Weekly review", dueDate = "2026-11-23T09:00:00", scheduledDate = "2026-11-21T09:00:00", recurrence = "FREQ=WEEKLY;BYDAY=MO" });

        await PostOk(task.Id, "complete", new { note = "first" });       // Nov 23 done; now due Nov 30
        _api.Clock.Now = new DateTime(2026, 11, 30, 8, 0, 0);
        var skipped = await PostOk(task.Id, "skip", new { note = "away" }); // Nov 30 skipped; now due Dec 7
        _api.Clock.Now = new DateTime(2026, 12, 7, 18, 0, 0);
        var last = await PostOk(task.Id, "complete");                    // Dec 7 done; now due Dec 14

        var log = await Log(task.Id);
        Assert.Equal(3, log.Total);
        Assert.Equal([false, true, false], log.Items.Select(c => c.Skipped));
        Assert.Equal([null, "away", "first"], log.Items.Select(c => c.Note));
        Assert.Equal(
            [new DateTime(2026, 12, 7, 9, 0, 0), new DateTime(2026, 11, 30, 9, 0, 0), new DateTime(2026, 11, 23, 9, 0, 0)],
            log.Items.Select(c => c.DueDate!.Value));
        Assert.Equal(new DateTime(2026, 11, 28, 9, 0, 0), log.Items[1].ScheduledDate);
        Assert.Equal(
            [new DateTime(2026, 12, 7, 18, 0, 0), new DateTime(2026, 11, 30, 8, 0, 0), new DateTime(2026, 11, 24, 9, 0, 0)],
            log.Items.Select(c => c.CompletedAt));

        // The skip moved the task on without counting it.
        Assert.Equal(new DateTime(2026, 12, 7, 9, 0, 0), skipped.DueDate);
        Assert.Equal(1, skipped.CompletionCount);
        Assert.Equal(new DateTime(2026, 11, 24, 9, 0, 0), skipped.CompletedAt);
        Assert.Equal(2, last.CompletionCount);
        Assert.Equal(new DateTime(2026, 12, 14, 9, 0, 0), last.DueDate);
    }

    [Fact]
    public async Task The_log_pages_with_limit_and_offset()
    {
        var task = await Create(new { title = "Daily", dueDate = "2026-11-24T08:00:00", recurrence = "FREQ=DAILY" });
        for (var day = 0; day < 3; day++)
        {
            _api.Clock.Now = new DateTime(2026, 11, 24 + day, 9, 0, 0);
            await PostOk(task.Id, "complete", new { note = $"day {day}" });
        }

        var first = await Log(task.Id, "?limit=2");
        var rest = await Log(task.Id, "?limit=2&offset=2");

        Assert.Equal(["day 2", "day 1"], first.Items.Select(c => c.Note));
        Assert.Equal(3, first.Total);
        Assert.Equal(["day 0"], rest.Items.Select(c => c.Note));
        Assert.Equal(3, rest.Total);
        Assert.Equal(HttpStatusCode.BadRequest, (await _http.GetAsync($"/api/tasks/{task.Id}/completions?limit=0")).StatusCode);
    }

    [Fact]
    public async Task The_log_of_an_unknown_task_is_404()
    {
        Assert.Equal(HttpStatusCode.NotFound, (await _http.GetAsync("/api/tasks/987654/completions")).StatusCode);
    }

    [Fact]
    public async Task A_task_completed_before_the_log_existed_lists_an_empty_log_and_keeps_its_count()
    {
        // As a V0.0.4 database looks after the upgrade: Done, counted, but no log rows.
        var task = await Create(new { title = "Old" });
        using (var scope = _api.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<TaskDbContext>();
            var completedAt = new DateTime(2026, 1, 5, 10, 0, 0);
            await db.Database.ExecuteSqlInterpolatedAsync(
                $"UPDATE dbo.Tasks SET Status = 'Done', CompletionCount = 3, History_CompletedAt = {completedAt} WHERE Id = {task.Id}");
        }

        var log = await Log(task.Id);
        Assert.Empty(log.Items);
        Assert.Equal(0, log.Total);
        Assert.Equal(3, (await Get(task.Id)).CompletionCount);

        // Reopening and completing it adds to the count it had; the log only has the new entry.
        await PostOk(task.Id, "reopen");
        Assert.Equal(4, (await PostOk(task.Id, "complete")).CompletionCount);
        Assert.Equal(1, (await Log(task.Id)).Total);
    }

    [Fact]
    public async Task Reopening_a_done_task_keeps_its_log()
    {
        var task = await Create(new { title = "Fix the leak" });
        await PostOk(task.Id, "complete", new { note = "patched it" });

        await PostOk(task.Id, "reopen");
        await PostOk(task.Id, "complete", new { note = "replaced the pipe" });

        Assert.Equal(["replaced the pipe", "patched it"], (await Log(task.Id)).Items.Select(c => c.Note));
    }

    [Fact]
    public async Task Deleting_a_task_deletes_its_log()
    {
        var task = await Create(new { title = "x" });
        await PostOk(task.Id, "complete");

        Assert.Equal(HttpStatusCode.NoContent, (await _http.DeleteAsync($"/api/tasks/{task.Id}")).StatusCode);

        using var scope = _api.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<TaskDbContext>();
        Assert.False(await db.Completions.AnyAsync(c => c.TaskId == task.Id));
    }

    // ---- skip ----------------------------------------------------------------------

    [Fact]
    public async Task Skip_on_a_one_off_task_is_409_and_changes_nothing()
    {
        var task = await Create(new { title = "Book the dentist", dueDate = "2026-11-27T17:00:00" });

        await AssertConflict(await Post(task.Id, "skip", new { note = "no" }), "Task cannot be skipped");

        AssertSame(task, await Get(task.Id));
        Assert.Equal(0, (await Log(task.Id)).Total);
    }

    [Fact]
    public async Task Skip_on_an_unknown_task_is_404()
    {
        Assert.Equal(HttpStatusCode.NotFound, (await Post(987654, "skip")).StatusCode);
    }

    [Fact]
    public async Task Skip_resets_subtasks_and_is_not_blocked_by_open_ones()
    {
        var parent = await Create(new { title = "Clean", dueDate = "2026-11-23T00:00:00", recurrence = "FREQ=WEEKLY;BYDAY=MO" });
        var started = await Create(new { title = "Kitchen", parentId = parent.Id });
        var untouched = await Create(new { title = "Bathroom", parentId = parent.Id });
        await PostOk(started.Id, "start");

        var skipped = await PostOk(parent.Id, "skip");

        Assert.Equal(StatusType.ToDo, skipped.Status);
        Assert.Equal(new DateTime(2026, 11, 30), skipped.DueDate);
        Assert.Equal(0, skipped.CompletionCount);
        Assert.Null(skipped.CompletedAt);
        Assert.Equal(StatusType.ToDo, (await Get(started.Id)).Status);
        Assert.Equal(StatusType.ToDo, (await Get(untouched.Id)).Status);
    }

    [Fact]
    public async Task Skipping_the_last_occurrence_makes_the_task_done_as_complete_would()
    {
        var task = await Create(new { title = "Twice", dueDate = "2026-11-23T09:00:00", recurrence = "FREQ=WEEKLY;BYDAY=MO;COUNT=2" });

        var first = await PostOk(task.Id, "complete");
        Assert.Equal("FREQ=WEEKLY;BYDAY=MO;COUNT=1", first.Recurrence);

        _api.Clock.Now = new DateTime(2026, 11, 30, 10, 0, 0);
        var last = await PostOk(task.Id, "skip", new { note = "not needed" });

        Assert.Equal(StatusType.Done, last.Status);
        Assert.Equal(1, last.CompletionCount);                              // the skip doesn't count
        Assert.Equal(new DateTime(2026, 11, 24, 9, 0, 0), last.CompletedAt); // still the real completion
        Assert.Equal(_api.Clock.Now, last.UpdatedAt);
        Assert.Equal([true, false], (await Log(task.Id)).Items.Select(c => c.Skipped));

        await AssertConflict(await Post(task.Id, "skip"), "Task cannot be skipped"); // Done now
    }

    [Fact]
    public async Task Open_subtasks_block_skipping_the_last_occurrence()
    {
        var parent = await Create(new { title = "Last one", dueDate = "2026-11-23T00:00:00", recurrence = "FREQ=WEEKLY;BYDAY=MO;COUNT=1" });
        await Create(new { title = "step", parentId = parent.Id });
        // Read again: it has a subtask to count now.
        parent = await Get(parent.Id);

        await AssertConflict(await Post(parent.Id, "skip"), "Task has open subtasks");

        AssertSame(parent, await Get(parent.Id));
        Assert.Equal(0, (await Log(parent.Id)).Total);
    }

    [Fact]
    public async Task Skip_honours_If_Match()
    {
        var task = await Create(new { title = "Weekly review", dueDate = "2026-11-23T09:00:00", recurrence = "FREQ=WEEKLY;BYDAY=MO" });
        var moved = await PostOk(task.Id, "skip"); // someone else skips first

        var stale = await Post(task.Id, "skip", ifMatch: Quoted(task));
        Assert.Equal(HttpStatusCode.PreconditionFailed, stale.StatusCode);
        AssertSame(moved, await Get(task.Id));
        Assert.Equal(1, (await Log(task.Id)).Total);

        var fresh = await Post(task.Id, "skip", new { note = "again" }, Quoted(moved));
        Assert.Equal(HttpStatusCode.OK, fresh.StatusCode);
        var skipped = (await fresh.Content.ReadFromJsonAsync<TaskResponse>(Json))!;
        Assert.Equal(Quoted(skipped), fresh.Headers.ETag!.Tag);
        Assert.Equal(new DateTime(2026, 12, 7, 9, 0, 0), skipped.DueDate);
        Assert.Equal(2, (await Log(task.Id)).Total);
    }

    [Fact]
    public async Task Skip_and_the_log_are_in_the_OpenAPI_document()
    {
        var doc = await _http.GetFromJsonAsync<JsonElement>("/openapi/v1.json");
        var paths = doc.GetProperty("paths");

        var skip = paths.GetProperty("/api/Tasks/{id}/skip").GetProperty("post");
        Assert.True(skip.TryGetProperty("summary", out _));
        Assert.Equal("#/components/schemas/CompletionRequest",
            skip.GetProperty("requestBody").GetProperty("content").GetProperty("application/json").GetProperty("schema").GetProperty("$ref").GetString());
        Assert.True(paths.GetProperty("/api/Tasks/{id}/complete").GetProperty("post").TryGetProperty("requestBody", out _));
        Assert.True(paths.GetProperty("/api/Tasks/{id}/completions").GetProperty("get").TryGetProperty("summary", out _));
    }
}
