using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TaskTracker.Api.Data;
using TaskTracker.Api.Dtos;
using TaskTracker.Api.Model;

namespace TaskTracker.Tests;

/// <summary>
/// POST /api/tasks/bulk/complete: real HTTP requests into the real app and a real SQL Server. Completing
/// several tasks is all or nothing, and each task gets exactly what a single complete would give it.
/// </summary>
public class BulkCompleteApiTests : IClassFixture<ApiFixture>
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    private static readonly DateTime T0 = new(2026, 11, 24, 9, 0, 0);

    private const string Refused = "Some tasks cannot be completed";

    private readonly ApiFixture _api;
    private readonly HttpClient _http;

    public BulkCompleteApiTests(ApiFixture api)
    {
        _api = api;
        _http = api.CreateClient();
        _api.Clock.Now = T0;
    }

    // ---- helpers -------------------------------------------------------------------

    private Task<HttpResponseMessage> Send(HttpMethod method, string url, object? body = null)
    {
        var request = new HttpRequestMessage(method, url);
        if (body is not null) request.Content = JsonContent.Create(body, options: Json);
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

    private Task<TaskResponse> Create(string title = "t", int? parentId = null, int[]? blockedBy = null, StatusType? status = null)
    {
        var body = new Dictionary<string, object?> { ["title"] = title };
        if (parentId is not null) body["parentId"] = parentId;
        if (blockedBy is not null) body["blockedBy"] = blockedBy;
        if (status is StatusType.Backlog) body["status"] = "Backlog";
        return CreateThen(body, status);
    }

    // New tasks start as ToDo or Backlog: other statuses are a move away.
    private async Task<TaskResponse> CreateThen(object body, StatusType? status)
    {
        var task = await Create(body);
        return status is StatusType.InProgress
            ? await Body<TaskResponse>(await Send(HttpMethod.Post, $"/api/tasks/{task.Id}/start"))
            : task;
    }

    private async Task<TaskResponse> Weekly(string title = "Weekly review", string rule = "FREQ=WEEKLY;BYDAY=MO", int? parentId = null) =>
        await Create(new Dictionary<string, object?>
        {
            ["title"] = title,
            ["dueDate"] = "2026-11-30T09:00:00",
            ["recurrence"] = rule,
            ["parentId"] = parentId,
        });

    private async Task<TaskResponse> Get(int id) =>
        (await _http.GetFromJsonAsync<TaskResponse>($"/api/tasks/{id}", Json))!;

    private Task<HttpResponseMessage> BulkBody(object body) => Send(HttpMethod.Post, "/api/tasks/bulk/complete", body);

    private Task<HttpResponseMessage> Bulk(IEnumerable<int> ids, string? note = null) =>
        BulkBody(note is null ? new { ids = ids.ToArray() } : new { ids = ids.ToArray(), note });

    private async Task<List<TaskResponse>> BulkOk(IEnumerable<int> ids, string? note = null)
    {
        var response = await Bulk(ids, note);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return (await Body<BulkTasksResponse>(response)).Items.ToList();
    }

    private async Task<CompletionListResponse> Log(int id) =>
        (await _http.GetFromJsonAsync<CompletionListResponse>($"/api/tasks/{id}/completions", Json))!;

    private async Task Complete(int id) =>
        Assert.Equal(HttpStatusCode.OK, (await Send(HttpMethod.Post, $"/api/tasks/{id}/complete")).StatusCode);

    private async Task Cancel(int id) =>
        Assert.Equal(HttpStatusCode.OK, (await Send(HttpMethod.Post, $"/api/tasks/{id}/cancel")).StatusCode);

    private static async Task<string[]> Errors(HttpResponseMessage response, string field)
    {
        var text = await response.Content.ReadAsStringAsync(); // a string, so a test can read the same answer twice
        using var document = JsonDocument.Parse(text);
        JsonElement messages = default;
        Assert.True(document.RootElement.TryGetProperty("errors", out var errors) && errors.TryGetProperty(field, out messages), text);
        return messages.EnumerateArray().Select(e => e.GetString()!).ToArray();
    }

    // A 409 "Some tasks cannot be completed": the refused task ids (in the order listed) and the reason for each.
    private static async Task<(string Detail, Dictionary<string, string[]> Refused)> Refusals(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);

        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(Refused, problem.GetProperty("title").GetString());
        Assert.Equal(409, problem.GetProperty("status").GetInt32());

        var detail = problem.GetProperty("detail").GetString()!;
        Assert.False(problem.TryGetProperty("errors", out _));
        var errors = problem.GetProperty("refused").EnumerateObject()
            .ToDictionary(p => p.Name, p => p.Value.EnumerateArray().Select(e => e.GetString()!).ToArray());
        return (detail, errors);
    }

    // The ids as the keys of the errors field, in the order given.
    private static string[] Keys(params int[] ids) => ids.Select(i => i.ToString()).ToArray();

    private async Task<int> LogCount(int id) => (await Log(id)).Total;

    // ---- all succeed ---------------------------------------------------------------

    [Fact]
    public async Task Completing_several_tasks_completes_each_one_with_the_note_on_every_log_entry()
    {
        var a = await Create("a");
        var b = await Create("b", status: StatusType.InProgress);
        var c = await Create("c", status: StatusType.Backlog);

        var items = await BulkOk([a.Id, b.Id, c.Id], "  all done on Friday  ");

        Assert.Equal([a.Id, b.Id, c.Id], items.Select(t => t.Id));
        foreach (var item in items)
        {
            Assert.Equal(StatusType.Done, item.Status);
            Assert.Equal(1, item.CompletionCount);
            Assert.Equal(T0, item.CompletedAt);
            Assert.Equal(T0, item.UpdatedAt);

            var entry = Assert.Single((await Log(item.Id)).Items);
            Assert.Equal("all done on Friday", entry.Note);
            Assert.False(entry.Skipped);
            Assert.Equal(T0, entry.CompletedAt);
            Assert.Equal(item.Version, (await Get(item.Id)).Version);
        }
    }

    [Fact]
    public async Task The_response_lists_the_tasks_in_the_order_the_ids_were_sent_and_duplicates_are_merged()
    {
        var a = await Create("a");
        var b = await Create("b");
        var c = await Create("c");

        var items = await BulkOk([c.Id, a.Id, c.Id, b.Id, a.Id]);

        Assert.Equal([c.Id, a.Id, b.Id], items.Select(t => t.Id));
        foreach (var id in new[] { a.Id, b.Id, c.Id })
        {
            Assert.Equal(1, (await Get(id)).CompletionCount);
            Assert.Equal(1, await LogCount(id));
        }
    }

    [Fact]
    public async Task Without_a_note_the_entries_have_none_and_a_blank_note_is_stored_as_none()
    {
        var a = await Create("a");
        var b = await Create("b");
        await BulkOk([a.Id]);
        await BulkOk([b.Id], "   ");

        Assert.Null(Assert.Single((await Log(a.Id)).Items).Note);
        Assert.Null(Assert.Single((await Log(b.Id)).Items).Note);
    }

    [Fact]
    public async Task A_task_completes_in_bulk_exactly_as_it_does_alone()
    {
        var alone = await Weekly("alone");
        var together = await Weekly("together");

        _api.Clock.Now = new DateTime(2026, 12, 2, 8, 30, 0); // two days after the occurrence, so a catch-up too
        await Complete(alone.Id);
        await BulkOk([together.Id]);

        var one = await Get(alone.Id);
        var many = await Get(together.Id);
        Assert.Equal(one.DueDate, many.DueDate);
        Assert.Equal(new DateTime(2026, 12, 7, 9, 0, 0), many.DueDate);
        Assert.Equal(one.Status, many.Status);
        Assert.Equal(one.Recurrence, many.Recurrence);
        Assert.Equal(one.CompletionCount, many.CompletionCount);
        Assert.Equal(one.CompletedAt, many.CompletedAt);
        Assert.Equal(one.UpdatedAt, many.UpdatedAt);

        var singleEntry = Assert.Single((await Log(alone.Id)).Items);
        var bulkEntry = Assert.Single((await Log(together.Id)).Items);
        Assert.Equal(singleEntry.DueDate, bulkEntry.DueDate);
        Assert.Equal(singleEntry.CompletedAt, bulkEntry.CompletedAt);
    }

    [Fact]
    public async Task The_route_does_not_clash_with_the_id_routes()
    {
        var task = await Create("still reachable");

        Assert.Equal(HttpStatusCode.OK, (await Send(HttpMethod.Post, $"/api/tasks/{task.Id}/complete")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Send(HttpMethod.Get, "/api/tasks/bulk")).StatusCode);
        Assert.Equal(HttpStatusCode.MethodNotAllowed, (await Send(HttpMethod.Get, "/api/tasks/bulk/complete")).StatusCode);
    }

    // ---- request validation --------------------------------------------------------

    [Fact]
    public async Task Unknown_ids_are_listed_together_in_a_400_and_nothing_changes()
    {
        var real = await Create("real");

        var response = await Bulk([real.Id, 999_912, 999_909]);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(["Tasks 999909, 999912 do not exist."], await Errors(response, "Ids"));

        var after = await Get(real.Id);
        Assert.Equal(StatusType.ToDo, after.Status);
        Assert.Equal(real.Version, after.Version);
        Assert.Equal(0, await LogCount(real.Id));

        var one = await Bulk([real.Id, 999_912]);
        Assert.Equal(["Task 999912 does not exist."], await Errors(one, "Ids"));
    }

    [Fact]
    public async Task A_missing_or_empty_list_is_a_400_on_Ids()
    {
        foreach (var body in new object[] { new { }, new { ids = (int[]?)null }, new { ids = Array.Empty<int>() }, new { note = "x" } })
        {
            var response = await BulkBody(body);
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            Assert.Single(await Errors(response, "Ids"));
        }
    }

    [Fact]
    public async Task A_hundred_ids_are_allowed_and_a_hundred_and_one_are_not()
    {
        // Past the count check these ids reach the existence check: they are all unknown tasks.
        var hundred = Enumerable.Range(900_001, 100).ToArray();
        var allowed = await Bulk(hundred);
        Assert.Equal(HttpStatusCode.BadRequest, allowed.StatusCode);
        Assert.Contains("do not exist", Assert.Single(await Errors(allowed, "Ids")));

        // Duplicates are merged before they are counted.
        var padded = await Bulk(hundred.Append(hundred[0]));
        Assert.Contains("do not exist", Assert.Single(await Errors(padded, "Ids")));

        var tooMany = await Bulk(hundred.Append(900_101));
        Assert.Equal(HttpStatusCode.BadRequest, tooMany.StatusCode);
        Assert.Equal(["At most 100 tasks can be completed at once."], await Errors(tooMany, "Ids"));
    }

    [Fact]
    public async Task A_hundred_real_tasks_complete_together()
    {
        var created = new List<int>();
        for (var i = 0; i < 100; i++)
            created.Add((await Create($"t{i}")).Id);

        var items = await BulkOk(created);

        Assert.Equal(created, items.Select(t => t.Id));
        Assert.All(items, t => Assert.Equal(StatusType.Done, t.Status));
    }

    [Fact]
    public async Task The_note_follows_the_rules_of_a_single_complete()
    {
        var a = await Create("a");
        var b = await Create("b");

        // 4000 characters after trimming is fine, however many spaces surround it.
        var longest = new string('n', 4000);
        await BulkOk([a.Id], $"   {longest}   ");
        Assert.Equal(longest, Assert.Single((await Log(a.Id)).Items).Note);

        var tooLong = await Bulk([b.Id], new string('n', 4001));
        Assert.Equal(HttpStatusCode.BadRequest, tooLong.StatusCode);
        Assert.Single(await Errors(tooLong, "Note"));
        Assert.Equal(StatusType.ToDo, (await Get(b.Id)).Status);
        Assert.Equal(0, await LogCount(b.Id));

        // Every problem of the request is reported together.
        var both = await BulkBody(new { ids = new[] { b.Id, 999_901 }, note = new string('n', 4001) });
        Assert.Equal(HttpStatusCode.BadRequest, both.StatusCode);
        Assert.Single(await Errors(both, "Note"));
        Assert.Equal(["Task 999901 does not exist."], await Errors(both, "Ids"));
    }

    // ---- tasks that can't be completed ---------------------------------------------

    [Fact]
    public async Task Done_Cancelled_blocked_and_open_subtask_tasks_are_all_listed_in_one_409_and_nothing_is_saved()
    {
        var fine = await Create("fine");
        var finished = await Create("finished");
        await Complete(finished.Id);
        var dropped = await Create("dropped");
        await Cancel(dropped.Id);
        var blocker = await Create("outside blocker");
        var blocked = await Create("blocked", blockedBy: [blocker.Id]);
        var parent = await Create("parent");
        var child = await Create("outside child", parentId: parent.Id);

        var before = await Task.WhenAll(new[] { fine, finished, dropped, blocked, parent }.Select(t => Get(t.Id)));
        var response = await Bulk([fine.Id, finished.Id, dropped.Id, blocked.Id, parent.Id], "x");

        var (detail, refused) = await Refusals(response);
        Assert.Equal(Keys(finished.Id, dropped.Id, blocked.Id, parent.Id), refused.Keys);
        Assert.Contains("already Done", Assert.Single(refused[finished.Id.ToString()]));
        Assert.Contains("already Cancelled", Assert.Single(refused[dropped.Id.ToString()]));
        Assert.Contains($"blocked by open tasks: {blocker.Id}", Assert.Single(refused[blocked.Id.ToString()]));
        Assert.Contains($"open subtasks: {child.Id}", Assert.Single(refused[parent.Id.ToString()]));
        Assert.StartsWith("Nothing was completed.", detail);
        Assert.All(refused.Values.SelectMany(r => r), reason => Assert.Contains(reason, detail));

        // Not even the task that could have been completed.
        foreach (var task in before)
        {
            var after = await Get(task.Id);
            Assert.Equal(task.Version, after.Version);
            Assert.Equal(task.Status, after.Status);
            Assert.Equal(task.CompletionCount, after.CompletionCount);
        }
        Assert.Equal(0, await LogCount(fine.Id));
        Assert.Equal(1, await LogCount(finished.Id)); // its own completion from before
    }

    [Fact]
    public async Task A_task_is_refused_while_the_blocker_or_subtask_it_waits_for_is_itself_refused()
    {
        var finished = await Create("finished");
        await Complete(finished.Id);
        var outside = await Create("outside blocker");
        var waits = await Create("waits for the refused one", blockedBy: [finished.Id, outside.Id]);
        var parent = await Create("parent");
        var stuckChild = await Create("blocked child", parentId: parent.Id, blockedBy: [outside.Id]);

        var response = await Bulk([waits.Id, stuckChild.Id, parent.Id]);

        var (_, refused) = await Refusals(response);
        Assert.Equal(Keys(waits.Id, stuckChild.Id, parent.Id), refused.Keys);
        Assert.Contains($"blocked by open tasks: {outside.Id}", Assert.Single(refused[stuckChild.Id.ToString()]));
        Assert.Contains($"open subtasks: {stuckChild.Id}", Assert.Single(refused[parent.Id.ToString()]));
    }

    [Fact]
    public async Task A_Done_blocker_or_a_Cancelled_subtask_outside_the_batch_does_not_stop_a_task()
    {
        var doneBlocker = await Create("done blocker");
        await Complete(doneBlocker.Id);
        var droppedBlocker = await Create("dropped blocker");
        await Cancel(droppedBlocker.Id);
        var parent = await Create("parent", blockedBy: [doneBlocker.Id, droppedBlocker.Id]);
        var droppedChild = await Create("dropped child", parentId: parent.Id);
        await Cancel(droppedChild.Id);

        var item = Assert.Single(await BulkOk([parent.Id]));

        Assert.Equal(StatusType.Done, item.Status);
        Assert.False(item.Blocked);
    }

    // ---- parents, children and blockers in one batch -------------------------------

    public static TheoryData<int[]> TreeOrders() => new()
    {
        new[] { 0, 1, 2, 3, 4 },
        new[] { 4, 3, 2, 1, 0 },
        new[] { 2, 0, 4, 1, 3 },
        new[] { 3, 4, 0, 2, 1 },
    };

    [Theory]
    [MemberData(nameof(TreeOrders))]
    public async Task A_parent_completes_together_with_its_whole_checklist_in_any_id_order(int[] order)
    {
        // grandparent > parent > two children, plus the grandparent's other child.
        var grandparent = await Create("grandparent");
        var parent = await Create("parent", parentId: grandparent.Id);
        var first = await Create("first", parentId: parent.Id, status: StatusType.InProgress);
        var second = await Create("second", parentId: parent.Id, status: StatusType.Backlog);
        var sibling = await Create("sibling", parentId: grandparent.Id);
        var tree = new[] { grandparent, parent, first, second, sibling };
        var sent = order.Select(i => tree[i].Id).ToArray();

        var items = await BulkOk(sent);

        Assert.Equal(sent, items.Select(t => t.Id));
        Assert.All(items, t => Assert.Equal(StatusType.Done, t.Status));
        foreach (var task in tree)
            Assert.Equal(1, await LogCount(task.Id));
    }

    [Fact]
    public async Task A_parent_whose_other_subtask_is_not_in_the_batch_is_refused()
    {
        var parent = await Create("parent");
        var inBatch = await Create("in the batch", parentId: parent.Id);
        var left = await Create("left out", parentId: parent.Id);

        var (_, refused) = await Refusals(await Bulk([parent.Id, inBatch.Id]));

        Assert.Equal([parent.Id.ToString()], refused.Keys);
        Assert.Contains($"open subtasks: {left.Id}", Assert.Single(refused[parent.Id.ToString()]));
        Assert.Equal(StatusType.ToDo, (await Get(inBatch.Id)).Status);
    }

    [Fact]
    public async Task A_blocker_completes_together_with_what_it_blocks_in_any_id_order()
    {
        var first = await Create("first");
        var second = await Create("second", blockedBy: [first.Id]);
        var third = await Create("third", blockedBy: [first.Id, second.Id]);

        var items = await BulkOk([third.Id, second.Id, first.Id]);

        Assert.Equal([third.Id, second.Id, first.Id], items.Select(t => t.Id));
        Assert.All(items, t => Assert.Equal(StatusType.Done, t.Status));
        Assert.All(items, t => Assert.False(t.Blocked));

        // blockedBy and blocking are filled, as for a single complete.
        Assert.Equal([first.Id, second.Id], items[0].BlockedBy);
        Assert.Equal([third.Id], items[1].Blocking);
        Assert.Equal([second.Id, third.Id], items[2].Blocking);
    }

    [Fact]
    public async Task A_blocker_inside_the_batch_does_not_unblock_a_task_whose_other_blocker_is_open()
    {
        var inBatch = await Create("in the batch");
        var outside = await Create("outside");
        var blocked = await Create("blocked by both", blockedBy: [inBatch.Id, outside.Id]);

        var (_, refused) = await Refusals(await Bulk([blocked.Id, inBatch.Id]));

        Assert.Equal([blocked.Id.ToString()], refused.Keys);
        Assert.Contains($"blocked by open tasks: {outside.Id}", Assert.Single(refused[blocked.Id.ToString()]));
        Assert.Equal(StatusType.ToDo, (await Get(inBatch.Id)).Status);
    }

    [Fact]
    public async Task A_blocker_completed_in_a_batch_unblocks_tasks_outside_it()
    {
        var blocker = await Create("blocker");
        var outside = await Create("outside", blockedBy: [blocker.Id]);
        Assert.True((await Get(outside.Id)).Blocked);

        var item = Assert.Single(await BulkOk([blocker.Id]));

        Assert.Equal([outside.Id], item.Blocking);
        Assert.False((await Get(outside.Id)).Blocked);
    }

    // ---- loops ---------------------------------------------------------------------

    [Fact]
    public async Task Tasks_in_the_batch_that_block_each_other_in_a_loop_are_a_409_and_nothing_is_saved()
    {
        var a = await Create("a");
        var b = await Create("b", blockedBy: [a.Id]);
        var c = await Create("c", blockedBy: [b.Id]);
        var free = await Create("free");
        // What two racing requests can leave behind: a also blocked by b.
        using (var scope = _api.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<TaskDbContext>();
            await db.Database.ExecuteSqlInterpolatedAsync(
                $"INSERT INTO dbo.TaskDependencies (TaskId, BlockedById) VALUES ({a.Id}, {b.Id})");
        }

        var response = await Bulk([free.Id, c.Id, b.Id, a.Id]);

        // The two in the loop, and the one that waits for them; the free task is not to blame.
        var (_, refused) = await Refusals(response);
        Assert.Equal(Keys(c.Id, b.Id, a.Id), refused.Keys);
        Assert.All(refused.Values.SelectMany(r => r), reason => Assert.Contains("loop", reason));
        Assert.Equal(StatusType.ToDo, (await Get(free.Id)).Status);
        Assert.Equal(0, await LogCount(free.Id));
        foreach (var task in new[] { a, b, c })
            Assert.Equal(StatusType.ToDo, (await Get(task.Id)).Status);

        // Without the loop's members the rest still goes.
        Assert.Single(await BulkOk([free.Id]));
    }

    [Fact]
    public async Task A_subtask_blocked_by_its_own_parent_can_never_go_first_so_the_pair_is_a_409()
    {
        var parent = await Create("parent");
        var child = await Create("child", parentId: parent.Id, blockedBy: [parent.Id]);

        var (_, refused) = await Refusals(await Bulk([child.Id, parent.Id]));

        Assert.Equal(Keys(child.Id, parent.Id), refused.Keys);
    }

    // ---- recurring tasks -----------------------------------------------------------

    [Fact]
    public async Task Recurring_tasks_advance_and_get_one_log_entry_each_with_the_note()
    {
        var weekly = await Weekly("weekly");
        var counted = await Weekly("counted", "FREQ=WEEKLY;BYDAY=MO;COUNT=3");
        var lastOne = await Weekly("last occurrence", "FREQ=WEEKLY;BYDAY=MO;COUNT=1");
        var oneOff = await Create("one-off");

        var items = await BulkOk([weekly.Id, counted.Id, lastOne.Id, oneOff.Id], "weekly round");

        Assert.Equal(StatusType.ToDo, items[0].Status);
        Assert.Equal(new DateTime(2026, 12, 7, 9, 0, 0), items[0].DueDate);
        Assert.Equal(1, items[0].CompletionCount);

        Assert.Equal(StatusType.ToDo, items[1].Status);
        Assert.Equal(new DateTime(2026, 12, 7, 9, 0, 0), items[1].DueDate);
        Assert.Equal("FREQ=WEEKLY;BYDAY=MO;COUNT=2", items[1].Recurrence);

        Assert.Equal(StatusType.Done, items[2].Status); // the series ran out
        Assert.Equal(StatusType.Done, items[3].Status);

        foreach (var item in items)
        {
            Assert.Equal(1, item.CompletionCount);
            var entry = Assert.Single((await Log(item.Id)).Items);
            Assert.Equal("weekly round", entry.Note);
            Assert.False(entry.Skipped);
        }

        // The entry holds the occurrence that was completed.
        Assert.Equal(new DateTime(2026, 11, 30, 9, 0, 0), Assert.Single((await Log(weekly.Id)).Items).DueDate);
        Assert.Null(Assert.Single((await Log(oneOff.Id)).Items).DueDate);
    }

    [Fact]
    public async Task A_recurring_parent_resets_its_subtasks_after_they_were_completed_in_the_batch()
    {
        var parent = await Weekly("chores");
        var done = await Create(new Dictionary<string, object?> { ["title"] = "done step", ["parentId"] = parent.Id });
        var inBatch = await Create(new Dictionary<string, object?> { ["title"] = "step in the batch", ["parentId"] = parent.Id });
        var cancelled = await Create(new Dictionary<string, object?> { ["title"] = "dropped step", ["parentId"] = parent.Id });
        await Complete(done.Id);
        await Cancel(cancelled.Id);

        // The parent is sent first: the children still go before it.
        var items = await BulkOk([parent.Id, inBatch.Id]);

        // The parent moved on to its next occurrence...
        Assert.Equal(StatusType.ToDo, items[0].Status);
        Assert.Equal(new DateTime(2026, 12, 7, 9, 0, 0), items[0].DueDate);
        Assert.Equal(1, items[0].CompletionCount);

        // ...and its checklist starts over, the subtask completed in the batch included. Its entry stays.
        Assert.Equal(StatusType.ToDo, items[1].Status);
        Assert.Equal(1, items[1].CompletionCount);
        Assert.Equal(1, await LogCount(inBatch.Id));
        Assert.Equal(StatusType.ToDo, (await Get(done.Id)).Status);
        Assert.Equal(StatusType.Cancelled, (await Get(cancelled.Id)).Status);
    }

    [Fact]
    public async Task A_recurring_subtask_completed_in_the_batch_still_holds_back_its_parent()
    {
        // The weekly step moves on to next week, so it is open again: a Done parent can't have it,
        // exactly as completing the two one after the other would refuse the parent.
        var parent = await Create("parent");
        var weeklyStep = await Weekly("weekly step", parentId: parent.Id);

        var (_, refused) = await Refusals(await Bulk([parent.Id, weeklyStep.Id]));

        Assert.Equal(Keys(parent.Id), refused.Keys);
        Assert.Contains(weeklyStep.Id.ToString(), refused[parent.Id.ToString()][0]);
        Assert.Equal(StatusType.ToDo, (await Get(parent.Id)).Status);
        Assert.Equal(0, (await Get(weeklyStep.Id)).CompletionCount);
    }

    [Fact]
    public async Task A_recurring_blocker_completed_in_the_batch_still_blocks()
    {
        var weekly = await Weekly("weekly blocker");
        var blocked = await Create(new { title = "blocked", blockedBy = new[] { weekly.Id } });

        var (_, refused) = await Refusals(await Bulk([weekly.Id, blocked.Id]));

        Assert.Equal(Keys(blocked.Id), refused.Keys);
        Assert.Equal(0, await LogCount(weekly.Id));
    }

    [Fact]
    public async Task Waiting_and_InReview_tasks_complete_and_lose_the_wait()
    {
        var waiting = await Create("waiting");
        await Send(HttpMethod.Post, $"/api/tasks/{waiting.Id}/wait", new { waitingOn = "Sam" });
        var inReview = await Create("in review");
        await Send(HttpMethod.Post, $"/api/tasks/{inReview.Id}/review");

        var items = await BulkOk([waiting.Id, inReview.Id]);

        Assert.All(items, t => Assert.Equal(StatusType.Done, t.Status));
        Assert.Null(items[0].WaitingOn);
    }

    [Fact]
    public async Task An_open_grandchild_outside_the_batch_refuses_its_parent_and_so_the_grandparent()
    {
        var grandparent = await Create("grandparent");
        var parent = await Create("parent", parentId: grandparent.Id);
        var grandchild = await Create("grandchild", parentId: parent.Id);

        var (_, refused) = await Refusals(await Bulk([grandparent.Id, parent.Id]));

        Assert.Contains(grandchild.Id.ToString(), refused[parent.Id.ToString()][0]);
        Assert.Contains(parent.Id.ToString(), refused[grandparent.Id.ToString()][0]);
    }

    [Fact]
    public async Task A_recurring_task_that_cannot_move_on_is_refused_and_nothing_is_saved()
    {
        var fine = await Create("fine");
        var broken = await Weekly("broken");
        using (var scope = _api.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<TaskDbContext>();
            await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE dbo.Tasks SET Recurrence = 'FREQ=SECONDLY' WHERE Id = {broken.Id}");
        }

        var (_, refused) = await Refusals(await Bulk([fine.Id, broken.Id]));

        Assert.Equal([broken.Id.ToString()], refused.Keys);
        Assert.Equal(StatusType.ToDo, (await Get(fine.Id)).Status);
        Assert.Equal(0, await LogCount(fine.Id));
    }

    // ---- concurrency ---------------------------------------------------------------

    [Fact]
    public async Task Two_batches_that_share_a_task_race_and_the_loser_saves_nothing()
    {
        for (var round = 0; round < 3; round++)
        {
            var onlyFirst = await Create("only in the first");
            var shared = await Create("in both");
            var onlySecond = await Create("only in the second");

            _api.SaveGate.Arm(2);
            var responses = await Task.WhenAll(
                Task.Run(() => Bulk([onlyFirst.Id, shared.Id])),
                Task.Run(() => Bulk([shared.Id, onlySecond.Id])));

            Assert.All(responses, r => Assert.True((int)r.StatusCode < 500, $"{r.StatusCode}"));
            Assert.Single(responses, r => r.StatusCode == HttpStatusCode.OK);
            var loser = Assert.Single(responses, r => r.StatusCode == HttpStatusCode.Conflict);
            Assert.StartsWith("application/problem+json", loser.Content.Headers.ContentType?.ToString());

            // The shared task counted once, and only the winner's other task was completed.
            Assert.Equal(1, (await Get(shared.Id)).CompletionCount);
            Assert.Equal(1, await LogCount(shared.Id));

            var firstWon = responses[0].StatusCode == HttpStatusCode.OK;
            var (winnerOnly, loserOnly) = firstWon ? (onlyFirst, onlySecond) : (onlySecond, onlyFirst);
            Assert.Equal(StatusType.Done, (await Get(winnerOnly.Id)).Status);
            var untouched = await Get(loserOnly.Id);
            Assert.Equal(StatusType.ToDo, untouched.Status);
            Assert.Equal(loserOnly.Version, untouched.Version);
            Assert.Equal(0, await LogCount(loserOnly.Id));
        }
    }

    [Fact]
    public async Task A_batch_racing_a_single_complete_of_one_of_its_tasks_lets_only_one_through()
    {
        var a = await Create("a");
        var b = await Create("b");
        var c = await Create("c");

        _api.SaveGate.Arm(2);
        var responses = await Task.WhenAll(
            Task.Run(() => Bulk([a.Id, b.Id, c.Id])),
            Task.Run(() => Send(HttpMethod.Post, $"/api/tasks/{b.Id}/complete")));

        Assert.Equal([HttpStatusCode.OK, HttpStatusCode.Conflict], responses.Select(r => r.StatusCode).Order());
        Assert.Equal(1, await LogCount(b.Id));
        Assert.Equal(1, (await Get(b.Id)).CompletionCount);

        // Either the batch won (all three Done) or the single one did (the other two untouched).
        var batchWon = responses[0].StatusCode == HttpStatusCode.OK;
        Assert.Equal(batchWon ? StatusType.Done : StatusType.ToDo, (await Get(a.Id)).Status);
        Assert.Equal(batchWon ? StatusType.Done : StatusType.ToDo, (await Get(c.Id)).Status);
        Assert.Equal(batchWon ? 1 : 0, await LogCount(a.Id));
    }

    // ---- queries -------------------------------------------------------------------

    // A parent with `children` subtasks, each blocked by a finished task outside the batch: the batch
    // reads children, blockers and open work, and sends the response, whatever its size.
    private async Task<int[]> Family(int children)
    {
        var gate = await Create("finished gate");
        await Complete(gate.Id);
        var parent = await Create("parent", blockedBy: [gate.Id]);

        var ids = new List<int> { parent.Id };
        for (var i = 0; i < children; i++)
            ids.Add((await Create($"child {i}", parentId: parent.Id, blockedBy: [gate.Id])).Id);

        return ids.ToArray();
    }

    private async Task<int> CommandsFor(int[] ids)
    {
        var before = _api.Commands.Count;
        await BulkOk(ids);
        return _api.Commands.Count - before;
    }

    [Fact]
    public async Task Completing_many_tasks_does_not_query_once_per_task()
    {
        var withFew = await CommandsFor(await Family(2));
        var withMany = await CommandsFor(await Family(60));

        Assert.True(withFew >= 5, $"The command counter is not seeing the app's queries ({withFew}).");
        // Only the save is split in batches of statements: 61 updates and 61 log entries are a couple more commands, never one per task.
        Assert.True(withMany <= withFew + 3, $"2 children took {withFew} SQL commands, 60 took {withMany}.");
        Assert.True(withMany <= 12, $"Bulk complete sent {withMany} SQL commands.");
    }

    [Fact]
    public async Task Completing_recurring_parents_with_many_subtasks_reads_their_subtasks_together()
    {
        async Task<int> Commands(int parents)
        {
            var ids = new List<int>();
            for (var p = 0; p < parents; p++)
            {
                var parent = await Weekly($"parent {p}");
                ids.Add(parent.Id);
                for (var c = 0; c < 2; c++)
                    ids.Add((await Create($"step {p}.{c}", parentId: parent.Id)).Id);
            }

            return await CommandsFor(ids.ToArray());
        }

        var withFew = await Commands(1);
        var withMany = await Commands(12);

        Assert.True(withMany <= withFew + 3, $"1 recurring parent took {withFew} SQL commands, 12 took {withMany}.");
    }
}
