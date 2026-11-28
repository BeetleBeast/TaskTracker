using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TaskTracker.Api.Data;
using TaskTracker.Api.Dtos;
using TaskTracker.Api.Model;

namespace TaskTracker.Tests;

/// <summary>
/// End-to-end tests for the manual order of siblings (rank, POST /api/tasks/{id}/move): real HTTP
/// requests into the real app and a real SQL Server. Most tests work in a sibling list of their own
/// (the subtasks of a new parent), since the tasks of one database are shared by the whole class and
/// all top-level tasks are one list.
/// </summary>
public class RankApiTests : IClassFixture<ApiFixture>
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    private static readonly DateTime T0 = new(2026, 11, 24, 9, 0, 0);

    private readonly ApiFixture _api;
    private readonly HttpClient _http;

    public RankApiTests(ApiFixture api)
    {
        _api = api;
        _http = api.CreateClient();
        _api.Clock.Now = T0;
    }

    // ---- helpers -------------------------------------------------------------------

    private Task<HttpResponseMessage> Send(HttpMethod method, string url, object? body = null, string? ifMatch = null)
    {
        var request = new HttpRequestMessage(method, url);
        if (body is not null) request.Content = JsonContent.Create(body, options: Json);
        if (ifMatch is not null) request.Headers.TryAddWithoutValidation("If-Match", ifMatch);
        return _http.SendAsync(request);
    }

    private static async Task<T> Body<T>(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<T>(Json))!;

    private static string Quoted(string version) => $"\"{version}\"";

    private static async Task<string[]> ErrorFields(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errors").EnumerateObject().Select(p => p.Name).ToArray();

    private async Task<TaskResponse> Create(object body)
    {
        var response = await Send(HttpMethod.Post, "/api/tasks", body);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return await Body<TaskResponse>(response);
    }

    private Task<TaskResponse> CreateSub(int parentId, string title = "sub") => Create(new { title, parentId });

    private async Task<TaskResponse> GetTask(int id) =>
        (await _http.GetFromJsonAsync<TaskResponse>($"/api/tasks/{id}", Json))!;

    // A new parent with `count` subtasks, in creation order: the sibling list most tests move around in.
    private async Task<(TaskResponse Parent, List<TaskResponse> Kids)> Family(int count)
    {
        var parent = await Create(new { title = "parent" });
        var kids = new List<TaskResponse>();
        for (var i = 0; i < count; i++)
            kids.Add(await CreateSub(parent.Id, $"kid {i}"));
        return (parent, kids);
    }

    private Task<HttpResponseMessage> Move(int id, object? body = null, string? ifMatch = null) =>
        Send(HttpMethod.Post, $"/api/tasks/{id}/move", body ?? new { }, ifMatch);

    private async Task<TaskResponse> MoveOk(int id, object? body = null, string? ifMatch = null)
    {
        var response = await Move(id, body, ifMatch);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var task = await Body<TaskResponse>(response);
        Assert.Equal(Quoted(task.Version), response.Headers.ETag?.Tag);
        return task;
    }

    private async Task<List<TaskResponse>> Siblings(int parentId) =>
        (await _http.GetFromJsonAsync<TaskListResponse>($"/api/tasks?parentId={parentId}&sort=Rank&limit=500", Json))!.Items.ToList();

    private async Task<List<int>> Order(int parentId) => (await Siblings(parentId)).Select(t => t.Id).ToList();

    // Writes ranks straight to the database, to set up neighbours with no gap left (the API never makes those).
    private async Task SeedRanks(params (int Id, long Rank)[] ranks)
    {
        using var scope = _api.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<TaskDbContext>();
        foreach (var (id, rank) in ranks)
            await db.Tasks.Where(t => t.Id == id).ExecuteUpdateAsync(s => s.SetProperty(t => t.Rank, rank));
    }

    private static List<int> Ids(IEnumerable<TaskResponse> tasks) => tasks.Select(t => t.Id).ToList();

    // ---- new tasks go last -----------------------------------------------------------

    [Fact]
    public async Task A_new_task_goes_to_the_end_of_its_parents_list_with_gaps_of_1024()
    {
        var (parent, kids) = await Family(3);

        Assert.Equal([1024L, 2048L, 3072L], kids.Select(k => k.Rank));
        Assert.Equal(Ids(kids), await Order(parent.Id));

        var later = await CreateSub(parent.Id);
        Assert.Equal(4096, later.Rank);
        Assert.Equal(Ids(kids).Append(later.Id), await Order(parent.Id));
    }

    [Fact]
    public async Task Every_parent_has_its_own_list_and_top_level_tasks_are_one_list()
    {
        var (parentA, kidsA) = await Family(2);
        var (parentB, kidsB) = await Family(1);

        // Another parent's list starts from the beginning, whatever the others hold.
        Assert.Equal(1024, kidsB[0].Rank);
        Assert.Equal(1024, kidsA[0].Rank);

        // The top-level tasks: a new one is after every other top-level task, so after both parents.
        var topLevel = await Create(new { title = "top" });
        Assert.True(topLevel.Rank > parentA.Rank && topLevel.Rank > parentB.Rank);
        Assert.True(parentB.Rank > parentA.Rank);
    }

    [Fact]
    public async Task Rank_is_read_only_and_ignored_when_sent_on_create_put_and_patch()
    {
        var (parent, kids) = await Family(2);

        var created = await Create(new { title = "x", parentId = parent.Id, rank = 5 });
        Assert.Equal(3072, created.Rank);

        var put = await Send(HttpMethod.Put, $"/api/tasks/{kids[0].Id}", new { title = "kid 0", status = "ToDo", parentId = parent.Id, rank = 99999 });
        Assert.Equal(HttpStatusCode.OK, put.StatusCode);
        Assert.Equal(kids[0].Rank, (await Body<TaskResponse>(put)).Rank);

        var patch = await Send(HttpMethod.Patch, $"/api/tasks/{kids[1].Id}", new { title = "renamed", rank = 99999 });
        Assert.Equal(HttpStatusCode.OK, patch.StatusCode);
        var patched = await Body<TaskResponse>(patch);
        Assert.Equal("renamed", patched.Title);
        Assert.Equal(kids[1].Rank, patched.Rank);
    }

    // ---- before, after, first, last --------------------------------------------------

    [Fact]
    public async Task Move_before_puts_the_task_directly_before_the_sibling()
    {
        var (parent, k) = await Family(4);

        var moved = await MoveOk(k[3].Id, new { before = k[1].Id });

        Assert.Equal([k[0].Id, k[3].Id, k[1].Id, k[2].Id], await Order(parent.Id));
        Assert.Equal((await GetTask(k[3].Id)).Rank, moved.Rank);
        Assert.True(k[0].Rank < moved.Rank && moved.Rank < k[1].Rank);
    }

    [Fact]
    public async Task Move_after_puts_the_task_directly_after_the_sibling()
    {
        var (parent, k) = await Family(4);

        await MoveOk(k[0].Id, new { after = k[2].Id });
        Assert.Equal([k[1].Id, k[2].Id, k[0].Id, k[3].Id], await Order(parent.Id));

        await MoveOk(k[1].Id, new { after = k[3].Id }); // after the last one: to the end
        Assert.Equal([k[2].Id, k[0].Id, k[3].Id, k[1].Id], await Order(parent.Id));
    }

    [Fact]
    public async Task Move_to_first_and_last()
    {
        var (parent, k) = await Family(3);

        await MoveOk(k[2].Id, new { position = "first" });
        Assert.Equal([k[2].Id, k[0].Id, k[1].Id], await Order(parent.Id));

        await MoveOk(k[2].Id, new { position = "last" });
        Assert.Equal([k[0].Id, k[1].Id, k[2].Id], await Order(parent.Id));

        // Not case sensitive, like every other enum.
        await MoveOk(k[1].Id, new { position = "FIRST" });
        Assert.Equal([k[1].Id, k[0].Id, k[2].Id], await Order(parent.Id));
    }

    [Fact]
    public async Task An_empty_body_or_no_body_at_all_means_last()
    {
        var (parent, k) = await Family(3);

        await MoveOk(k[0].Id, new { });
        Assert.Equal([k[1].Id, k[2].Id, k[0].Id], await Order(parent.Id));

        var noBody = await Send(HttpMethod.Post, $"/api/tasks/{k[1].Id}/move");
        Assert.Equal(HttpStatusCode.OK, noBody.StatusCode);
        Assert.Equal([k[2].Id, k[0].Id, k[1].Id], await Order(parent.Id));
    }

    [Fact]
    public async Task Moves_to_the_front_can_be_repeated_without_running_out_of_ranks()
    {
        var (parent, k) = await Family(2);

        // Each move to the front takes a whole gap below the first task, so none needs a renumber.
        for (var i = 0; i < 20; i++)
        {
            await MoveOk(k[i % 2].Id, new { position = "first" });
            Assert.Equal(k[i % 2].Id, (await Order(parent.Id))[0]);
        }
    }

    [Fact]
    public async Task A_move_writes_only_the_moved_task_when_there_is_room()
    {
        var (parent, k) = await Family(4);

        await MoveOk(k[3].Id, new { before = k[1].Id });

        // The others keep both their rank and their version.
        foreach (var other in k.Take(3))
        {
            var now = await GetTask(other.Id);
            Assert.Equal(other.Rank, now.Rank);
            Assert.Equal(other.Version, now.Version);
        }
    }

    [Fact]
    public async Task Moving_in_one_list_leaves_every_other_list_alone()
    {
        var (parentA, a) = await Family(3);
        var (parentB, b) = await Family(3);

        await MoveOk(a[2].Id, new { position = "first" });

        Assert.Equal(Ids(b), await Order(parentB.Id));
        foreach (var task in b)
            Assert.Equal(task.Version, (await GetTask(task.Id)).Version);
    }

    [Fact]
    public async Task Top_level_tasks_can_be_moved_among_themselves()
    {
        var a = await Create(new { title = "top a" });
        var b = await Create(new { title = "top b" });
        var c = await Create(new { title = "top c" });

        await MoveOk(c.Id, new { before = a.Id });

        var list = (await _http.GetFromJsonAsync<TaskListResponse>("/api/tasks?topLevel=true&sort=Rank&limit=500", Json))!.Items;
        Assert.Equal([c.Id, a.Id, b.Id], Ids(list).Where(id => id == a.Id || id == b.Id || id == c.Id));
    }

    // ---- the task it is placed against -----------------------------------------------

    [Fact]
    public async Task A_task_that_is_not_a_sibling_is_a_400_on_that_field()
    {
        var (parent, k) = await Family(2);
        var (_, other) = await Family(1);
        var top = await Create(new { title = "top" });

        foreach (var (field, body) in new (string, object)[]
                 {
                     ("before", new { before = other[0].Id }),   // another parent
                     ("after", new { after = other[0].Id }),
                     ("before", new { before = top.Id }),        // top level, while the task has a parent
                     ("after", new { after = parent.Id }),       // its own parent is not its sibling
                     ("before", new { before = 2000000000 }),    // does not exist
                 })
        {
            var response = await Move(k[0].Id, body);
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            Assert.Contains(await ErrorFields(response), f => string.Equals(f, field, StringComparison.OrdinalIgnoreCase));
        }

        // And the other way round: a top-level task against a subtask.
        Assert.Equal(HttpStatusCode.BadRequest, (await Move(top.Id, new { before = k[0].Id })).StatusCode);

        Assert.Equal(Ids(k), await Order(parent.Id));
        Assert.Equal(k[0].Version, (await GetTask(k[0].Id)).Version);
    }

    [Fact]
    public async Task Moving_a_task_relative_to_itself_is_a_400()
    {
        var (parent, k) = await Family(2);

        foreach (var body in new object[] { new { before = k[0].Id }, new { after = k[0].Id } })
        {
            var response = await Move(k[0].Id, body);
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            Assert.NotEmpty(await ErrorFields(response));
        }

        Assert.Equal(k[0].Version, (await GetTask(k[0].Id)).Version);
        Assert.Equal(Ids(k), await Order(parent.Id));
    }

    [Fact]
    public async Task Exactly_one_of_before_after_or_position_is_allowed()
    {
        var (_, k) = await Family(3);

        foreach (var body in new object[]
                 {
                     new { before = k[1].Id, after = k[2].Id },
                     new { before = k[1].Id, position = "first" },
                     new { after = k[2].Id, position = "last" },
                     new { before = k[1].Id, after = k[2].Id, position = "last" },
                 })
        {
            Assert.Equal(HttpStatusCode.BadRequest, (await Move(k[0].Id, body)).StatusCode);
        }

        // A position that is not first or last never gets as far as the workflow.
        Assert.Equal(HttpStatusCode.BadRequest, (await Move(k[0].Id, new { position = "middle" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Move(k[0].Id, new { position = 1 })).StatusCode);

        Assert.Equal(k[0].Version, (await GetTask(k[0].Id)).Version);
    }

    [Fact]
    public async Task Moving_an_unknown_task_is_a_404()
    {
        Assert.Equal(HttpStatusCode.NotFound, (await Move(2000000000, new { position = "first" })).StatusCode);
    }

    [Fact]
    public async Task A_Done_or_Cancelled_sibling_can_be_the_place_to_move_to()
    {
        var (parent, k) = await Family(3);
        await Send(HttpMethod.Post, $"/api/tasks/{k[0].Id}/complete");
        await Send(HttpMethod.Post, $"/api/tasks/{k[1].Id}/cancel");

        await MoveOk(k[2].Id, new { before = k[0].Id });
        Assert.Equal([k[2].Id, k[0].Id, k[1].Id], await Order(parent.Id));

        await MoveOk(k[2].Id, new { after = k[1].Id });
        Assert.Equal([k[0].Id, k[1].Id, k[2].Id], await Order(parent.Id));
    }

    // ---- already in that place -------------------------------------------------------

    [Fact]
    public async Task Moving_a_task_to_where_it_already_is_is_a_200_that_changes_nothing()
    {
        var (parent, k) = await Family(3);

        foreach (var (id, body) in new (int, object)[]
                 {
                     (k[0].Id, new { position = "first" }),
                     (k[2].Id, new { position = "last" }),
                     (k[2].Id, new { }),
                     (k[0].Id, new { before = k[1].Id }),   // directly before it already
                     (k[1].Id, new { after = k[0].Id }),    // directly after it already
                     (k[1].Id, new { before = k[2].Id }),
                 })
        {
            _api.Clock.Now = _api.Clock.Now.AddMinutes(1);
            var before = await GetTask(id);
            var response = await Move(id, body);

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var after = await Body<TaskResponse>(response);
            Assert.Equal(before.Rank, after.Rank);
            Assert.Equal(before.Version, after.Version);
            Assert.Equal(before.UpdatedAt, after.UpdatedAt);
            Assert.Equal(Quoted(before.Version), response.Headers.ETag?.Tag);
        }

        Assert.Equal(Ids(k), await Order(parent.Id));
    }

    [Fact]
    public async Task A_task_that_is_alone_in_its_list_stays_put()
    {
        var (_, k) = await Family(1);

        var moved = await MoveOk(k[0].Id, new { position = "last" });

        Assert.Equal(k[0].Rank, moved.Rank);
        Assert.Equal(k[0].Version, moved.Version);
    }

    // ---- a move is organisation, not editing -----------------------------------------

    [Fact]
    public async Task A_move_works_on_a_Done_task_keeps_UpdatedAt_and_moves_the_version()
    {
        var (parent, k) = await Family(3);
        var doneResponse = await Send(HttpMethod.Post, $"/api/tasks/{k[0].Id}/complete");
        var done = await Body<TaskResponse>(doneResponse);
        Assert.Equal(StatusType.Done, done.Status);

        // A normal edit is refused, a move is not.
        Assert.Equal(HttpStatusCode.Conflict, (await Send(HttpMethod.Patch, $"/api/tasks/{k[0].Id}", new { title = "x" })).StatusCode);
        _api.Clock.Now = T0.AddDays(7);
        var response = await Move(k[0].Id, new { position = "last" });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await Body<TaskResponse>(response);
        Assert.Equal(StatusType.Done, body.Status);
        Assert.Equal(done.UpdatedAt, body.UpdatedAt);
        Assert.Equal(done.CompletedAt, body.CompletedAt);
        Assert.Equal(done.CompletionCount, body.CompletionCount);
        Assert.NotEqual(done.Version, body.Version);
        Assert.Equal(Quoted(body.Version), response.Headers.ETag?.Tag);
        Assert.Equal(body.Version, (await GetTask(k[0].Id)).Version);
        Assert.Equal([k[1].Id, k[2].Id, k[0].Id], await Order(parent.Id));
    }

    [Fact]
    public async Task A_move_works_on_a_Cancelled_task_and_on_a_subtask_of_a_Done_parent()
    {
        var (parent, k) = await Family(3);
        await Send(HttpMethod.Post, $"/api/tasks/{k[0].Id}/cancel");
        foreach (var kid in k.Skip(1)) await Send(HttpMethod.Post, $"/api/tasks/{kid.Id}/complete");
        Assert.Equal(StatusType.Done, (await Body<TaskResponse>(await Send(HttpMethod.Post, $"/api/tasks/{parent.Id}/complete"))).Status);

        await MoveOk(k[0].Id, new { position = "last" });
        await MoveOk(k[2].Id, new { position = "first" });

        Assert.Equal([k[2].Id, k[1].Id, k[0].Id], await Order(parent.Id));
    }

    [Fact]
    public async Task A_move_changes_nothing_but_the_rank_and_the_version_on_an_open_task_too()
    {
        var group = (await Body<GroupResponse>(await Send(HttpMethod.Post, "/api/groups", new { name = "g" + Guid.NewGuid().ToString("N")[..12] })));
        var parent = await Create(new { title = "parent" });
        var task = await Create(new { title = "t", parentId = parent.Id, tags = new[] { "x" }, groupIds = new[] { group.Id }, priority = 4 });
        var other = await CreateSub(parent.Id);
        _api.Clock.Now = T0.AddDays(1);

        var body = await MoveOk(task.Id, new { after = other.Id });

        Assert.Equal(task.UpdatedAt, body.UpdatedAt);
        Assert.Equal(["x"], body.Tags);
        Assert.Equal([group.Id], body.GroupIds);
        Assert.Equal(4, body.Priority);
        Assert.Equal(StatusType.ToDo, body.Status);
        Assert.Equal(parent.Id, body.ParentId);
        Assert.NotEqual(task.Rank, body.Rank);
        Assert.NotEqual(task.Version, body.Version);
    }

    [Fact]
    public async Task A_move_honours_If_Match()
    {
        var (parent, k) = await Family(3);

        var stale = await Move(k[2].Id, new { position = "first" }, "\"0000000000000001\"");
        Assert.Equal(HttpStatusCode.PreconditionFailed, stale.StatusCode);
        Assert.Equal(Ids(k), await Order(parent.Id));
        Assert.Equal(k[2].Version, (await GetTask(k[2].Id)).Version);

        var fresh = await Move(k[2].Id, new { position = "first" }, Quoted(k[2].Version));
        Assert.Equal(HttpStatusCode.OK, fresh.StatusCode);
        Assert.Equal([k[2].Id, k[0].Id, k[1].Id], await Order(parent.Id));

        // The version moved on, so the ETag just used is stale now, and * matches any.
        Assert.Equal(HttpStatusCode.PreconditionFailed, (await Move(k[2].Id, new { position = "last" }, Quoted(k[2].Version))).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Move(k[2].Id, new { position = "last" }, "*")).StatusCode);
        Assert.Equal(Ids(k), await Order(parent.Id));
    }

    [Fact]
    public async Task A_stale_If_Match_is_a_412_even_when_the_task_is_already_in_that_place()
    {
        var (_, k) = await Family(2);

        var response = await Move(k[0].Id, new { position = "first" }, "\"0000000000000001\"");

        Assert.Equal(HttpStatusCode.PreconditionFailed, response.StatusCode);
    }

    // ---- renumbering -----------------------------------------------------------------

    [Fact]
    public async Task When_two_neighbours_have_no_gap_left_the_whole_list_is_renumbered_in_the_same_save()
    {
        var (parent, k) = await Family(4);
        await SeedRanks((k[0].Id, 10), (k[1].Id, 11), (k[2].Id, 12), (k[3].Id, 13));
        var before = new List<TaskResponse>();
        foreach (var kid in k) before.Add(await GetTask(kid.Id));
        _api.Clock.Now = T0.AddDays(2);

        var moved = await MoveOk(k[3].Id, new { before = k[1].Id }); // between 10 and 11: no room

        var siblings = await Siblings(parent.Id);
        Assert.Equal([k[0].Id, k[3].Id, k[1].Id, k[2].Id], Ids(siblings));
        Assert.Equal([1024L, 2048L, 3072L, 4096L], siblings.Select(s => s.Rank));
        Assert.Equal(2048, moved.Rank);

        // Renumbering writes every task of that list: their versions moved on, and nothing else about them did.
        foreach (var s in siblings)
        {
            var old = before.Single(b => b.Id == s.Id);
            Assert.NotEqual(old.Version, s.Version);
            Assert.Equal(old.UpdatedAt, s.UpdatedAt);
            Assert.Equal(old.Title, s.Title);
        }
    }

    [Fact]
    public async Task Renumbering_only_touches_the_list_that_ran_out_of_room()
    {
        var (_, a) = await Family(3);
        var (parentB, b) = await Family(3);
        await SeedRanks((a[0].Id, 10), (a[1].Id, 11), (a[2].Id, 12));

        await MoveOk(a[2].Id, new { before = a[1].Id });

        foreach (var task in b)
        {
            var now = await GetTask(task.Id);
            Assert.Equal(task.Rank, now.Rank);
            Assert.Equal(task.Version, now.Version);
        }
        Assert.Equal(Ids(b), await Order(parentB.Id));
    }

    [Fact]
    public async Task Equal_ranks_are_ordered_by_id_and_placing_a_task_between_them_renumbers()
    {
        var (parent, k) = await Family(4);
        await SeedRanks((k[0].Id, 5), (k[1].Id, 5), (k[2].Id, 5), (k[3].Id, 9));
        Assert.Equal([k[0].Id, k[1].Id, k[2].Id, k[3].Id], await Order(parent.Id)); // ties by id

        // After the first of three equal ranks: no number fits between two equal ranks.
        await MoveOk(k[3].Id, new { after = k[0].Id });

        var siblings = await Siblings(parent.Id);
        Assert.Equal([k[0].Id, k[3].Id, k[1].Id, k[2].Id], Ids(siblings));
        Assert.Equal([1024L, 2048L, 3072L, 4096L], siblings.Select(s => s.Rank));
    }

    [Fact]
    public async Task Moves_at_the_ends_of_a_list_never_need_a_renumber_whatever_the_ranks_are()
    {
        var (parent, k) = await Family(3);
        await SeedRanks((k[0].Id, 1), (k[1].Id, 2), (k[2].Id, 3));

        await MoveOk(k[2].Id, new { position = "first" });
        await MoveOk(k[0].Id, new { position = "last" });

        Assert.Equal([k[2].Id, k[1].Id, k[0].Id], await Order(parent.Id));
        // k[1] was never written.
        Assert.Equal(2, (await GetTask(k[1].Id)).Rank);
    }

    [Fact]
    public async Task Ranks_can_run_far_into_the_negative_without_trouble()
    {
        var (parent, k) = await Family(2);
        await SeedRanks((k[0].Id, long.MinValue + 10), (k[1].Id, long.MinValue + 20));

        // No room below the first task (less than a gap from the minimum): the list is renumbered.
        await MoveOk(k[1].Id, new { position = "first" });

        var siblings = await Siblings(parent.Id);
        Assert.Equal([k[1].Id, k[0].Id], Ids(siblings));
        Assert.Equal([1024L, 2048L], siblings.Select(s => s.Rank));
    }

    // ---- changing the parent ---------------------------------------------------------

    [Fact]
    public async Task A_task_given_a_new_parent_by_PUT_goes_to_the_end_of_the_new_list()
    {
        var (parentA, a) = await Family(3);
        var (parentB, b) = await Family(2);

        var response = await Send(HttpMethod.Put, $"/api/tasks/{a[0].Id}", new { title = "kid 0", status = "ToDo", parentId = parentB.Id });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var moved = await Body<TaskResponse>(response);
        Assert.Equal(parentB.Id, moved.ParentId);
        Assert.Equal(3072, moved.Rank); // after the two there, which hold 1024 and 2048
        Assert.Equal(Ids(b).Append(a[0].Id), await Order(parentB.Id));
        Assert.Equal([a[1].Id, a[2].Id], await Order(parentA.Id));
    }

    [Fact]
    public async Task A_task_given_a_new_parent_by_PATCH_goes_to_the_end_of_the_new_list_and_top_level_too()
    {
        var (parentA, a) = await Family(2);
        var (parentB, b) = await Family(2);

        var toB = await Send(HttpMethod.Patch, $"/api/tasks/{a[0].Id}", new { parentId = parentB.Id });
        Assert.Equal(HttpStatusCode.OK, toB.StatusCode);
        Assert.Equal(Ids(b).Append(a[0].Id), await Order(parentB.Id));

        // Back to top level: after every top-level task, the parents included.
        var toTop = await Body<TaskResponse>(await Send(HttpMethod.Patch, $"/api/tasks/{a[0].Id}", new { parentId = (int?)null }));
        Assert.Null(toTop.ParentId);
        Assert.True(toTop.Rank > parentA.Rank && toTop.Rank > parentB.Rank);
        Assert.Equal(Ids(b), await Order(parentB.Id));
    }

    [Fact]
    public async Task Editing_a_task_without_changing_its_parent_keeps_its_place()
    {
        var (parent, k) = await Family(3);
        await MoveOk(k[2].Id, new { position = "first" });
        var first = await GetTask(k[2].Id);

        var put = await Body<TaskResponse>(await Send(HttpMethod.Put, $"/api/tasks/{k[2].Id}", new { title = "edited", status = "ToDo", parentId = parent.Id }));
        var patch = await Body<TaskResponse>(await Send(HttpMethod.Patch, $"/api/tasks/{k[2].Id}", new { title = "edited again", priority = 3 }));
        var start = await Body<TaskResponse>(await Send(HttpMethod.Post, $"/api/tasks/{k[2].Id}/start"));

        Assert.Equal(first.Rank, put.Rank);
        Assert.Equal(first.Rank, patch.Rank);
        Assert.Equal(first.Rank, start.Rank);
        Assert.Equal([k[2].Id, k[0].Id, k[1].Id], await Order(parent.Id));
    }

    // ---- sorting ---------------------------------------------------------------------

    [Fact]
    public async Task Sort_by_Rank_with_a_parent_follows_the_manual_order_and_Desc_reverses_it()
    {
        var (parent, k) = await Family(4);
        await MoveOk(k[3].Id, new { position = "first" });
        await MoveOk(k[0].Id, new { after = k[2].Id });
        var expected = new List<int> { k[3].Id, k[1].Id, k[2].Id, k[0].Id };

        Assert.Equal(expected, await Order(parent.Id));

        var desc = (await _http.GetFromJsonAsync<TaskListResponse>($"/api/tasks?parentId={parent.Id}&sort=rank&order=desc", Json))!;
        Assert.Equal(Enumerable.Reverse(expected), Ids(desc.Items));
        Assert.Equal(4, desc.Total);

        // Paged: ties and all, the page boundaries fall in the same order.
        var page = (await _http.GetFromJsonAsync<TaskListResponse>($"/api/tasks?parentId={parent.Id}&sort=Rank&limit=2&offset=1", Json))!;
        Assert.Equal(expected.Skip(1).Take(2), Ids(page.Items));
    }

    [Fact]
    public async Task Sort_by_Rank_with_topLevel_orders_the_top_level_tasks()
    {
        var a = await Create(new { title = "a" });
        var b = await Create(new { title = "b" });
        var c = await Create(new { title = "c" });
        await MoveOk(a.Id, new { position = "last" });
        var mine = new HashSet<int> { a.Id, b.Id, c.Id };

        var asc = (await _http.GetFromJsonAsync<TaskListResponse>("/api/tasks?topLevel=true&sort=Rank&limit=500", Json))!.Items;
        Assert.Equal([b.Id, c.Id, a.Id], Ids(asc).Where(mine.Contains));
        Assert.All(asc, t => Assert.Null(t.ParentId));

        var desc = (await _http.GetFromJsonAsync<TaskListResponse>("/api/tasks?topLevel=true&sort=Rank&order=Desc&limit=500", Json))!.Items;
        Assert.Equal([a.Id, c.Id, b.Id], Ids(desc).Where(mine.Contains));
    }

    [Fact]
    public async Task Sort_by_Rank_without_a_parent_filter_orders_by_rank_across_all_the_lists_then_by_id()
    {
        var (_, a) = await Family(2);
        await Family(2);

        var asc = (await _http.GetFromJsonAsync<TaskListResponse>("/api/tasks?sort=Rank&limit=500", Json))!.Items.ToList();
        Assert.True(asc.Count >= 5);
        for (var i = 1; i < asc.Count; i++)
            Assert.True((asc[i - 1].Rank, asc[i - 1].Id).CompareTo((asc[i].Rank, asc[i].Id)) < 0, "by rank, then id");

        var desc = (await _http.GetFromJsonAsync<TaskListResponse>("/api/tasks?sort=Rank&order=Desc&limit=500", Json))!.Items;
        Assert.Equal(Enumerable.Reverse(Ids(asc)), Ids(desc));
        Assert.Contains(a[0].Id, Ids(asc));
    }

    // ---- racing moves ----------------------------------------------------------------

    private async Task<HttpResponseMessage[]> Race(params Func<Task<HttpResponseMessage>>[] requests)
    {
        _api.SaveGate.Arm(requests.Length);
        return await Task.WhenAll(requests.Select(r => Task.Run(r)));
    }

    [Fact]
    public async Task Simultaneous_moves_of_different_tasks_in_one_list_all_succeed_and_leave_a_whole_list()
    {
        var (parent, k) = await Family(8);

        // (Not the first task: it is already first, so its move saves nothing and would never reach the gate.)
        var moving = k.Skip(1).Take(5).ToList();
        var responses = await Race(moving
            .Select(kid => (Func<Task<HttpResponseMessage>>)(() => Move(kid.Id, new { position = "first" })))
            .ToArray());

        // Each wrote only its own row, so none of them conflicts.
        Assert.All(responses, r => Assert.Equal(HttpStatusCode.OK, r.StatusCode));

        // Every task is still there exactly once, whichever way the ties between them fell.
        var siblings = await Siblings(parent.Id);
        Assert.Equal(Ids(k).Order(), Ids(siblings).Order());
        // The five that moved are in front, and the three that did not are behind them, in their old order.
        Assert.Equal(Ids(moving).Order(), Ids(siblings.Take(5)).Order());
        Assert.Equal([k[0].Id, k[6].Id, k[7].Id], Ids(siblings.Skip(5)));
        for (var i = 1; i < siblings.Count; i++)
            Assert.True((siblings[i - 1].Rank, siblings[i - 1].Id).CompareTo((siblings[i].Rank, siblings[i].Id)) < 0);
    }

    [Fact]
    public async Task Simultaneous_moves_of_one_task_let_one_through_and_the_rest_get_409()
    {
        var (parent, k) = await Family(4);

        var responses = await Race(
            () => Move(k[0].Id, new { position = "last" }),
            () => Move(k[0].Id, new { before = k[2].Id }),
            () => Move(k[0].Id, new { after = k[1].Id }));

        Assert.Single(responses, r => r.StatusCode == HttpStatusCode.OK);
        Assert.Equal(2, responses.Count(r => r.StatusCode == HttpStatusCode.Conflict));
        Assert.Equal(Ids(k).Order(), (await Order(parent.Id)).Order());
    }

    [Fact]
    public async Task Simultaneous_moves_with_the_same_If_Match_let_one_through_and_the_rest_get_412()
    {
        var (_, k) = await Family(4);
        var ifMatch = Quoted(k[0].Version);

        var responses = await Race(
            () => Move(k[0].Id, new { position = "last" }, ifMatch),
            () => Move(k[0].Id, new { before = k[2].Id }, ifMatch));

        Assert.Equal([HttpStatusCode.OK, HttpStatusCode.PreconditionFailed], responses.Select(r => r.StatusCode).Order());
    }

    [Fact]
    public async Task Simultaneous_renumbering_moves_in_one_list_let_one_through_and_leave_a_clean_list()
    {
        var (parent, k) = await Family(6);
        await SeedRanks(k.Select((kid, i) => (kid.Id, 10L + i)).ToArray()); // no gap anywhere

        // Each of the three needs a renumber, which writes (and version-checks) every task in the list.
        var responses = await Race(
            () => Move(k[2].Id, new { after = k[0].Id }),
            () => Move(k[3].Id, new { after = k[0].Id }),
            () => Move(k[4].Id, new { after = k[0].Id }));

        Assert.Equal(1, responses.Count(r => r.StatusCode == HttpStatusCode.OK));
        Assert.Equal(2, responses.Count(r => r.StatusCode == HttpStatusCode.Conflict));
        var winner = (await Body<TaskResponse>(responses.Single(r => r.StatusCode == HttpStatusCode.OK))).Id;

        // The winner's move is the whole outcome: it is right after k[0], the others keep their order,
        // and the list is cleanly numbered, not a mix of two renumberings.
        var siblings = await Siblings(parent.Id);
        var expected = new List<int> { k[0].Id, winner }.Concat(k.Skip(1).Select(x => x.Id).Where(id => id != winner)).ToList();
        Assert.Equal(expected, Ids(siblings));
        Assert.Equal(Enumerable.Range(1, 6).Select(i => i * 1024L), siblings.Select(s => s.Rank));
    }

    [Fact]
    public async Task Simultaneous_new_tasks_in_one_list_all_get_created_and_stay_orderable()
    {
        var parent = await Create(new { title = "parent" });

        var responses = await Race(Enumerable.Range(0, 4)
            .Select(i => (Func<Task<HttpResponseMessage>>)(() => Send(HttpMethod.Post, "/api/tasks", new { title = $"racer {i}", parentId = parent.Id })))
            .ToArray());

        Assert.All(responses, r => Assert.Equal(HttpStatusCode.Created, r.StatusCode));
        var created = new List<int>();
        foreach (var r in responses) created.Add((await Body<TaskResponse>(r)).Id);

        // They may have picked the same rank, which the id breaks: still one list holding all four.
        var siblings = await Siblings(parent.Id);
        Assert.Equal(created.Order(), Ids(siblings).Order());

        // And the list is movable as usual.
        await MoveOk(siblings[3].Id, new { position = "first" });
        Assert.Equal(siblings[3].Id, (await Order(parent.Id))[0]);
    }
}
