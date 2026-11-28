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

    private async Task<TaskListResponse> ListPage(string query) =>
        (await _http.GetFromJsonAsync<TaskListResponse>($"/api/tasks?{query}", Json))!;

    private async Task<List<TaskResponse>> List(string query) => (await ListPage(query)).Items.ToList();

    private async Task<HttpResponseMessage> Put(int id, object body) =>
        await _http.PutAsJsonAsync($"/api/tasks/{id}", body, Json);

    private async Task<TaskResponse> Complete(int id)
    {
        var response = await _http.PostAsync($"/api/tasks/{id}/complete", null);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<TaskResponse>(Json))!;
    }

    // Unique per test: the API fixture shares one database, and sibling group names must be unique.
    private static string NewName() => "g" + Guid.NewGuid().ToString("N")[..12];

    private async Task<GroupResponse> CreateGroup(object body)
    {
        var response = await _http.PostAsJsonAsync("/api/groups", body, Json);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<GroupResponse>(Json))!;
    }

    private async Task<GroupResponse> GetGroup(int id) =>
        (await _http.GetFromJsonAsync<GroupResponse>($"/api/groups/{id}", Json))!;

    private async Task<List<GroupResponse>> ListGroups(string query) =>
        (await _http.GetFromJsonAsync<List<GroupResponse>>($"/api/groups{query}", Json))!;

    private async Task<HttpResponseMessage> PutGroup(int id, object body) =>
        await _http.PutAsJsonAsync($"/api/groups/{id}", body, Json);

    private async Task<HttpResponseMessage> SetGroups(int taskId, int[] groupIds) =>
        await _http.PutAsJsonAsync($"/api/tasks/{taskId}/groups", new { groupIds }, Json);

    // Records compare list fields (links) by reference, so compare what actually goes over the wire.
    private static void AssertSameGroup(GroupResponse expected, GroupResponse actual) =>
        Assert.Equal(JsonSerializer.Serialize(expected, Json), JsonSerializer.Serialize(actual, Json));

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

    // A 400 the service makes (not MVC's own validation of the body) has the shape of the 400s MVC makes.
    [Fact]
    public async Task A_validation_problem_from_the_service_is_a_problem_json_400_with_the_field_in_PascalCase()
    {
        var task = await Create(new { title = "to edit" });

        var response = await Put(task.Id, new { title = "to edit", status = "ToDo", parentId = 987654 });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("One or more validation errors occurred.", problem.GetProperty("title").GetString());
        Assert.Equal(400, problem.GetProperty("status").GetInt32());
        Assert.False(string.IsNullOrWhiteSpace(problem.GetProperty("traceId").GetString()));
        var errors = problem.GetProperty("errors");
        var field = Assert.Single(errors.EnumerateObject());
        Assert.Equal("ParentId", field.Name);
        Assert.Equal("Task 987654 does not exist.", Assert.Single(field.Value.EnumerateArray()).GetString());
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
    public async Task List_scheduled_range_includes_the_whole_last_day()
    {
        var tag = NewTag();
        await Create(new { title = "before", tags = new[] { tag }, scheduledDate = "2026-11-30T23:00:00" });
        var inside = await Create(new { title = "inside", tags = new[] { tag }, scheduledDate = "2026-12-05T17:00:00" });
        var lastDay = await Create(new { title = "last day", tags = new[] { tag }, scheduledDate = "2026-12-10T23:30:00" });
        await Create(new { title = "after", tags = new[] { tag }, scheduledDate = "2026-12-11T00:00:00" });
        await Create(new { title = "unscheduled", tags = new[] { tag }, dueDate = "2026-12-05T00:00:00" });

        var both = await List($"tag={tag}&scheduledFrom=2026-12-01&scheduledTo=2026-12-10");
        var fromOnly = await List($"tag={tag}&scheduledFrom=2026-12-10");
        var toOnly = await List($"tag={tag}&scheduledTo=2026-11-30");

        Assert.Equal([inside.Id, lastDay.Id], both.Select(t => t.Id).Order());
        Assert.Equal(2, fromOnly.Count);                       // last day and "after"; the unscheduled task never matches
        Assert.Equal("before", Assert.Single(toOnly).Title);
    }

    [Fact]
    public async Task List_scheduled_and_due_ranges_are_independent_and_combine()
    {
        var tag = NewTag();
        var match = await Create(new { title = "match", tags = new[] { tag }, scheduledDate = "2026-12-02T09:00:00", dueDate = "2026-12-20T09:00:00" });
        await Create(new { title = "scheduled in range, due outside", tags = new[] { tag }, scheduledDate = "2026-12-02T09:00:00", dueDate = "2026-12-30T09:00:00" });

        var result = await List($"tag={tag}&scheduledFrom=2026-12-01&scheduledTo=2026-12-03&dueTo=2026-12-25");

        Assert.Equal([match.Id], result.Select(t => t.Id));
    }

    [Fact]
    public async Task List_filters_by_priority_range_and_skips_tasks_without_one()
    {
        var tag = NewTag();
        var low = await Create(new { title = "low", tags = new[] { tag }, priority = 2 });
        var mid = await Create(new { title = "mid", tags = new[] { tag }, priority = 5 });
        var high = await Create(new { title = "high", tags = new[] { tag }, priority = 10 });
        var none = await Create(new { title = "none", tags = new[] { tag } });

        Assert.Equal([mid.Id, high.Id], (await List($"tag={tag}&minPriority=5")).Select(t => t.Id).Order());
        Assert.Equal([low.Id, mid.Id], (await List($"tag={tag}&maxPriority=5")).Select(t => t.Id).Order());
        Assert.Equal([mid.Id], (await List($"tag={tag}&minPriority=5&maxPriority=5")).Select(t => t.Id));
        Assert.Equal([low.Id, mid.Id, high.Id, none.Id], (await List($"tag={tag}")).Select(t => t.Id).Order());
        Assert.Equal(3, (await ListPage($"tag={tag}&minPriority=1&maxPriority=10")).Total);
    }

    [Fact]
    public async Task List_priority_bounds_outside_1_to_10_return_400()
    {
        foreach (var query in new[] { "minPriority=0", "minPriority=11", "maxPriority=0", "maxPriority=11", "minPriority=abc" })
            Assert.Equal(HttpStatusCode.BadRequest, (await _http.GetAsync($"/api/tasks?{query}")).StatusCode);
    }

    [Fact]
    public async Task List_overdue_means_due_before_now_and_still_open()
    {
        var tag = NewTag();
        var pastDue = await Create(new { title = "past due", tags = new[] { tag }, dueDate = "2026-11-24T08:59:00" });
        var yesterday = await Create(new { title = "yesterday", tags = new[] { tag }, dueDate = "2026-11-23T00:00:00", status = "Backlog" });
        var started = await Create(new { title = "started", tags = new[] { tag }, dueDate = "2026-11-01T00:00:00" });
        await Put(started.Id, new { title = "started", status = "InProgress", tags = new[] { tag }, dueDate = "2026-11-01T00:00:00" });
        var done = await Create(new { title = "done", tags = new[] { tag }, dueDate = "2026-11-01T00:00:00" });
        await Complete(done.Id);
        var cancelled = await Create(new { title = "cancelled", tags = new[] { tag }, dueDate = "2026-11-01T00:00:00" });
        await Put(cancelled.Id, new { title = "cancelled", status = "Cancelled", tags = new[] { tag }, dueDate = "2026-11-01T00:00:00" });
        await Create(new { title = "due later today", tags = new[] { tag }, dueDate = "2026-11-24T17:00:00" });
        await Create(new { title = "due exactly now", tags = new[] { tag }, dueDate = "2026-11-24T09:00:00" });
        await Create(new { title = "undated", tags = new[] { tag } });

        var result = await ListPage($"tag={tag}&overdue=true");

        Assert.Equal([pastDue.Id, yesterday.Id, started.Id], result.Items.Select(t => t.Id).Order());
        Assert.Equal(3, result.Total);
        Assert.Equal(8, (await ListPage($"tag={tag}&overdue=false")).Total);   // false is "no restriction"
    }

    [Fact]
    public async Task List_overdue_follows_the_clock()
    {
        var tag = NewTag();
        var task = await Create(new { title = "tonight", tags = new[] { tag }, dueDate = "2026-11-24T17:00:00" });

        Assert.Empty(await List($"tag={tag}&overdue=true"));

        _api.Clock.Now = new DateTime(2026, 11, 24, 17, 0, 1);

        Assert.Equal([task.Id], (await List($"tag={tag}&overdue=true")).Select(t => t.Id));
    }

    [Fact]
    public async Task List_overdue_combines_with_other_filters()
    {
        var tag = NewTag();
        var important = await Create(new { title = "important", tags = new[] { tag }, dueDate = "2026-11-01T00:00:00", priority = 8 });
        await Create(new { title = "minor", tags = new[] { tag }, dueDate = "2026-11-01T00:00:00", priority = 2 });

        Assert.Equal([important.Id], (await List($"tag={tag}&overdue=true&minPriority=5")).Select(t => t.Id));
        Assert.Empty(await List($"tag={tag}&overdue=true&status=Done"));
    }

    [Fact]
    public async Task List_search_matches_the_description_as_well_as_the_title()
    {
        var tag = NewTag();
        var inTitle = await Create(new { title = "Repot the cactus", tags = new[] { tag } });
        var inDescription = await Create(new { title = "Garden chore", description = "the cactus on the balcony", tags = new[] { tag } });
        await Create(new { title = "Unrelated", description = "nothing to see", tags = new[] { tag } });
        await Create(new { title = "No description", tags = new[] { tag } });

        Assert.Equal([inTitle.Id, inDescription.Id], (await List($"tag={tag}&search=CACTUS")).Select(t => t.Id).Order());
        Assert.Equal([inTitle.Id, inDescription.Id], (await List($"tag={tag}&search=cactus&searchIn=TitleAndDescription")).Select(t => t.Id).Order());
        Assert.Equal([inTitle.Id], (await List($"tag={tag}&search=cactus&searchIn=Title")).Select(t => t.Id));
        Assert.Equal(2, (await ListPage($"tag={tag}&search=cactus")).Total);
    }

    [Fact]
    public async Task List_search_treats_wildcard_characters_as_plain_text()
    {
        var tag = NewTag();
        var percent = await Create(new { title = "Save 100% of it", tags = new[] { tag } });
        await Create(new { title = "Save 100 of it", description = "a_b", tags = new[] { tag } });

        Assert.Equal([percent.Id], (await List($"tag={tag}&search=" + Uri.EscapeDataString("100%"))).Select(t => t.Id));
        Assert.Empty(await List($"tag={tag}&search=" + Uri.EscapeDataString("a%b")));
        Assert.Single(await List($"tag={tag}&search=" + Uri.EscapeDataString("a_b")));
    }

    [Fact]
    public async Task List_rejects_an_unknown_searchIn()
    {
        Assert.Equal(HttpStatusCode.BadRequest, (await _http.GetAsync("/api/tasks?search=x&searchIn=Everywhere")).StatusCode);
    }

    // ---- list: sorting -------------------------------------------------------------

    [Fact]
    public async Task List_without_sort_is_the_same_as_sorting_by_due_date_ascending()
    {
        var tag = NewTag();
        await Create(new { title = "undated b", tags = new[] { tag } });
        await Create(new { title = "later", tags = new[] { tag }, dueDate = "2026-12-10T00:00:00" });
        await Create(new { title = "sooner", tags = new[] { tag }, dueDate = "2026-12-01T00:00:00" });
        await Create(new { title = "undated a", tags = new[] { tag } });
        await Create(new { title = "same day, created second", tags = new[] { tag }, dueDate = "2026-12-01T00:00:00" });

        var byDefault = (await List($"tag={tag}")).Select(t => t.Id).ToList();

        Assert.Equal(byDefault, (await List($"tag={tag}&sort=dueDate")).Select(t => t.Id));
        Assert.Equal(byDefault, (await List($"tag={tag}&sort=DueDate&order=asc")).Select(t => t.Id));
        Assert.Equal(byDefault, (await List($"tag={tag}&order=Asc")).Select(t => t.Id));
    }

    [Fact]
    public async Task List_sorts_by_due_date_descending_with_undated_tasks_still_last()
    {
        var tag = NewTag();
        var undated = await Create(new { title = "undated", tags = new[] { tag } });
        var later = await Create(new { title = "later", tags = new[] { tag }, dueDate = "2026-12-10T00:00:00" });
        var sooner = await Create(new { title = "sooner", tags = new[] { tag }, dueDate = "2026-12-01T00:00:00" });

        Assert.Equal([later.Id, sooner.Id, undated.Id], (await List($"tag={tag}&sort=dueDate&order=desc")).Select(t => t.Id));
        Assert.Equal([later.Id, sooner.Id, undated.Id], (await List($"tag={tag}&order=desc")).Select(t => t.Id)); // sort left out = due date
    }

    [Fact]
    public async Task List_sorts_by_scheduled_date_with_unscheduled_tasks_last_in_both_directions()
    {
        var tag = NewTag();
        var none = await Create(new { title = "none", tags = new[] { tag }, dueDate = "2026-12-01T00:00:00" });
        var late = await Create(new { title = "late", tags = new[] { tag }, scheduledDate = "2026-12-09T00:00:00" });
        var early = await Create(new { title = "early", tags = new[] { tag }, scheduledDate = "2026-12-02T00:00:00" });

        Assert.Equal([early.Id, late.Id, none.Id], (await List($"tag={tag}&sort=scheduledDate")).Select(t => t.Id));
        Assert.Equal([late.Id, early.Id, none.Id], (await List($"tag={tag}&sort=scheduledDate&order=desc")).Select(t => t.Id));
    }

    [Fact]
    public async Task List_sorts_by_priority_with_unprioritised_tasks_last_in_both_directions()
    {
        var tag = NewTag();
        var none = await Create(new { title = "none", tags = new[] { tag } });
        var p7 = await Create(new { title = "p7", tags = new[] { tag }, priority = 7 });
        var p2 = await Create(new { title = "p2", tags = new[] { tag }, priority = 2 });
        var p10 = await Create(new { title = "p10", tags = new[] { tag }, priority = 10 });

        Assert.Equal([p2.Id, p7.Id, p10.Id, none.Id], (await List($"tag={tag}&sort=priority")).Select(t => t.Id));
        Assert.Equal([p10.Id, p7.Id, p2.Id, none.Id], (await List($"tag={tag}&sort=priority&order=desc")).Select(t => t.Id));
    }

    [Fact]
    public async Task List_sorts_by_created_and_updated_time()
    {
        var tag = NewTag();
        _api.Clock.Now = new DateTime(2026, 11, 24, 9, 0, 0);
        var first = await Create(new { title = "first", tags = new[] { tag } });
        _api.Clock.Now = new DateTime(2026, 11, 24, 10, 0, 0);
        var second = await Create(new { title = "second", tags = new[] { tag } });
        _api.Clock.Now = new DateTime(2026, 11, 24, 11, 0, 0);
        var third = await Create(new { title = "third", tags = new[] { tag } });

        _api.Clock.Now = new DateTime(2026, 11, 25, 9, 0, 0);
        await Put(first.Id, new { title = "first", status = "InProgress", tags = new[] { tag } }); // touched last

        Assert.Equal([first.Id, second.Id, third.Id], (await List($"tag={tag}&sort=createdAt")).Select(t => t.Id));
        Assert.Equal([third.Id, second.Id, first.Id], (await List($"tag={tag}&sort=createdAt&order=desc")).Select(t => t.Id));
        Assert.Equal([second.Id, third.Id, first.Id], (await List($"tag={tag}&sort=updatedAt")).Select(t => t.Id));
        Assert.Equal([first.Id, third.Id, second.Id], (await List($"tag={tag}&sort=updatedAt&order=desc")).Select(t => t.Id));
    }

    [Fact]
    public async Task List_sorts_by_title_ignoring_case()
    {
        var tag = NewTag();
        var banana = await Create(new { title = "banana", tags = new[] { tag } });
        var cherry = await Create(new { title = "Cherry", tags = new[] { tag } });
        var apple = await Create(new { title = "APPLE", tags = new[] { tag } });

        Assert.Equal([apple.Id, banana.Id, cherry.Id], (await List($"tag={tag}&sort=title")).Select(t => t.Id));
        Assert.Equal([cherry.Id, banana.Id, apple.Id], (await List($"tag={tag}&sort=title&order=desc")).Select(t => t.Id));
    }

    [Fact]
    public async Task Ties_are_broken_by_id_in_the_direction_of_the_sort_so_paging_is_stable()
    {
        var tag = NewTag();
        var ids = new List<int>();
        for (var i = 0; i < 5; i++)
            ids.Add((await Create(new { title = $"t{i}", tags = new[] { tag }, priority = 4 })).Id); // all tied

        Assert.Equal(ids, (await List($"tag={tag}&sort=priority")).Select(t => t.Id));
        Assert.Equal(Enumerable.Reverse(ids), (await List($"tag={tag}&sort=priority&order=desc")).Select(t => t.Id));

        // Walking the pages one task at a time visits every task exactly once.
        var walked = new List<int>();
        for (var offset = 0; offset < 5; offset++)
            walked.AddRange((await List($"tag={tag}&sort=priority&order=desc&limit=1&offset={offset}")).Select(t => t.Id));
        Assert.Equal(Enumerable.Reverse(ids), walked);
    }

    [Fact]
    public async Task Sorting_combines_with_filters_and_leaves_the_total_alone()
    {
        var tag = NewTag();
        var a = await Create(new { title = "a", tags = new[] { tag }, priority = 3 });
        var b = await Create(new { title = "b", tags = new[] { tag }, priority = 9 });
        await Create(new { title = "c", tags = new[] { tag }, priority = 1 });

        var page = await ListPage($"tag={tag}&minPriority=3&sort=priority&order=desc&limit=1");

        Assert.Equal([b.Id], page.Items.Select(t => t.Id));
        Assert.Equal(2, page.Total);
        Assert.Equal([a.Id], (await List($"tag={tag}&minPriority=3&sort=priority&order=desc&limit=1&offset=1")).Select(t => t.Id));
    }

    [Theory]
    [InlineData("sort=banana")]
    [InlineData("sort=")]
    [InlineData("sort=99")]
    [InlineData("sort=-1")]
    [InlineData("order=sideways")]
    [InlineData("order=2")]
    [InlineData("sort=title&order=up")]
    public async Task List_with_an_unknown_sort_or_order_returns_a_validation_problem(string query)
    {
        var response = await _http.GetAsync($"/api/tasks?{query}");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(400, problem.GetProperty("status").GetInt32());
        Assert.True(HasErrorOn(problem.GetProperty("errors"), query.StartsWith("order") || query.Contains("&order") ? "order" : "sort"));
    }

    [Fact]
    public async Task OpenApi_lists_the_allowed_sort_and_order_values()
    {
        var doc = await _http.GetFromJsonAsync<JsonElement>("/openapi/v1.json");
        var parameters = doc.GetProperty("paths").GetProperty("/api/Tasks").GetProperty("get").GetProperty("parameters");

        string[] EnumValues(string name)
        {
            var schema = parameters.EnumerateArray().Single(p => p.GetProperty("name").GetString() == name).GetProperty("schema");
            // The shared enum is a $ref into components, possibly wrapped in allOf (see Program.cs).
            var reference = schema.TryGetProperty("$ref", out var r) ? r
                : schema.TryGetProperty("allOf", out var all) ? all[0].GetProperty("$ref") : default;
            if (reference.ValueKind != JsonValueKind.Undefined)
                schema = doc.GetProperty("components").GetProperty("schemas").GetProperty(reference.GetString()!.Split('/').Last());
            return schema.GetProperty("enum").EnumerateArray().Select(v => v.GetString()!).ToArray();
        }

        Assert.Equal(["DueDate", "ScheduledDate", "Priority", "CreatedAt", "UpdatedAt", "Title", "Rank"], EnumValues("sort"));
        Assert.Equal(["Asc", "Desc"], EnumValues("order"));
        Assert.Equal(["TitleAndDescription", "Title"], EnumValues("searchIn"));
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
        var alsoDone = await Create(new { title = "Bathroom", parentId = parent.Id, status = "ToDo" });
        var cancelled = await Create(new { title = "Garage", parentId = parent.Id });
        var grandchild = await Create(new { title = "Sink", parentId = done.Id });

        await Complete(grandchild.Id);
        await Complete(done.Id);
        await Complete(alsoDone.Id);
        await Put(cancelled.Id, new { title = "Garage", status = "Cancelled", parentId = parent.Id });

        await Complete(parent.Id);

        Assert.Equal(StatusType.ToDo, (await Get(done.Id)).Status);
        Assert.Equal(StatusType.ToDo, (await Get(alsoDone.Id)).Status);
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

    // ---- list: total count and multiple tags ---------------------------------------

    [Fact]
    public async Task List_reports_the_total_whatever_the_page_size()
    {
        var tag = NewTag();
        for (var i = 1; i <= 3; i++)
            await Create(new { title = $"t{i}", tags = new[] { tag }, dueDate = $"2026-12-0{i}T00:00:00" });
        await Create(new { title = "other", tags = new[] { NewTag() } });

        var first = await ListPage($"tag={tag}&limit=2");
        var last = await ListPage($"tag={tag}&limit=2&offset=2");
        var beyond = await ListPage($"tag={tag}&limit=2&offset=10");

        Assert.Equal(2, first.Items.Count);
        Assert.Equal(3, first.Total);
        Assert.Single(last.Items);
        Assert.Equal(3, last.Total);
        Assert.Empty(beyond.Items);
        Assert.Equal(3, beyond.Total);
    }

    [Fact]
    public async Task List_with_several_tags_requires_all_of_them()
    {
        var shared = NewTag();
        var both = await Create(new { title = "both", tags = new[] { shared, "urgent" } });
        await Create(new { title = "only shared", tags = new[] { shared } });
        await Create(new { title = "only urgent", tags = new[] { "urgent", NewTag() } });

        Assert.Equal([both.Id], (await List($"tag={shared}&tag=urgent")).Select(t => t.Id));
        Assert.Equal([both.Id], (await List($"tag={shared.ToUpperInvariant()}&tag=URGENT")).Select(t => t.Id));
        Assert.Equal(1, (await ListPage($"tag={shared}&tag=urgent")).Total);
    }

    // ---- completing a parent -------------------------------------------------------

    [Fact]
    public async Task A_parent_cannot_be_completed_while_a_subtask_is_open()
    {
        var parent = await Create(new { title = "parent" });
        var todo = await Create(new { title = "todo", parentId = parent.Id });
        var backlog = await Create(new { title = "backlog", parentId = parent.Id, status = "Backlog" });

        var blocked = await _http.PostAsync($"/api/tasks/{parent.Id}/complete", null);

        Assert.Equal(HttpStatusCode.Conflict, blocked.StatusCode);
        var detail = (await blocked.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("detail").GetString()!;
        Assert.Contains(todo.Id.ToString(), detail);
        Assert.Contains(backlog.Id.ToString(), detail);
        var unchanged = await Get(parent.Id);
        Assert.Equal(StatusType.ToDo, unchanged.Status);
        Assert.Equal(0, unchanged.CompletionCount);
    }

    [Fact]
    public async Task A_parent_can_be_completed_once_every_subtask_is_done_or_cancelled()
    {
        var parent = await Create(new { title = "parent" });
        var done = await Create(new { title = "done", parentId = parent.Id });
        var cancelled = await Create(new { title = "cancelled", parentId = parent.Id });
        await Complete(done.Id);
        await Put(cancelled.Id, new { title = "cancelled", status = "Cancelled", parentId = parent.Id });

        var finished = await Complete(parent.Id);

        Assert.Equal(StatusType.Done, finished.Status);
    }

    [Fact]
    public async Task A_recurring_parent_is_blocked_by_open_subtasks_too()
    {
        var parent = await Create(new { title = "Clean", dueDate = "2026-11-23T00:00:00", recurrence = "FREQ=WEEKLY;BYDAY=MO" });
        await Create(new { title = "Kitchen", parentId = parent.Id });

        var blocked = await _http.PostAsync($"/api/tasks/{parent.Id}/complete", null);

        Assert.Equal(HttpStatusCode.Conflict, blocked.StatusCode);
        Assert.Equal(new DateTime(2026, 11, 23), (await Get(parent.Id)).DueDate);
    }

    // ---- a Done task is locked until reopened; links are how you follow up ----------

    [Fact]
    public async Task A_done_task_cannot_be_edited_or_reopened_by_PUT()
    {
        var task = await Create(new { title = "Fix the leak", priority = 5 });
        var done = await Complete(task.Id);

        var edit = await Put(task.Id, new { title = "Fix the leak (really)", status = "ToDo" });
        var reopen = await Put(task.Id, new { title = "Fix the leak", status = "InProgress" });

        Assert.Equal(HttpStatusCode.Conflict, edit.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, reopen.StatusCode);
        Assert.Equal("Task is Done", (await edit.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("title").GetString());
        AssertSame(done, await Get(task.Id));
    }

    [Fact]
    public async Task A_follow_up_task_can_link_back_to_a_done_task()
    {
        var original = await Create(new { title = "Fix the leak" });
        await Complete(original.Id);
        var tag = NewTag();

        var followUp = await Create(new { title = "Fix the leak properly", linkedTaskId = original.Id, tags = new[] { tag } });

        Assert.Equal(original.Id, followUp.LinkedTaskId);
        Assert.Equal(original.Id, (await Get(followUp.Id)).LinkedTaskId);
        Assert.Equal(StatusType.Done, (await Get(original.Id)).Status); // the original is untouched
        Assert.Equal([followUp.Id], (await List($"linkedTaskId={original.Id}")).Select(t => t.Id));
    }

    [Fact]
    public async Task A_link_can_be_changed_and_removed_on_an_open_task()
    {
        var a = await Create(new { title = "a" });
        var b = await Create(new { title = "b" });
        var task = await Create(new { title = "task", linkedTaskId = a.Id });

        await Put(task.Id, new { title = "task", status = "ToDo", linkedTaskId = b.Id });
        Assert.Equal(b.Id, (await Get(task.Id)).LinkedTaskId);

        await Put(task.Id, new { title = "task", status = "ToDo" });
        Assert.Null((await Get(task.Id)).LinkedTaskId);
    }

    [Fact]
    public async Task A_link_must_point_at_an_existing_task_other_than_itself()
    {
        var missing = await _http.PostAsJsonAsync("/api/tasks", new { title = "x", linkedTaskId = 987654 }, Json);
        Assert.Equal(HttpStatusCode.BadRequest, missing.StatusCode);
        Assert.True(HasErrorOn(await Errors(missing), "LinkedTaskId"));

        var task = await Create(new { title = "x" });
        var self = await Put(task.Id, new { title = "x", status = "ToDo", linkedTaskId = task.Id });
        Assert.Equal(HttpStatusCode.BadRequest, self.StatusCode);
        Assert.True(HasErrorOn(await Errors(self), "LinkedTaskId"));
    }

    [Fact]
    public async Task A_task_that_others_link_to_cannot_be_deleted()
    {
        var original = await Create(new { title = "original" });
        var followUp = await Create(new { title = "follow-up", linkedTaskId = original.Id });

        Assert.Equal(HttpStatusCode.Conflict, (await _http.DeleteAsync($"/api/tasks/{original.Id}")).StatusCode);

        Assert.Equal(HttpStatusCode.NoContent, (await _http.DeleteAsync($"/api/tasks/{followUp.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await _http.DeleteAsync($"/api/tasks/{original.Id}")).StatusCode);
    }

    [Fact]
    public async Task A_done_task_cannot_take_new_subtasks()
    {
        var parent = await Create(new { title = "parent" });
        await Complete(parent.Id);

        var response = await _http.PostAsJsonAsync("/api/tasks", new { title = "late addition", parentId = parent.Id }, Json);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.True(HasErrorOn(await Errors(response), "ParentId"));
    }

    // ---- sub-daily recurrence over HTTP --------------------------------------------

    [Fact]
    public async Task Every_four_hours_moves_the_due_time_on_completion()
    {
        var created = await Create(new { title = "Take medicine", dueDate = "2026-11-24T09:00:00", recurrence = "FREQ=HOURLY;INTERVAL=4" });

        var next = await Complete(created.Id);

        Assert.Equal(new DateTime(2026, 11, 24, 13, 0, 0), next.DueDate);
        Assert.Equal(StatusType.ToDo, next.Status);
    }

    [Fact]
    public async Task Every_second_is_rejected()
    {
        var response = await _http.PostAsJsonAsync("/api/tasks", new { title = "x", dueDate = "2026-11-24T09:00:00", recurrence = "FREQ=SECONDLY" }, Json);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.True(HasErrorOn(await Errors(response), "Recurrence"));
    }

    // ---- groups: CRUD --------------------------------------------------------------

    [Fact]
    public async Task Create_group_returns_201_with_location_and_defaults()
    {
        var name = NewName();

        var response = await _http.PostAsJsonAsync("/api/groups", new { name = $"  {name} ", color = "#3366CC" }, Json);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = (await response.Content.ReadFromJsonAsync<GroupResponse>(Json))!;
        Assert.Equal($"/api/Groups/{created.Id}", response.Headers.Location!.AbsolutePath, ignoreCase: true);
        Assert.True(created.Id > 0);
        Assert.Equal(name, created.Name);
        Assert.Equal("#3366cc", created.Color);
        Assert.Null(created.Description);
        Assert.Null(created.ParentId);
        Assert.False(created.Archived);
        Assert.Equal(0, created.TaskCount);
        Assert.Equal(0, created.TotalTaskCount);
        AssertSameGroup(created, await GetGroup(created.Id));
    }

    [Fact]
    public async Task Create_group_with_an_invalid_body_returns_400_listing_every_problem()
    {
        var response = await _http.PostAsJsonAsync("/api/groups",
            new { name = "  ", color = "blue", description = new string('x', 501) }, Json);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var errors = await Errors(response);
        Assert.True(HasErrorOn(errors, "Name"));
        Assert.True(HasErrorOn(errors, "Color"));
        Assert.True(HasErrorOn(errors, "Description"));

        var tooLong = await _http.PostAsJsonAsync("/api/groups", new { name = new string('x', 101) }, Json);
        Assert.Equal(HttpStatusCode.BadRequest, tooLong.StatusCode);
    }

    [Fact]
    public async Task Unknown_group_returns_404()
    {
        Assert.Equal(HttpStatusCode.NotFound, (await _http.GetAsync("/api/groups/987654")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await PutGroup(987654, new { name = NewName() })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _http.DeleteAsync("/api/groups/987654")).StatusCode);
    }

    [Fact]
    public async Task Update_group_replaces_every_field_and_clears_what_is_left_out()
    {
        var parent = await CreateGroup(new { name = NewName() });
        var group = await CreateGroup(new { name = NewName(), description = "old", color = "#112233", archived = true, parentId = parent.Id });
        var newName = NewName();

        var updated = await PutGroup(group.Id, new { name = newName, description = "new" });

        Assert.Equal(HttpStatusCode.OK, updated.StatusCode);
        var body = (await updated.Content.ReadFromJsonAsync<GroupResponse>(Json))!;
        AssertSameGroup(new GroupResponse(group.Id, newName, "new", null, false, null, body.Links, 0, 0, null, null, body.Version), body);
        AssertSameGroup(body, await GetGroup(group.Id));
    }

    [Fact]
    public async Task List_groups_filters_by_archived_and_counts_only_direct_tasks()
    {
        var parent = await CreateGroup(new { name = NewName() });
        var child = await CreateGroup(new { name = NewName(), parentId = parent.Id });
        var archived = await CreateGroup(new { name = NewName(), archived = true });
        await Create(new { title = "in parent", groupIds = new[] { parent.Id } });
        await Create(new { title = "in child 1", groupIds = new[] { child.Id } });
        await Create(new { title = "in child 2", groupIds = new[] { child.Id } });

        var all = await ListGroups("");
        var open = await ListGroups("?archived=false");
        var onlyArchived = await ListGroups("?archived=true");

        Assert.Equal(1, all.Single(g => g.Id == parent.Id).TaskCount);
        Assert.Equal(2, all.Single(g => g.Id == child.Id).TaskCount);
        Assert.Contains(all, g => g.Id == archived.Id);
        Assert.DoesNotContain(open, g => g.Id == archived.Id);
        Assert.Contains(open, g => g.Id == parent.Id);
        Assert.Contains(onlyArchived, g => g.Id == archived.Id);
        Assert.DoesNotContain(onlyArchived, g => g.Id == parent.Id);
        Assert.Equal(all.OrderBy(g => g.Name, StringComparer.OrdinalIgnoreCase).Select(g => g.Id), all.Select(g => g.Id));
    }

    // ---- groups: totalTaskCount ----------------------------------------------------

    [Fact]
    public async Task A_group_total_counts_tasks_in_it_and_in_every_subgroup()
    {
        var coding = await CreateGroup(new { name = NewName() });
        var tracker = await CreateGroup(new { name = NewName(), parentId = coding.Id });
        var api = await CreateGroup(new { name = NewName(), parentId = tracker.Id });
        var home = await CreateGroup(new { name = NewName() });
        await Create(new { title = "in coding", groupIds = new[] { coding.Id } });
        await Create(new { title = "in tracker 1", groupIds = new[] { tracker.Id } });
        await Create(new { title = "in tracker 2", groupIds = new[] { tracker.Id } });
        await Create(new { title = "in api", groupIds = new[] { api.Id } });
        await Create(new { title = "in home", groupIds = new[] { home.Id } });
        await Create(new { title = "loose" });

        var all = await ListGroups("");

        Assert.Equal((1, 4), Counts(all, coding));
        Assert.Equal((2, 3), Counts(all, tracker));
        Assert.Equal((1, 1), Counts(all, api));
        Assert.Equal((1, 1), Counts(all, home));
        Assert.Equal(Counts(all, coding), Counts(await GetGroup(coding.Id)));
        Assert.Equal(Counts(all, tracker), Counts(await GetGroup(tracker.Id)));
    }

    [Fact]
    public async Task A_task_in_several_subgroups_is_counted_once_in_the_total_of_their_parent()
    {
        var coding = await CreateGroup(new { name = NewName() });
        var a = await CreateGroup(new { name = NewName(), parentId = coding.Id });
        var b = await CreateGroup(new { name = NewName(), parentId = coding.Id });
        await Create(new { title = "in both subgroups and the parent", groupIds = new[] { coding.Id, a.Id, b.Id } });
        await Create(new { title = "only a", groupIds = new[] { a.Id } });

        var all = await ListGroups("");

        Assert.Equal((1, 2), Counts(all, coding));   // not 4: two tasks
        Assert.Equal((2, 2), Counts(all, a));
        Assert.Equal((1, 1), Counts(all, b));
    }

    [Fact]
    public async Task A_group_total_agrees_with_the_task_list_filtered_by_that_group()
    {
        var tag = NewTag();
        var coding = await CreateGroup(new { name = NewName() });
        var tracker = await CreateGroup(new { name = NewName(), parentId = coding.Id });
        var home = await CreateGroup(new { name = NewName(), parentId = coding.Id });
        await Create(new { title = "1", tags = new[] { tag }, groupIds = new[] { tracker.Id, home.Id } });
        await Create(new { title = "2", tags = new[] { tag }, groupIds = new[] { coding.Id, tracker.Id } });
        await Create(new { title = "3", tags = new[] { tag }, groupIds = new[] { home.Id } });

        foreach (var group in new[] { coding, tracker, home })
            Assert.Equal((await ListPage($"groupId={group.Id}")).Total, (await GetGroup(group.Id)).TotalTaskCount);
    }

    [Fact]
    public async Task A_group_total_includes_done_tasks_and_archived_subgroups_and_follows_moves_and_deletes()
    {
        var parent = await CreateGroup(new { name = NewName() });
        var archived = await CreateGroup(new { name = NewName(), parentId = parent.Id, archived = true });
        var task = await Create(new { title = "in archived", groupIds = new[] { archived.Id } });
        var done = await Create(new { title = "done", groupIds = new[] { parent.Id } });
        await Complete(done.Id);

        // Hiding the archived subgroup from the list does not take its tasks out of the parent's total.
        var visible = await ListGroups("?archived=false");
        Assert.Equal((1, 2), Counts(visible, parent));
        Assert.DoesNotContain(visible, g => g.Id == archived.Id);

        // Moving the subgroup to the top level takes its tasks out of the old parent's total.
        await PutGroup(archived.Id, new { name = archived.Name, archived = true });
        Assert.Equal((1, 1), Counts(await GetGroup(parent.Id)));

        // A task leaving its group, and a deleted task, leave the totals.
        await SetGroups(done.Id, Array.Empty<int>());
        Assert.Equal((0, 0), Counts(await GetGroup(parent.Id)));
        await SetGroups(task.Id, new[] { parent.Id });
        Assert.Equal((1, 1), Counts(await GetGroup(parent.Id)));
        Assert.Equal(HttpStatusCode.NoContent, (await _http.DeleteAsync($"/api/tasks/{task.Id}")).StatusCode);
        Assert.Equal((0, 0), Counts(await GetGroup(parent.Id)));
    }

    [Fact]
    public async Task A_group_update_returns_the_new_totals()
    {
        var a = await CreateGroup(new { name = NewName() });
        var b = await CreateGroup(new { name = NewName() });
        await Create(new { title = "in b", groupIds = new[] { b.Id } });

        var response = await PutGroup(b.Id, new { name = b.Name, parentId = a.Id });
        var moved = (await response.Content.ReadFromJsonAsync<GroupResponse>(Json))!;

        Assert.Equal((1, 1), Counts(moved));
        Assert.Equal((0, 1), Counts(await GetGroup(a.Id)));
    }

    [Fact]
    public async Task Listing_groups_does_not_query_once_per_group()
    {
        async Task<int> CommandsForList()
        {
            var before = _api.Commands.Count;
            await ListGroups("");
            return _api.Commands.Count - before;
        }

        var root = await CreateGroup(new { name = NewName() });
        await Create(new { title = "t", groupIds = new[] { root.Id } });
        var withFewGroups = await CommandsForList();

        // Many more groups, nested and with tasks: the number of commands must not grow.
        var parent = root;
        for (var i = 0; i < 25; i++)
        {
            parent = await CreateGroup(new { name = NewName(), parentId = i % 3 == 0 ? root.Id : parent.Id });
            await Create(new { title = $"t{i}", groupIds = new[] { parent.Id } });
        }
        var withManyGroups = await CommandsForList();

        Assert.True(withFewGroups >= 2, "The command counter is not seeing the app's queries.");
        Assert.Equal(withFewGroups, withManyGroups);
        Assert.True(withManyGroups <= 4, $"GET /api/groups sent {withManyGroups} SQL commands.");
    }

    private static (int Direct, int Total) Counts(GroupResponse group) => (group.TaskCount, group.TotalTaskCount);

    private static (int Direct, int Total) Counts(IEnumerable<GroupResponse> groups, GroupResponse group) =>
        Counts(groups.Single(g => g.Id == group.Id));

    // ---- groups: names -------------------------------------------------------------

    [Fact]
    public async Task Sibling_group_names_must_be_unique_ignoring_case()
    {
        var name = NewName();
        await CreateGroup(new { name });

        var topLevel = await _http.PostAsJsonAsync("/api/groups", new { name = name.ToUpperInvariant() }, Json);

        Assert.Equal(HttpStatusCode.Conflict, topLevel.StatusCode);

        var parent = await CreateGroup(new { name = NewName() });
        await CreateGroup(new { name, parentId = parent.Id });
        var underParent = await _http.PostAsJsonAsync("/api/groups", new { name = $" {name} ", parentId = parent.Id }, Json);

        Assert.Equal(HttpStatusCode.Conflict, underParent.StatusCode);
    }

    [Fact]
    public async Task The_same_group_name_is_fine_under_different_parents()
    {
        var name = NewName();
        var first = await CreateGroup(new { name = NewName() });
        var second = await CreateGroup(new { name = NewName() });

        var top = await CreateGroup(new { name });
        var underFirst = await CreateGroup(new { name, parentId = first.Id });
        var underSecond = await CreateGroup(new { name, parentId = second.Id });

        Assert.Equal(3, new[] { top.Id, underFirst.Id, underSecond.Id }.Distinct().Count());
    }

    [Fact]
    public async Task Renaming_or_moving_a_group_onto_a_sibling_name_returns_409()
    {
        var parent = await CreateGroup(new { name = NewName() });
        var taken = NewName();
        await CreateGroup(new { name = taken, parentId = parent.Id });
        var other = await CreateGroup(new { name = NewName(), parentId = parent.Id });
        var topLevelTwin = await CreateGroup(new { name = taken });

        var rename = await PutGroup(other.Id, new { name = taken, parentId = parent.Id });
        var move = await PutGroup(topLevelTwin.Id, new { name = taken, parentId = parent.Id });

        Assert.Equal(HttpStatusCode.Conflict, rename.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, move.StatusCode);
        Assert.Null((await GetGroup(topLevelTwin.Id)).ParentId);
    }

    [Fact]
    public async Task A_group_can_be_saved_again_under_its_own_name_or_with_the_case_changed()
    {
        var name = NewName();
        var group = await CreateGroup(new { name });

        var same = await PutGroup(group.Id, new { name, description = "now with text" });
        var recased = await PutGroup(group.Id, new { name = name.ToUpperInvariant() });

        Assert.Equal(HttpStatusCode.OK, same.StatusCode);
        Assert.Equal(HttpStatusCode.OK, recased.StatusCode);
        Assert.Equal(name.ToUpperInvariant(), (await GetGroup(group.Id)).Name);
    }

    // ---- groups: parents -----------------------------------------------------------

    [Fact]
    public async Task A_group_parent_must_exist()
    {
        var response = await _http.PostAsJsonAsync("/api/groups", new { name = NewName(), parentId = 987654 }, Json);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.True(HasErrorOn(await Errors(response), "ParentId"));
    }

    [Fact]
    public async Task A_group_cannot_be_its_own_parent()
    {
        var group = await CreateGroup(new { name = NewName() });

        var response = await PutGroup(group.Id, new { name = group.Name, parentId = group.Id });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.True(HasErrorOn(await Errors(response), "ParentId"));
        Assert.Null((await GetGroup(group.Id)).ParentId);
    }

    [Fact]
    public async Task A_group_cannot_be_moved_under_its_own_subgroup()
    {
        var a = await CreateGroup(new { name = NewName() });
        var b = await CreateGroup(new { name = NewName(), parentId = a.Id });
        var c = await CreateGroup(new { name = NewName(), parentId = b.Id });

        var loop = await PutGroup(a.Id, new { name = a.Name, parentId = c.Id });
        var direct = await PutGroup(a.Id, new { name = a.Name, parentId = b.Id });

        Assert.Equal(HttpStatusCode.BadRequest, loop.StatusCode);
        Assert.True(HasErrorOn(await Errors(loop), "ParentId"));
        Assert.Equal(HttpStatusCode.BadRequest, direct.StatusCode);
        Assert.Null((await GetGroup(a.Id)).ParentId);
    }

    [Fact]
    public async Task A_group_can_be_moved_to_another_parent_and_back_to_the_top()
    {
        var one = await CreateGroup(new { name = NewName() });
        var two = await CreateGroup(new { name = NewName() });
        var group = await CreateGroup(new { name = NewName(), parentId = one.Id });

        await PutGroup(group.Id, new { name = group.Name, parentId = two.Id });
        Assert.Equal(two.Id, (await GetGroup(group.Id)).ParentId);

        await PutGroup(group.Id, new { name = group.Name });
        Assert.Null((await GetGroup(group.Id)).ParentId);
    }

    // ---- groups: deleting ----------------------------------------------------------

    [Fact]
    public async Task A_group_with_subgroups_cannot_be_deleted()
    {
        var parent = await CreateGroup(new { name = NewName() });
        var child = await CreateGroup(new { name = NewName(), parentId = parent.Id });

        Assert.Equal(HttpStatusCode.Conflict, (await _http.DeleteAsync($"/api/groups/{parent.Id}")).StatusCode);
        AssertSameGroup(parent, await GetGroup(parent.Id));

        Assert.Equal(HttpStatusCode.NoContent, (await _http.DeleteAsync($"/api/groups/{child.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await _http.DeleteAsync($"/api/groups/{parent.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _http.GetAsync($"/api/groups/{parent.Id}")).StatusCode);
    }

    [Fact]
    public async Task A_group_with_tasks_cannot_be_deleted_until_they_are_taken_out()
    {
        var group = await CreateGroup(new { name = NewName() });
        var task = await Create(new { title = "member", groupIds = new[] { group.Id } });

        Assert.Equal(HttpStatusCode.Conflict, (await _http.DeleteAsync($"/api/groups/{group.Id}")).StatusCode);
        Assert.Equal([group.Id], (await Get(task.Id)).GroupIds);

        await SetGroups(task.Id, Array.Empty<int>());

        Assert.Equal(HttpStatusCode.NoContent, (await _http.DeleteAsync($"/api/groups/{group.Id}")).StatusCode);
    }

    [Fact]
    public async Task An_archived_group_keeps_its_tasks()
    {
        var group = await CreateGroup(new { name = NewName() });
        var task = await Create(new { title = "member", groupIds = new[] { group.Id } });

        await PutGroup(group.Id, new { name = group.Name, archived = true });

        var after = await GetGroup(group.Id);
        Assert.True(after.Archived);
        Assert.Equal(1, after.TaskCount);
        Assert.Equal([group.Id], (await Get(task.Id)).GroupIds);
    }

    // ---- tasks in groups -----------------------------------------------------------

    [Fact]
    public async Task A_task_can_be_created_in_several_groups_and_lists_them_sorted_without_duplicates()
    {
        var first = await CreateGroup(new { name = NewName() });
        var second = await CreateGroup(new { name = NewName() });

        var created = await Create(new { title = "TaskTracker API", groupIds = new[] { second.Id, first.Id, second.Id } });

        Assert.Equal([first.Id, second.Id], created.GroupIds);
        Assert.Equal([first.Id, second.Id], (await Get(created.Id)).GroupIds);
        Assert.Equal(1, (await GetGroup(first.Id)).TaskCount);
        Assert.Equal(1, (await GetGroup(second.Id)).TaskCount);
    }

    [Fact]
    public async Task A_task_without_groupIds_is_in_no_group()
    {
        var created = await Create(new { title = "loose" });

        Assert.Empty(created.GroupIds);
        Assert.Empty((await Get(created.Id)).GroupIds);
    }

    [Fact]
    public async Task Creating_or_updating_a_task_with_an_unknown_group_returns_400_and_changes_nothing()
    {
        var group = await CreateGroup(new { name = NewName() });
        var task = await Create(new { title = "member", groupIds = new[] { group.Id } });

        var create = await _http.PostAsJsonAsync("/api/tasks", new { title = "x", groupIds = new[] { group.Id, 987654 } }, Json);
        var update = await Put(task.Id, new { title = "member", status = "ToDo", groupIds = new[] { 987654 } });

        Assert.Equal(HttpStatusCode.BadRequest, create.StatusCode);
        Assert.True(HasErrorOn(await Errors(create), "GroupIds"));
        Assert.Equal(HttpStatusCode.BadRequest, update.StatusCode);
        Assert.True(HasErrorOn(await Errors(update), "GroupIds"));
        Assert.Equal([group.Id], (await Get(task.Id)).GroupIds);
    }

    [Fact]
    public async Task A_task_cannot_be_in_more_than_20_groups()
    {
        var ids = Enumerable.Range(1, 21).ToArray();

        var response = await _http.PostAsJsonAsync("/api/tasks", new { title = "x", groupIds = ids }, Json);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.True(HasErrorOn(await Errors(response), "GroupIds"));
    }

    [Fact]
    public async Task Update_replaces_the_groups_and_leaving_groupIds_out_clears_them()
    {
        var a = await CreateGroup(new { name = NewName() });
        var b = await CreateGroup(new { name = NewName() });
        var c = await CreateGroup(new { name = NewName() });
        var task = await Create(new { title = "member", groupIds = new[] { a.Id, b.Id } });

        var replaced = await Put(task.Id, new { title = "member", status = "ToDo", groupIds = new[] { b.Id, c.Id, c.Id } });
        Assert.Equal(HttpStatusCode.OK, replaced.StatusCode);
        Assert.Equal([b.Id, c.Id], (await replaced.Content.ReadFromJsonAsync<TaskResponse>(Json))!.GroupIds);
        Assert.Equal([b.Id, c.Id], (await Get(task.Id)).GroupIds);
        Assert.Equal(0, (await GetGroup(a.Id)).TaskCount);

        var cleared = await Put(task.Id, new { title = "member", status = "InProgress" });
        Assert.Equal(HttpStatusCode.OK, cleared.StatusCode);
        Assert.Empty((await cleared.Content.ReadFromJsonAsync<TaskResponse>(Json))!.GroupIds);
        Assert.Empty((await Get(task.Id)).GroupIds);
    }

    [Fact]
    public async Task Saving_a_task_with_the_same_groups_again_works()
    {
        var group = await CreateGroup(new { name = NewName() });
        var task = await Create(new { title = "member", groupIds = new[] { group.Id } });

        var again = await Put(task.Id, new { title = "member", status = "ToDo", groupIds = new[] { group.Id } });

        Assert.Equal(HttpStatusCode.OK, again.StatusCode);
        Assert.Equal([group.Id], (await Get(task.Id)).GroupIds);
    }

    [Fact]
    public async Task Subtasks_are_in_their_parents_groups_but_only_list_the_groups_they_were_put_in()
    {
        var group = await CreateGroup(new { name = NewName() });
        var parent = await Create(new { title = "parent", groupIds = new[] { group.Id } });
        var child = await Create(new { title = "child", parentId = parent.Id });

        Assert.Empty(child.GroupIds);
        Assert.Empty((await Get(child.Id)).GroupIds);
        Assert.Equal([parent.Id, child.Id], (await List($"groupId={group.Id}")).Select(t => t.Id));
        Assert.Equal((1, 2), Counts(await GetGroup(group.Id)));   // one put directly, two in all
    }

    [Fact]
    public async Task A_subtask_at_any_depth_is_in_the_groups_of_every_task_above_it()
    {
        var group = await CreateGroup(new { name = NewName() });
        var parent = await Create(new { title = "parent", groupIds = new[] { group.Id } });
        var child = await Create(new { title = "child", parentId = parent.Id });
        var grandchild = await Create(new { title = "grandchild", parentId = child.Id });

        Assert.Equal([parent.Id, child.Id, grandchild.Id], (await List($"groupId={group.Id}")).Select(t => t.Id));
        Assert.Empty((await Get(grandchild.Id)).GroupIds);
        Assert.Equal((1, 3), Counts(await GetGroup(group.Id)));
    }

    [Fact]
    public async Task Several_group_filters_must_all_match_counting_inherited_membership()
    {
        var a = await CreateGroup(new { name = NewName() });
        var b = await CreateGroup(new { name = NewName() });
        var parent = await Create(new { title = "parent", groupIds = new[] { a.Id } });
        var child = await Create(new { title = "child", parentId = parent.Id, groupIds = new[] { b.Id } });

        // The child is in A through its parent and in B directly; the parent is only in A.
        Assert.Equal([child.Id], (await List($"groupId={a.Id}&groupId={b.Id}")).Select(t => t.Id));
        Assert.Equal([parent.Id, child.Id], (await List($"groupId={a.Id}")).Select(t => t.Id));
        Assert.Equal([child.Id], (await List($"groupId={b.Id}")).Select(t => t.Id));
    }

    [Fact]
    public async Task A_subtask_of_a_task_in_a_subgroup_is_found_through_the_groups_above_it()
    {
        var coding = await CreateGroup(new { name = NewName() });
        var tracker = await CreateGroup(new { name = NewName(), parentId = coding.Id });
        var parent = await Create(new { title = "parent", groupIds = new[] { tracker.Id } });
        var child = await Create(new { title = "child", parentId = parent.Id });

        Assert.Equal([parent.Id, child.Id], (await List($"groupId={coding.Id}")).Select(t => t.Id));
        Assert.Equal([parent.Id, child.Id], (await List($"groupId={tracker.Id}")).Select(t => t.Id));

        var all = await ListGroups("");
        Assert.Equal((0, 2), Counts(all, coding));
        Assert.Equal((1, 2), Counts(all, tracker));
    }

    [Fact]
    public async Task A_subtask_directly_in_a_group_as_well_as_through_its_parent_is_counted_once()
    {
        var coding = await CreateGroup(new { name = NewName() });
        var tracker = await CreateGroup(new { name = NewName(), parentId = coding.Id });
        var parent = await Create(new { title = "parent", groupIds = new[] { coding.Id } });
        var child = await Create(new { title = "child", parentId = parent.Id, groupIds = new[] { coding.Id, tracker.Id } });
        var grandchild = await Create(new { title = "grandchild", parentId = child.Id, groupIds = new[] { tracker.Id } });

        // parent, child and grandchild: the child is in coding both ways and still counts once.
        var all = await ListGroups("");
        Assert.Equal((2, 3), Counts(all, coding));
        Assert.Equal((2, 2), Counts(all, tracker));
        Assert.Equal(3, (await ListPage($"groupId={coding.Id}")).Total);
        Assert.Equal(Counts(all, coding), Counts(await GetGroup(coding.Id)));
        Assert.Equal(Counts(all, tracker), Counts(await GetGroup(tracker.Id)));
        Assert.Equal([coding.Id, tracker.Id], child.GroupIds.Order());
        Assert.Equal([tracker.Id], grandchild.GroupIds);
    }

    [Fact]
    public async Task Subtasks_follow_their_parents_groups_and_their_own_parent_as_they_change()
    {
        var group = await CreateGroup(new { name = NewName() });
        var parent = await Create(new { title = "parent" });
        var child = await Create(new { title = "child", parentId = parent.Id });
        Assert.DoesNotContain(child.Id, (await List($"groupId={group.Id}")).Select(t => t.Id));

        // The parent joins the group: the child is in it at once.
        await Put(parent.Id, new { title = "parent", status = "ToDo", groupIds = new[] { group.Id } });
        Assert.Equal([parent.Id, child.Id], (await List($"groupId={group.Id}")).Select(t => t.Id));

        // The parent leaves it: so does the child.
        await Put(parent.Id, new { title = "parent", status = "ToDo" });
        Assert.DoesNotContain(child.Id, (await List($"groupId={group.Id}")).Select(t => t.Id));

        // Moved under a parent that is in the group: in it again, with nothing stored for it.
        var inGroup = await Create(new { title = "in group", groupIds = new[] { group.Id } });
        await Put(child.Id, new { title = "child", status = "ToDo", parentId = inGroup.Id });
        Assert.Equal(new[] { inGroup.Id, child.Id }.Order(), (await List($"groupId={group.Id}")).Select(t => t.Id).Order());
        Assert.Empty((await Get(child.Id)).GroupIds);

        // Made a top-level task again: out of the group.
        await Put(child.Id, new { title = "child", status = "ToDo" });
        Assert.Equal([inGroup.Id], (await List($"groupId={group.Id}")).Select(t => t.Id));
        Assert.Equal((1, 1), Counts(await GetGroup(group.Id)));
    }

    [Fact]
    public async Task Groups_are_kept_when_a_task_is_completed()
    {
        var group = await CreateGroup(new { name = NewName() });
        var once = await Create(new { title = "once", groupIds = new[] { group.Id } });
        var weekly = await Create(new { title = "weekly", dueDate = "2026-11-23T00:00:00", recurrence = "FREQ=WEEKLY;BYDAY=MO", groupIds = new[] { group.Id } });

        Assert.Equal([group.Id], (await Complete(once.Id)).GroupIds);
        Assert.Equal([group.Id], (await Complete(weekly.Id)).GroupIds);
        Assert.Equal([group.Id], (await Get(weekly.Id)).GroupIds);
    }

    [Fact]
    public async Task Deleting_a_task_removes_its_group_memberships()
    {
        var group = await CreateGroup(new { name = NewName() });
        var task = await Create(new { title = "member", groupIds = new[] { group.Id } });
        Assert.Equal(1, (await GetGroup(group.Id)).TaskCount);

        Assert.Equal(HttpStatusCode.NoContent, (await _http.DeleteAsync($"/api/tasks/{task.Id}")).StatusCode);

        Assert.Equal(0, (await GetGroup(group.Id)).TaskCount);
        Assert.Equal(HttpStatusCode.NoContent, (await _http.DeleteAsync($"/api/groups/{group.Id}")).StatusCode);
    }

    // ---- filtering the task list by group ------------------------------------------

    [Fact]
    public async Task Filtering_by_a_group_includes_tasks_in_its_subgroups_at_any_depth()
    {
        var tag = NewTag();
        var coding = await CreateGroup(new { name = NewName() });
        var tracker = await CreateGroup(new { name = NewName(), parentId = coding.Id });
        var api = await CreateGroup(new { name = NewName(), parentId = tracker.Id });
        var home = await CreateGroup(new { name = NewName() });
        var inCoding = await Create(new { title = "in coding", tags = new[] { tag }, groupIds = new[] { coding.Id } });
        var inTracker = await Create(new { title = "in tracker", tags = new[] { tag }, groupIds = new[] { tracker.Id } });
        var inApi = await Create(new { title = "in api", tags = new[] { tag }, groupIds = new[] { api.Id } });
        await Create(new { title = "in home", tags = new[] { tag }, groupIds = new[] { home.Id } });
        await Create(new { title = "loose", tags = new[] { tag } });

        Assert.Equal([inCoding.Id, inTracker.Id, inApi.Id], (await List($"tag={tag}&groupId={coding.Id}")).Select(t => t.Id));
        Assert.Equal([inTracker.Id, inApi.Id], (await List($"tag={tag}&groupId={tracker.Id}")).Select(t => t.Id));
        Assert.Equal([inApi.Id], (await List($"tag={tag}&groupId={api.Id}")).Select(t => t.Id));
    }

    [Fact]
    public async Task A_task_in_a_subgroup_only_lists_that_subgroup_but_matches_the_parent()
    {
        var tag = NewTag();
        var coding = await CreateGroup(new { name = NewName() });
        var tracker = await CreateGroup(new { name = NewName(), parentId = coding.Id });
        var task = await Create(new { title = "TaskTracker API", tags = new[] { tag }, groupIds = new[] { tracker.Id } });

        var listed = (await List($"tag={tag}&groupId={coding.Id}")).Single();

        Assert.Equal(task.Id, listed.Id);
        Assert.Equal([tracker.Id], listed.GroupIds);
    }

    [Fact]
    public async Task Several_groupId_filters_must_all_match()
    {
        var tag = NewTag();
        var coding = await CreateGroup(new { name = NewName() });
        var tracker = await CreateGroup(new { name = NewName(), parentId = coding.Id });
        var home = await CreateGroup(new { name = NewName() });
        var both = await Create(new { title = "both", tags = new[] { tag }, groupIds = new[] { tracker.Id, home.Id } });
        await Create(new { title = "only coding side", tags = new[] { tag }, groupIds = new[] { tracker.Id } });
        await Create(new { title = "only home", tags = new[] { tag }, groupIds = new[] { home.Id } });

        var result = await List($"tag={tag}&groupId={coding.Id}&groupId={home.Id}");
        var same = await List($"tag={tag}&groupId={home.Id}&groupId={home.Id}");

        Assert.Equal([both.Id], result.Select(t => t.Id));
        Assert.Equal(2, same.Count);
    }

    [Fact]
    public async Task The_total_respects_the_group_filter()
    {
        var tag = NewTag();
        var coding = await CreateGroup(new { name = NewName() });
        var tracker = await CreateGroup(new { name = NewName(), parentId = coding.Id });
        for (var i = 1; i <= 3; i++)
            await Create(new { title = $"t{i}", tags = new[] { tag }, dueDate = $"2026-12-0{i}T00:00:00", groupIds = new[] { i == 1 ? coding.Id : tracker.Id } });
        await Create(new { title = "outside", tags = new[] { tag } });

        var page = await ListPage($"tag={tag}&groupId={coding.Id}&limit=2");

        Assert.Equal(2, page.Items.Count);
        Assert.Equal(3, page.Total);
        Assert.Equal(4, (await ListPage($"tag={tag}")).Total);
        Assert.Equal(2, (await ListPage($"tag={tag}&groupId={tracker.Id}")).Total);
        Assert.Equal(0, (await ListPage($"tag={tag}&groupId=987654")).Total);
    }

    [Fact]
    public async Task List_responses_carry_each_tasks_group_ids()
    {
        var tag = NewTag();
        var a = await CreateGroup(new { name = NewName() });
        var b = await CreateGroup(new { name = NewName() });
        var task = await Create(new { title = "member", tags = new[] { tag }, groupIds = new[] { b.Id, a.Id } });
        await Create(new { title = "loose", tags = new[] { tag }, dueDate = "2026-12-01T00:00:00" });

        var result = await List($"tag={tag}");

        Assert.Equal([a.Id, b.Id], result.Single(t => t.Id == task.Id).GroupIds);
        Assert.Contains(result, t => t.Id != task.Id && t.GroupIds.Count == 0);
    }

    // ---- tags in use ---------------------------------------------------------------

    // The fixture's database is shared by every test, so these scope themselves to a group of their own.
    private async Task<List<TagResponse>> ListTags(string query = "") =>
        (await _http.GetFromJsonAsync<List<TagResponse>>($"/api/tags{(query.Length > 0 ? "?" + query : "")}", Json))!;

    [Fact]
    public async Task Tags_are_listed_with_a_count_most_used_first_then_alphabetical()
    {
        var group = await CreateGroup(new { name = NewName() });
        var g = new[] { group.Id };
        await Create(new { title = "1", tags = new[] { "home", "urgent" }, groupIds = g });
        await Create(new { title = "2", tags = new[] { "home", "errand" }, groupIds = g });
        await Create(new { title = "3", tags = new[] { "home" }, groupIds = g });
        await Create(new { title = "4", tags = new[] { "work" }, groupIds = g });
        await Create(new { title = "no tags", groupIds = g });

        var tags = await ListTags($"groupId={group.Id}");

        Assert.Equal(
            [("home", 3), ("errand", 1), ("urgent", 1), ("work", 1)],
            tags.Select(t => (t.Tag, t.Count)));
    }

    [Fact]
    public async Task Tags_that_differ_only_in_case_are_one_tag_and_come_back_lower_case()
    {
        var group = await CreateGroup(new { name = NewName() });
        var g = new[] { group.Id };
        await Create(new { title = "1", tags = new[] { "Home" }, groupIds = g });
        await Create(new { title = "2", tags = new[] { "HOME", "Errand" }, groupIds = g });
        await Create(new { title = "3", tags = new[] { "home", "Home" }, groupIds = g }); // merged to one when saved

        var tags = await ListTags($"groupId={group.Id}");

        Assert.Equal([("home", 3), ("errand", 1)], tags.Select(t => (t.Tag, t.Count)));
        // The returned tag is usable as a filter and finds exactly the counted tasks.
        Assert.Equal(3, (await ListPage($"tag=home&groupId={group.Id}")).Total);
    }

    [Fact]
    public async Task Tag_counts_follow_the_status_filter()
    {
        var group = await CreateGroup(new { name = NewName() });
        var g = new[] { group.Id };
        await Create(new { title = "todo", tags = new[] { "a", "b" }, groupIds = g });
        await Create(new { title = "backlog", tags = new[] { "a" }, groupIds = g, status = "Backlog" });
        var done = await Create(new { title = "done", tags = new[] { "a", "c" }, groupIds = g });
        await Complete(done.Id);

        Assert.Equal([("a", 3), ("b", 1), ("c", 1)], (await ListTags($"groupId={group.Id}")).Select(t => (t.Tag, t.Count)));
        Assert.Equal([("a", 1), ("c", 1)], (await ListTags($"groupId={group.Id}&status=Done")).Select(t => (t.Tag, t.Count)));
        Assert.Equal([("a", 2), ("b", 1)], (await ListTags($"groupId={group.Id}&status=ToDo&status=Backlog")).Select(t => (t.Tag, t.Count)));
        Assert.Empty(await ListTags($"groupId={group.Id}&status=Cancelled"));
    }

    [Fact]
    public async Task Tag_counts_follow_the_group_filter_including_subgroups()
    {
        var coding = await CreateGroup(new { name = NewName() });
        var tracker = await CreateGroup(new { name = NewName(), parentId = coding.Id });
        var home = await CreateGroup(new { name = NewName() });
        await Create(new { title = "in coding", tags = new[] { "x" }, groupIds = new[] { coding.Id } });
        await Create(new { title = "in tracker", tags = new[] { "x", "y" }, groupIds = new[] { tracker.Id } });
        await Create(new { title = "in both branches", tags = new[] { "x" }, groupIds = new[] { tracker.Id, home.Id } });
        await Create(new { title = "in home", tags = new[] { "z" }, groupIds = new[] { home.Id } });

        Assert.Equal([("x", 3), ("y", 1)], (await ListTags($"groupId={coding.Id}")).Select(t => (t.Tag, t.Count)));   // the "in both" task counts once
        Assert.Equal([("x", 2), ("y", 1)], (await ListTags($"groupId={tracker.Id}")).Select(t => (t.Tag, t.Count)));
        Assert.Equal([("x", 1)], (await ListTags($"groupId={coding.Id}&groupId={home.Id}")).Select(t => (t.Tag, t.Count))); // must be in both
        Assert.Empty(await ListTags("groupId=987654"));
    }

    [Fact]
    public async Task Tag_counts_with_a_group_filter_include_subtasks_of_tasks_in_the_group()
    {
        var coding = await CreateGroup(new { name = NewName() });
        var tracker = await CreateGroup(new { name = NewName(), parentId = coding.Id });
        var parent = await Create(new { title = "parent", tags = new[] { "x" }, groupIds = new[] { tracker.Id } });
        await Create(new { title = "child", tags = new[] { "x", "y" }, parentId = parent.Id });
        await Create(new { title = "grandchild", tags = new[] { "y" }, parentId = parent.Id });
        await Create(new { title = "loose", tags = new[] { "z" } });

        Assert.Equal([("x", 2), ("y", 2)], (await ListTags($"groupId={coding.Id}")).Select(t => (t.Tag, t.Count)));
        Assert.Equal([("x", 2), ("y", 2)], (await ListTags($"groupId={tracker.Id}")).Select(t => (t.Tag, t.Count)));
    }

    [Fact]
    public async Task Tags_nobody_has_any_more_are_not_listed()
    {
        var group = await CreateGroup(new { name = NewName() });
        var task = await Create(new { title = "t", tags = new[] { "temporary" }, groupIds = new[] { group.Id } });
        Assert.Contains(await ListTags($"groupId={group.Id}"), t => t.Tag == "temporary");

        await Put(task.Id, new { title = "t", status = "ToDo", groupIds = new[] { group.Id } }); // tags left out, so cleared

        Assert.Empty(await ListTags($"groupId={group.Id}"));
        Assert.DoesNotContain(await ListTags(), t => t.Tag == "temporary");
    }

    [Fact]
    public async Task Tags_with_special_characters_are_counted_as_they_are()
    {
        var group = await CreateGroup(new { name = NewName() });
        var g = new[] { group.Id };
        await Create(new { title = "1", tags = new[] { "c#", "say \"hi\"", "50%", "über" }, groupIds = g });
        await Create(new { title = "2", tags = new[] { "C#", "ÜBER" }, groupIds = g });

        var tags = (await ListTags($"groupId={group.Id}")).ToDictionary(t => t.Tag, t => t.Count);

        Assert.Equal(2, tags["c#"]);
        Assert.Equal(2, tags["über"]);
        Assert.Equal(1, tags["say \"hi\""]);
        Assert.Equal(1, tags["50%"]);
    }

    [Fact]
    public async Task Tags_reject_an_unknown_status()
    {
        Assert.Equal(HttpStatusCode.BadRequest, (await _http.GetAsync("/api/tags?status=Nope")).StatusCode);
    }

    // ---- changing groups on any task, Done included --------------------------------

    [Fact]
    public async Task A_done_tasks_groups_can_be_changed_without_touching_anything_else()
    {
        var a = await CreateGroup(new { name = NewName() });
        var b = await CreateGroup(new { name = NewName() });
        var task = await Create(new { title = "Fix the leak", priority = 5, groupIds = new[] { a.Id } });
        var done = await Complete(task.Id);
        _api.Clock.Now = new DateTime(2026, 12, 5, 12, 0, 0);

        var response = await SetGroups(task.Id, new[] { b.Id });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var changed = (await response.Content.ReadFromJsonAsync<TaskResponse>(Json))!;
        Assert.Equal([b.Id], changed.GroupIds);
        Assert.Equal(done.UpdatedAt, changed.UpdatedAt);
        Assert.Equal(StatusType.Done, changed.Status);
        AssertSame(changed, await Get(task.Id));
        // Only the version moves on, so a client holding the old ETag notices the change.
        Assert.NotEqual(done.Version, changed.Version);
        AssertSame(done with { GroupIds = [b.Id], Version = changed.Version }, changed);
        Assert.Equal(0, (await GetGroup(a.Id)).TaskCount);
        Assert.Equal(1, (await GetGroup(b.Id)).TaskCount);
    }

    [Fact]
    public async Task A_normal_update_of_a_done_task_is_still_refused_even_with_groupIds()
    {
        var group = await CreateGroup(new { name = NewName() });
        var task = await Create(new { title = "Fix the leak" });
        var done = await Complete(task.Id);

        var response = await Put(task.Id, new { title = "Fix the leak", status = "ToDo", groupIds = new[] { group.Id } });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        AssertSame(done, await Get(task.Id));
    }

    [Fact]
    public async Task Setting_groups_replaces_the_membership_and_an_empty_list_clears_it()
    {
        var a = await CreateGroup(new { name = NewName() });
        var b = await CreateGroup(new { name = NewName() });
        var task = await Create(new { title = "member", groupIds = new[] { a.Id } });

        var replaced = await SetGroups(task.Id, new[] { b.Id, b.Id });
        Assert.Equal([b.Id], (await replaced.Content.ReadFromJsonAsync<TaskResponse>(Json))!.GroupIds);

        var same = await SetGroups(task.Id, new[] { b.Id });
        Assert.Equal(HttpStatusCode.OK, same.StatusCode);

        var cleared = await SetGroups(task.Id, Array.Empty<int>());
        Assert.Empty((await cleared.Content.ReadFromJsonAsync<TaskResponse>(Json))!.GroupIds);
        Assert.Empty((await Get(task.Id)).GroupIds);
    }

    [Fact]
    public async Task Setting_groups_on_an_unknown_task_returns_404_and_with_an_unknown_group_400()
    {
        var group = await CreateGroup(new { name = NewName() });
        var task = await Create(new { title = "member", groupIds = new[] { group.Id } });

        var noTask = await SetGroups(987654, new[] { group.Id });
        var noGroup = await SetGroups(task.Id, new[] { group.Id, 987654 });

        Assert.Equal(HttpStatusCode.NotFound, noTask.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, noGroup.StatusCode);
        Assert.True(HasErrorOn(await Errors(noGroup), "GroupIds"));
        Assert.Equal([group.Id], (await Get(task.Id)).GroupIds);
    }

    [Fact]
    public async Task Setting_groups_without_a_groupIds_list_is_rejected_instead_of_clearing()
    {
        var group = await CreateGroup(new { name = NewName() });
        var task = await Create(new { title = "member", groupIds = new[] { group.Id } });

        var response = await _http.PutAsJsonAsync($"/api/tasks/{task.Id}/groups", new { }, Json);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal([group.Id], (await Get(task.Id)).GroupIds);
    }
}
