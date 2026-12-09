using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using TaskTracker.Api.Dtos;
using TaskTracker.Api.Model;

namespace TaskTracker.Tests;

/// <summary>
/// End-to-end tests for partial updates: PATCH /api/tasks/{id} (a JSON merge patch) and the
/// start/cancel/reopen status actions. Real HTTP requests into the real app and a real SQL Server.
/// </summary>
public class TaskPatchApiTests : IClassFixture<ApiFixture>
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    private readonly ApiFixture _api;
    private readonly HttpClient _http;

    public TaskPatchApiTests(ApiFixture api)
    {
        _api = api;
        _http = api.CreateClient();
        _api.Clock.Now = new DateTime(2026, 11, 24, 9, 0, 0);
    }

    // ---- helpers -------------------------------------------------------------------

    private static string NewName() => "g" + Guid.NewGuid().ToString("N")[..12];

    private async Task<TaskResponse> Create(object body)
    {
        var response = await _http.PostAsJsonAsync("/api/tasks", body, Json);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<TaskResponse>(Json))!;
    }

    private async Task<int> CreateGroup()
    {
        var response = await _http.PostAsJsonAsync("/api/groups", new { name = NewName() }, Json);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<GroupResponse>(Json))!.Id;
    }

    private async Task<TaskResponse> Get(int id) =>
        (await _http.GetFromJsonAsync<TaskResponse>($"/api/tasks/{id}", Json))!;

    private async Task<TaskResponse> Complete(int id)
    {
        var response = await _http.PostAsync($"/api/tasks/{id}/complete", null);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<TaskResponse>(Json))!;
    }

    // Sends raw JSON, so a test can say exactly which fields are present and which are null.
    private async Task<HttpResponseMessage> Patch(int id, string json, string contentType = "application/merge-patch+json")
    {
        var content = new StringContent(json, Encoding.UTF8);
        content.Headers.ContentType = new MediaTypeHeaderValue(contentType);
        return await _http.PatchAsync($"/api/tasks/{id}", content);
    }

    private async Task<TaskResponse> PatchOk(int id, string json)
    {
        var response = await Patch(id, json);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<TaskResponse>(Json))!;
    }

    private async Task<HttpResponseMessage> Action(int id, string action) =>
        await _http.PostAsync($"/api/tasks/{id}/{action}", null);

    private async Task<TaskResponse> ActionOk(int id, string action)
    {
        var response = await Action(id, action);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<TaskResponse>(Json))!;
    }

    private static void AssertSame(TaskResponse expected, TaskResponse actual) =>
        Assert.Equal(JsonSerializer.Serialize(expected, Json), JsonSerializer.Serialize(actual, Json));

    private static async Task<JsonElement> Errors(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errors");

    private static bool HasErrorOn(JsonElement errors, string field) =>
        errors.EnumerateObject().Any(p => string.Equals(p.Name, field, StringComparison.OrdinalIgnoreCase));

    // Returns the errors, so a test can check for more fields (the body can only be read once).
    private static async Task<JsonElement> AssertBadRequestOn(HttpResponseMessage response, string field)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        var errors = JsonDocument.Parse(body).RootElement.GetProperty("errors");
        Assert.True(HasErrorOn(errors, field), body);
        return errors;
    }

    private static async Task AssertConflict(HttpResponseMessage response, string title)
    {
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(title, problem.GetProperty("title").GetString());
        Assert.Equal(409, problem.GetProperty("status").GetInt32());
    }

    // ---- PATCH: absent keeps, null clears --------------------------------------------

    [Fact]
    public async Task Patch_changes_only_the_fields_sent()
    {
        var group = await CreateGroup();
        var created = await Create(new
        {
            title = "Book the dentist", description = "Ask about the filling", priority = 3, tags = new[] { "health" },
            groupIds = new[] { group }, dueDate = "2026-12-01T17:00:00", scheduledDate = "2026-11-28T09:00:00",
        });
        _api.Clock.Now = new DateTime(2026, 11, 25, 12, 0, 0);

        var patched = await PatchOk(created.Id, """{ "status": "InProgress" }""");

        Assert.Equal(StatusType.InProgress, patched.Status);
        AssertSame(created with { Status = StatusType.InProgress, UpdatedAt = _api.Clock.Now, Version = patched.Version }, patched);
        Assert.NotEqual(created.Version, patched.Version); // every write moves the version on
        AssertSame(patched, await Get(created.Id));
    }

    [Fact]
    public async Task Patch_with_null_clears_a_field_and_leaving_it_out_keeps_it()
    {
        var group = await CreateGroup();
        var created = await Create(new
        {
            title = "Book the dentist", description = "Ask about the filling", priority = 3, tags = new[] { "health" },
            groupIds = new[] { group }, dueDate = "2026-12-01T17:00:00",
        });

        var patched = await PatchOk(created.Id, """{ "priority": null, "tags": null, "groupIds": null, "dueDate": null }""");

        Assert.Null(patched.Priority);
        Assert.Empty(patched.Tags);
        Assert.Empty(patched.GroupIds);
        Assert.Null(patched.DueDate);
        Assert.Equal("Book the dentist", patched.Title);           // left out: kept
        Assert.Equal("Ask about the filling", patched.Description);
        Assert.Equal(StatusType.ToDo, patched.Status);
        AssertSame(patched, await Get(created.Id));
    }

    [Fact]
    public async Task Patch_replaces_lists_as_a_whole()
    {
        var a = await CreateGroup();
        var b = await CreateGroup();
        var created = await Create(new { title = "x", tags = new[] { "one", "two" }, groupIds = new[] { a } });

        var patched = await PatchOk(created.Id, $$"""{ "tags": ["three"], "groupIds": [{{b}}, {{b}}] }""");

        Assert.Equal(["three"], patched.Tags);
        Assert.Equal([b], patched.GroupIds);
    }

    [Fact]
    public async Task Patch_normalises_values_like_put()
    {
        var created = await Create(new { title = "x" });

        var patched = await PatchOk(created.Id, """{ "title": "  Trimmed  ", "description": "   ", "tags": [" a ", "A", "b"] }""");

        Assert.Equal("Trimmed", patched.Title);
        Assert.Null(patched.Description);
        Assert.Equal(["a", "b"], patched.Tags);
    }

    [Fact]
    public async Task Patch_with_repeatFrom_null_goes_back_to_Schedule()
    {
        var created = await Create(new { title = "x", dueDate = "2026-12-01T00:00:00", recurrence = "FREQ=DAILY", repeatFrom = "Completion" });

        var patched = await PatchOk(created.Id, """{ "repeatFrom": null }""");

        Assert.Equal(RepeatFrom.Schedule, patched.RepeatFrom);
        Assert.Equal("FREQ=DAILY", patched.Recurrence);
    }

    [Fact]
    public async Task An_empty_patch_changes_nothing_but_updatedAt()
    {
        var created = await Create(new { title = "x", priority = 2 });
        _api.Clock.Now = new DateTime(2026, 11, 25, 12, 0, 0);

        var patched = await PatchOk(created.Id, "{}");

        AssertSame(created with { UpdatedAt = _api.Clock.Now, Version = patched.Version }, patched);
        Assert.NotEqual(created.Version, patched.Version);
    }

    [Fact]
    public async Task Patch_ignores_server_owned_fields()
    {
        var created = await Create(new { title = "x" });

        var patched = await PatchOk(created.Id, """{ "id": 999999, "completionCount": 5, "createdAt": "2020-01-01T00:00:00", "priority": 1 }""");

        Assert.Equal(created.Id, patched.Id);
        Assert.Equal(0, patched.CompletionCount);
        Assert.Equal(created.CreatedAt, patched.CreatedAt);
        Assert.Equal(1, patched.Priority);
    }

    // ---- PATCH: content types and malformed bodies -----------------------------------

    [Fact]
    public async Task Patch_accepts_plain_json_too()
    {
        var created = await Create(new { title = "x" });

        var response = await Patch(created.Id, """{ "priority": 7 }""", "application/json");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(7, (await Get(created.Id)).Priority);
    }

    [Fact]
    public async Task Patch_with_another_content_type_returns_415()
    {
        var created = await Create(new { title = "x" });

        var response = await Patch(created.Id, """{ "priority": 7 }""", "text/plain");

        Assert.Equal(HttpStatusCode.UnsupportedMediaType, response.StatusCode);
    }

    [Fact]
    public async Task Patch_that_is_not_an_object_returns_400()
    {
        var created = await Create(new { title = "x" });

        Assert.Equal(HttpStatusCode.BadRequest, (await Patch(created.Id, """["status", "Done"]""")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Patch(created.Id, """{ "status": 2 }""")).StatusCode); // names only
        AssertSame(created, await Get(created.Id));
    }

    [Fact]
    public async Task Patch_unknown_id_returns_404()
    {
        Assert.Equal(HttpStatusCode.NotFound, (await Patch(987654, """{ "priority": 1 }""")).StatusCode);
    }

    // ---- PATCH: the same rules as PUT, on the merged result --------------------------

    [Fact]
    public async Task Patch_cannot_clear_the_title_or_the_status()
    {
        var created = await Create(new { title = "x" });

        var response = await Patch(created.Id, """{ "title": null, "status": null }""");

        var errors = await AssertBadRequestOn(response, "Title");
        Assert.True(HasErrorOn(errors, "Status"));
        AssertSame(created, await Get(created.Id));
    }

    [Fact]
    public async Task Patch_rejects_values_that_are_invalid_on_their_own()
    {
        var created = await Create(new { title = "x" });

        await AssertBadRequestOn(await Patch(created.Id, """{ "title": "   " }"""), "Title");
        await AssertBadRequestOn(await Patch(created.Id, $$"""{ "title": "{{new string('x', 201)}}" }"""), "Title");
        await AssertBadRequestOn(await Patch(created.Id, """{ "priority": 11 }"""), "Priority");
        await AssertBadRequestOn(await Patch(created.Id, """{ "tags": ["ok", " "] }"""), "Tags");
        var tooManyTags = string.Join(", ", Enumerable.Range(0, TaskInput.MaxTags + 1).Select(i => $"\"t{i}\""));
        await AssertBadRequestOn(await Patch(created.Id, $$"""{ "tags": [{{tooManyTags}}] }"""), "Tags");
        var tooManyGroups = string.Join(", ", Enumerable.Range(1, TaskInput.MaxGroups + 1));
        await AssertBadRequestOn(await Patch(created.Id, $$"""{ "groupIds": [{{tooManyGroups}}] }"""), "GroupIds");

        AssertSame(created, await Get(created.Id));
    }

    [Fact]
    public async Task Patch_cannot_set_Done()
    {
        var created = await Create(new { title = "x" });

        await AssertBadRequestOn(await Patch(created.Id, """{ "status": "Done" }"""), "Status");

        Assert.Equal(StatusType.ToDo, (await Get(created.Id)).Status);
    }

    [Fact]
    public async Task Patch_accepts_a_scheduled_date_after_the_due_date()
    {
        var created = await Create(new { title = "x", dueDate = "2026-12-10T00:00:00", scheduledDate = "2026-12-05T00:00:00" });

        // Only dueDate is sent, so it now falls before the scheduledDate the task already has: planned after the deadline.
        var late = await PatchOk(created.Id, """{ "dueDate": "2026-12-01T00:00:00" }""");
        Assert.Equal(new DateTime(2026, 12, 1), late.DueDate);
        Assert.Equal(new DateTime(2026, 12, 5), late.ScheduledDate);

        // Moving both together is fine.
        var moved = await PatchOk(created.Id, """{ "dueDate": "2026-12-01T00:00:00", "scheduledDate": "2026-11-30T00:00:00" }""");
        Assert.Equal(new DateTime(2026, 12, 1), moved.DueDate);
        Assert.Equal(new DateTime(2026, 11, 30), moved.ScheduledDate);
    }

    [Fact]
    public async Task Patch_checks_recurrence_against_the_merged_task()
    {
        var created = await Create(new { title = "x", dueDate = "2026-12-01T00:00:00", recurrence = "FREQ=WEEKLY;BYDAY=TU" });

        // Clearing the only date of a recurring task would leave it nothing to count from.
        await AssertBadRequestOn(await Patch(created.Id, """{ "dueDate": null }"""), "Recurrence");
        await AssertBadRequestOn(await Patch(created.Id, """{ "recurrence": "FREQ=SECONDLY" }"""), "Recurrence");
        AssertSame(created, await Get(created.Id));

        // A recurrence added to a dated task is fine, and one added to an undated task isn't.
        var undated = await Create(new { title = "y" });
        await AssertBadRequestOn(await Patch(undated.Id, """{ "recurrence": "FREQ=DAILY" }"""), "Recurrence");
        var oneOff = await PatchOk(created.Id, """{ "recurrence": null, "dueDate": null }""");
        Assert.Null(oneOff.Recurrence);
        Assert.Null(oneOff.DueDate);
    }

    [Fact]
    public async Task Patch_checks_parent_link_and_group_references()
    {
        var grandparent = await Create(new { title = "grandparent" });
        var parent = await Create(new { title = "parent", parentId = grandparent.Id });
        var child = await Create(new { title = "child", parentId = parent.Id });
        // Read again: it has a subtask to count now.
        grandparent = await Get(grandparent.Id);

        await AssertBadRequestOn(await Patch(grandparent.Id, $$"""{ "parentId": {{grandparent.Id}} }"""), "ParentId");
        await AssertBadRequestOn(await Patch(grandparent.Id, $$"""{ "parentId": {{child.Id}} }"""), "ParentId"); // a loop
        await AssertBadRequestOn(await Patch(grandparent.Id, """{ "parentId": 987654 }"""), "ParentId");
        await AssertBadRequestOn(await Patch(grandparent.Id, $$"""{ "linkedTaskId": {{grandparent.Id}} }"""), "LinkedTaskId");
        await AssertBadRequestOn(await Patch(grandparent.Id, """{ "linkedTaskId": 987654 }"""), "LinkedTaskId");
        await AssertBadRequestOn(await Patch(grandparent.Id, """{ "groupIds": [987654] }"""), "GroupIds");
        AssertSame(grandparent, await Get(grandparent.Id));

        // Moving a subtask to the top level, and linking it, is fine.
        var moved = await PatchOk(child.Id, $$"""{ "parentId": null, "linkedTaskId": {{parent.Id}} }""");
        Assert.Null(moved.ParentId);
        Assert.Equal(parent.Id, moved.LinkedTaskId);
    }

    [Fact]
    public async Task Patch_checks_the_body_before_the_references_like_put()
    {
        var created = await Create(new { title = "x" });

        var response = await Patch(created.Id, """{ "status": "Done", "parentId": 987654, "linkedTaskId": 987654 }""");

        await AssertBadRequestOn(response, "Status");
        // Reference checks only run once the body itself is valid, as with PUT.
        var fixedStatus = await Patch(created.Id, """{ "parentId": 987654, "linkedTaskId": 987654 }""");
        var errors = await Errors(fixedStatus);
        Assert.True(HasErrorOn(errors, "ParentId"));
        Assert.True(HasErrorOn(errors, "LinkedTaskId"));
    }

    // ---- PATCH: a Done task is locked until reopened ----------------------------------

    [Fact]
    public async Task A_done_task_cannot_be_patched_at_all()
    {
        var group = await CreateGroup();
        var task = await Create(new { title = "Fix the leak", priority = 5 });
        var done = await Complete(task.Id);

        await AssertConflict(await Patch(task.Id, """{ "status": "ToDo" }"""), "Task is Done");
        await AssertConflict(await Patch(task.Id, """{ "priority": null }"""), "Task is Done");
        await AssertConflict(await Patch(task.Id, $$"""{ "groupIds": [{{group}}] }"""), "Task is Done"); // use PUT .../groups
        await AssertConflict(await Patch(task.Id, "{}"), "Task is Done");

        AssertSame(done, await Get(task.Id));
    }

    [Fact]
    public async Task A_cancelled_subtask_of_a_done_parent_cannot_be_patched_back_open()
    {
        var parent = await Create(new { title = "parent" });
        var child = await Create(new { title = "child", parentId = parent.Id });
        await ActionOk(child.Id, "cancel");
        await Complete(parent.Id);

        await AssertBadRequestOn(await Patch(child.Id, """{ "status": "ToDo" }"""), "ParentId");

        // It can still be edited while it stays Cancelled.
        Assert.Equal("renamed", (await PatchOk(child.Id, """{ "title": "renamed" }""")).Title);
    }

    // ---- start / cancel / reopen ----------------------------------------------------

    [Fact]
    public async Task Start_moves_a_task_to_InProgress_and_keeps_everything_else()
    {
        var group = await CreateGroup();
        var created = await Create(new { title = "x", status = "Backlog", priority = 4, tags = new[] { "home" }, groupIds = new[] { group } });
        _api.Clock.Now = new DateTime(2026, 11, 25, 12, 0, 0);

        var started = await ActionOk(created.Id, "start");

        AssertSame(created with { Status = StatusType.InProgress, UpdatedAt = _api.Clock.Now, Version = started.Version }, started);
        Assert.NotEqual(created.Version, started.Version);
        AssertSame(started, await Get(created.Id));
    }

    [Fact]
    public async Task Each_action_on_a_task_already_in_its_status_returns_it_unchanged()
    {
        var created = await Create(new { title = "x" });
        _api.Clock.Now = new DateTime(2026, 11, 25, 12, 0, 0);

        AssertSame(created, await ActionOk(created.Id, "reopen")); // already ToDo
        var started = await ActionOk(created.Id, "start");

        _api.Clock.Now = new DateTime(2026, 11, 26, 12, 0, 0);
        AssertSame(started, await ActionOk(created.Id, "start"));   // already InProgress: updatedAt stays
        var cancelled = await ActionOk(created.Id, "cancel");
        Assert.Equal(StatusType.Cancelled, cancelled.Status);
        AssertSame(cancelled, await ActionOk(created.Id, "cancel"));
    }

    [Fact]
    public async Task Cancel_works_from_every_open_status()
    {
        foreach (var setup in new[] { "Backlog", "ToDo", "InProgress" })
        {
            var task = await Create(new { title = setup, status = setup == "InProgress" ? "ToDo" : setup });
            if (setup == "InProgress") await ActionOk(task.Id, "start");

            Assert.Equal(StatusType.Cancelled, (await ActionOk(task.Id, "cancel")).Status);
        }
    }

    [Fact]
    public async Task Reopen_brings_back_a_cancelled_or_backlog_task_as_ToDo()
    {
        var cancelled = await Create(new { title = "dropped" });
        await ActionOk(cancelled.Id, "cancel");
        var backlog = await Create(new { title = "idea", status = "Backlog" });

        Assert.Equal(StatusType.ToDo, (await ActionOk(cancelled.Id, "reopen")).Status);
        Assert.Equal(StatusType.ToDo, (await ActionOk(backlog.Id, "reopen")).Status);
    }

    [Fact]
    public async Task Illegal_moves_return_409_and_change_nothing()
    {
        var cancelled = await Create(new { title = "dropped" });
        cancelled = await ActionOk(cancelled.Id, "cancel");
        var inProgress = await Create(new { title = "busy" });
        inProgress = await ActionOk(inProgress.Id, "start");

        await AssertConflict(await Action(cancelled.Id, "start"), "Task cannot be started");   // reopen it first
        await AssertConflict(await Action(inProgress.Id, "reopen"), "Task cannot be reopened"); // it isn't closed

        AssertSame(cancelled, await Get(cancelled.Id));
        AssertSame(inProgress, await Get(inProgress.Id));
    }

    [Fact]
    public async Task Start_and_cancel_cannot_move_a_done_task()
    {
        var task = await Create(new { title = "Fix the leak" });
        var done = await Complete(task.Id);

        foreach (var action in new[] { "start", "cancel" })
            await AssertConflict(await Action(task.Id, action), "Task is Done");

        AssertSame(done, await Get(task.Id));
    }

    [Fact]
    public async Task Reopen_brings_a_done_task_back_as_ToDo_and_keeps_its_history()
    {
        var task = await Create(new { title = "Fix the leak", priority = 5 });
        _api.Clock.Now = new DateTime(2026, 11, 25, 10, 0, 0);
        var done = await Complete(task.Id);
        _api.Clock.Now = new DateTime(2026, 11, 26, 8, 0, 0);

        var reopened = await ActionOk(task.Id, "reopen");

        AssertSame(done with { Status = StatusType.ToDo, UpdatedAt = _api.Clock.Now, Version = reopened.Version }, reopened);
        Assert.NotEqual(done.Version, reopened.Version);
        Assert.Equal(new DateTime(2026, 11, 25, 10, 0, 0), reopened.CompletedAt); // when it was last completed
        Assert.Equal(1, reopened.CompletionCount);

        var log = (await _http.GetFromJsonAsync<CompletionListResponse>($"/api/tasks/{task.Id}/completions", Json))!;
        Assert.Equal(1, log.Total);

        // Unlocked again: it can be edited and completed a second time.
        Assert.Equal(7, (await PatchOk(task.Id, """{ "priority": 7 }""")).Priority);
        Assert.Equal(2, (await Complete(task.Id)).CompletionCount);
    }

    [Fact]
    public async Task A_done_subtask_of_a_done_parent_cannot_be_reopened()
    {
        var parent = await Create(new { title = "parent" });
        var child = await Create(new { title = "child", parentId = parent.Id });
        var childDone = await Complete(child.Id);
        await Complete(parent.Id);

        await AssertConflict(await Action(child.Id, "reopen"), "Task cannot be reopened");
        AssertSame(childDone, await Get(child.Id));

        // Reopening the parent leaves the subtask as it is; then the subtask can be reopened too.
        await ActionOk(parent.Id, "reopen");
        AssertSame(childDone, await Get(child.Id));
        Assert.Equal(StatusType.ToDo, (await ActionOk(child.Id, "reopen")).Status);
    }

    [Fact]
    public async Task A_recurring_task_whose_series_ran_out_reopens_with_its_last_dates_and_rule()
    {
        var task = await Create(new { title = "Last one", dueDate = "2026-11-23T09:00:00", recurrence = "FREQ=WEEKLY;BYDAY=MO;COUNT=1" });
        var done = await Complete(task.Id);
        Assert.Equal(StatusType.Done, done.Status);

        var reopened = await ActionOk(task.Id, "reopen");

        Assert.Equal(StatusType.ToDo, reopened.Status);
        Assert.Equal(done.DueDate, reopened.DueDate);
        Assert.Equal(done.Recurrence, reopened.Recurrence);

        // The series has no occurrences left, so completing it again just finishes it.
        var again = await Complete(task.Id);
        Assert.Equal(StatusType.Done, again.Status);
        Assert.Equal(done.DueDate, again.DueDate);
        Assert.Equal(2, again.CompletionCount);
    }

    [Fact]
    public async Task Reopening_a_done_task_honours_If_Match()
    {
        var task = await Create(new { title = "x" });
        var done = await Complete(task.Id);

        var stale = await Send(HttpMethod.Post, $"/api/tasks/{task.Id}/reopen", Quoted(task));
        Assert.Equal(HttpStatusCode.PreconditionFailed, stale.StatusCode);
        AssertSame(done, await Get(task.Id));

        var fresh = await Send(HttpMethod.Post, $"/api/tasks/{task.Id}/reopen", Quoted(done));
        Assert.Equal(HttpStatusCode.OK, fresh.StatusCode);
        var reopened = (await fresh.Content.ReadFromJsonAsync<TaskResponse>(Json))!;
        Assert.Equal(StatusType.ToDo, reopened.Status);
        Assert.Equal(Quoted(reopened), fresh.Headers.ETag!.Tag);
    }

    [Fact]
    public async Task A_cancelled_subtask_of_a_done_parent_cannot_be_reopened()
    {
        var parent = await Create(new { title = "parent" });
        var child = await Create(new { title = "child", parentId = parent.Id });
        var cancelled = await ActionOk(child.Id, "cancel");
        await Complete(parent.Id);

        var response = await Action(child.Id, "reopen");

        await AssertConflict(response, "Task cannot be reopened");
        AssertSame(cancelled, await Get(child.Id));
    }

    [Fact]
    public async Task Cancelling_a_subtask_unblocks_completing_its_parent()
    {
        var parent = await Create(new { title = "parent" });
        var child = await Create(new { title = "child", parentId = parent.Id });

        Assert.Equal(HttpStatusCode.Conflict, (await _http.PostAsync($"/api/tasks/{parent.Id}/complete", null)).StatusCode);

        await ActionOk(child.Id, "cancel");
        Assert.Equal(StatusType.Done, (await Complete(parent.Id)).Status);
    }

    [Fact]
    public async Task Actions_on_an_unknown_task_return_404()
    {
        foreach (var action in new[] { "start", "cancel", "reopen" })
            Assert.Equal(HttpStatusCode.NotFound, (await Action(987654, action)).StatusCode);
    }

    // ---- OpenAPI ---------------------------------------------------------------------

    [Fact]
    public async Task The_OpenAPI_document_describes_the_patch_body()
    {
        var doc = await _http.GetFromJsonAsync<JsonElement>("/openapi/v1.json");
        var task = doc.GetProperty("paths").GetProperty("/api/Tasks/{id}");

        var patchBody = task.GetProperty("patch").GetProperty("requestBody").GetProperty("content");
        Assert.True(patchBody.TryGetProperty("application/merge-patch+json", out var mergePatch));
        Assert.Equal("#/components/schemas/TaskPatchRequest", mergePatch.GetProperty("schema").GetProperty("$ref").GetString());
        Assert.True(patchBody.TryGetProperty("application/json", out _));

        // Only PATCH takes merge patches.
        Assert.False(task.GetProperty("put").GetProperty("requestBody").GetProperty("content").TryGetProperty("application/merge-patch+json", out _));

        var schemas = doc.GetProperty("components").GetProperty("schemas");
        var properties = schemas.GetProperty("TaskPatchRequest").GetProperty("properties");
        Assert.True(properties.GetProperty("priority").GetProperty("nullable").GetBoolean());
        Assert.Contains("null clears it", properties.GetProperty("priority").GetProperty("description").GetString());

        // Nullable enums keep their own field text, and the shared enum schema keeps its type.
        var status = properties.GetProperty("status");
        Assert.Contains("can't be Done", status.GetProperty("description").GetString());
        var statusRef = status.GetProperty("allOf")[0].GetProperty("$ref").GetString()!;
        var statusSchema = schemas.GetProperty(statusRef.Split('/')[^1]);
        Assert.Equal("string", statusSchema.GetProperty("type").GetString());
        Assert.StartsWith("Where a task stands.", statusSchema.GetProperty("description").GetString());

        foreach (var action in new[] { "start", "cancel", "reopen" })
            Assert.True(doc.GetProperty("paths").GetProperty($"/api/Tasks/{{id}}/{action}").GetProperty("post").TryGetProperty("summary", out _));
    }

    // ---- If-Match ------------------------------------------------------------------

    private static string Quoted(TaskResponse task) => $"\"{task.Version}\"";

    private async Task<HttpResponseMessage> Send(HttpMethod method, string url, string? ifMatch, string? json = null)
    {
        var request = new HttpRequestMessage(method, url);
        if (ifMatch is not null) request.Headers.TryAddWithoutValidation("If-Match", ifMatch);
        if (json is not null)
            request.Content = new StringContent(json, Encoding.UTF8, "application/merge-patch+json");
        return await _http.SendAsync(request);
    }

    [Fact]
    public async Task Patch_with_the_current_ETag_works_and_returns_the_new_one()
    {
        var created = await Create(new { title = "x" });

        var response = await Send(HttpMethod.Patch, $"/api/tasks/{created.Id}", Quoted(created), "{ \"priority\": 4 }");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var patched = (await response.Content.ReadFromJsonAsync<TaskResponse>(Json))!;
        Assert.Equal(4, patched.Priority);
        Assert.Equal(Quoted(patched), response.Headers.ETag!.Tag);
        Assert.NotEqual(created.Version, patched.Version);
    }

    [Fact]
    public async Task Patch_with_a_stale_ETag_is_a_412_and_saves_nothing()
    {
        var created = await Create(new { title = "x" });
        await PatchOk(created.Id, "{ \"priority\": 2 }"); // someone else changes it first
        var current = await Get(created.Id);

        var response = await Send(HttpMethod.Patch, $"/api/tasks/{created.Id}", Quoted(created), "{ \"priority\": 9 }");

        Assert.Equal(HttpStatusCode.PreconditionFailed, response.StatusCode);
        AssertSame(current, await Get(created.Id));
    }

    [Theory]
    [InlineData("start")]
    [InlineData("cancel")]
    public async Task Status_actions_honour_If_Match(string action)
    {
        var created = await Create(new { title = "x" });
        await PatchOk(created.Id, "{ \"priority\": 2 }");
        var current = await Get(created.Id);

        var stale = await Send(HttpMethod.Post, $"/api/tasks/{created.Id}/{action}", Quoted(created));
        Assert.Equal(HttpStatusCode.PreconditionFailed, stale.StatusCode);
        AssertSame(current, await Get(created.Id));

        var fresh = await Send(HttpMethod.Post, $"/api/tasks/{created.Id}/{action}", Quoted(current));
        Assert.Equal(HttpStatusCode.OK, fresh.StatusCode);
        var moved = (await fresh.Content.ReadFromJsonAsync<TaskResponse>(Json))!;
        Assert.Equal(Quoted(moved), fresh.Headers.ETag!.Tag);
    }
}
