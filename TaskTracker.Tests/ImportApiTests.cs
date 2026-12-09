using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using Microsoft.Extensions.DependencyInjection;
using TaskTracker.Api.Data;
using TaskTracker.Api.Dtos;
using TaskTracker.Api.Model;

namespace TaskTracker.Tests;

/// <summary>
/// POST /api/tasks/import: a tree of tasks created in one save, all or nothing, with groups and milestones by name
/// and dependencies by key. Real HTTP requests into the real app and a real SQL Server.
/// </summary>
public class ImportApiTests : IClassFixture<ApiFixture>
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    private static readonly DateTime T0 = new(2026, 11, 24, 9, 0, 0);

    private readonly ApiFixture _api;
    private readonly HttpClient _http;

    public ImportApiTests(ApiFixture api)
    {
        _api = api;
        _http = api.CreateClient();
        _api.Clock.Now = T0;
    }

    // ---- helpers -------------------------------------------------------------------

    private static string Unique(string prefix = "x") => $"{prefix}-{Guid.NewGuid():N}"[..Math.Min(prefix.Length + 13, 40)];

    // A JsonNode is written as it is, however deep (the client's serializer would stop at 64 levels).
    private Task<HttpResponseMessage> Import(object body) =>
        _http.PostAsync("/api/tasks/import", body is JsonNode node
            ? new StringContent(node.ToJsonString(new JsonSerializerOptions { MaxDepth = 1024 }), System.Text.Encoding.UTF8, "application/json")
            : JsonContent.Create(body, options: Json));

    private async Task<ImportResponse> ImportOk(object body)
    {
        var response = await Import(body);
        var text = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == HttpStatusCode.Created, text);
        return JsonSerializer.Deserialize<ImportResponse>(text, Json)!;
    }

    // The 400's errors, by path.
    private static async Task<Dictionary<string, string[]>> Errors(HttpResponseMessage response)
    {
        var text = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == HttpStatusCode.BadRequest, text);
        using var document = JsonDocument.Parse(text);
        return document.RootElement.GetProperty("errors").EnumerateObject()
            .ToDictionary(p => p.Name, p => p.Value.EnumerateArray().Select(e => e.GetString()!).ToArray());
    }

    private static async Task<string[]> ErrorsOn(HttpResponseMessage response, string path)
    {
        var errors = await Errors(response);
        Assert.True(errors.TryGetValue(path, out var messages), $"No error on {path}: {string.Join("; ", errors.Select(e => $"{e.Key}: {string.Join(" | ", e.Value)}"))}");
        return messages!;
    }

    private async Task<List<TaskResponse>> Tagged(string tag) =>
        (await _http.GetFromJsonAsync<TaskListResponse>($"/api/tasks?tag={tag}&limit=500", Json))!.Items.ToList();

    private async Task<TaskResponse> Get(int id) =>
        (await _http.GetFromJsonAsync<TaskResponse>($"/api/tasks/{id}", Json))!;

    private async Task<GroupResponse> CreateGroup(string name, int? parentId = null)
    {
        var response = await _http.PostAsJsonAsync("/api/groups", new { name, parentId }, Json);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<GroupResponse>(Json))!;
    }

    private async Task<MilestoneResponse> CreateMilestone(string name, int? groupId = null)
    {
        var response = await _http.PostAsJsonAsync("/api/milestones", new { name, groupId }, Json);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<MilestoneResponse>(Json))!;
    }

    private async Task<List<GroupResponse>> Groups() =>
        (await _http.GetFromJsonAsync<List<GroupResponse>>("/api/groups", Json))!;

    private async Task<List<MilestoneResponse>> Milestones() =>
        (await _http.GetFromJsonAsync<List<MilestoneResponse>>("/api/milestones", Json))!;

    // A group or milestone as an older version of the API could have let it be made, with a "/" in its name:
    // the API refuses those now, so they are put in the database directly.
    private async Task<(int GroupId, int MilestoneId)> InsertWithSlashes(string groupName, string milestoneName)
    {
        using var scope = _api.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<TaskDbContext>();
        var group = new Group { Name = groupName };
        var milestone = new Milestone { Name = milestoneName };
        db.Groups.Add(group);
        db.Milestones.Add(milestone);
        await db.SaveChangesAsync();
        return (group.Id, milestone.Id);
    }

    // ---- the tree ---------------------------------------------------------------------

    [Fact]
    public async Task A_nested_import_creates_the_tree_in_order_and_returns_it_flat()
    {
        var tag = Unique("tree");
        var result = await ImportOk(new
        {
            tasks = new object[]
            {
                new
                {
                    title = "Kitchen",
                    description = "Redo the kitchen",
                    priority = 7,
                    tags = new[] { tag, "home" },
                    links = new[] { new { url = "https://example.com/plan", label = "Plan" } },
                    dueDate = "2026-12-20T17:00:00",
                    scheduledDate = "2026-12-01T09:00:00",
                    subtasks = new object[]
                    {
                        new { title = "Pick tiles", tags = new[] { tag }, subtasks = new object[] { new { title = "Visit the shop", tags = new[] { tag } } } },
                        new { title = "Book plumber", tags = new[] { tag }, status = "Waiting", waitingOn = "the plumber", followUpDate = "2026-11-27T09:00:00" },
                    },
                },
                new { title = "Garden", tags = new[] { tag }, status = "Backlog", recurrence = "FREQ=WEEKLY;BYDAY=SA", dueDate = "2026-11-28T10:00:00", repeatFrom = "Completion" },
            },
        });

        Assert.Equal(5, result.TasksCreated);
        Assert.Equal(0, result.GroupsCreated);
        Assert.Equal(0, result.MilestonesCreated);
        Assert.Empty(result.Keys);

        // Top-level first, in order, then each one's subtasks, depth first.
        Assert.Equal(["Kitchen", "Garden", "Pick tiles", "Visit the shop", "Book plumber"], result.Items.Select(t => t.Title));
        var (kitchen, garden, tiles, shop, plumber) = (result.Items[0], result.Items[1], result.Items[2], result.Items[3], result.Items[4]);

        Assert.Null(kitchen.ParentId);
        Assert.Null(garden.ParentId);
        Assert.Equal(kitchen.Id, tiles.ParentId);
        Assert.Equal(tiles.Id, shop.ParentId);
        Assert.Equal(kitchen.Id, plumber.ParentId);

        Assert.Equal("Redo the kitchen", kitchen.Description);
        Assert.Equal(7, kitchen.Priority);
        Assert.Equal([tag, "home"], kitchen.Tags);
        Assert.Equal("https://example.com/plan", Assert.Single(kitchen.Links).Url);
        Assert.Equal(new DateTime(2026, 12, 20, 17, 0, 0), kitchen.DueDate);
        Assert.Equal(T0, kitchen.CreatedAt);
        Assert.Equal(StatusType.Waiting, plumber.Status);
        Assert.Equal("the plumber", plumber.WaitingOn);
        Assert.Equal(StatusType.Backlog, garden.Status);
        Assert.Equal("FREQ=WEEKLY;BYDAY=SA", garden.Recurrence);
        Assert.Equal(RepeatFrom.Completion, garden.RepeatFrom);

        // What was returned is what was saved.
        foreach (var item in result.Items)
            Assert.Equal(item.Version, (await Get(item.Id)).Version);
        Assert.Equal(5, (await Tagged(tag)).Count);
    }

    [Fact]
    public async Task Subtasks_keep_the_order_sent_and_top_level_tasks_go_last_in_order()
    {
        var before = await ImportOk(new { tasks = new[] { new { title = "already there" } } });

        var result = await ImportOk(new
        {
            tasks = new object[]
            {
                new { title = "first", subtasks = new[] { new { title = "c" }, new { title = "a" }, new { title = "b" } } },
                new { title = "second" },
            },
        });

        var top = (await _http.GetFromJsonAsync<TaskListResponse>("/api/tasks?topLevel=true&sort=Rank&limit=500", Json))!.Items;
        Assert.Equal([before.Items[0].Id, result.Items[0].Id, result.Items[1].Id], top.TakeLast(3).Select(t => t.Id));

        var children = (await _http.GetFromJsonAsync<TaskListResponse>($"/api/tasks?parentId={result.Items[0].Id}&sort=Rank", Json))!.Items;
        Assert.Equal(["c", "a", "b"], children.Select(t => t.Title));
        Assert.True(children[0].Rank < children[1].Rank && children[1].Rank < children[2].Rank);
    }

    [Fact]
    public async Task Done_tasks_keep_their_own_dates_with_a_log_entry_only_when_completedAt_is_given()
    {
        var result = await ImportOk(new
        {
            tasks = new object[]
            {
                new
                {
                    title = "v0.1",
                    status = "Done",
                    subtasks = new object[]
                    {
                        new { title = "dated", status = "Done", createdAt = "2025-01-02T09:00:00", completedAt = "2025-01-10T12:00:00" },
                        new { title = "undated", status = "Done" },
                        new { title = "dropped", status = "Cancelled" },
                    },
                },
            },
        });

        var (release, dated, undated) = (result.Items[0], result.Items[1], result.Items[2]);
        Assert.All(new[] { release, dated, undated }, t => Assert.Equal((StatusType.Done, 1), (t.Status, t.CompletionCount)));
        Assert.Null(release.CompletedAt);
        Assert.Null(undated.CompletedAt);
        Assert.Equal(new DateTime(2025, 1, 10, 12, 0, 0), dated.CompletedAt);
        Assert.Equal(new DateTime(2025, 1, 2, 9, 0, 0), dated.CreatedAt);

        async Task<CompletionListResponse> Log(int id) => (await _http.GetFromJsonAsync<CompletionListResponse>($"/api/tasks/{id}/completions", Json))!;
        Assert.Equal(new DateTime(2025, 1, 10, 12, 0, 0), Assert.Single((await Log(dated.Id)).Items).CompletedAt);
        Assert.Empty((await Log(undated.Id)).Items);
        Assert.Empty((await Log(release.Id)).Items);
    }

    [Fact]
    public async Task Open_work_under_a_Done_task_is_refused_at_its_path()
    {
        var response = await Import(new
        {
            tasks = new object[]
            {
                new
                {
                    title = "v0.1",
                    status = "Done",
                    subtasks = new object[] { new { title = "dropped", status = "Cancelled", subtasks = new[] { new { title = "still open" } } } },
                },
            },
        });

        Assert.Contains("tasks[0], above this task, is Done", Assert.Single(await ErrorsOn(response, "tasks[0].subtasks[0].subtasks[0].status")));
    }

    [Fact]
    public async Task Each_task_is_checked_as_a_create_and_every_problem_is_reported_by_its_path()
    {
        var response = await Import(new
        {
            tasks = new object[]
            {
                new { title = "fine" },
                new
                {
                    title = "parent",
                    subtasks = new object[]
                    {
                        new
                        {
                            title = "fine too",
                            subtasks = new object[]
                            {
                                new { title = "ok" },
                                new { title = "ok" },
                                new { title = "", priority = 11 },
                            },
                        },
                    },
                },
                new { title = "weekly", status = "Done", dueDate = "2026-11-30T09:00:00", recurrence = "FREQ=WEEKLY" },
                new { title = "later", createdAt = "2027-01-01T00:00:00", scheduledDate = "2026-12-02T00:00:00", dueDate = "2026-12-01T00:00:00" },
            },
        });

        var errors = await Errors(response);
        Assert.Contains("tasks[1].subtasks[0].subtasks[2].title", errors.Keys);
        Assert.Contains("tasks[1].subtasks[0].subtasks[2].priority", errors.Keys);
        Assert.Contains("repeating task can't be created as Done", Assert.Single(errors["tasks[2].status"]));
        Assert.Equal(["CreatedAt can't be in the future."], errors["tasks[3].createdAt"]);
        // Planned after the deadline is allowed, so only the future createdAt is reported for it.
        Assert.DoesNotContain("tasks[3].scheduledDate", errors.Keys);
        Assert.DoesNotContain(errors.Keys, k => k.StartsWith("tasks[0]"));
    }

    [Fact]
    public async Task One_bad_task_deep_in_the_tree_saves_nothing_at_all()
    {
        var tag = Unique("atomic");
        var newGroup = Unique("g");
        var newMilestone = Unique("m");
        var groupsBefore = (await Groups()).Count;
        var milestonesBefore = (await Milestones()).Count;

        var response = await Import(new
        {
            createMissing = true,
            tasks = new object[]
            {
                new
                {
                    title = "good",
                    tags = new[] { tag },
                    groups = new[] { newGroup },
                    milestone = newMilestone,
                    notes = new[] { new { body = "a note" } },
                    subtasks = new object[]
                    {
                        new { title = "good child", tags = new[] { tag }, subtasks = new object[] { new { title = new string('x', 201), tags = new[] { tag } } } },
                    },
                },
                new { title = "also good", tags = new[] { tag }, status = "Done", completedAt = "2025-01-01T00:00:00" },
            },
        });

        Assert.Contains("tasks[0].subtasks[0].subtasks[0].title", (await Errors(response)).Keys);
        Assert.Empty(await Tagged(tag));
        Assert.Equal(groupsBefore, (await Groups()).Count);
        Assert.Equal(milestonesBefore, (await Milestones()).Count);
    }

    [Fact]
    public async Task More_than_1000_tasks_in_all_is_a_400_and_1000_is_fine()
    {
        object Tree(int subtasks, string tag) => new
        {
            tasks = new[] { new { title = "root", tags = new[] { tag }, subtasks = Enumerable.Range(0, subtasks).Select(i => new { title = $"step {i}", tags = new[] { tag } }).ToArray() } },
        };

        var tooMany = await Import(Tree(1000, Unique("big")));
        Assert.Contains("at most 1000 tasks", Assert.Single(await ErrorsOn(tooMany, "tasks")));

        var tag = Unique("max");
        var result = await ImportOk(Tree(999, tag));
        Assert.Equal(1000, result.TasksCreated);
        Assert.Equal(1000, result.Items.Count);
        Assert.Equal(1000, (await _http.GetFromJsonAsync<TaskListResponse>($"/api/tasks?tag={tag}&limit=1", Json))!.Total);
    }

    [Fact]
    public async Task No_tasks_is_a_400()
    {
        Assert.Contains("tasks", (await Errors(await Import(new { tasks = Array.Empty<object>() }))).Keys);
        Assert.Contains("tasks", (await Errors(await Import(new { createMissing = true }))).Keys);
        Assert.Contains("tasks[1]", (await Errors(await Import(new { tasks = new object?[] { new { title = "x" }, null } }))).Keys);
    }

    [Fact]
    public async Task Subtasks_can_nest_deeply()
    {
        JsonObject task = new() { ["title"] = "deepest" };
        for (var level = 0; level < 25; level++)
            task = new JsonObject { ["title"] = $"level {level}", ["subtasks"] = new JsonArray(task) };

        var result = await ImportOk(new JsonObject { ["tasks"] = new JsonArray(task) });

        Assert.Equal(26, result.TasksCreated);
        Assert.Equal("deepest", result.Items[^1].Title);
        Assert.Equal(result.Items[^2].Id, result.Items[^1].ParentId);
    }

    [Fact]
    public async Task Subtasks_nest_at_most_32_levels_and_a_deeper_body_is_a_400_not_a_500()
    {
        JsonObject Chain(int levels)
        {
            JsonObject task = new() { ["title"] = "deepest", ["notes"] = new JsonArray(new JsonObject { ["body"] = "n" }) };
            for (var level = 0; level < levels; level++)
                task = new JsonObject { ["title"] = $"level {level}", ["subtasks"] = new JsonArray(task) };
            return new JsonObject { ["tasks"] = new JsonArray(task) };
        }

        Assert.Equal(33, (await ImportOk(Chain(32))).TasksCreated);

        var tooDeep = await Errors(await Import(Chain(33)));
        var path = "tasks[0]" + string.Concat(Enumerable.Repeat(".subtasks[0]", 33));
        Assert.Contains("at most 32 levels", Assert.Single(tooDeep[path]));

        // Far too deep for the JSON reader: still a 400.
        Assert.Contains("$", (await Errors(await Import(Chain(60)))).Keys);
    }

    // ---- groups by name ------------------------------------------------------------------

    [Fact]
    public async Task Groups_are_found_by_name_ignoring_case_and_by_path()
    {
        var coding = await CreateGroup(Unique("coding"));
        var project = await CreateGroup(Unique("proj"), coding.Id);
        var home = await CreateGroup(Unique("home"));

        var result = await ImportOk(new
        {
            tasks = new object[]
            {
                new { title = "by name", groups = new[] { home.Name.ToUpperInvariant(), project.Name } },
                new { title = "by path", groups = new[] { $"{coding.Name} / {project.Name}", project.Name } },
            },
        });

        Assert.Equal(new[] { project.Id, home.Id }.Order(), result.Items[0].GroupIds);
        Assert.Equal([project.Id], result.Items[1].GroupIds);
        Assert.Equal(0, result.GroupsCreated);
    }

    [Fact]
    public async Task A_name_that_matches_several_groups_is_a_400_listing_their_paths()
    {
        var shared = Unique("shared");
        var a = await CreateGroup(Unique("a"));
        var b = await CreateGroup(Unique("b"));
        await CreateGroup(shared, a.Id);
        var underB = await CreateGroup(shared, b.Id);

        var response = await Import(new { tasks = new[] { new { title = "which?", groups = new[] { shared } } } });

        var message = Assert.Single(await ErrorsOn(response, "tasks[0].groups"));
        Assert.Contains("ambiguous", message);
        Assert.Contains($"{a.Name}/{shared}", message);
        Assert.Contains($"{b.Name}/{shared}", message);

        // The path picks one.
        var result = await ImportOk(new { tasks = new[] { new { title = "this one", groups = new[] { $"{b.Name}/{shared}" } } } });
        Assert.Equal([underB.Id], result.Items[0].GroupIds);
    }

    [Fact]
    public async Task Unknown_groups_are_a_400_unless_createMissing_creates_them()
    {
        var area = Unique("area");
        var path = $"{area}/{Unique("sub")}/{Unique("leaf")}";
        object Body(bool createMissing) => new
        {
            createMissing,
            tasks = new object[]
            {
                new { title = "one", groups = new[] { area, path } },
                new { title = "two", groups = new[] { path } },
            },
        };

        var refused = await Errors(await Import(Body(false)));
        Assert.Equal(2, refused["tasks[0].groups"].Length);
        Assert.Contains(refused["tasks[0].groups"], m => m.StartsWith($"Group '{area}' does not exist."));
        Assert.Contains($"there is no top-level group '{area}'", Assert.Single(refused["tasks[1].groups"]));

        var result = await ImportOk(Body(true));

        // The top-level group is shared by the plain name and the path, and each missing group is created once.
        Assert.Equal(3, result.GroupsCreated);
        var groups = await Groups();
        var top = Assert.Single(groups, g => g.Name == area);
        Assert.Null(top.ParentId);
        var leaf = Assert.Single(groups, g => g.Name == path.Split('/')[2]);
        var sub = Assert.Single(groups, g => g.Id == leaf.ParentId);
        Assert.Equal(top.Id, sub.ParentId);
        Assert.Equal(new[] { top.Id, leaf.Id }.Order(), result.Items[0].GroupIds);
        Assert.Equal([leaf.Id], result.Items[1].GroupIds);

        // Next time they exist.
        Assert.Equal(0, (await ImportOk(Body(true))).GroupsCreated);
        Assert.Equal(0, (await ImportOk(Body(false))).GroupsCreated);
    }

    // ---- milestones by name -------------------------------------------------------------

    [Fact]
    public async Task Milestones_are_found_by_name_and_by_group_and_name_when_ambiguous()
    {
        var unique = await CreateMilestone(Unique("v"));
        var shared = Unique("rel");
        var first = await CreateGroup(Unique("p1"));
        var second = await CreateGroup(Unique("p2"));
        await CreateMilestone(shared, first.Id);
        var inSecond = await CreateMilestone(shared, second.Id);

        var result = await ImportOk(new
        {
            tasks = new object[]
            {
                new { title = "plain", milestone = unique.Name.ToUpperInvariant() },
                new { title = "qualified", milestone = $"{second.Name}/{shared}" },
            },
        });
        Assert.Equal(unique.Id, result.Items[0].MilestoneId);
        Assert.Equal(inSecond.Id, result.Items[1].MilestoneId);

        var ambiguous = await Import(new { tasks = new[] { new { title = "which?", milestone = shared } } });
        var message = Assert.Single(await ErrorsOn(ambiguous, "tasks[0].milestone"));
        Assert.Contains($"{first.Name}/{shared}", message);
        Assert.Contains($"{second.Name}/{shared}", message);
    }

    [Fact]
    public async Task Unknown_milestones_are_a_400_unless_createMissing_creates_them_Planned()
    {
        var plain = Unique("v");
        var project = await CreateGroup(Unique("proj"));
        var inProject = Unique("w");
        object Body(bool createMissing) => new
        {
            createMissing,
            tasks = new object[]
            {
                new { title = "a", milestone = plain },
                new { title = "b", milestone = plain },
                new { title = "c", milestone = $"{project.Name}/{inProject}" },
            },
        };

        var refused = await Errors(await Import(Body(false)));
        Assert.Contains($"Milestone '{plain}' does not exist", Assert.Single(refused["tasks[0].milestone"]));
        Assert.Contains($"has no milestone '{inProject}'", Assert.Single(refused["tasks[2].milestone"]));

        var result = await ImportOk(Body(true));
        Assert.Equal(2, result.MilestonesCreated);

        var milestones = await Milestones();
        var created = Assert.Single(milestones, m => m.Name == plain);
        Assert.Null(created.GroupId);
        Assert.Equal(MilestoneStatus.Planned, created.Status);
        var grouped = Assert.Single(milestones, m => m.Name == inProject);
        Assert.Equal(project.Id, grouped.GroupId);
        Assert.Equal([created.Id, created.Id, grouped.Id], result.Items.Select(t => t.MilestoneId!.Value));
    }

    // ---- keys and blockedBy -------------------------------------------------------------

    [Fact]
    public async Task Keys_let_tasks_of_the_import_block_each_other()
    {
        var result = await ImportOk(new
        {
            tasks = new object[]
            {
                new { title = "deploy", key = "deploy", blockedBy = new[] { "build", "test" } },
                new { title = "build", key = "build", subtasks = new object[] { new { title = "test", key = "test", blockedBy = new[] { "build" } } } },
            },
        });

        var (deploy, build, test) = (result.Items[0], result.Items[1], result.Items[2]);
        Assert.Equal(new Dictionary<string, int> { ["deploy"] = deploy.Id, ["build"] = build.Id, ["test"] = test.Id }, result.Keys);
        Assert.Equal(new[] { build.Id, test.Id }.Order(), deploy.BlockedBy);
        Assert.True(deploy.Blocked);
        Assert.Equal(new[] { deploy.Id, test.Id }.Order(), build.Blocking);
        Assert.Equal([build.Id], test.BlockedBy);
        Assert.Equal(new[] { build.Id, test.Id }.Order(), (await Get(deploy.Id)).BlockedBy);
    }

    [Fact]
    public async Task Unknown_duplicate_and_self_keys_are_400s()
    {
        var response = await Import(new
        {
            tasks = new object[]
            {
                new { title = "a", key = "a", blockedBy = new string?[] { "nope", "a", null } },
                new { title = "b", key = "a" },
            },
        });

        var errors = await Errors(response);
        Assert.Contains(errors["tasks[0].blockedBy"], m => m.Contains("'nope'"));
        Assert.Contains(errors["tasks[0].blockedBy"], m => m.Contains("itself"));
        Assert.Contains(errors["tasks[0].blockedBy"], m => m.Contains("can't be empty"));
        Assert.Contains("already the key of tasks[0]", Assert.Single(errors["tasks[1].key"]));
    }

    [Fact]
    public async Task A_loop_of_blockers_is_a_400()
    {
        var response = await Import(new
        {
            tasks = new object[]
            {
                new { title = "a", key = "a", blockedBy = new[] { "c" } },
                new { title = "b", key = "b", blockedBy = new[] { "a" } },
                new { title = "c", key = "c", blockedBy = new[] { "b" } },
                new { title = "free", key = "free", blockedBy = new[] { "x" }, subtasks = new[] { new { title = "x", key = "x" } } },
            },
        });

        var errors = await Errors(response);
        Assert.All(new[] { "tasks[0]", "tasks[1]", "tasks[2]" }, path => Assert.Contains("loop", Assert.Single(errors[$"{path}.blockedBy"])));
        Assert.DoesNotContain(errors.Keys, k => k.StartsWith("tasks[3]"));
    }

    [Fact]
    public async Task A_task_starting_InProgress_cannot_be_blocked_by_an_open_task_of_the_import_but_a_Done_one_can()
    {
        var response = await Import(new
        {
            tasks = new object[]
            {
                new { title = "open", key = "open" },
                new { title = "done", key = "done", status = "Done" },
                new { title = "started", status = "InProgress", blockedBy = new[] { "open" } },
                new { title = "fine", status = "InProgress", blockedBy = new[] { "done" } },
                new { title = "history", status = "Done", blockedBy = new[] { "open" } },
            },
        });

        var errors = await Errors(response);
        Assert.Contains("blocked by open tasks: tasks[0]", Assert.Single(errors["tasks[2].status"]));
        Assert.Single(errors);
    }

    // ---- notes ----------------------------------------------------------------------------

    [Fact]
    public async Task Notes_are_added_in_order_with_their_kind_and_time()
    {
        var result = await ImportOk(new
        {
            tasks = new[]
            {
                new
                {
                    title = "with notes",
                    notes = new object[]
                    {
                        new { body = "  first  ", kind = "decision", createdAt = "2025-01-01T08:00:00" },
                        new { body = "second" },
                        new { body = "third", kind = "Log" },
                    },
                },
            },
        });

        var notes = (await _http.GetFromJsonAsync<NoteListResponse>($"/api/tasks/{result.Items[0].Id}/notes", Json))!.Items;
        Assert.Equal(["first", "second", "third"], notes.Select(n => n.Body));
        Assert.Equal([NoteKind.Decision, null, NoteKind.Log], notes.Select(n => n.Kind));
        Assert.Equal([new DateTime(2025, 1, 1, 8, 0, 0), T0, T0], notes.Select(n => n.CreatedAt));
        Assert.All(notes, n => Assert.Equal(result.Items[0].Id, n.TaskId));
    }

    [Fact]
    public async Task Bad_notes_are_400s_at_their_path()
    {
        var response = await Import(new
        {
            tasks = new[]
            {
                new { title = "t", notes = new object?[] { new { body = "   " }, new { body = "fine", createdAt = "2027-01-01T00:00:00" }, null } },
            },
        });

        var errors = await Errors(response);
        Assert.Contains("tasks[0].notes[0].body", errors.Keys);
        Assert.Contains("tasks[0].notes[1].createdAt", errors.Keys);
        Assert.Contains("tasks[0].notes[2]", errors.Keys);
    }

    [Fact]
    public async Task OpenApi_describes_the_import_body_and_the_history_endpoint()
    {
        var doc = await _http.GetFromJsonAsync<JsonElement>("/openapi/v1.json");
        var paths = doc.GetProperty("paths");

        var import = paths.GetProperty("/api/Tasks/import").GetProperty("post");
        Assert.True(import.GetProperty("requestBody").GetProperty("content").TryGetProperty("application/json", out _));
        Assert.True(import.GetProperty("responses").TryGetProperty("201", out _));
        Assert.True(paths.GetProperty("/api/Tasks/{id}/history").TryGetProperty("put", out _));

        var task = doc.GetProperty("components").GetProperty("schemas").GetProperty("ImportTaskRequest").GetProperty("properties");
        foreach (var field in new[] { "groups", "milestone", "notes", "subtasks", "key", "blockedBy", "createdAt", "completedAt" })
            Assert.True(task.TryGetProperty(field, out _), field);
    }

    // ---- names the import creates itself ----------------------------------------------------

    // The example of TaskTracker.Api.http and the README (with unique names, as the tests share a database): a group by path in one
    // task, a milestone named by that group's plain name in another, in either order.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A_milestone_named_by_a_plain_group_name_goes_in_the_group_a_path_creates_not_in_a_second_top_level_group(bool milestoneTaskFirst)
    {
        var (area, project) = (Unique("coding"), Unique("TaskTracker"));
        object[] tasks =
        [
            new { title = "Release v0.2", groups = new[] { $"{area}/{project}" }, milestone = $"{project}/v0.2", subtasks = new[] { new { title = "Fix the login bug" } } },
            new { title = "Release v0.3", groups = new[] { $"{area}/{project}" }, milestone = $"{project}/v0.3" },
            new { title = "Next up", groups = new[] { project.ToUpperInvariant() } },
        ];

        var result = await ImportOk(new { createMissing = true, tasks = milestoneTaskFirst ? tasks.Reverse().ToArray() : tasks });

        Assert.Equal((2, 2), (result.GroupsCreated, result.MilestonesCreated));
        var groups = await Groups();
        var top = Assert.Single(groups, g => g.Name == area);
        var created = Assert.Single(groups, g => g.Name == project); // one TaskTracker, not a second top-level one
        Assert.Equal(top.Id, created.ParentId);
        var milestones = (await Milestones()).Where(m => m.Name is "v0.2" or "v0.3" && m.GroupId == created.Id).ToList();
        Assert.Equal(2, milestones.Count);
        Assert.All(result.Items.Where(t => t.Title.StartsWith("Release")), t => Assert.Contains(t.MilestoneId!.Value, milestones.Select(m => m.Id)));
        Assert.All(result.Items.Where(t => t.Title is "Release v0.2" or "Release v0.3" or "Next up"), t => Assert.Equal([created.Id], t.GroupIds));
    }

    [Fact]
    public async Task A_plain_group_name_that_an_existing_group_and_a_group_created_by_a_path_share_is_a_400_listing_both()
    {
        var shared = Unique("shared");
        var existing = await CreateGroup(shared);
        var area = Unique("area");

        var response = await Import(new
        {
            createMissing = true,
            tasks = new object[]
            {
                new { title = "creates", groups = new[] { $"{area}/{shared}" } },
                new { title = "which?", groups = new[] { shared } },
            },
        });

        var message = Assert.Single(await ErrorsOn(response, "tasks[1].groups"));
        Assert.Contains($"{area}/{shared}, {shared}", message);
        Assert.DoesNotContain(await Groups(), g => g.Name == area);
        Assert.Equal(existing.Id, Assert.Single(await Groups(), g => g.Name == shared).Id);
    }

    // ---- "/" in names -------------------------------------------------------------------------

    [Fact]
    public async Task A_group_or_milestone_name_with_a_slash_is_a_400_on_Name_on_create_and_update()
    {
        var group = await CreateGroup(Unique("plain"));
        var milestone = await CreateMilestone(Unique("plain"));

        var responses = new[]
        {
            await _http.PostAsJsonAsync("/api/groups", new { name = "Ops/2025" }, Json),
            await _http.PutAsJsonAsync($"/api/groups/{group.Id}", new { name = "Ops/2025" }, Json),
            await _http.PostAsJsonAsync("/api/milestones", new { name = "2025/Q1" }, Json),
            await _http.PutAsJsonAsync($"/api/milestones/{milestone.Id}", new { name = "2025/Q1" }, Json),
        };

        foreach (var response in responses)
        {
            var message = Assert.Single(await ErrorsOn(response, "Name"));
            Assert.Contains("name can't contain '/'", message);
            Assert.Contains("import", message);
        }

        // Nothing changed, and the same request without the slash is fine.
        Assert.Equal(group.Name, Assert.Single(await Groups(), g => g.Id == group.Id).Name);
        Assert.Equal(milestone.Name, Assert.Single(await Milestones(), m => m.Id == milestone.Id).Name);
        Assert.Equal(HttpStatusCode.OK, (await _http.PutAsJsonAsync($"/api/groups/{group.Id}", new { name = Unique("renamed") }, Json)).StatusCode);
    }

    [Fact]
    public async Task A_group_or_milestone_that_already_has_a_slash_cannot_be_named_in_an_import_and_is_never_split()
    {
        var (ops, milestone) = (Unique("ops"), Unique("ms"));
        await InsertWithSlashes($"{ops}/2025", $"{milestone}/final");
        var (groupsBefore, milestonesBefore) = ((await Groups()).Count, (await Milestones()).Count);

        var response = await Import(new
        {
            createMissing = true,
            tasks = new object[]
            {
                new { title = "the group", groups = new[] { $"{ops.ToUpperInvariant()}/2025" } },
                new { title = "the milestone", milestone = $"{milestone}/final" },
                new { title = "a milestone in the group", milestone = $"{ops}/2025/Q1" },
            },
        });

        var errors = await Errors(response);
        Assert.Contains("can't be named in an import", Assert.Single(errors["tasks[0].groups"]));
        Assert.Contains("can't be named in an import", Assert.Single(errors["tasks[1].milestone"]));
        Assert.Contains($"Group '{ops}/2025' can't be named in an import", Assert.Single(errors["tasks[2].milestone"]));
        Assert.Equal((groupsBefore, milestonesBefore), ((await Groups()).Count, (await Milestones()).Count));
    }

    // ---- statuses and recurrence ----------------------------------------------------------------

    [Fact]
    public async Task A_Waiting_task_keeps_its_wait_and_a_wait_on_any_other_task_is_a_400_at_its_path()
    {
        var result = await ImportOk(new
        {
            tasks = new object[]
            {
                new
                {
                    title = "quote",
                    status = "Waiting",
                    waitingOn = " Sam ",
                    followUpDate = "2026-12-01T09:00:00",
                    subtasks = new object[] { new { title = "chase the courier", status = "Waiting", waitingOn = "the courier" } },
                },
            },
        });

        var (quote, chase) = (result.Items[0], result.Items[1]);
        Assert.Equal((StatusType.Waiting, "Sam", new DateTime(2026, 12, 1, 9, 0, 0)), (quote.Status, quote.WaitingOn, quote.FollowUpDate));
        Assert.Equal((StatusType.Waiting, "the courier", (DateTime?)null), (chase.Status, chase.WaitingOn, chase.FollowUpDate));
        Assert.Equal((quote.WaitingOn, quote.FollowUpDate), ((await Get(quote.Id)).WaitingOn, (await Get(quote.Id)).FollowUpDate));

        var refused = await Errors(await Import(new
        {
            tasks = new object[]
            {
                new { title = "fine" },
                new { title = "todo", waitingOn = "Sam", subtasks = new object[] { new { title = "inner", followUpDate = "2026-12-01T09:00:00" } } },
                new { title = "too long", status = "Waiting", waitingOn = new string('w', 201) },
            },
        }));
        Assert.Contains("WaitingOn can only be set on a Waiting task", Assert.Single(refused["tasks[1].waitingOn"]));
        Assert.Contains("FollowUpDate can only be set on a Waiting task", Assert.Single(refused["tasks[1].subtasks[0].followUpDate"]));
        Assert.Contains("tasks[2].waitingOn", refused.Keys);
        Assert.DoesNotContain(refused.Keys, k => k.StartsWith("tasks[0]"));
    }

    [Fact]
    public async Task A_recurring_open_task_is_created_open_and_moves_on_when_completed()
    {
        var tag = Unique("weekly");
        var result = await ImportOk(new
        {
            tasks = new[]
            {
                new { title = "Water the plants", tags = new[] { tag }, recurrence = "FREQ=WEEKLY;BYDAY=SA", dueDate = "2026-11-28T10:00:00", repeatFrom = "Schedule" },
            },
        });

        var plants = result.Items[0];
        Assert.Equal((StatusType.ToDo, "FREQ=WEEKLY;BYDAY=SA", RepeatFrom.Schedule), (plants.Status, plants.Recurrence, plants.RepeatFrom));
        Assert.Equal(new DateTime(2026, 11, 28, 10, 0, 0), plants.DueDate);
        Assert.Equal(0, plants.CompletionCount);

        var completed = await _http.PostAsync($"/api/tasks/{plants.Id}/complete", null);
        Assert.Equal(HttpStatusCode.OK, completed.StatusCode);
        var next = (await completed.Content.ReadFromJsonAsync<TaskResponse>(Json))!;
        Assert.Equal((StatusType.ToDo, 1), (next.Status, next.CompletionCount));
        Assert.Equal(new DateTime(2026, 12, 5, 10, 0, 0), next.DueDate);
    }

    [Fact]
    public async Task Recurrence_with_Done_is_a_400_at_the_status_of_that_task_and_recurrence_needs_a_date()
    {
        var response = await Import(new
        {
            tasks = new object[]
            {
                new
                {
                    title = "v1",
                    status = "Done",
                    subtasks = new object[] { new { title = "weekly", status = "Done", dueDate = "2026-11-30T09:00:00", recurrence = "FREQ=WEEKLY" } },
                },
                new { title = "undated", recurrence = "FREQ=DAILY" },
            },
        });

        var errors = await Errors(response);
        Assert.Contains("repeating task can't be created as Done", Assert.Single(errors["tasks[0].subtasks[0].status"]));
        Assert.Contains("needs a DueDate or a ScheduledDate", Assert.Single(errors["tasks[1].recurrence"]));
        Assert.Equal(2, errors.Count);
    }

    // ---- dates are wall-clock values: up to 14 hours ahead of the server is not "the future" ------------

    [Fact]
    public async Task A_date_up_to_14_hours_past_the_servers_clock_is_accepted_and_later_is_a_400()
    {
        _api.Clock.Now = T0; // 09:00; the limit is 23:00 the same day
        var tag = Unique("tz");

        var fine = await ImportOk(new
        {
            tasks = new object[]
            {
                new
                {
                    title = "just now in Auckland",
                    tags = new[] { tag },
                    createdAt = "2026-11-24T23:00:00",
                    notes = new[] { new { body = "written just now", createdAt = "2026-11-24T23:00:00" } },
                },
                new { title = "done just now", tags = new[] { tag }, status = "Done", createdAt = "2026-11-24T22:00:00", completedAt = "2026-11-24T23:00:00" },
            },
        });
        Assert.Equal(new DateTime(2026, 11, 24, 23, 0, 0), fine.Items[0].CreatedAt);
        Assert.Equal(new DateTime(2026, 11, 24, 23, 0, 0), fine.Items[1].CompletedAt);

        var late = await Errors(await Import(new
        {
            tasks = new object[]
            {
                new { title = "too far", tags = new[] { tag }, createdAt = "2026-11-24T23:00:01", notes = new[] { new { body = "n", createdAt = "2026-11-24T23:00:01" } } },
                new { title = "done too far", tags = new[] { tag }, status = "Done", completedAt = "2026-11-25T00:00:00" },
            },
        }));
        Assert.Equal(["CreatedAt can't be in the future."], late["tasks[0].createdAt"]);
        Assert.Equal(["A note's createdAt can't be in the future."], late["tasks[0].notes[0].createdAt"]);
        Assert.Equal(["CompletedAt can't be in the future."], late["tasks[1].completedAt"]);
        Assert.Equal(2, (await Tagged(tag)).Count);
    }

    // ---- races ------------------------------------------------------------------------------

    [Fact]
    public async Task An_import_racing_a_create_of_the_group_it_creates_is_saved_whole_or_not_at_all()
    {
        var name = Unique("race");
        var tag = Unique("race");

        // Both requests do their checks (the group doesn't exist yet), then save at the same moment.
        _api.SaveGate.Arm(2);
        var importing = Task.Run(() => Import(new { createMissing = true, tasks = new[] { new { title = "t", tags = new[] { tag }, groups = new[] { name } } } }));
        var creating = Task.Run(() => _http.PostAsJsonAsync("/api/groups", new { name }, Json));
        var (import, group) = (await importing, await creating);

        Assert.Single(await Groups(), g => g.Name == name);
        if (import.StatusCode == HttpStatusCode.Created)
        {
            Assert.Equal(HttpStatusCode.Conflict, group.StatusCode);
            Assert.Single(await Tagged(tag));
        }
        else
        {
            // The import's names are looked up again: they are all fine now, so it is the usual conflict to retry.
            Assert.Equal(HttpStatusCode.Conflict, import.StatusCode);
            Assert.Equal(HttpStatusCode.Created, group.StatusCode);
            Assert.Empty(await Tagged(tag));

            var retried = await ImportOk(new { createMissing = true, tasks = new[] { new { title = "t", tags = new[] { tag }, groups = new[] { name } } } });
            Assert.Equal(0, retried.GroupsCreated);
        }
    }

    // ---- cost ------------------------------------------------------------------------------

    [Fact]
    public async Task Importing_many_tasks_does_not_query_once_per_task_or_name()
    {
        var group = await CreateGroup(Unique("cost"));
        var milestone = await CreateMilestone(Unique("cost"));

        async Task<int> CommandsFor(int count)
        {
            var body = new
            {
                tasks = Enumerable.Range(0, count).Select(i => new
                {
                    title = $"task {i}",
                    key = $"k{i}",
                    blockedBy = i > 0 ? new[] { $"k{i - 1}" } : [],
                    groups = new[] { group.Name },
                    milestone = milestone.Name,
                    notes = new[] { new { body = "note" } },
                    subtasks = new[] { new { title = "sub", status = "Done", completedAt = "2025-01-01T00:00:00" } },
                }).ToArray(),
            };

            var before = _api.Commands.Count;
            var result = await ImportOk(body);
            Assert.Equal(count * 2, result.TasksCreated);
            return _api.Commands.Count - before;
        }

        var withFew = await CommandsFor(2);
        var withMany = await CommandsFor(60);

        Assert.True(withFew >= 5, $"The command counter is not seeing the app's queries ({withFew}).");
        // Reads are a fixed number (groups, milestones, last rank, and two for the response). Only the save grows, in
        // batches of up to 42 statements: 120 tasks with their memberships, blockers, notes and log entries (about 700
        // rows) are a handful more commands, never one per task or per name.
        Assert.True(withMany <= withFew + 10, $"4 tasks took {withFew} SQL commands, 120 took {withMany}.");
        Assert.True(withMany < 30, $"Importing 120 tasks sent {withMany} SQL commands.");
    }
}
