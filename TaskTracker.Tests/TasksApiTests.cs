using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using TaskTracker.Api.Dtos;
using TaskTracker.Api.Model;

namespace TaskTracker.Tests;

/// <summary>End-to-end tests: real HTTP requests into the real app and a real SQL Server.</summary>
public class TasksApiTests : IClassFixture<ApiFixture>
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    private readonly ApiFixture _api;
    private readonly HttpClient _http;

    public TasksApiTests(ApiFixture api)
    {
        _api = api;
        _http = api.CreateClient();
        _api.Clock.Now = new DateTime(2026, 11, 24, 9, 0, 0);
    }

    // ---- helpers -------------------------------------------------------------------

    // Every test tags its tasks with a fresh label, so list filters only see its own tasks.
    private static string NewTag() => "t" + Guid.NewGuid().ToString("N")[..12];

    private async Task<TaskResponse> Create(object body)
    {
        var response = await _http.PostAsJsonAsync("/api/tasks", body, Json);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<TaskResponse>(Json))!;
    }

    private async Task<TaskResponse> Get(int id) =>
        (await _http.GetFromJsonAsync<TaskResponse>($"/api/tasks/{id}", Json))!;

    private async Task<List<TaskResponse>> List(string query) =>
        (await _http.GetFromJsonAsync<List<TaskResponse>>($"/api/tasks?{query}", Json))!;

    private async Task<TaskResponse> Complete(int id)
    {
        var response = await _http.PostAsync($"/api/tasks/{id}/complete", null);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<TaskResponse>(Json))!;
    }

    // Records compare list fields by reference, so compare what actually goes over the wire.
    private static void AssertSame(TaskResponse expected, TaskResponse actual) =>
        Assert.Equal(JsonSerializer.Serialize(expected, Json), JsonSerializer.Serialize(actual, Json));

    private static async Task<JsonElement> Errors(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errors");

    private static bool HasErrorOn(JsonElement errors, string field) =>
        errors.EnumerateObject().Any(p => string.Equals(p.Name, field, StringComparison.OrdinalIgnoreCase));

    // ---- create / read -------------------------------------------------------------

    [Fact]
    public async Task Create_returns_201_with_location_and_server_set_fields()
    {
        var response = await _http.PostAsJsonAsync("/api/tasks", new { title = "  Water the plants ", priority = 3, tags = new[] { "home" } }, Json);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = (await response.Content.ReadFromJsonAsync<TaskResponse>(Json))!;
        Assert.Equal($"/api/Tasks/{created.Id}", response.Headers.Location!.AbsolutePath, ignoreCase: true);
        Assert.True(created.Id > 0);
        Assert.Equal("Water the plants", created.Title);
        Assert.Equal(StatusType.ToDo, created.Status);
        Assert.Equal(0, created.CompletionCount);
        Assert.Equal(_api.Clock.Now, created.CreatedAt);
        Assert.Null(created.CompletedAt);

        AssertSame(created, await Get(created.Id));
    }

    [Fact]
    public async Task Create_with_invalid_body_returns_400_listing_every_problem()
    {
        var response = await _http.PostAsJsonAsync("/api/tasks",
            new { title = "", priority = 99, recurrence = "FREQ=WEEKLY" }, Json);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var errors = await Errors(response);
        Assert.True(HasErrorOn(errors, "Title"));
        Assert.True(HasErrorOn(errors, "Priority"));
    }

    [Fact]
    public async Task Create_with_a_recurrence_but_no_date_returns_400()
    {
        var response = await _http.PostAsJsonAsync("/api/tasks", new { title = "x", recurrence = "FREQ=WEEKLY" }, Json);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.True(HasErrorOn(await Errors(response), "Recurrence"));
    }

    [Fact]
    public async Task Create_with_a_missing_parent_returns_400()
    {
        var response = await _http.PostAsJsonAsync("/api/tasks", new { title = "orphan", parentId = 987654 }, Json);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.True(HasErrorOn(await Errors(response), "ParentId"));
    }

    [Fact]
    public async Task Get_unknown_id_returns_404()
    {
        Assert.Equal(HttpStatusCode.NotFound, (await _http.GetAsync("/api/tasks/987654")).StatusCode);
    }

    [Fact]
    public async Task Responses_use_enum_names()
    {
        var created = await Create(new { title = "x", status = "Backlog" });
        var raw = await _http.GetStringAsync($"/api/tasks/{created.Id}");

        Assert.Contains("\"status\":\"Backlog\"", raw);
        Assert.Contains("\"repeatFrom\":\"Schedule\"", raw);
    }

    // ---- list and filters ----------------------------------------------------------

    [Fact]
    public async Task List_orders_by_due_date_with_undated_tasks_last()
    {
        var tag = NewTag();
        var undated = await Create(new { title = "undated", tags = new[] { tag } });
        var later = await Create(new { title = "later", tags = new[] { tag }, dueDate = "2026-12-10T00:00:00" });
        var sooner = await Create(new { title = "sooner", tags = new[] { tag }, dueDate = "2026-12-01T00:00:00" });

        var result = await List($"tag={tag}");

        Assert.Equal([sooner.Id, later.Id, undated.Id], result.Select(t => t.Id));
    }

    [Fact]
    public async Task List_filters_by_status_tag_and_text()
    {
        var tag = NewTag();
        var todo = await Create(new { title = "Water the plants", tags = new[] { tag } });
        var backlog = await Create(new { title = "Repot the cactus", tags = new[] { tag }, status = "Backlog" });
        await Create(new { title = "Unrelated", tags = new[] { NewTag() } });

        Assert.Equal([todo.Id, backlog.Id], (await List($"tag={tag}")).Select(t => t.Id));
        Assert.Equal([backlog.Id], (await List($"tag={tag}&status=Backlog")).Select(t => t.Id));
        Assert.Equal([todo.Id, backlog.Id], (await List($"tag={tag}&status=Backlog&status=ToDo")).Select(t => t.Id));
        Assert.Equal([todo.Id], (await List($"tag={tag}&search=plants")).Select(t => t.Id));
        Assert.Equal([todo.Id, backlog.Id], (await List($"tag={tag.ToUpperInvariant()}")).Select(t => t.Id)); // tags ignore case
    }

    [Fact]
    public async Task List_due_range_includes_the_whole_last_day()
    {
        var tag = NewTag();
        var before = await Create(new { title = "before", tags = new[] { tag }, dueDate = "2026-11-30T23:00:00" });
        var inside = await Create(new { title = "inside", tags = new[] { tag }, dueDate = "2026-12-05T17:00:00" });
        var lastDay = await Create(new { title = "last day", tags = new[] { tag }, dueDate = "2026-12-10T23:30:00" });
        await Create(new { title = "after", tags = new[] { tag }, dueDate = "2026-12-11T00:00:00" });
        await Create(new { title = "undated", tags = new[] { tag } });

        var result = await List($"tag={tag}&dueFrom=2026-12-01&dueTo=2026-12-10");

        Assert.Equal([inside.Id, lastDay.Id], result.Select(t => t.Id));
        Assert.DoesNotContain(result, t => t.Id == before.Id);
    }

    [Fact]
    public async Task List_filters_by_parent_and_top_level()
    {
        var tag = NewTag();
        var parent = await Create(new { title = "parent", tags = new[] { tag } });
        var child = await Create(new { title = "child", tags = new[] { tag }, parentId = parent.Id });

        Assert.Equal([child.Id], (await List($"tag={tag}&parentId={parent.Id}")).Select(t => t.Id));
        Assert.Equal([parent.Id], (await List($"tag={tag}&topLevel=true")).Select(t => t.Id));
    }

    [Fact]
    public async Task List_pages_with_limit_and_offset()
    {
        var tag = NewTag();
        var ids = new List<int>();
        for (var i = 1; i <= 3; i++)
            ids.Add((await Create(new { title = $"t{i}", tags = new[] { tag }, dueDate = $"2026-12-0{i}T00:00:00" })).Id);

        Assert.Equal(ids.Take(2), (await List($"tag={tag}&limit=2")).Select(t => t.Id));
        Assert.Equal(ids.Skip(2), (await List($"tag={tag}&limit=2&offset=2")).Select(t => t.Id));
        Assert.Equal(HttpStatusCode.BadRequest, (await _http.GetAsync("/api/tasks?limit=0")).StatusCode);
    }

    // ---- update --------------------------------------------------------------------

    [Fact]
    public async Task Update_replaces_fields_and_keeps_server_owned_ones()
    {
        var created = await Create(new { title = "Old", priority = 5, tags = new[] { "old" } });
        _api.Clock.Now = new DateTime(2026, 11, 25, 12, 0, 0);

        var response = await _http.PutAsJsonAsync($"/api/tasks/{created.Id}",
            new { title = "New", status = "InProgress", description = "details" }, Json);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var updated = (await response.Content.ReadFromJsonAsync<TaskResponse>(Json))!;
        Assert.Equal("New", updated.Title);
        Assert.Equal(StatusType.InProgress, updated.Status);
        Assert.Equal("details", updated.Description);
        Assert.Null(updated.Priority);      // left out, so cleared
        Assert.Empty(updated.Tags);
        Assert.Equal(created.Id, updated.Id);
        Assert.Equal(created.CreatedAt, updated.CreatedAt);
        Assert.Equal(_api.Clock.Now, updated.UpdatedAt);
        AssertSame(updated, await Get(created.Id));
    }

    [Fact]
    public async Task Update_unknown_id_returns_404()
    {
        var response = await _http.PutAsJsonAsync("/api/tasks/987654", new { title = "x", status = "ToDo" }, Json);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Update_cannot_set_Done()
    {
        var created = await Create(new { title = "x" });

        var response = await _http.PutAsJsonAsync($"/api/tasks/{created.Id}", new { title = "x", status = "Done" }, Json);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.True(HasErrorOn(await Errors(response), "Status"));
        Assert.Equal(StatusType.ToDo, (await Get(created.Id)).Status);
    }

    [Fact]
    public async Task Update_rejects_a_task_as_its_own_parent()
    {
        var created = await Create(new { title = "x" });

        var response = await _http.PutAsJsonAsync($"/api/tasks/{created.Id}",
            new { title = "x", status = "ToDo", parentId = created.Id }, Json);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.True(HasErrorOn(await Errors(response), "ParentId"));
    }

    [Fact]
    public async Task Update_rejects_a_parent_loop()
    {
        var grandparent = await Create(new { title = "grandparent" });
        var parent = await Create(new { title = "parent", parentId = grandparent.Id });
        var child = await Create(new { title = "child", parentId = parent.Id });

        // Making the grandparent a child of its own grandchild would close the loop.
        var response = await _http.PutAsJsonAsync($"/api/tasks/{grandparent.Id}",
            new { title = "grandparent", status = "ToDo", parentId = child.Id }, Json);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.True(HasErrorOn(await Errors(response), "ParentId"));
        Assert.Null((await Get(grandparent.Id)).ParentId);
    }

    [Fact]
    public async Task Update_can_move_a_task_under_another_parent()
    {
        var parent = await Create(new { title = "parent" });
        var task = await Create(new { title = "task" });

        var response = await _http.PutAsJsonAsync($"/api/tasks/{task.Id}",
            new { title = "task", status = "ToDo", parentId = parent.Id }, Json);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(parent.Id, (await Get(task.Id)).ParentId);
    }

    // ---- delete --------------------------------------------------------------------

    [Fact]
    public async Task Delete_removes_the_task()
    {
        var created = await Create(new { title = "x" });

        Assert.Equal(HttpStatusCode.NoContent, (await _http.DeleteAsync($"/api/tasks/{created.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _http.GetAsync($"/api/tasks/{created.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _http.DeleteAsync($"/api/tasks/{created.Id}")).StatusCode);
    }

    [Fact]
    public async Task Delete_is_refused_while_subtasks_exist()
    {
        var parent = await Create(new { title = "parent" });
        var child = await Create(new { title = "child", parentId = parent.Id });

        Assert.Equal(HttpStatusCode.Conflict, (await _http.DeleteAsync($"/api/tasks/{parent.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await _http.GetAsync($"/api/tasks/{parent.Id}")).StatusCode);

        Assert.Equal(HttpStatusCode.NoContent, (await _http.DeleteAsync($"/api/tasks/{child.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await _http.DeleteAsync($"/api/tasks/{parent.Id}")).StatusCode);
    }

    // ---- complete ------------------------------------------------------------------

    [Fact]
    public async Task Complete_marks_a_one_off_task_done()
    {
        var created = await Create(new { title = "x" });
        _api.Clock.Now = new DateTime(2026, 11, 25, 15, 0, 0);

        var done = await Complete(created.Id);

        Assert.Equal(StatusType.Done, done.Status);
        Assert.Equal(1, done.CompletionCount);
        Assert.Equal(_api.Clock.Now, done.CompletedAt);
        AssertSame(done, await Get(created.Id));
    }

    [Fact]
    public async Task Completing_twice_returns_409()
    {
        var created = await Create(new { title = "x" });
        await Complete(created.Id);

        var second = await _http.PostAsync($"/api/tasks/{created.Id}/complete", null);

        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
        Assert.Equal(1, (await Get(created.Id)).CompletionCount);
    }

    [Fact]
    public async Task Complete_unknown_id_returns_404()
    {
        Assert.Equal(HttpStatusCode.NotFound, (await _http.PostAsync("/api/tasks/987654/complete", null)).StatusCode);
    }

    [Fact]
    public async Task Complete_recurring_task_moves_it_to_the_next_occurrence()
    {
        // Mon Nov 23 weekly; "now" is Tue Nov 24.
        var created = await Create(new
        {
            title = "Weekly review",
            dueDate = "2026-11-23T09:00:00",
            scheduledDate = "2026-11-21T09:00:00",
            recurrence = "FREQ=WEEKLY;BYDAY=MO",
        });

        var next = await Complete(created.Id);

        Assert.Equal(StatusType.ToDo, next.Status);
        Assert.Equal(new DateTime(2026, 11, 30, 9, 0, 0), next.DueDate);
        Assert.Equal(new DateTime(2026, 11, 28, 9, 0, 0), next.ScheduledDate); // same 2-day gap
        Assert.Equal(1, next.CompletionCount);
        Assert.Equal(_api.Clock.Now, next.CompletedAt);
        AssertSame(next, await Get(created.Id));
    }

    [Fact]
    public async Task Complete_recurring_task_resets_subtasks_at_every_depth()
    {
        var parent = await Create(new { title = "Clean", dueDate = "2026-11-23T00:00:00", recurrence = "FREQ=WEEKLY;BYDAY=MO" });
        var done = await Create(new { title = "Kitchen", parentId = parent.Id });
        var inProgress = await Create(new { title = "Bathroom", parentId = parent.Id, status = "ToDo" });
        var cancelled = await Create(new { title = "Garage", parentId = parent.Id });
        var grandchild = await Create(new { title = "Sink", parentId = done.Id });

        await Complete(done.Id);
        await Complete(grandchild.Id);
        await _http.PutAsJsonAsync($"/api/tasks/{inProgress.Id}",
            new { title = "Bathroom", status = "InProgress", parentId = parent.Id }, Json);
        await _http.PutAsJsonAsync($"/api/tasks/{cancelled.Id}",
            new { title = "Garage", status = "Cancelled", parentId = parent.Id }, Json);

        await Complete(parent.Id);

        Assert.Equal(StatusType.ToDo, (await Get(done.Id)).Status);
        Assert.Equal(StatusType.ToDo, (await Get(inProgress.Id)).Status);
        Assert.Equal(StatusType.ToDo, (await Get(grandchild.Id)).Status);
        Assert.Equal(StatusType.Cancelled, (await Get(cancelled.Id)).Status);
        Assert.Equal(_api.Clock.Now, (await Get(done.Id)).UpdatedAt);
    }

    [Fact]
    public async Task Complete_final_occurrence_ends_the_series_and_leaves_subtasks_alone()
    {
        var parent = await Create(new { title = "Last one", dueDate = "2026-11-23T00:00:00", recurrence = "FREQ=WEEKLY;BYDAY=MO;COUNT=1" });
        var child = await Create(new { title = "step", parentId = parent.Id });
        await Complete(child.Id);

        var finished = await Complete(parent.Id);

        Assert.Equal(StatusType.Done, finished.Status);
        Assert.Equal(StatusType.Done, (await Get(child.Id)).Status);
    }

    [Fact]
    public async Task Complete_counts_down_a_limited_series_across_calls()
    {
        var created = await Create(new { title = "Twice", dueDate = "2026-11-24T00:00:00", recurrence = "FREQ=DAILY;INTERVAL=7;COUNT=2", repeatFrom = "Completion" });

        var first = await Complete(created.Id);
        Assert.Equal("FREQ=DAILY;INTERVAL=7;COUNT=1", first.Recurrence);
        Assert.Equal(new DateTime(2026, 12, 1), first.DueDate);

        _api.Clock.Now = new DateTime(2026, 12, 1, 9, 0, 0);
        var second = await Complete(created.Id);
        Assert.Equal(StatusType.Done, second.Status);
        Assert.Equal(2, second.CompletionCount);
    }
}
