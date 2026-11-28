using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TaskTracker.Api.Data;
using TaskTracker.Api.Dtos;
using TaskTracker.Api.Model;

namespace TaskTracker.Tests;

/// <summary>
/// End-to-end tests for blocked-by dependencies: real HTTP requests into the real app and a real
/// SQL Server. The tests share one database, so each tags its tasks with a fresh label and the
/// list filters only look at those.
/// </summary>
public class DependenciesApiTests : IClassFixture<ApiFixture>
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    private static readonly DateTime T0 = new(2026, 11, 24, 9, 0, 0);

    private readonly ApiFixture _api;
    private readonly HttpClient _http;

    public DependenciesApiTests(ApiFixture api)
    {
        _api = api;
        _http = api.CreateClient();
        _api.Clock.Now = T0;
    }

    // ---- helpers -------------------------------------------------------------------

    private static string NewTag() => "d" + Guid.NewGuid().ToString("N")[..12];

    private Task<HttpResponseMessage> Send(HttpMethod method, string url, object? body = null, string? ifMatch = null)
    {
        var request = new HttpRequestMessage(method, url);
        if (body is not null) request.Content = JsonContent.Create(body, options: Json);
        if (ifMatch is not null) request.Headers.TryAddWithoutValidation("If-Match", ifMatch);
        return _http.SendAsync(request);
    }

    private static async Task<T> Body<T>(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<T>(Json))!;

    private async Task<TaskResponse> Create(object body)
    {
        var response = await Send(HttpMethod.Post, "/api/tasks", body);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return await Body<TaskResponse>(response);
    }

    private async Task<TaskResponse> Create(string title = "t", int[]? blockedBy = null, string? tag = null, int? parentId = null)
    {
        var body = new Dictionary<string, object?> { ["title"] = title };
        if (blockedBy is not null) body["blockedBy"] = blockedBy;
        if (tag is not null) body["tags"] = new[] { tag };
        if (parentId is not null) body["parentId"] = parentId;
        return await Create(body);
    }

    private async Task<TaskResponse> Get(int id) =>
        (await _http.GetFromJsonAsync<TaskResponse>($"/api/tasks/{id}", Json))!;

    private Task<HttpResponseMessage> SetBlockedBy(int id, int[] blockedBy, string? ifMatch = null) =>
        Send(HttpMethod.Put, $"/api/tasks/{id}/blocked-by", new { blockedBy }, ifMatch);

    private async Task<TaskResponse> SetBlockedByOk(int id, params int[] blockedBy)
    {
        var response = await SetBlockedBy(id, blockedBy);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await Body<TaskResponse>(response);
    }

    private Task<HttpResponseMessage> Post(int id, string action, object? body = null, string? ifMatch = null) =>
        Send(HttpMethod.Post, $"/api/tasks/{id}/{action}", body, ifMatch);

    private async Task Ok(Task<HttpResponseMessage> request) => Assert.Equal(HttpStatusCode.OK, (await request).StatusCode);

    private async Task<TaskResponse> Done(int id)
    {
        var response = await Post(id, "complete");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await Body<TaskResponse>(response);
    }

    private async Task<TaskListResponse> ListPage(string query) =>
        (await _http.GetFromJsonAsync<TaskListResponse>($"/api/tasks?{query}", Json))!;

    private static async Task<ProblemDetails> Problem(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<ProblemDetails>())!;

    private static async Task<string[]> Errors(HttpResponseMessage response, string field) =>
        (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errors").GetProperty(field)
            .EnumerateArray().Select(e => e.GetString()!).ToArray();

    private static string Quoted(string version) => $"\"{version}\"";

    // A 400 whose only error is on BlockedBy; returns its messages.
    private static async Task<string[]> BlockedByError(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        return await Errors(response, "BlockedBy");
    }

    // ---- a loop already in the data, and which 409 wins ------------------------------

    [Fact]
    public async Task Tasks_in_a_loop_left_by_a_race_can_still_be_cancelled_and_edited()
    {
        var a = await Create("a");
        var b = await Create("b", blockedBy: [a.Id]);
        // What two racing requests can leave behind: a also blocked by b.
        using (var scope = _api.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<TaskDbContext>();
            await db.Database.ExecuteSqlInterpolatedAsync(
                $"INSERT INTO dbo.TaskDependencies (TaskId, BlockedById) VALUES ({a.Id}, {b.Id})");
        }

        var patched = await Send(HttpMethod.Patch, $"/api/tasks/{a.Id}", new { title = "a renamed" });
        Assert.Equal(HttpStatusCode.OK, patched.StatusCode);
        await Ok(Post(a.Id, "wait"));
        await Ok(Post(a.Id, "cancel"));
        await Ok(Post(a.Id, "reopen"));

        // Editing the list breaks the loop.
        Assert.Empty((await SetBlockedByOk(a.Id)).BlockedBy);
    }

    [Fact]
    public async Task A_Cancelled_blocked_task_set_to_InProgress_is_refused_by_the_status_table_first()
    {
        var blocker = await Create("blocker");
        var task = await Create("t", blockedBy: [blocker.Id]);
        await Ok(Post(task.Id, "cancel"));

        var response = await Send(HttpMethod.Patch, $"/api/tasks/{task.Id}", new { status = "InProgress" });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("Task cannot be started", (await Problem(response)).Title);
    }

    // ---- setting the list ----------------------------------------------------------

    [Fact]
    public async Task A_task_can_be_created_blocked_and_the_list_comes_back_sorted_and_merged()
    {
        var a = await Create("a");
        var b = await Create("b");

        var task = await Create("c", blockedBy: [b.Id, a.Id, b.Id]);

        Assert.Equal([a.Id, b.Id], task.BlockedBy);
        Assert.True(task.Blocked);
        Assert.Empty(task.Blocking);
        Assert.Equal([a.Id, b.Id], (await Get(task.Id)).BlockedBy);
    }

    [Fact]
    public async Task A_task_without_blockers_is_not_blocked_and_blocks_nothing()
    {
        var task = await Create("lonely");

        Assert.Empty(task.BlockedBy);
        Assert.False(task.Blocked);
        Assert.Empty(task.Blocking);
    }

    [Fact]
    public async Task The_other_side_lists_what_a_task_blocks()
    {
        var blocker = await Create("blocker");
        var x = await Create("x", blockedBy: [blocker.Id]);
        var y = await Create("y", blockedBy: [blocker.Id]);

        var seen = await Get(blocker.Id);

        Assert.Equal([x.Id, y.Id], seen.Blocking);
        Assert.False(seen.Blocked);
        Assert.Empty(seen.BlockedBy);
    }

    [Fact]
    public async Task A_blocker_can_be_a_sibling_an_unrelated_task_or_a_Done_one()
    {
        var parent = await Create("parent");
        var sibling = await Create("sibling", parentId: parent.Id);
        var unrelated = await Create("unrelated");
        var finished = await Create("finished");
        await Done(finished.Id);

        var task = await Create("c", blockedBy: [sibling.Id, unrelated.Id, finished.Id], parentId: parent.Id);

        Assert.Equal(new[] { sibling.Id, unrelated.Id, finished.Id }.Order(), task.BlockedBy);
    }

    [Fact]
    public async Task A_put_replaces_the_list_and_leaving_it_out_clears_it()
    {
        var a = await Create("a");
        var b = await Create("b");
        var task = await Create("t", blockedBy: [a.Id]);

        var replaced = await Send(HttpMethod.Put, $"/api/tasks/{task.Id}", new { title = "t", status = "ToDo", blockedBy = new[] { b.Id } });
        Assert.Equal([b.Id], (await Body<TaskResponse>(replaced)).BlockedBy);
        Assert.Empty((await Get(a.Id)).Blocking);
        Assert.Equal([task.Id], (await Get(b.Id)).Blocking);

        var cleared = await Send(HttpMethod.Put, $"/api/tasks/{task.Id}", new { title = "t", status = "ToDo" });
        var after = await Body<TaskResponse>(cleared);
        Assert.Empty(after.BlockedBy);
        Assert.False(after.Blocked);
    }

    [Fact]
    public async Task A_patch_replaces_the_list_keeps_it_when_left_out_and_clears_it_with_null_or_empty()
    {
        var a = await Create("a");
        var b = await Create("b");
        var task = await Create("t", blockedBy: [a.Id]);

        Assert.Equal([a.Id], (await Body<TaskResponse>(await Send(HttpMethod.Patch, $"/api/tasks/{task.Id}", new { priority = 3 }))).BlockedBy);
        Assert.Equal([b.Id], (await Body<TaskResponse>(await Send(HttpMethod.Patch, $"/api/tasks/{task.Id}", new { blockedBy = new[] { b.Id } }))).BlockedBy);
        Assert.Empty((await Body<TaskResponse>(await Send(HttpMethod.Patch, $"/api/tasks/{task.Id}", new { blockedBy = Array.Empty<int>() }))).BlockedBy);

        await Send(HttpMethod.Patch, $"/api/tasks/{task.Id}", new { blockedBy = new[] { a.Id } });
        var nulled = await Send(HttpMethod.Patch, $"/api/tasks/{task.Id}", new { blockedBy = (int[]?)null });
        Assert.Empty((await Body<TaskResponse>(nulled)).BlockedBy);
    }

    [Fact]
    public async Task The_endpoint_sets_replaces_and_clears_the_list()
    {
        var a = await Create("a");
        var b = await Create("b");
        var task = await Create("t");

        Assert.Equal([a.Id, b.Id], (await SetBlockedByOk(task.Id, b.Id, a.Id, a.Id)).BlockedBy);
        Assert.Equal([b.Id], (await SetBlockedByOk(task.Id, b.Id)).BlockedBy);
        Assert.Empty((await SetBlockedByOk(task.Id)).BlockedBy);
        Assert.Empty((await Get(a.Id)).Blocking);
    }

    [Fact]
    public async Task The_endpoint_for_an_unknown_task_is_404()
    {
        Assert.Equal(HttpStatusCode.NotFound, (await SetBlockedBy(int.MaxValue, [])).StatusCode);
    }

    // ---- validation ----------------------------------------------------------------

    [Fact]
    public async Task An_unknown_blocker_is_a_400_on_BlockedBy_everywhere_the_list_is_set()
    {
        var task = await Create("t");
        var missing = 2_000_000_000;

        var create = await Send(HttpMethod.Post, "/api/tasks", new { title = "x", blockedBy = new[] { missing } });
        Assert.Equal([$"Task {missing} does not exist."], await BlockedByError(create));

        var put = await Send(HttpMethod.Put, $"/api/tasks/{task.Id}", new { title = "t", status = "ToDo", blockedBy = new[] { missing } });
        Assert.Equal([$"Task {missing} does not exist."], await BlockedByError(put));

        var patch = await Send(HttpMethod.Patch, $"/api/tasks/{task.Id}", new { blockedBy = new[] { missing } });
        Assert.Equal([$"Task {missing} does not exist."], await BlockedByError(patch));

        var endpoint = await SetBlockedBy(task.Id, [missing]);
        Assert.Equal([$"Task {missing} does not exist."], await BlockedByError(endpoint));

        Assert.Empty((await Get(task.Id)).BlockedBy);
    }

    [Fact]
    public async Task A_task_cannot_block_itself()
    {
        var task = await Create("t");

        Assert.Equal(["A task cannot be blocked by itself."], await BlockedByError(await SetBlockedBy(task.Id, [task.Id])));
        Assert.Equal(["A task cannot be blocked by itself."], await BlockedByError(
            await Send(HttpMethod.Patch, $"/api/tasks/{task.Id}", new { blockedBy = new[] { task.Id } })));
    }

    [Fact]
    public async Task A_direct_loop_is_refused()
    {
        var a = await Create("a");
        var b = await Create("b", blockedBy: [a.Id]);

        // a would wait for b, which waits for a.
        var messages = await BlockedByError(await SetBlockedBy(a.Id, [b.Id]));

        Assert.Equal([$"Task {b.Id} is blocked by this task (directly or through other tasks), so it can't also block it: that would be a loop."], messages);
        Assert.Empty((await Get(a.Id)).BlockedBy);
    }

    [Fact]
    public async Task A_loop_through_a_longer_chain_is_refused_whichever_way_it_is_set()
    {
        // c waits for b, b waits for a: so a waiting for c would be a loop of three.
        var a = await Create("a");
        var b = await Create("b", blockedBy: [a.Id]);
        var c = await Create("c", blockedBy: [b.Id]);

        await BlockedByError(await SetBlockedBy(a.Id, [c.Id]));
        await BlockedByError(await Send(HttpMethod.Patch, $"/api/tasks/{a.Id}", new { blockedBy = new[] { c.Id } }));
        await BlockedByError(await Send(HttpMethod.Put, $"/api/tasks/{a.Id}", new { title = "a", status = "ToDo", blockedBy = new[] { c.Id } }));

        // Not a loop: the same tasks, but nothing waits on a.
        Assert.Equal([a.Id, b.Id], (await SetBlockedByOk(c.Id, a.Id, b.Id)).BlockedBy);
        Assert.Empty((await Get(a.Id)).BlockedBy);
    }

    [Fact]
    public async Task A_diamond_is_not_a_loop()
    {
        var root = await Create("root");
        var left = await Create("left", blockedBy: [root.Id]);
        var right = await Create("right", blockedBy: [root.Id]);

        var bottom = await Create("bottom", blockedBy: [left.Id, right.Id, root.Id]);

        Assert.Equal(new[] { root.Id, left.Id, right.Id }.Order(), bottom.BlockedBy);
    }

    [Fact]
    public async Task More_than_20_blockers_is_a_400_but_20_distinct_ones_and_repeats_are_fine()
    {
        var blockers = new List<int>();
        for (var i = 0; i < 21; i++) blockers.Add((await Create($"b{i}")).Id);
        var task = await Create("t");

        var tooMany = await SetBlockedBy(task.Id, [.. blockers]);
        Assert.Equal(["A task can be blocked by at most 20 tasks."], await BlockedByError(tooMany));

        // Repeats merge first, so this is 20 distinct ids.
        var ok = await SetBlockedByOk(task.Id, [.. blockers.Take(20), .. blockers.Take(5)]);
        Assert.Equal(20, ok.BlockedBy.Count);

        var create = await Send(HttpMethod.Post, "/api/tasks", new { title = "x", blockedBy = blockers });
        Assert.Equal(["A task can be blocked by at most 20 tasks."], await BlockedByError(create));
    }

    // ---- blocked is computed -------------------------------------------------------

    [Fact]
    public async Task Blocked_follows_the_blockers_status()
    {
        var blocker = await Create("blocker");
        var task = await Create("t", blockedBy: [blocker.Id]);
        Assert.True((await Get(task.Id)).Blocked);

        await Done(blocker.Id);
        Assert.False((await Get(task.Id)).Blocked);

        // Reopening the blocker blocks the task again: nothing about it was stored.
        await Ok(Post(blocker.Id, "reopen"));
        Assert.True((await Get(task.Id)).Blocked);

        await Ok(Post(blocker.Id, "cancel"));
        Assert.False((await Get(task.Id)).Blocked);
    }

    [Theory]
    [InlineData("Backlog")]
    [InlineData("ToDo")]
    [InlineData("InProgress")]
    [InlineData("Waiting")]
    [InlineData("InReview")]
    public async Task An_open_blocker_in_any_open_status_blocks(string status)
    {
        var blocker = await Create("blocker");
        await Send(HttpMethod.Patch, $"/api/tasks/{blocker.Id}", new { status });
        var task = await Create("t", blockedBy: [blocker.Id]);

        Assert.True((await Get(task.Id)).Blocked);
    }

    [Fact]
    public async Task One_open_blocker_among_closed_ones_is_enough()
    {
        var done = await Create("done");
        await Done(done.Id);
        var cancelled = await Create("cancelled");
        await Ok(Post(cancelled.Id, "cancel"));
        var open = await Create("open");

        var task = await Create("t", blockedBy: [done.Id, cancelled.Id]);
        Assert.False(task.Blocked);

        Assert.True((await SetBlockedByOk(task.Id, done.Id, cancelled.Id, open.Id)).Blocked);
    }

    // ---- status rules --------------------------------------------------------------

    [Fact]
    public async Task Start_and_complete_are_a_409_while_blocked_and_name_the_open_blockers()
    {
        var done = await Create("done");
        await Done(done.Id);
        var open1 = await Create("open1");
        var open2 = await Create("open2");
        var task = await Create("t", blockedBy: [open2.Id, done.Id, open1.Id]);

        foreach (var action in new[] { "start", "complete" })
        {
            var response = await Post(task.Id, action);
            Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
            var problem = await Problem(response);
            Assert.Equal("Task is blocked", problem.Title);
            var named = Regex.Match(problem.Detail!, @"tasks: ([\d, ]+)\.").Groups[1].Value.Split(", ").Select(int.Parse);
            Assert.Equal([open1.Id, open2.Id], named);
        }

        var unchanged = await Get(task.Id);
        Assert.Equal(StatusType.ToDo, unchanged.Status);
        Assert.Equal(task.Version, unchanged.Version);
    }

    [Fact]
    public async Task Start_and_complete_work_once_the_blocker_is_done_or_cancelled()
    {
        var first = await Create("first");
        var second = await Create("second");
        var started = await Create("started", blockedBy: [first.Id]);
        var finished = await Create("finished", blockedBy: [second.Id]);

        await Done(first.Id);
        await Ok(Post(second.Id, "cancel"));

        Assert.Equal(StatusType.InProgress, (await Body<TaskResponse>(await Post(started.Id, "start"))).Status);
        var completed = await Body<TaskResponse>(await Post(finished.Id, "complete"));
        Assert.Equal(StatusType.Done, completed.Status);
        Assert.False(completed.Blocked);
    }

    [Fact]
    public async Task Complete_is_blocked_from_every_open_status()
    {
        var blocker = await Create("blocker");
        foreach (var status in new[] { "Backlog", "ToDo", "InProgress", "Waiting", "InReview" })
        {
            var task = await Create("t", blockedBy: [blocker.Id]);
            if (status != "ToDo")
            {
                // Put it there first, with no blocker in the way, then block it.
                await SetBlockedByOk(task.Id);
                Assert.Equal(HttpStatusCode.OK, (await Send(HttpMethod.Patch, $"/api/tasks/{task.Id}", new { status })).StatusCode);
                await SetBlockedByOk(task.Id, blocker.Id);
            }

            Assert.Equal(HttpStatusCode.Conflict, (await Post(task.Id, "complete")).StatusCode);
        }
    }

    [Fact]
    public async Task Skip_is_not_blocked()
    {
        var blocker = await Create("blocker");
        var task = await Create(new
        {
            title = "weekly",
            recurrence = "FREQ=WEEKLY;BYDAY=MO",
            dueDate = "2026-11-30T09:00:00",
            blockedBy = new[] { blocker.Id },
        });

        var skipped = await Post(task.Id, "skip");

        Assert.Equal(HttpStatusCode.OK, skipped.StatusCode);
        Assert.Equal(DateTime.Parse("2026-12-07T09:00:00"), (await Body<TaskResponse>(skipped)).DueDate);
    }

    [Fact]
    public async Task Wait_review_cancel_and_reopen_are_not_blocked()
    {
        var blocker = await Create("blocker");
        var task = await Create("t", blockedBy: [blocker.Id]);

        Assert.Equal(StatusType.Waiting, (await Body<TaskResponse>(await Post(task.Id, "wait", new { waitingOn = "Sam" }))).Status);
        Assert.Equal(StatusType.InReview, (await Body<TaskResponse>(await Post(task.Id, "review"))).Status);
        Assert.Equal(StatusType.Cancelled, (await Body<TaskResponse>(await Post(task.Id, "cancel"))).Status);

        // Reopening puts it back to ToDo, not to work in progress.
        var reopened = await Body<TaskResponse>(await Post(task.Id, "reopen"));
        Assert.Equal(StatusType.ToDo, reopened.Status);
        Assert.True(reopened.Blocked);
    }

    [Fact]
    public async Task Starting_through_a_put_or_patch_is_a_409_while_blocked()
    {
        var blocker = await Create("blocker");
        var task = await Create("t", blockedBy: [blocker.Id]);

        var put = await Send(HttpMethod.Put, $"/api/tasks/{task.Id}", new { title = "t", status = "InProgress", blockedBy = new[] { blocker.Id } });
        Assert.Equal(HttpStatusCode.Conflict, put.StatusCode);
        Assert.Equal("Task is blocked", (await Problem(put)).Title);

        var patch = await Send(HttpMethod.Patch, $"/api/tasks/{task.Id}", new { status = "InProgress" });
        Assert.Equal(HttpStatusCode.Conflict, patch.StatusCode);
        Assert.Equal("Task is blocked", (await Problem(patch)).Title);

        Assert.Equal(StatusType.ToDo, (await Get(task.Id)).Status);
    }

    [Fact]
    public async Task A_put_or_patch_that_removes_the_blocker_in_the_same_request_may_start_the_task()
    {
        var blocker = await Create("blocker");
        var a = await Create("a", blockedBy: [blocker.Id]);
        var b = await Create("b", blockedBy: [blocker.Id]);

        var put = await Send(HttpMethod.Put, $"/api/tasks/{a.Id}", new { title = "a", status = "InProgress" });
        var patch = await Send(HttpMethod.Patch, $"/api/tasks/{b.Id}", new { status = "InProgress", blockedBy = Array.Empty<int>() });

        Assert.Equal(HttpStatusCode.OK, put.StatusCode);
        Assert.Equal(HttpStatusCode.OK, patch.StatusCode);
    }

    [Fact]
    public async Task Editing_a_task_that_is_already_InProgress_is_not_blocked_when_a_blocker_comes_back()
    {
        var blocker = await Create("blocker");
        await Done(blocker.Id);
        var task = await Create("t", blockedBy: [blocker.Id]);
        await Post(task.Id, "start");
        await Ok(Post(blocker.Id, "reopen"));
        Assert.True((await Get(task.Id)).Blocked);

        // It is not moved into InProgress, only edited: start answers "already there" too.
        var edit = await Send(HttpMethod.Patch, $"/api/tasks/{task.Id}", new { priority = 4 });
        var again = await Post(task.Id, "start");

        Assert.Equal(HttpStatusCode.OK, edit.StatusCode);
        Assert.Equal(HttpStatusCode.OK, again.StatusCode);
    }

    [Fact]
    public async Task A_task_that_blocks_others_can_still_be_started_and_completed()
    {
        var blocker = await Create("blocker");
        var task = await Create("t", blockedBy: [blocker.Id]);

        await Ok(Post(blocker.Id, "start"));
        await Ok(Post(blocker.Id, "complete"));

        Assert.False((await Get(task.Id)).Blocked);
    }

    // ---- Done tasks ----------------------------------------------------------------

    [Fact]
    public async Task The_endpoint_works_on_a_Done_task_and_only_moves_the_version()
    {
        var blocker = await Create("blocker");
        var task = await Create("t");
        var finished = await Done(task.Id);
        _api.Clock.Now = T0.AddHours(3);

        var response = await SetBlockedBy(task.Id, [blocker.Id]);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var changed = await Body<TaskResponse>(response);
        Assert.Equal([blocker.Id], changed.BlockedBy);
        Assert.Equal(StatusType.Done, changed.Status);
        Assert.Equal(finished.UpdatedAt, changed.UpdatedAt);
        Assert.Equal(finished.CompletedAt, changed.CompletedAt);
        Assert.NotEqual(finished.Version, changed.Version);
        Assert.Equal(Quoted(changed.Version), response.Headers.ETag!.Tag);

        // A normal edit of the same Done task is still locked.
        Assert.Equal(HttpStatusCode.Conflict, (await Send(HttpMethod.Patch, $"/api/tasks/{task.Id}", new { blockedBy = Array.Empty<int>() })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await Send(HttpMethod.Put, $"/api/tasks/{task.Id}", new { title = "t", status = "ToDo" })).StatusCode);

        // Clearing it works the same way.
        var cleared = await SetBlockedByOk(task.Id);
        Assert.Empty(cleared.BlockedBy);
        Assert.Equal(finished.UpdatedAt, cleared.UpdatedAt);
    }

    [Fact]
    public async Task A_Done_task_may_be_a_blocker_and_a_blocked_task_that_is_Done_reports_blocked_once_its_blocker_reopens()
    {
        var blocker = await Create("blocker");
        await Done(blocker.Id);
        var task = await Create("t", blockedBy: [blocker.Id]);
        await Done(task.Id);

        await Ok(Post(blocker.Id, "reopen"));

        // Reopening the blocker is allowed: the dependent's Done is history. blocked is just the blockers' state.
        var seen = await Get(task.Id);
        Assert.Equal(StatusType.Done, seen.Status);
        Assert.True(seen.Blocked);
    }

    // ---- If-Match ------------------------------------------------------------------

    [Fact]
    public async Task The_endpoint_honours_If_Match()
    {
        var blocker = await Create("blocker");
        var task = await Create("t");

        var stale = await SetBlockedBy(task.Id, [blocker.Id], ifMatch: Quoted("0000000000000001"));
        Assert.Equal(HttpStatusCode.PreconditionFailed, stale.StatusCode);
        Assert.Equal("Task has changed", (await Problem(stale)).Title);
        Assert.Empty((await Get(task.Id)).BlockedBy);

        var fresh = await SetBlockedBy(task.Id, [blocker.Id], ifMatch: Quoted(task.Version));
        Assert.Equal(HttpStatusCode.OK, fresh.StatusCode);
        var changed = await Body<TaskResponse>(fresh);

        // The version moved, so the old ETag is stale now.
        Assert.Equal(HttpStatusCode.PreconditionFailed, (await SetBlockedBy(task.Id, [], ifMatch: Quoted(task.Version))).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await SetBlockedBy(task.Id, [], ifMatch: "*")).StatusCode);
        Assert.NotEqual(changed.Version, (await Get(task.Id)).Version);
    }

    [Fact]
    public async Task Adding_a_blocker_moves_the_blocked_tasks_version_but_not_the_blockers()
    {
        var blocker = await Create("blocker");
        var task = await Create("t");

        await SetBlockedByOk(task.Id, blocker.Id);

        Assert.NotEqual(task.Version, (await Get(task.Id)).Version);
        Assert.Equal(blocker.Version, (await Get(blocker.Id)).Version);
    }

    // ---- delete --------------------------------------------------------------------

    [Fact]
    public async Task Deleting_a_blocker_is_allowed_and_unblocks_the_tasks_it_blocked()
    {
        var blocker = await Create("blocker");
        var x = await Create("x", blockedBy: [blocker.Id]);
        var y = await Create("y", blockedBy: [blocker.Id]);
        Assert.True(x.Blocked);

        var delete = await Send(HttpMethod.Delete, $"/api/tasks/{blocker.Id}");

        Assert.Equal(HttpStatusCode.NoContent, delete.StatusCode);
        foreach (var id in new[] { x.Id, y.Id })
        {
            var seen = await Get(id);
            Assert.Empty(seen.BlockedBy);
            Assert.False(seen.Blocked);
        }
        // Their rows were not written, so a version they held stays valid.
        Assert.Equal(x.Version, (await Get(x.Id)).Version);
        Assert.Equal(HttpStatusCode.OK, (await Post(x.Id, "start")).StatusCode);
    }

    [Fact]
    public async Task Deleting_a_blocked_task_removes_its_rows_and_the_blockers_stop_listing_it()
    {
        var blocker = await Create("blocker");
        var task = await Create("t", blockedBy: [blocker.Id]);
        Assert.Equal([task.Id], (await Get(blocker.Id)).Blocking);

        Assert.Equal(HttpStatusCode.NoContent, (await Send(HttpMethod.Delete, $"/api/tasks/{task.Id}")).StatusCode);

        Assert.Empty((await Get(blocker.Id)).Blocking);
        Assert.Equal(HttpStatusCode.NoContent, (await Send(HttpMethod.Delete, $"/api/tasks/{blocker.Id}")).StatusCode);
    }

    [Fact]
    public async Task Deleting_a_task_in_the_middle_of_a_chain_removes_both_directions_in_one_go()
    {
        var a = await Create("a");
        var b = await Create("b", blockedBy: [a.Id]);
        var c = await Create("c", blockedBy: [b.Id]);

        Assert.Equal(HttpStatusCode.NoContent, (await Send(HttpMethod.Delete, $"/api/tasks/{b.Id}")).StatusCode);

        Assert.Empty((await Get(a.Id)).Blocking);
        Assert.Empty((await Get(c.Id)).BlockedBy);
        Assert.False((await Get(c.Id)).Blocked);
    }

    [Fact]
    public async Task A_task_that_others_link_to_still_cannot_be_deleted_but_being_a_blocker_is_no_obstacle()
    {
        var target = await Create("target");
        await Create(new { title = "follow-up", linkedTaskId = target.Id });
        var blocked = await Create("blocked", blockedBy: [target.Id]);

        var refused = await Send(HttpMethod.Delete, $"/api/tasks/{target.Id}");

        Assert.Equal(HttpStatusCode.Conflict, refused.StatusCode);
        Assert.Equal("Task is linked from other tasks", (await Problem(refused)).Title);
        Assert.Equal([target.Id], (await Get(blocked.Id)).BlockedBy);
    }

    // ---- filter and list -----------------------------------------------------------

    [Fact]
    public async Task The_blocked_filter_uses_the_same_open_definition()
    {
        var tag = NewTag();
        var open = await Create("open", tag: tag);
        var done = await Create("done", tag: tag);
        await Done(done.Id);
        var cancelled = await Create("cancelled", tag: tag);
        await Ok(Post(cancelled.Id, "cancel"));

        var blocked = await Create("blocked", [open.Id], tag);
        var mixed = await Create("mixed", [open.Id, done.Id, cancelled.Id], tag);
        var freed = await Create("freed", [done.Id, cancelled.Id], tag);
        var free = await Create("free", tag: tag);

        var blockedIds = (await ListPage($"tag={tag}&blocked=true")).Items.Select(t => t.Id).Order();
        var notBlockedIds = (await ListPage($"tag={tag}&blocked=false")).Items.Select(t => t.Id).Order();
        var all = (await ListPage($"tag={tag}")).Items.Count;

        Assert.Equal(new[] { blocked.Id, mixed.Id }.Order(), blockedIds);
        Assert.Equal(new[] { open.Id, done.Id, cancelled.Id, freed.Id, free.Id }.Order(), notBlockedIds);
        Assert.Equal(7, all);
        Assert.Equal(2, (await ListPage($"tag={tag}&blocked=true")).Total);

        // It combines with the other filters.
        Assert.Equal([blocked.Id], (await ListPage($"tag={tag}&blocked=true&search=blocked&searchIn=Title")).Items.Select(t => t.Id));

        // The blocker finishing moves tasks across the filter.
        await Done(open.Id);
        Assert.Empty((await ListPage($"tag={tag}&blocked=true")).Items);
    }

    [Fact]
    public async Task The_list_carries_blockedBy_blocked_and_blocking_for_each_task()
    {
        var tag = NewTag();
        var blocker = await Create("blocker", tag: tag);
        var blocked = await Create("blocked", [blocker.Id], tag);

        var items = (await ListPage($"tag={tag}")).Items.ToDictionary(t => t.Id);

        Assert.Equal([blocker.Id], items[blocked.Id].BlockedBy);
        Assert.True(items[blocked.Id].Blocked);
        Assert.Equal([blocked.Id], items[blocker.Id].Blocking);
        Assert.False(items[blocker.Id].Blocked);
    }

    [Fact]
    public async Task Listing_does_not_query_once_per_task()
    {
        async Task<int> CommandsForList(string tag)
        {
            var before = _api.Commands.Count;
            await ListPage($"tag={tag}");
            return _api.Commands.Count - before;
        }

        var tag = NewTag();
        var root = await Create("root", tag: tag);
        await Create("one", [root.Id], tag);
        var withFew = await CommandsForList(tag);

        var previous = root;
        for (var i = 0; i < 30; i++)
            previous = await Create($"t{i}", [root.Id, previous.Id], tag);
        var withMany = await CommandsForList(tag);

        Assert.True(withFew >= 3, "The command counter is not seeing the app's queries.");
        Assert.Equal(withFew, withMany);
        Assert.True(withMany <= 6, $"GET /api/tasks sent {withMany} SQL commands.");

        // The same goes for the blocked filter.
        var before = _api.Commands.Count;
        await ListPage($"tag={tag}&blocked=true");
        Assert.True(_api.Commands.Count - before <= 6);
    }

    // ---- races ---------------------------------------------------------------------

    [Fact]
    public async Task A_task_deleted_while_it_is_being_made_a_blocker_never_leaves_a_dangling_row_or_a_500()
    {
        for (var round = 0; round < 3; round++)
        {
            var doomed = await Create("doomed");
            var waiting = await Create("waiting");

            // Both pass their checks, then race to save: the delete reads no rows for the task yet, while
            // the other request is about to add one.
            _api.SaveGate.Arm(2);
            var responses = await Task.WhenAll(
                Task.Run(() => SetBlockedBy(waiting.Id, [doomed.Id])),
                Task.Run(() => Send(HttpMethod.Delete, $"/api/tasks/{doomed.Id}")));
            var (set, delete) = (responses[0], responses[1]);

            Assert.All(responses, r => Assert.True((int)r.StatusCode < 500, $"{r.StatusCode}"));
            Assert.False(set.IsSuccessStatusCode && delete.IsSuccessStatusCode, "Both succeeded: the blocker would be gone with a row still naming it.");

            var seen = await Get(waiting.Id);
            if (set.IsSuccessStatusCode)
            {
                Assert.Equal([doomed.Id], seen.BlockedBy);
                Assert.Equal(HttpStatusCode.OK, (await _http.GetAsync($"/api/tasks/{doomed.Id}")).StatusCode);
            }
            else
            {
                // The delete won: the loser is told why (the blocker no longer exists, or the generic retry-me
                // conflict if it lost a deadlock instead). Nothing was saved for it.
                Assert.Empty(seen.BlockedBy);
                Assert.Contains(set.StatusCode, new[] { HttpStatusCode.BadRequest, HttpStatusCode.Conflict });
            }
        }
    }

    // ---- reopen checks every ancestor ----------------------------------------------

    [Fact]
    public async Task Reopening_a_Done_task_is_refused_while_any_ancestor_is_Done_even_through_a_Cancelled_parent()
    {
        var grandparent = await Create("grandparent");
        var parent = await Create("parent", parentId: grandparent.Id);
        var child = await Create("child", parentId: parent.Id);
        var other = await Create("other", parentId: parent.Id);
        await Done(child.Id);
        await Ok(Post(other.Id, "cancel"));
        await Ok(Post(parent.Id, "cancel"));
        await Done(grandparent.Id);

        var refused = await Post(child.Id, "reopen");

        Assert.Equal(HttpStatusCode.Conflict, refused.StatusCode);
        var problem = await Problem(refused);
        Assert.Equal("Task cannot be reopened", problem.Title);
        Assert.Contains($"Task {grandparent.Id}", problem.Detail);
        Assert.Equal(StatusType.Done, (await Get(child.Id)).Status);

        // The same for a Cancelled task under a Cancelled one under a Done one.
        Assert.Equal(HttpStatusCode.Conflict, (await Post(other.Id, "reopen")).StatusCode);

        // Reopen from the top down and it works.
        await Ok(Post(grandparent.Id, "reopen"));
        await Ok(Post(child.Id, "reopen"));
        Assert.Equal(StatusType.ToDo, (await Get(child.Id)).Status);
    }
}
