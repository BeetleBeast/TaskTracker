using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc;
using TaskTracker.Api.Dtos;
using TaskTracker.Api.Model;
using TaskTracker.Api.Service;

namespace TaskTracker.Tests;

/// <summary>
/// End-to-end tests for the Waiting and InReview statuses: the wait and review actions, the wait
/// fields (waitingOn, followUpDate) and how every status move treats them. Real HTTP requests into
/// the real app and a real SQL Server.
/// </summary>
public class WaitingAndReviewApiTests : IClassFixture<ApiFixture>
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    private static readonly DateTime FollowUp = new(2026, 11, 27, 9, 0, 0);

    private readonly ApiFixture _api;
    private readonly HttpClient _http;

    public WaitingAndReviewApiTests(ApiFixture api)
    {
        _api = api;
        _http = api.CreateClient();
        _api.Clock.Now = new DateTime(2026, 11, 24, 9, 0, 0);
    }

    // ---- helpers -------------------------------------------------------------------

    private static string NewTag() => "t" + Guid.NewGuid().ToString("N")[..12];

    private static string Quoted(TaskResponse task) => $"\"{task.Version}\"";

    private async Task<TaskResponse> Create(object body)
    {
        var response = await _http.PostAsJsonAsync("/api/tasks", body, Json);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<TaskResponse>(Json))!;
    }

    private async Task<TaskResponse> Get(int id) =>
        (await _http.GetFromJsonAsync<TaskResponse>($"/api/tasks/{id}", Json))!;

    private async Task<List<TaskResponse>> List(string query) =>
        (await _http.GetFromJsonAsync<TaskListResponse>($"/api/tasks?{query}", Json))!.Items.ToList();

    // Sends raw JSON (or nothing), so a test can say exactly which fields are present.
    private async Task<HttpResponseMessage> Send(HttpMethod method, string url, string? json = null, string? ifMatch = null,
        string contentType = "application/json")
    {
        var request = new HttpRequestMessage(method, url);
        if (json is not null)
        {
            request.Content = new StringContent(json, Encoding.UTF8);
            request.Content.Headers.ContentType = new MediaTypeHeaderValue(contentType);
        }
        if (ifMatch is not null) request.Headers.TryAddWithoutValidation("If-Match", ifMatch);
        return await _http.SendAsync(request);
    }

    private Task<HttpResponseMessage> Action(int id, string action, string? json = null, string? ifMatch = null) =>
        Send(HttpMethod.Post, $"/api/tasks/{id}/{action}", json, ifMatch);

    private static async Task<TaskResponse> Ok(HttpResponseMessage response)
    {
        Assert.True(response.StatusCode == HttpStatusCode.OK, await response.Content.ReadAsStringAsync());
        return (await response.Content.ReadFromJsonAsync<TaskResponse>(Json))!;
    }

    private async Task<TaskResponse> ActionOk(int id, string action, string? json = null) => await Ok(await Action(id, action, json));

    private Task<HttpResponseMessage> Patch(int id, string json) =>
        Send(HttpMethod.Patch, $"/api/tasks/{id}", json, contentType: "application/merge-patch+json");

    private static void AssertSame(TaskResponse expected, TaskResponse actual) =>
        Assert.Equal(JsonSerializer.Serialize(expected, Json), JsonSerializer.Serialize(actual, Json));

    private static async Task AssertBadRequestOn(HttpResponseMessage response, string field)
    {
        var body = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == HttpStatusCode.BadRequest, body);
        var errors = JsonDocument.Parse(body).RootElement.GetProperty("errors");
        Assert.True(errors.EnumerateObject().Any(p => string.Equals(p.Name, field, StringComparison.OrdinalIgnoreCase)), body);
    }

    private static async Task AssertConflict(HttpResponseMessage response, string title)
    {
        var body = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == HttpStatusCode.Conflict, body);
        Assert.Equal(title, JsonDocument.Parse(body).RootElement.GetProperty("title").GetString());
    }

    [Fact]
    public async Task Wait_on_a_task_it_cannot_move_from_is_a_conflict_even_with_a_bad_body()
    {
        var cancelled = await InStatus(StatusType.Cancelled);
        var tooLong = JsonSerializer.Serialize(new { waitingOn = new string('x', 201) });

        await AssertConflict(await Action(cancelled.Id, "wait", tooLong), "Task cannot be set to Waiting");
    }

    // ---- PUT and PATCH follow the transition table (loosely: back to Backlog/ToDo is always fine) ----

    [Theory]
    // Moves the table allows, and the loosening: an open task may go back to Backlog or ToDo.
    [InlineData(StatusType.Backlog, StatusType.InProgress, null)]
    [InlineData(StatusType.InProgress, StatusType.ToDo, null)]
    [InlineData(StatusType.InReview, StatusType.Backlog, null)]
    [InlineData(StatusType.Waiting, StatusType.ToDo, null)]
    [InlineData(StatusType.Cancelled, StatusType.ToDo, null)]          // what reopen does
    [InlineData(StatusType.ToDo, StatusType.Cancelled, null)]
    // Moves the table refuses: the same 409 as the matching endpoint.
    [InlineData(StatusType.Backlog, StatusType.InReview, "Task cannot be sent for review")]
    [InlineData(StatusType.Cancelled, StatusType.InProgress, "Task cannot be started")]
    [InlineData(StatusType.Cancelled, StatusType.Waiting, "Task cannot be set to Waiting")]
    [InlineData(StatusType.Cancelled, StatusType.Backlog, "Task cannot be moved to Backlog")]
    public void The_status_table_for_edits(StatusType from, StatusType to, string? refusedAs)
    {
        var refused = StatusMoves.RefusedEdit(from, to);

        if (refusedAs is null) Assert.Null(refused);
        else Assert.Equal(refusedAs, $"Task cannot be {refused!.Done}");
    }

    [Fact]
    public async Task Patch_refuses_a_status_change_the_table_does_not_allow_and_changes_nothing()
    {
        var backlog = await InStatus(StatusType.Backlog);

        await AssertConflict(await Patch(backlog.Id, """{ "status": "InReview", "title": "renamed" }"""), "Task cannot be sent for review");

        AssertSame(backlog, await Get(backlog.Id));
    }

    [Fact]
    public async Task Patch_may_always_send_an_open_task_back_to_ToDo_or_Backlog()
    {
        var inReview = await InStatus(StatusType.InReview);
        Assert.Equal(StatusType.ToDo, (await Ok(await Patch(inReview.Id, """{ "status": "ToDo" }"""))).Status);

        var started = await InStatus(StatusType.InProgress);
        Assert.Equal(StatusType.Backlog, (await Ok(await Patch(started.Id, """{ "status": "Backlog" }"""))).Status);
    }

    [Fact]
    public async Task Put_follows_the_table_too()
    {
        var cancelled = await InStatus(StatusType.Cancelled);

        var response = await Send(HttpMethod.Put, $"/api/tasks/{cancelled.Id}", """{ "title": "Cancelled", "status": "InProgress" }""");

        await AssertConflict(response, "Task cannot be started");
        Assert.Equal(StatusType.Cancelled, (await Get(cancelled.Id)).Status);
    }

    private static void AssertNoWait(TaskResponse task)
    {
        Assert.Null(task.WaitingOn);
        Assert.Null(task.FollowUpDate);
    }

    // A new task in `status`, reached through the endpoints. A Waiting one has a wait.
    private async Task<TaskResponse> InStatus(StatusType status, object? extra = null)
    {
        var task = await Create(extra ?? new { title = status.ToString(), status = status == StatusType.Backlog ? "Backlog" : "ToDo" });
        return status switch
        {
            StatusType.Backlog or StatusType.ToDo => task,
            StatusType.InProgress => await ActionOk(task.Id, "start"),
            StatusType.Waiting => await ActionOk(task.Id, "wait", """{ "waitingOn": "Sam's reply", "followUpDate": "2026-11-27T09:00:00" }"""),
            StatusType.InReview => await ActionOk(task.Id, "review"),
            StatusType.Done => await ActionOk(task.Id, "complete"),
            StatusType.Cancelled => await ActionOk(task.Id, "cancel"),
            _ => throw new ArgumentOutOfRangeException(nameof(status)),
        };
    }

    private static readonly Dictionary<string, StatusMove> Moves = new()
    {
        ["start"] = StatusMoves.Start,
        ["wait"] = StatusMoves.Wait,
        ["review"] = StatusMoves.Review,
        ["cancel"] = StatusMoves.Cancel,
        ["reopen"] = StatusMoves.Reopen,
    };

    public static TheoryData<string, StatusType> EveryMoveFromEveryStatus()
    {
        var data = new TheoryData<string, StatusType>();
        foreach (var move in Moves.Keys)
            foreach (var from in Enum.GetValues<StatusType>())
                data.Add(move, from);
        return data;
    }

    // ---- the transition table --------------------------------------------------------

    [Theory]
    [MemberData(nameof(EveryMoveFromEveryStatus))]
    public async Task Each_move_from_each_status_does_what_the_table_says(string action, StatusType from)
    {
        var move = Moves[action];
        var before = await InStatus(from);
        _api.Clock.Now = new DateTime(2026, 11, 25, 12, 0, 0);

        var response = await Action(before.Id, action);

        if (from == move.To)
        {
            AssertSame(before, await Ok(response)); // already there: not even updatedAt moves
        }
        else if (move.From.Contains(from))
        {
            var moved = await Ok(response);
            Assert.Equal(move.To, moved.Status);
            Assert.Equal(_api.Clock.Now, moved.UpdatedAt);
            AssertNoWait(moved); // left Waiting, or came to it without a body
            AssertSame(moved, await Get(before.Id));
        }
        else
        {
            await AssertConflict(response, from == StatusType.Done ? "Task is Done" : $"Task cannot be {move.Done}");
            AssertSame(before, await Get(before.Id));
        }
    }

    [Theory]
    [InlineData(StatusType.Waiting)]
    [InlineData(StatusType.InReview)]
    public async Task Waiting_and_InReview_tasks_can_be_completed(StatusType status)
    {
        var task = await InStatus(status);

        var done = await ActionOk(task.Id, "complete");

        Assert.Equal(StatusType.Done, done.Status);
        Assert.Equal(1, done.CompletionCount);
        AssertNoWait(done);
    }

    [Theory]
    [InlineData(StatusType.Waiting)]
    [InlineData(StatusType.InReview)]
    public async Task Waiting_and_InReview_recurring_tasks_can_be_skipped(StatusType status)
    {
        var task = await InStatus(status, new { title = "weekly", dueDate = "2026-11-30T09:00:00", recurrence = "FREQ=WEEKLY" });

        var skipped = await ActionOk(task.Id, "skip");

        Assert.Equal(StatusType.ToDo, skipped.Status);
        Assert.Equal(new DateTime(2026, 12, 7, 9, 0, 0), skipped.DueDate);
        AssertNoWait(skipped);
    }

    [Fact]
    public async Task The_new_actions_on_an_unknown_task_return_404()
    {
        Assert.Equal(HttpStatusCode.NotFound, (await Action(987654, "wait")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Action(987654, "review")).StatusCode);
    }

    // ---- wait and its body ----------------------------------------------------------

    [Fact]
    public async Task Wait_with_a_body_sets_the_wait_and_it_is_stored()
    {
        var task = await Create(new { title = "Send the quote", priority = 3 });
        _api.Clock.Now = new DateTime(2026, 11, 25, 12, 0, 0);

        var response = await Action(task.Id, "wait", """{ "waitingOn": "  the client's sign-off  ", "followUpDate": "2026-11-27T09:00:00" }""");
        var waiting = await Ok(response);

        AssertSame(task with
        {
            Status = StatusType.Waiting,
            WaitingOn = "the client's sign-off",
            FollowUpDate = FollowUp,
            UpdatedAt = _api.Clock.Now,
            Version = waiting.Version,
        }, waiting);
        Assert.Equal(Quoted(waiting), response.Headers.ETag!.Tag);
        AssertSame(waiting, await Get(task.Id));

        var json = await _http.GetStringAsync($"/api/tasks/{task.Id}");
        Assert.Contains("\"waitingOn\":\"the client's sign-off\"", json);
        Assert.Contains("\"followUpDate\":\"2026-11-27T09:00:00\"", json);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("{}")]
    [InlineData("""{ "waitingOn": "   ", "followUpDate": null }""")]
    public async Task Wait_works_without_a_body_or_with_an_empty_one(string? body)
    {
        var task = await Create(new { title = "x" });

        var waiting = await Ok(await Action(task.Id, "wait", body));

        Assert.Equal(StatusType.Waiting, waiting.Status);
        AssertNoWait(waiting);
    }

    [Fact]
    public async Task Wait_again_with_the_same_wait_or_without_a_body_returns_the_task_unchanged()
    {
        var waiting = await InStatus(StatusType.Waiting);
        _api.Clock.Now = new DateTime(2026, 11, 26, 12, 0, 0);

        AssertSame(waiting, await ActionOk(waiting.Id, "wait"));
        AssertSame(waiting, await ActionOk(waiting.Id, "wait", "{}"));
        AssertSame(waiting, await ActionOk(waiting.Id, "wait", """{ "waitingOn": "Sam's reply", "followUpDate": "2026-11-27T09:00:00" }"""));
        AssertSame(waiting, await Get(waiting.Id));
    }

    [Fact]
    public async Task Wait_on_a_Waiting_task_with_new_values_changes_only_those_fields()
    {
        var waiting = await InStatus(StatusType.Waiting);
        _api.Clock.Now = new DateTime(2026, 11, 26, 12, 0, 0);

        // Left out keeps: only the follow-up moves.
        var later = await ActionOk(waiting.Id, "wait", """{ "followUpDate": "2026-12-01T09:00:00" }""");
        AssertSame(waiting with { FollowUpDate = new DateTime(2026, 12, 1, 9, 0, 0), UpdatedAt = _api.Clock.Now, Version = later.Version }, later);
        Assert.NotEqual(waiting.Version, later.Version);

        // null clears.
        var cleared = await ActionOk(waiting.Id, "wait", """{ "waitingOn": null }""");
        Assert.Null(cleared.WaitingOn);
        Assert.Equal(new DateTime(2026, 12, 1, 9, 0, 0), cleared.FollowUpDate);
        Assert.Equal(StatusType.Waiting, cleared.Status);
    }

    [Fact]
    public async Task Wait_with_a_waitingOn_over_200_characters_is_a_400_and_changes_nothing()
    {
        var task = await Create(new { title = "x" });

        await AssertBadRequestOn(await Action(task.Id, "wait", $$"""{ "waitingOn": "{{new string('x', 201)}}" }"""), "WaitingOn");
        AssertSame(task, await Get(task.Id));

        // 200 with spaces around them fits: the spaces are trimmed first.
        var fits = await Ok(await Action(task.Id, "wait", $$"""{ "waitingOn": "  {{new string('x', 200)}}  " }"""));
        Assert.Equal(200, fits.WaitingOn!.Length);
    }

    // ---- leaving Waiting clears the wait ---------------------------------------------

    [Theory]
    [InlineData("start")]
    [InlineData("review")]
    [InlineData("cancel")]
    [InlineData("complete")]
    public async Task Leaving_Waiting_through_an_action_clears_the_wait(string action)
    {
        var waiting = await InStatus(StatusType.Waiting);

        var left = await ActionOk(waiting.Id, action);

        Assert.NotEqual(StatusType.Waiting, left.Status);
        AssertNoWait(left);
        AssertNoWait(await Get(waiting.Id));
    }

    [Fact]
    public async Task Patching_only_the_status_away_from_Waiting_clears_the_wait()
    {
        var waiting = await InStatus(StatusType.Waiting);

        var patched = await Ok(await Patch(waiting.Id, """{ "status": "ToDo" }"""));

        Assert.Equal(StatusType.ToDo, patched.Status);
        AssertNoWait(patched);
    }

    [Fact]
    public async Task A_PUT_away_from_Waiting_clears_the_wait_and_one_that_stays_keeps_what_it_sends()
    {
        var stays = await InStatus(StatusType.Waiting);
        var leaves = await InStatus(StatusType.Waiting);

        var kept = await Ok(await Send(HttpMethod.Put, $"/api/tasks/{stays.Id}",
            """{ "title": "still waiting", "status": "Waiting", "waitingOn": "the bank" }"""));
        Assert.Equal("the bank", kept.WaitingOn);
        Assert.Null(kept.FollowUpDate); // left out of a PUT, so cleared

        var moved = await Ok(await Send(HttpMethod.Put, $"/api/tasks/{leaves.Id}", """{ "title": "moving on", "status": "InProgress" }"""));
        AssertNoWait(moved);
    }

    // ---- setting the wait through PUT, PATCH and create ------------------------------

    [Fact]
    public async Task Patching_a_wait_onto_a_task_that_is_not_Waiting_is_a_400()
    {
        var task = await InStatus(StatusType.InProgress);

        await AssertBadRequestOn(await Patch(task.Id, """{ "waitingOn": "Sam" }"""), "WaitingOn");
        await AssertBadRequestOn(await Patch(task.Id, """{ "followUpDate": "2026-11-27T09:00:00" }"""), "FollowUpDate");
        await AssertBadRequestOn(await Patch(task.Id, """{ "status": "InReview", "waitingOn": "Sam" }"""), "WaitingOn");

        AssertSame(task, await Get(task.Id));
    }

    [Fact]
    public async Task Patching_a_Waiting_task_away_from_Waiting_while_sending_a_wait_is_a_400()
    {
        var waiting = await InStatus(StatusType.Waiting);

        await AssertBadRequestOn(await Patch(waiting.Id, """{ "status": "InProgress", "waitingOn": "Sam" }"""), "WaitingOn");

        AssertSame(waiting, await Get(waiting.Id));
    }

    [Fact]
    public async Task A_patch_can_move_a_task_to_Waiting_and_set_the_wait_at_once()
    {
        var task = await Create(new { title = "x" });

        var patched = await Ok(await Patch(task.Id, """{ "status": "Waiting", "waitingOn": " Sam ", "followUpDate": "2026-11-27T09:00:00" }"""));

        Assert.Equal(StatusType.Waiting, patched.Status);
        Assert.Equal("Sam", patched.WaitingOn);
        Assert.Equal(FollowUp, patched.FollowUpDate);
    }

    [Fact]
    public async Task Patching_the_wait_of_a_Waiting_task_keeps_it_Waiting_and_leaves_the_other_field()
    {
        var waiting = await InStatus(StatusType.Waiting);

        var patched = await Ok(await Patch(waiting.Id, """{ "waitingOn": "the client" }"""));

        Assert.Equal(StatusType.Waiting, patched.Status);
        Assert.Equal("the client", patched.WaitingOn);
        Assert.Equal(FollowUp, patched.FollowUpDate);
    }

    [Fact]
    public async Task Patching_a_waitingOn_over_200_characters_is_a_400()
    {
        var waiting = await InStatus(StatusType.Waiting);

        await AssertBadRequestOn(await Patch(waiting.Id, $$"""{ "waitingOn": "{{new string('x', 201)}}" }"""), "WaitingOn");
    }

    [Fact]
    public async Task A_PUT_with_a_wait_on_a_task_that_will_not_be_Waiting_is_a_400()
    {
        var task = await Create(new { title = "x" });

        var response = await Send(HttpMethod.Put, $"/api/tasks/{task.Id}", """{ "title": "x", "status": "ToDo", "followUpDate": "2026-11-27T09:00:00" }""");

        await AssertBadRequestOn(response, "FollowUpDate");
        AssertSame(task, await Get(task.Id));
    }

    [Fact]
    public async Task Creating_a_task_with_a_wait_is_a_400()
    {
        var response = await _http.PostAsJsonAsync("/api/tasks", new { title = "x", waitingOn = "Sam" }, Json);

        await AssertBadRequestOn(response, "WaitingOn");
    }

    // ---- subtasks --------------------------------------------------------------------

    [Theory]
    [InlineData(StatusType.Waiting)]
    [InlineData(StatusType.InReview)]
    public async Task Waiting_and_InReview_subtasks_block_completing_their_parent(StatusType status)
    {
        var parent = await Create(new { title = "parent" });
        var child = await InStatus(status, new { title = "child", parentId = parent.Id });

        var response = await Action(parent.Id, "complete");

        var body = await response.Content.ReadAsStringAsync();
        await AssertConflict(response, "Task has open subtasks");
        Assert.Contains(child.Id.ToString(), body);

        await ActionOk(child.Id, "complete");
        Assert.Equal(StatusType.Done, (await ActionOk(parent.Id, "complete")).Status);
    }

    [Fact]
    public async Task Moving_a_recurring_parent_on_puts_Waiting_and_InReview_subtasks_back_to_ToDo_without_their_wait()
    {
        var parent = await Create(new { title = "weekly", dueDate = "2026-11-30T09:00:00", recurrence = "FREQ=WEEKLY" });
        var waiting = await InStatus(StatusType.Waiting, new { title = "waiting", parentId = parent.Id });
        var inReview = await InStatus(StatusType.InReview, new { title = "in review", parentId = parent.Id });
        var backlog = await InStatus(StatusType.Backlog, new { title = "backlog", status = "Backlog", parentId = parent.Id });

        await ActionOk(parent.Id, "skip"); // open subtasks don't block a skip; the reset is the same as for complete

        foreach (var id in new[] { waiting.Id, inReview.Id })
        {
            var child = await Get(id);
            Assert.Equal(StatusType.ToDo, child.Status);
            AssertNoWait(child);
        }
        Assert.Equal(StatusType.Backlog, (await Get(backlog.Id)).Status);
    }

    [Theory]
    [InlineData("Waiting")]
    [InlineData("InReview")]
    public async Task A_Waiting_or_InReview_task_cannot_go_under_a_Done_parent(string status)
    {
        var parent = await InStatus(StatusType.Done);
        var task = await Create(new { title = "x" });

        await AssertBadRequestOn(await Patch(task.Id, $$"""{ "parentId": {{parent.Id}}, "status": "{{status}}" }"""), "ParentId");
    }

    // ---- lists -----------------------------------------------------------------------

    [Fact]
    public async Task The_status_filter_finds_Waiting_and_InReview_tasks()
    {
        var tag = NewTag();
        var waiting = await InStatus(StatusType.Waiting, new { title = "w", tags = new[] { tag } });
        var inReview = await InStatus(StatusType.InReview, new { title = "r", tags = new[] { tag } });
        await Create(new { title = "todo", tags = new[] { tag } });

        Assert.Equal([waiting.Id], (await List($"tag={tag}&status=Waiting")).Select(t => t.Id));
        Assert.Equal([inReview.Id], (await List($"tag={tag}&status=InReview")).Select(t => t.Id));
        Assert.Equal([waiting.Id, inReview.Id], (await List($"tag={tag}&status=Waiting&status=InReview")).Select(t => t.Id).Order());

        var tags = (await _http.GetFromJsonAsync<List<TagResponse>>($"/api/tags?status=Waiting&status=InReview", Json))!;
        Assert.Equal(2, Assert.Single(tags, t => t.Tag == tag).Count);
    }

    [Fact]
    public async Task The_follow_up_filters_are_whole_days_and_skip_tasks_without_one()
    {
        var tag = NewTag();
        async Task<TaskResponse> WaitUntil(string? followUp)
        {
            var task = await Create(new { title = followUp ?? "none", tags = new[] { tag } });
            var body = followUp is null ? "{}" : $$"""{ "followUpDate": "{{followUp}}" }""";
            return await ActionOk(task.Id, "wait", body);
        }

        var monday = await WaitUntil("2026-11-30T17:30:00");
        var tuesday = await WaitUntil("2026-12-01T08:00:00");
        await WaitUntil(null);
        await Create(new { title = "not waiting", tags = new[] { tag } });

        Assert.Equal([monday.Id], (await List($"tag={tag}&followUpTo=2026-11-30")).Select(t => t.Id));
        Assert.Equal([tuesday.Id], (await List($"tag={tag}&followUpFrom=2026-12-01")).Select(t => t.Id));
        Assert.Equal([monday.Id, tuesday.Id], (await List($"tag={tag}&followUpFrom=2026-11-30&followUpTo=2026-12-01")).Select(t => t.Id).Order());
    }

    [Fact]
    public async Task Waiting_and_InReview_tasks_can_be_overdue()
    {
        var tag = NewTag();
        var waiting = await InStatus(StatusType.Waiting, new { title = "w", dueDate = "2026-11-23T09:00:00", tags = new[] { tag } });
        var inReview = await InStatus(StatusType.InReview, new { title = "r", dueDate = "2026-11-23T09:00:00", tags = new[] { tag } });

        Assert.Equal([waiting.Id, inReview.Id], (await List($"tag={tag}&overdue=true")).Select(t => t.Id).Order());
    }

    // ---- If-Match and races ----------------------------------------------------------

    [Theory]
    [InlineData("wait")]
    [InlineData("review")]
    public async Task The_new_actions_honour_If_Match(string action)
    {
        var created = await Create(new { title = "x" });
        await Ok(await Patch(created.Id, """{ "priority": 2 }"""));
        var current = await Get(created.Id);

        var stale = await Action(created.Id, action, ifMatch: Quoted(created));
        Assert.Equal(HttpStatusCode.PreconditionFailed, stale.StatusCode);
        AssertSame(current, await Get(created.Id));

        var fresh = await Action(created.Id, action, ifMatch: Quoted(current));
        var moved = await Ok(fresh);
        Assert.Equal(Moves[action].To, moved.Status);
        Assert.Equal(Quoted(moved), fresh.Headers.ETag!.Tag);
    }

    [Fact]
    public async Task Changing_the_wait_of_a_Waiting_task_honours_If_Match()
    {
        var waiting = await InStatus(StatusType.Waiting);

        var stale = await Action(waiting.Id, "wait", """{ "waitingOn": "someone else" }""", ifMatch: "\"0000000000000001\"");
        Assert.Equal(HttpStatusCode.PreconditionFailed, stale.StatusCode);
        AssertSame(waiting, await Get(waiting.Id));

        var fresh = await Ok(await Action(waiting.Id, "wait", """{ "waitingOn": "someone else" }""", ifMatch: Quoted(waiting)));
        Assert.Equal("someone else", fresh.WaitingOn);
    }

    // Starts the requests together and holds each at SaveChanges until all have got there.
    private async Task<HttpResponseMessage[]> Race(params Func<Task<HttpResponseMessage>>[] requests)
    {
        _api.SaveGate.Arm(requests.Length);
        return await Task.WhenAll(requests.Select(r => Task.Run(r)));
    }

    [Fact]
    public async Task Two_different_waits_at_once_let_only_one_through()
    {
        var task = await Create(new { title = "x" });

        var responses = await Race(
            () => Action(task.Id, "wait", """{ "waitingOn": "Sam" }"""),
            () => Action(task.Id, "wait", """{ "waitingOn": "Alex" }"""));

        Assert.Equal([HttpStatusCode.OK, HttpStatusCode.Conflict], responses.Select(r => r.StatusCode).Order());
        var loser = responses.Single(r => r.StatusCode == HttpStatusCode.Conflict);
        Assert.Equal("Task was changed by another request", (await loser.Content.ReadFromJsonAsync<ProblemDetails>())!.Title);

        var winner = await Ok(responses.Single(r => r.StatusCode == HttpStatusCode.OK));
        AssertSame(winner, await Get(task.Id));
    }

    [Fact]
    public async Task A_review_racing_a_wait_with_the_same_If_Match_lets_only_one_through()
    {
        var task = await Create(new { title = "x" });

        var responses = await Race(
            () => Action(task.Id, "review", ifMatch: Quoted(task)),
            () => Action(task.Id, "wait", """{ "waitingOn": "Sam" }""", ifMatch: Quoted(task)));

        Assert.Equal([HttpStatusCode.OK, HttpStatusCode.PreconditionFailed], responses.Select(r => r.StatusCode).Order());
        var after = await Get(task.Id);
        Assert.Contains(after.Status, new[] { StatusType.InReview, StatusType.Waiting });
        Assert.Equal(after.Status == StatusType.Waiting ? "Sam" : null, after.WaitingOn);
    }

    // ---- OpenAPI ---------------------------------------------------------------------

    [Fact]
    public async Task The_OpenAPI_document_describes_the_new_statuses_actions_and_fields()
    {
        var doc = await _http.GetFromJsonAsync<JsonElement>("/openapi/v1.json");
        var paths = doc.GetProperty("paths");
        var schemas = doc.GetProperty("components").GetProperty("schemas");

        foreach (var action in new[] { "wait", "review" })
            Assert.True(paths.GetProperty($"/api/Tasks/{{id}}/{action}").GetProperty("post").TryGetProperty("summary", out _));

        var waitBody = paths.GetProperty("/api/Tasks/{id}/wait").GetProperty("post").GetProperty("requestBody").GetProperty("content");
        Assert.Equal("#/components/schemas/WaitRequest", waitBody.GetProperty("application/json").GetProperty("schema").GetProperty("$ref").GetString());
        Assert.True(schemas.GetProperty("WaitRequest").GetProperty("properties").TryGetProperty("waitingOn", out _));
        Assert.True(schemas.GetProperty("WaitRequest").GetProperty("properties").TryGetProperty("followUpDate", out _));

        var statuses = schemas.GetProperty("StatusType").GetProperty("enum").EnumerateArray().Select(e => e.GetString()).ToList();
        Assert.Contains("Waiting", statuses);
        Assert.Contains("InReview", statuses);

        foreach (var schema in new[] { "TaskResponse", "TaskPatchRequest", "UpdateTaskRequest" })
        {
            var properties = schemas.GetProperty(schema).GetProperty("properties");
            Assert.True(properties.TryGetProperty("waitingOn", out _), schema);
            Assert.True(properties.TryGetProperty("followUpDate", out _), schema);
        }
    }
}
