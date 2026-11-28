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
/// End-to-end tests for milestones: real HTTP requests into the real app and a real SQL Server.
/// The tests share one database, so each makes its own group (names are unique per group, and a
/// group has one Active milestone) and only one test touches milestones that have no group.
/// </summary>
public class MilestonesApiTests : IClassFixture<ApiFixture>
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    private static readonly DateTime T0 = new(2026, 11, 24, 9, 0, 0);

    private readonly ApiFixture _api;
    private readonly HttpClient _http;

    public MilestonesApiTests(ApiFixture api)
    {
        _api = api;
        _http = api.CreateClient();
        _api.Clock.Now = T0;
    }

    // ---- helpers -------------------------------------------------------------------

    private static string NewName() => "m" + Guid.NewGuid().ToString("N")[..12];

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

    private static async Task<string?> ProblemTitle(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<ProblemDetails>())!.Title;

    private static async Task<string[]> ErrorFields(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errors").EnumerateObject().Select(p => p.Name).ToArray();

    private async Task<GroupResponse> CreateGroup()
    {
        var response = await Send(HttpMethod.Post, "/api/groups", new { name = NewName() });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return await Body<GroupResponse>(response);
    }

    private async Task<GroupResponse> GetGroup(int id) =>
        (await _http.GetFromJsonAsync<GroupResponse>($"/api/groups/{id}", Json))!;

    private async Task<MilestoneResponse> CreateMilestone(object body)
    {
        var response = await Send(HttpMethod.Post, "/api/milestones", body);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return await Body<MilestoneResponse>(response);
    }

    private Task<MilestoneResponse> CreateMilestone(int groupId, string? name = null, string? status = null, DateTime? target = null) =>
        CreateMilestone(new { name = name ?? NewName(), groupId, status = status ?? "Planned", targetDate = target });

    private async Task<MilestoneResponse> GetMilestone(int id) =>
        (await _http.GetFromJsonAsync<MilestoneResponse>($"/api/milestones/{id}", Json))!;

    private Task<HttpResponseMessage> Reach(int id, object? body = null, string? ifMatch = null) =>
        Send(HttpMethod.Post, $"/api/milestones/{id}/reach", body, ifMatch);

    private async Task<MilestoneResponse> ReachOk(int id, object? body = null)
    {
        var response = await Reach(id, body);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await Body<MilestoneResponse>(response);
    }

    private async Task<TaskResponse> CreateTask(object body)
    {
        var response = await Send(HttpMethod.Post, "/api/tasks", body);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return await Body<TaskResponse>(response);
    }

    private async Task<TaskResponse> GetTask(int id) =>
        (await _http.GetFromJsonAsync<TaskResponse>($"/api/tasks/{id}", Json))!;

    private async Task<TaskResponse> Complete(int id)
    {
        var response = await Send(HttpMethod.Post, $"/api/tasks/{id}/complete");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await Body<TaskResponse>(response);
    }

    private async Task<TaskResponse> Cancel(int id)
    {
        var response = await Send(HttpMethod.Post, $"/api/tasks/{id}/cancel");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await Body<TaskResponse>(response);
    }

    private Task<HttpResponseMessage> SetMilestone(int taskId, object body, string? ifMatch = null) =>
        Send(HttpMethod.Put, $"/api/tasks/{taskId}/milestone", body, ifMatch);

    private async Task<List<NoteResponse>> Notes(int taskId) =>
        (await _http.GetFromJsonAsync<NoteListResponse>($"/api/tasks/{taskId}/notes", Json))!.Items.ToList();

    private async Task<List<int>> TaskIdsOn(int milestoneId) =>
        (await _http.GetFromJsonAsync<TaskListResponse>($"/api/tasks?milestoneId={milestoneId}", Json))!.Items.Select(t => t.Id).Order().ToList();

    // ---- create, read -----------------------------------------------------------------

    [Fact]
    public async Task Creating_a_milestone_returns_201_with_a_location_an_ETag_and_the_stored_fields()
    {
        var group = await CreateGroup();
        var name = NewName();

        var response = await Send(HttpMethod.Post, "/api/milestones", new
        {
            name = $"  {name}  ",
            kind = " release ",
            description = "  first fix  ",
            targetDate = "2026-12-01T17:00:00",
            groupId = group.Id,
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var milestone = await Body<MilestoneResponse>(response);
        Assert.Equal($"/api/milestones/{milestone.Id}", response.Headers.Location!.AbsolutePath, ignoreCase: true);
        Assert.Equal(Quoted(milestone.Version), response.Headers.ETag?.Tag);
        Assert.Matches("^[0-9A-F]{16}$", milestone.Version);
        Assert.Equal(name, milestone.Name);
        Assert.Equal("release", milestone.Kind);
        Assert.Equal("first fix", milestone.Description);
        Assert.Equal(new DateTime(2026, 12, 1, 17, 0, 0), milestone.TargetDate);
        Assert.Equal(MilestoneStatus.Planned, milestone.Status);
        Assert.Null(milestone.ReachedAt);
        Assert.Equal(group.Id, milestone.GroupId);

        var read = await Send(HttpMethod.Get, $"/api/milestones/{milestone.Id}");
        Assert.Equal(Quoted(milestone.Version), read.Headers.ETag?.Tag);
        Assert.Equal(JsonSerializer.Serialize(milestone, Json), JsonSerializer.Serialize(await Body<MilestoneResponse>(read), Json));
    }

    [Fact]
    public async Task A_milestone_needs_only_a_name_and_the_status_goes_over_the_wire_as_a_name()
    {
        var response = await Send(HttpMethod.Post, "/api/milestones", new { name = NewName(), groupId = (await CreateGroup()).Id });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var raw = (await response.Content.ReadFromJsonAsync<JsonElement>());
        Assert.Equal("Planned", raw.GetProperty("status").GetString());
        Assert.Equal(JsonValueKind.Null, raw.GetProperty("targetDate").ValueKind);
        Assert.Equal(JsonValueKind.Null, raw.GetProperty("reachedAt").ValueKind);
    }

    [Fact]
    public async Task An_unknown_milestone_is_a_404_on_every_verb()
    {
        Assert.Equal(HttpStatusCode.NotFound, (await Send(HttpMethod.Get, "/api/milestones/2000000000")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Send(HttpMethod.Put, "/api/milestones/2000000000", new { name = "x" })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Send(HttpMethod.Delete, "/api/milestones/2000000000")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Reach(2000000000)).StatusCode);
    }

    [Fact]
    public async Task Invalid_milestones_are_a_400_listing_each_field()
    {
        var group = await CreateGroup();

        var tooLong = await Send(HttpMethod.Post, "/api/milestones", new
        {
            name = new string('n', 101),
            kind = new string('k', 51),
            description = new string('d', 501),
            groupId = group.Id,
        });
        Assert.Equal(HttpStatusCode.BadRequest, tooLong.StatusCode);
        var fields = (await ErrorFields(tooLong)).Select(f => f.ToLowerInvariant()).ToArray();
        Assert.Contains("name", fields);
        Assert.Contains("kind", fields);
        Assert.Contains("description", fields);

        Assert.Equal(HttpStatusCode.BadRequest, (await Send(HttpMethod.Post, "/api/milestones", new { groupId = group.Id })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Send(HttpMethod.Post, "/api/milestones", new { name = "" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Send(HttpMethod.Post, "/api/milestones", new { name = NewName(), status = "Finished" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Send(HttpMethod.Post, "/api/milestones", new { name = NewName(), status = 1 })).StatusCode);

        // The limits themselves are allowed.
        var atLimit = await Send(HttpMethod.Post, "/api/milestones", new
        {
            name = new string('n', 100),
            kind = new string('k', 50),
            description = new string('d', 500),
            groupId = group.Id,
        });
        Assert.Equal(HttpStatusCode.Created, atLimit.StatusCode);
    }

    [Fact]
    public async Task A_group_that_does_not_exist_is_a_400_on_GroupId()
    {
        var response = await Send(HttpMethod.Post, "/api/milestones", new { name = NewName(), groupId = 2000000000 });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains(await ErrorFields(response), f => string.Equals(f, "GroupId", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task A_milestone_cannot_be_created_or_updated_to_Reached()
    {
        var group = await CreateGroup();

        var create = await Send(HttpMethod.Post, "/api/milestones", new { name = NewName(), groupId = group.Id, status = "Reached" });
        Assert.Equal(HttpStatusCode.BadRequest, create.StatusCode);
        Assert.Contains(await ErrorFields(create), f => string.Equals(f, "Status", StringComparison.OrdinalIgnoreCase));

        var milestone = await CreateMilestone(group.Id);
        var update = await Send(HttpMethod.Put, $"/api/milestones/{milestone.Id}", new { name = milestone.Name, groupId = group.Id, status = "Reached" });
        Assert.Equal(HttpStatusCode.BadRequest, update.StatusCode);
        Assert.Equal(MilestoneStatus.Planned, (await GetMilestone(milestone.Id)).Status);
    }

    [Fact]
    public async Task Names_are_unique_within_a_group_ignoring_case_but_not_across_groups()
    {
        var group = await CreateGroup();
        var other = await CreateGroup();
        var name = NewName();
        await CreateMilestone(group.Id, name);

        var clash = await Send(HttpMethod.Post, "/api/milestones", new { name = name.ToUpperInvariant(), groupId = group.Id });
        Assert.Equal(HttpStatusCode.Conflict, clash.StatusCode);
        Assert.Equal("Milestone name already used", await ProblemTitle(clash));

        await CreateMilestone(other.Id, name);

        // Renaming onto a sibling's name is a conflict too; keeping its own name (in another case) is not.
        var second = await CreateMilestone(group.Id);
        Assert.Equal(HttpStatusCode.Conflict, (await Send(HttpMethod.Put, $"/api/milestones/{second.Id}", new { name, groupId = group.Id })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Send(HttpMethod.Put, $"/api/milestones/{second.Id}", new { name = second.Name.ToUpperInvariant(), groupId = group.Id })).StatusCode);
    }

    // ---- update, list, delete -----------------------------------------------------------

    [Fact]
    public async Task Update_replaces_every_field_and_anything_left_out_is_cleared()
    {
        var group = await CreateGroup();
        var other = await CreateGroup();
        var created = await CreateMilestone(new
        {
            name = NewName(),
            kind = "release",
            description = "old",
            targetDate = "2026-12-01T00:00:00",
            status = "Active",
            groupId = group.Id,
        });

        var response = await Send(HttpMethod.Put, $"/api/milestones/{created.Id}", new { name = "renamed " + created.Name, groupId = other.Id });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var updated = await Body<MilestoneResponse>(response);
        Assert.Equal("renamed " + created.Name, updated.Name);
        Assert.Null(updated.Kind);
        Assert.Null(updated.Description);
        Assert.Null(updated.TargetDate);
        Assert.Equal(MilestoneStatus.Planned, updated.Status);
        Assert.Equal(other.Id, updated.GroupId);
        Assert.NotEqual(created.Version, updated.Version);
        Assert.Equal(Quoted(updated.Version), response.Headers.ETag?.Tag);
        Assert.Equal(updated.Version, (await GetMilestone(created.Id)).Version);
    }

    [Fact]
    public async Task The_list_is_sorted_by_target_date_with_undated_last_then_id_and_filters_by_group_and_status()
    {
        var group = await CreateGroup();
        var undatedFirst = await CreateMilestone(group.Id);
        var late = await CreateMilestone(group.Id, target: new DateTime(2027, 3, 1));
        var undatedSecond = await CreateMilestone(group.Id);
        var early = await CreateMilestone(group.Id, target: new DateTime(2026, 12, 1), status: "Active");
        var tied = await CreateMilestone(group.Id, target: new DateTime(2026, 12, 1));
        var reached = await CreateMilestone(group.Id, target: new DateTime(2026, 1, 1));
        await ReachOk(reached.Id);
        var otherGroup = await CreateGroup();
        await CreateMilestone(otherGroup.Id);

        async Task<int[]> List(string query) =>
            (await _http.GetFromJsonAsync<List<MilestoneResponse>>($"/api/milestones{query}", Json))!.Select(m => m.Id).ToArray();

        Assert.Equal([reached.Id, early.Id, tied.Id, late.Id, undatedFirst.Id, undatedSecond.Id], await List($"?groupId={group.Id}"));
        Assert.Equal([early.Id], await List($"?groupId={group.Id}&status=Active"));
        Assert.Equal([reached.Id], await List($"?groupId={group.Id}&status=Reached"));
        Assert.Equal([early.Id, tied.Id, late.Id, undatedFirst.Id, undatedSecond.Id], await List($"?groupId={group.Id}&status=Planned&status=Active"));
        Assert.Empty(await List("?groupId=2000000000"));

        var all = await List("");
        Assert.Contains(otherGroup.Id, (await _http.GetFromJsonAsync<List<MilestoneResponse>>("/api/milestones", Json))!.Select(m => m.GroupId!.Value));
        Assert.True(all.Length >= 7);

        Assert.Equal(HttpStatusCode.BadRequest, (await Send(HttpMethod.Get, "/api/milestones?status=Finished")).StatusCode);
    }

    [Fact]
    public async Task Delete_removes_a_milestone_and_it_is_gone()
    {
        var milestone = await CreateMilestone((await CreateGroup()).Id);

        Assert.Equal(HttpStatusCode.NoContent, (await Send(HttpMethod.Delete, $"/api/milestones/{milestone.Id}")).StatusCode);

        Assert.Equal(HttpStatusCode.NotFound, (await Send(HttpMethod.Get, $"/api/milestones/{milestone.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Send(HttpMethod.Delete, $"/api/milestones/{milestone.Id}")).StatusCode);
    }

    [Fact]
    public async Task Delete_is_a_409_while_any_task_points_at_the_milestone_open_Done_or_Cancelled()
    {
        var group = await CreateGroup();
        var milestone = await CreateMilestone(group.Id);
        var open = await CreateTask(new { title = "open", milestoneId = milestone.Id });
        var done = await CreateTask(new { title = "done", milestoneId = milestone.Id });
        await Complete(done.Id);
        var cancelled = await CreateTask(new { title = "cancelled", milestoneId = milestone.Id });
        await Cancel(cancelled.Id);

        var blocked = await Send(HttpMethod.Delete, $"/api/milestones/{milestone.Id}");
        Assert.Equal(HttpStatusCode.Conflict, blocked.StatusCode);
        Assert.Equal("Milestone has tasks", await ProblemTitle(blocked));

        // Even the finished and dropped ones count, until each is moved off the milestone.
        foreach (var task in new[] { open, done, cancelled })
        {
            Assert.Equal(HttpStatusCode.Conflict, (await Send(HttpMethod.Delete, $"/api/milestones/{milestone.Id}")).StatusCode);
            Assert.Equal(HttpStatusCode.OK, (await SetMilestone(task.Id, new { milestoneId = (int?)null })).StatusCode);
        }

        Assert.Equal(HttpStatusCode.NoContent, (await Send(HttpMethod.Delete, $"/api/milestones/{milestone.Id}")).StatusCode);
    }

    [Fact]
    public async Task A_group_with_milestones_cannot_be_deleted_until_they_are_gone()
    {
        var group = await CreateGroup();
        var milestone = await CreateMilestone(group.Id);

        var blocked = await Send(HttpMethod.Delete, $"/api/groups/{group.Id}");
        Assert.Equal(HttpStatusCode.Conflict, blocked.StatusCode);
        Assert.Equal("Group has milestones", await ProblemTitle(blocked));

        await Send(HttpMethod.Delete, $"/api/milestones/{milestone.Id}");
        Assert.Equal(HttpStatusCode.NoContent, (await Send(HttpMethod.Delete, $"/api/groups/{group.Id}")).StatusCode);
    }

    // ---- If-Match ----------------------------------------------------------------------

    [Fact]
    public async Task A_stale_If_Match_gets_412_on_update_delete_and_reach_and_changes_nothing()
    {
        var group = await CreateGroup();
        var milestone = await CreateMilestone(group.Id);
        var stale = Quoted(milestone.Version);
        var current = await Body<MilestoneResponse>(await Send(HttpMethod.Put, $"/api/milestones/{milestone.Id}", new { name = milestone.Name, groupId = group.Id, description = "second" }));

        var update = await Send(HttpMethod.Put, $"/api/milestones/{milestone.Id}", new { name = milestone.Name, groupId = group.Id, description = "mine" }, stale);
        var delete = await Send(HttpMethod.Delete, $"/api/milestones/{milestone.Id}", ifMatch: stale);
        var reach = await Reach(milestone.Id, ifMatch: stale);

        foreach (var response in new[] { update, delete, reach })
        {
            Assert.Equal(HttpStatusCode.PreconditionFailed, response.StatusCode);
            Assert.Equal("Milestone has changed", await ProblemTitle(response));
        }
        var after = await GetMilestone(milestone.Id);
        Assert.Equal("second", after.Description);
        Assert.Equal(MilestoneStatus.Planned, after.Status);
        Assert.Equal(current.Version, after.Version);

        // The current ETag, a list that includes it and * all work; a weak tag never does.
        Assert.Equal(HttpStatusCode.PreconditionFailed,
            (await Send(HttpMethod.Put, $"/api/milestones/{milestone.Id}", new { name = milestone.Name, groupId = group.Id }, $"W/{Quoted(current.Version)}")).StatusCode);
        var ok = await Send(HttpMethod.Put, $"/api/milestones/{milestone.Id}", new { name = milestone.Name, groupId = group.Id }, $"\"0000000000000001\", {Quoted(current.Version)}");
        Assert.Equal(HttpStatusCode.OK, ok.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Send(HttpMethod.Put, $"/api/milestones/{milestone.Id}", new { name = milestone.Name, groupId = group.Id }, "*")).StatusCode);

        var latest = await GetMilestone(milestone.Id);
        Assert.Equal(HttpStatusCode.OK, (await Reach(milestone.Id, ifMatch: Quoted(latest.Version))).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await Send(HttpMethod.Delete, $"/api/milestones/{milestone.Id}", ifMatch: "*")).StatusCode);
    }

    [Fact]
    public async Task Every_write_to_a_milestone_moves_its_version()
    {
        var group = await CreateGroup();
        var milestone = await CreateMilestone(group.Id);
        var seen = new HashSet<string> { milestone.Version };

        var same = await Body<MilestoneResponse>(await Send(HttpMethod.Put, $"/api/milestones/{milestone.Id}", new { name = milestone.Name, groupId = group.Id }));
        Assert.True(seen.Add(same.Version), "a PUT of the same values is still a write");

        var reached = await ReachOk(milestone.Id);
        Assert.True(seen.Add(reached.Version));
    }

    // ---- the one Active milestone per group ---------------------------------------------

    [Fact]
    public async Task A_group_can_have_only_one_Active_milestone_on_create_and_update()
    {
        var group = await CreateGroup();
        var other = await CreateGroup();
        var first = await CreateMilestone(group.Id, status: "Active");

        var second = await Send(HttpMethod.Post, "/api/milestones", new { name = NewName(), groupId = group.Id, status = "Active" });
        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
        Assert.Equal("Group already has an active milestone", await ProblemTitle(second));

        // Planned beside it is fine, an Active one in another group is fine, and activating the Planned one is not.
        var planned = await CreateMilestone(group.Id);
        await CreateMilestone(other.Id, status: "Active");
        var activate = await Send(HttpMethod.Put, $"/api/milestones/{planned.Id}", new { name = planned.Name, groupId = group.Id, status = "Active" });
        Assert.Equal(HttpStatusCode.Conflict, activate.StatusCode);
        Assert.Equal(MilestoneStatus.Planned, (await GetMilestone(planned.Id)).Status);

        // The Active milestone can be saved as Active again; once it is Planned the other can take over.
        Assert.Equal(HttpStatusCode.OK, (await Send(HttpMethod.Put, $"/api/milestones/{first.Id}", new { name = first.Name, groupId = group.Id, status = "Active" })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Send(HttpMethod.Put, $"/api/milestones/{first.Id}", new { name = first.Name, groupId = group.Id, status = "Planned" })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Send(HttpMethod.Put, $"/api/milestones/{planned.Id}", new { name = planned.Name, groupId = group.Id, status = "Active" })).StatusCode);
    }

    [Fact]
    public async Task Reaching_the_Active_milestone_frees_the_slot()
    {
        var group = await CreateGroup();
        var first = await CreateMilestone(group.Id, status: "Active");

        await ReachOk(first.Id);

        Assert.Equal(HttpStatusCode.Created, (await Send(HttpMethod.Post, "/api/milestones", new { name = NewName(), groupId = group.Id, status = "Active" })).StatusCode);
    }

    [Fact]
    public async Task A_Reached_milestone_can_be_edited_and_can_go_back_to_Planned_or_Active_which_clears_ReachedAt()
    {
        var group = await CreateGroup();
        var milestone = await CreateMilestone(group.Id);
        _api.Clock.Now = T0.AddDays(2);
        var reached = await ReachOk(milestone.Id);
        Assert.Equal(T0.AddDays(2), reached.ReachedAt);

        // Editing it while it stays Reached keeps ReachedAt.
        var edited = await Body<MilestoneResponse>(await Send(HttpMethod.Put, $"/api/milestones/{milestone.Id}",
            new { name = milestone.Name, groupId = group.Id, status = "Reached", description = "shipped" }));
        Assert.Equal(MilestoneStatus.Reached, edited.Status);
        Assert.Equal(reached.ReachedAt, edited.ReachedAt);
        Assert.Equal("shipped", edited.Description);

        var active = await Body<MilestoneResponse>(await Send(HttpMethod.Put, $"/api/milestones/{milestone.Id}",
            new { name = milestone.Name, groupId = group.Id, status = "Active" }));
        Assert.Equal(MilestoneStatus.Active, active.Status);
        Assert.Null(active.ReachedAt);

        await ReachOk(milestone.Id);
        var planned = await Body<MilestoneResponse>(await Send(HttpMethod.Put, $"/api/milestones/{milestone.Id}",
            new { name = milestone.Name, groupId = group.Id }));
        Assert.Equal(MilestoneStatus.Planned, planned.Status);
        Assert.Null(planned.ReachedAt);
    }

    [Fact]
    public async Task Milestones_without_a_group_count_as_one_group_for_the_Active_rule()
    {
        // The only test that uses milestones without a group, since they would clash across tests.
        var first = await CreateMilestone(new { name = NewName(), status = "Active" });
        try
        {
            var second = await Send(HttpMethod.Post, "/api/milestones", new { name = NewName(), status = "Active" });
            Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
            Assert.Equal("Group already has an active milestone", await ProblemTitle(second));

            Assert.Equal(HttpStatusCode.Created, (await Send(HttpMethod.Post, "/api/milestones", new { name = NewName(), groupId = (await CreateGroup()).Id, status = "Active" })).StatusCode);
        }
        finally
        {
            await Send(HttpMethod.Delete, $"/api/milestones/{first.Id}");
        }
    }

    [Fact]
    public async Task The_database_holds_the_one_Active_rule_too_so_a_race_cannot_break_it()
    {
        var group = await CreateGroup();
        using var scope = _api.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<TaskDbContext>();
        db.Milestones.Add(new Milestone { Name = NewName(), GroupId = group.Id, Status = MilestoneStatus.Active });
        db.Milestones.Add(new Milestone { Name = NewName(), GroupId = group.Id, Status = MilestoneStatus.Active });

        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }

    // ---- reaching a milestone ---------------------------------------------------------------

    // ---- milestones together with the Waiting / InReview statuses --------------------

    [Fact]
    public async Task Reach_moves_Waiting_and_InReview_tasks_and_keeps_the_wait()
    {
        var group = await CreateGroup();
        var current = await CreateMilestone(group.Id, target: new DateTime(2026, 12, 1));
        var next = await CreateMilestone(group.Id, target: new DateTime(2026, 12, 15));

        var waiting = await CreateTask(new { title = "waiting", milestoneId = current.Id });
        var follow = new DateTime(2026, 12, 3, 10, 0, 0);
        Assert.Equal(HttpStatusCode.OK, (await Send(HttpMethod.Post, $"/api/tasks/{waiting.Id}/wait", new { waitingOn = "Sam", followUpDate = follow })).StatusCode);
        var inReview = await CreateTask(new { title = "in review", milestoneId = current.Id });
        Assert.Equal(HttpStatusCode.OK, (await Send(HttpMethod.Post, $"/api/tasks/{inReview.Id}/review")).StatusCode);

        await ReachOk(current.Id);

        var movedWaiting = await GetTask(waiting.Id);
        Assert.Equal(next.Id, movedWaiting.MilestoneId);
        Assert.Equal(StatusType.Waiting, movedWaiting.Status);
        Assert.Equal("Sam", movedWaiting.WaitingOn);
        Assert.Equal(follow, movedWaiting.FollowUpDate);

        var movedReview = await GetTask(inReview.Id);
        Assert.Equal(next.Id, movedReview.MilestoneId);
        Assert.Equal(StatusType.InReview, movedReview.Status);
        Assert.Single(await Notes(inReview.Id));
    }

    [Fact]
    public async Task Status_moves_keep_the_milestone_even_when_it_is_Reached()
    {
        var group = await CreateGroup();
        var milestone = await CreateMilestone(group.Id);
        var task = await CreateTask(new { title = "t", milestoneId = milestone.Id });
        await ReachOk(milestone.Id, new { moveOpenTasksTo = (await CreateMilestone(group.Id)).Id });

        // Put it back on the Reached milestone (allowed), then walk it through the statuses.
        Assert.Equal(HttpStatusCode.OK, (await SetMilestone(task.Id, new { milestoneId = milestone.Id })).StatusCode);
        foreach (var action in new[] { "wait", "review", "start", "wait" })
        {
            var response = await Send(HttpMethod.Post, $"/api/tasks/{task.Id}/{action}");
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Equal(milestone.Id, (await Body<TaskResponse>(response)).MilestoneId);
        }
    }

    [Fact]
    public async Task Patching_only_the_milestone_of_a_Waiting_task_keeps_the_wait()
    {
        var group = await CreateGroup();
        var milestone = await CreateMilestone(group.Id);
        var task = await CreateTask(new { title = "t" });
        await Send(HttpMethod.Post, $"/api/tasks/{task.Id}/wait", new { waitingOn = "the printer" });

        var request = new HttpRequestMessage(HttpMethod.Patch, $"/api/tasks/{task.Id}")
        {
            Content = new StringContent($"{{\"milestoneId\":{milestone.Id}}}", System.Text.Encoding.UTF8, "application/merge-patch+json"),
        };
        var response = await _http.SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var patched = await Body<TaskResponse>(response);
        Assert.Equal(milestone.Id, patched.MilestoneId);
        Assert.Equal(StatusType.Waiting, patched.Status);
        Assert.Equal("the printer", patched.WaitingOn);
    }

    [Fact]
    public async Task Reach_moves_the_target_milestones_version_on()
    {
        // The target is written too, so a reach racing a reach (or edit) of the target fails cleanly.
        var group = await CreateGroup();
        var current = await CreateMilestone(group.Id, target: new DateTime(2026, 12, 1));
        var next = await CreateMilestone(group.Id, target: new DateTime(2026, 12, 15));
        await CreateTask(new { title = "t", milestoneId = current.Id });

        await ReachOk(current.Id);

        var after = await GetMilestone(next.Id);
        Assert.NotEqual(next.Version, after.Version);
        Assert.Equal(HttpStatusCode.PreconditionFailed, (await Reach(next.Id, ifMatch: Quoted(next.Version))).StatusCode);
    }

    [Fact]
    public async Task Reach_moves_open_tasks_to_the_next_milestone_leaves_Done_and_Cancelled_and_adds_Log_notes()
    {
        var group = await CreateGroup();
        var current = await CreateMilestone(group.Id, "v0.29.1", "Active", new DateTime(2026, 12, 1));
        var next = await CreateMilestone(group.Id, target: new DateTime(2026, 12, 15));
        await CreateMilestone(group.Id, target: new DateTime(2027, 6, 1));

        var todo = await CreateTask(new { title = "todo", milestoneId = current.Id });
        var backlog = await CreateTask(new { title = "backlog", status = "Backlog", milestoneId = current.Id });
        var started = await CreateTask(new { title = "started", milestoneId = current.Id });
        await Send(HttpMethod.Post, $"/api/tasks/{started.Id}/start");
        var done = await Complete((await CreateTask(new { title = "done", milestoneId = current.Id })).Id);
        var cancelled = await Cancel((await CreateTask(new { title = "cancelled", milestoneId = current.Id })).Id);
        var alreadyThere = await CreateTask(new { title = "already there", milestoneId = next.Id });

        _api.Clock.Now = T0.AddDays(3);
        var response = await Reach(current.Id);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var reached = await Body<MilestoneResponse>(response);
        Assert.Equal(MilestoneStatus.Reached, reached.Status);
        Assert.Equal(T0.AddDays(3), reached.ReachedAt);
        Assert.Equal(Quoted(reached.Version), response.Headers.ETag?.Tag);
        Assert.Equal(reached.Version, (await GetMilestone(current.Id)).Version);

        // Open tasks (whatever their open status) moved; Done and Cancelled stayed as history.
        Assert.Equal([done.Id, cancelled.Id], await TaskIdsOn(current.Id));
        Assert.Equal([todo.Id, backlog.Id, started.Id, alreadyThere.Id], await TaskIdsOn(next.Id));
        Assert.Equal(StatusType.Done, (await GetTask(done.Id)).Status);
        Assert.Equal(StatusType.Cancelled, (await GetTask(cancelled.Id)).Status);

        // Each moved task has one Log note; the others have none.
        foreach (var moved in new[] { todo, backlog, started })
        {
            var note = Assert.Single(await Notes(moved.Id));
            Assert.Equal(NoteKind.Log, note.Kind);
            Assert.Equal("Moved from milestone 'v0.29.1' when it was reached.", note.Body);
            Assert.Equal(T0.AddDays(3), note.CreatedAt);
        }
        Assert.Empty(await Notes(done.Id));
        Assert.Empty(await Notes(cancelled.Id));
        Assert.Empty(await Notes(alreadyThere.Id));
    }

    [Fact]
    public async Task Moved_tasks_keep_their_UpdatedAt_but_get_a_new_version()
    {
        var group = await CreateGroup();
        var current = await CreateMilestone(group.Id);
        await CreateMilestone(group.Id);
        var task = await CreateTask(new { title = "moves", milestoneId = current.Id });

        _api.Clock.Now = T0.AddDays(5);
        await ReachOk(current.Id);

        var moved = await GetTask(task.Id);
        Assert.NotEqual(current.Id, moved.MilestoneId);
        Assert.Equal(task.UpdatedAt, moved.UpdatedAt);
        Assert.NotEqual(task.Version, moved.Version);

        // So an If-Match held from before the move no longer matches.
        var stale = await Send(HttpMethod.Put, $"/api/tasks/{task.Id}", new { title = "moves", status = "ToDo" }, Quoted(task.Version));
        Assert.Equal(HttpStatusCode.PreconditionFailed, stale.StatusCode);
    }

    [Fact]
    public async Task Reach_honours_an_explicit_target()
    {
        var group = await CreateGroup();
        var current = await CreateMilestone(group.Id, target: new DateTime(2026, 12, 1));
        await CreateMilestone(group.Id, target: new DateTime(2026, 12, 2));
        var chosen = await CreateMilestone(group.Id, target: new DateTime(2030, 1, 1));
        var task = await CreateTask(new { title = "t", milestoneId = current.Id });

        await ReachOk(current.Id, new { moveOpenTasksTo = chosen.Id });

        Assert.Equal(chosen.Id, (await GetTask(task.Id)).MilestoneId);
    }

    [Fact]
    public async Task Reach_with_open_tasks_and_no_next_milestone_is_a_409_that_changes_nothing_and_an_explicit_target_fixes_it()
    {
        var group = await CreateGroup();
        var other = await CreateGroup();
        var current = await CreateMilestone(group.Id, status: "Active");
        var alreadyReached = await CreateMilestone(group.Id);
        await ReachOk(alreadyReached.Id);
        await CreateMilestone(other.Id); // another group's milestone is not "next"
        var task = await CreateTask(new { title = "t", milestoneId = current.Id });

        var response = await Reach(current.Id);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal("Milestone has open tasks", problem!.Title);
        Assert.Contains("moveOpenTasksTo", problem.Detail);
        var after = await GetMilestone(current.Id);
        Assert.Equal(MilestoneStatus.Active, after.Status);
        Assert.Null(after.ReachedAt);
        Assert.Equal(current.Version, after.Version);
        Assert.Equal(current.Id, (await GetTask(task.Id)).MilestoneId);
        Assert.Empty(await Notes(task.Id));

        // Creating a milestone is enough, and so is naming another group's milestone.
        var created = await CreateMilestone(group.Id);
        await ReachOk(current.Id);
        Assert.Equal(created.Id, (await GetTask(task.Id)).MilestoneId);
    }

    [Fact]
    public async Task Reach_with_no_open_tasks_needs_no_next_milestone()
    {
        var group = await CreateGroup();
        var current = await CreateMilestone(group.Id, status: "Active");
        var done = await Complete((await CreateTask(new { title = "done", milestoneId = current.Id })).Id);

        var reached = await ReachOk(current.Id);

        Assert.Equal(MilestoneStatus.Reached, reached.Status);
        Assert.Equal(current.Id, (await GetTask(done.Id)).MilestoneId);
    }

    [Fact]
    public async Task Reach_is_idempotent_the_second_call_is_a_200_and_changes_nothing()
    {
        var group = await CreateGroup();
        var current = await CreateMilestone(group.Id);
        var next = await CreateMilestone(group.Id);
        var task = await CreateTask(new { title = "t", milestoneId = current.Id });
        var first = await ReachOk(current.Id);
        _api.Clock.Now = T0.AddDays(10);

        // A body asking to move tasks changes nothing either: it was already reached.
        var again = await ReachOk(current.Id, new { moveOpenTasksTo = next.Id });

        Assert.Equal(first.ReachedAt, again.ReachedAt);
        Assert.Equal(first.Version, again.Version);
        Assert.Single(await Notes(task.Id));

        // The task is open on another milestone now; reaching the first again does not pull it back.
        Assert.Equal(next.Id, (await GetTask(task.Id)).MilestoneId);
    }

    [Fact]
    public async Task Reach_validates_an_explicit_target_with_a_400_on_MoveOpenTasksTo()
    {
        var group = await CreateGroup();
        var current = await CreateMilestone(group.Id);
        var reached = await CreateMilestone(group.Id);
        await ReachOk(reached.Id);
        var task = await CreateTask(new { title = "t", milestoneId = current.Id });

        foreach (var target in new[] { current.Id, 2000000000, reached.Id })
        {
            var response = await Reach(current.Id, new { moveOpenTasksTo = target });
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            Assert.Contains(await ErrorFields(response), f => string.Equals(f, "MoveOpenTasksTo", StringComparison.OrdinalIgnoreCase));
        }

        Assert.Equal(MilestoneStatus.Planned, (await GetMilestone(current.Id)).Status);
        Assert.Equal(current.Id, (await GetTask(task.Id)).MilestoneId);
    }

    [Fact]
    public async Task Reach_takes_no_body_an_empty_body_or_an_empty_object()
    {
        var group = await CreateGroup();
        var a = await CreateMilestone(group.Id);
        var b = await CreateMilestone(group.Id);
        var c = await CreateMilestone(group.Id);

        Assert.Equal(HttpStatusCode.OK, (await Reach(a.Id)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Reach(b.Id, new { })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await _http.PostAsync($"/api/milestones/{c.Id}/reach", new StringContent("", System.Text.Encoding.UTF8, "application/json"))).StatusCode);
    }

    // ---- milestoneId on tasks -------------------------------------------------------------

    [Fact]
    public async Task A_task_can_be_created_with_a_milestone_and_the_response_carries_it()
    {
        var milestone = await CreateMilestone((await CreateGroup()).Id);

        var task = await CreateTask(new { title = "aimed", milestoneId = milestone.Id });

        Assert.Equal(milestone.Id, task.MilestoneId);
        Assert.Equal(milestone.Id, (await GetTask(task.Id)).MilestoneId);
        Assert.Null((await CreateTask(new { title = "free" })).MilestoneId);
    }

    [Fact]
    public async Task A_milestone_that_does_not_exist_is_a_400_on_MilestoneId_for_create_put_and_patch()
    {
        var task = await CreateTask(new { title = "t" });

        var responses = new[]
        {
            await Send(HttpMethod.Post, "/api/tasks", new { title = "x", milestoneId = 2000000000 }),
            await Send(HttpMethod.Put, $"/api/tasks/{task.Id}", new { title = "t", status = "ToDo", milestoneId = 2000000000 }),
            await Send(HttpMethod.Patch, $"/api/tasks/{task.Id}", new { milestoneId = 2000000000 }),
        };

        foreach (var response in responses)
        {
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            Assert.Contains(await ErrorFields(response), f => string.Equals(f, "MilestoneId", StringComparison.OrdinalIgnoreCase));
        }
        Assert.Null((await GetTask(task.Id)).MilestoneId);
    }

    [Fact]
    public async Task Put_replaces_the_milestone_and_leaving_it_out_clears_it()
    {
        var group = await CreateGroup();
        var one = await CreateMilestone(group.Id);
        var two = await CreateMilestone(group.Id);
        var task = await CreateTask(new { title = "t", milestoneId = one.Id });

        var moved = await Body<TaskResponse>(await Send(HttpMethod.Put, $"/api/tasks/{task.Id}", new { title = "t", status = "ToDo", milestoneId = two.Id }));
        Assert.Equal(two.Id, moved.MilestoneId);

        var cleared = await Body<TaskResponse>(await Send(HttpMethod.Put, $"/api/tasks/{task.Id}", new { title = "t", status = "ToDo" }));
        Assert.Null(cleared.MilestoneId);
    }

    [Fact]
    public async Task Patch_sets_clears_or_keeps_the_milestone()
    {
        var milestone = await CreateMilestone((await CreateGroup()).Id);
        var task = await CreateTask(new { title = "t" });

        var set = await Body<TaskResponse>(await Send(HttpMethod.Patch, $"/api/tasks/{task.Id}", new { milestoneId = milestone.Id }));
        Assert.Equal(milestone.Id, set.MilestoneId);

        var kept = await Body<TaskResponse>(await Send(HttpMethod.Patch, $"/api/tasks/{task.Id}", new { title = "renamed" }));
        Assert.Equal(milestone.Id, kept.MilestoneId);

        // A null is "clear it", which an anonymous object would also send, but the raw merge patch is the real thing.
        var cleared = await _http.SendAsync(new HttpRequestMessage(HttpMethod.Patch, $"/api/tasks/{task.Id}")
        {
            Content = new StringContent("""{ "milestoneId": null }""", System.Text.Encoding.UTF8, "application/merge-patch+json"),
        });
        Assert.Equal(HttpStatusCode.OK, cleared.StatusCode);
        Assert.Null((await Body<TaskResponse>(cleared)).MilestoneId);
    }

    [Fact]
    public async Task A_Reached_milestone_can_be_assigned_for_history_and_imports()
    {
        var group = await CreateGroup();
        var milestone = await CreateMilestone(group.Id);
        await ReachOk(milestone.Id);

        var created = await CreateTask(new { title = "old work", milestoneId = milestone.Id });
        Assert.Equal(milestone.Id, created.MilestoneId);

        var other = await CreateTask(new { title = "other" });
        Assert.Equal(HttpStatusCode.OK, (await SetMilestone(other.Id, new { milestoneId = milestone.Id })).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Send(HttpMethod.Patch, $"/api/tasks/{other.Id}", new { milestoneId = milestone.Id })).StatusCode);
    }

    [Fact]
    public async Task The_task_list_filters_by_milestoneId_and_combines_with_other_filters()
    {
        var group = await CreateGroup();
        var one = await CreateMilestone(group.Id);
        var two = await CreateMilestone(group.Id);
        var a = await CreateTask(new { title = "a", milestoneId = one.Id, tags = new[] { "x" } });
        var b = await CreateTask(new { title = "b", milestoneId = one.Id });
        var c = await CreateTask(new { title = "c", milestoneId = two.Id });
        await CreateTask(new { title = "d" });
        await Complete(b.Id);

        Assert.Equal([a.Id, b.Id], await TaskIdsOn(one.Id));
        Assert.Equal([c.Id], await TaskIdsOn(two.Id));
        Assert.Empty(await TaskIdsOn(2000000000));

        var list = (await _http.GetFromJsonAsync<TaskListResponse>($"/api/tasks?milestoneId={one.Id}&status=ToDo", Json))!;
        Assert.Equal([a.Id], list.Items.Select(t => t.Id));
        Assert.Equal(1, list.Total);
        Assert.Equal([a.Id], (await _http.GetFromJsonAsync<TaskListResponse>($"/api/tasks?milestoneId={one.Id}&tag=x", Json))!.Items.Select(t => t.Id));
    }

    // ---- PUT /api/tasks/{id}/milestone -----------------------------------------------------

    [Fact]
    public async Task The_milestone_endpoint_works_on_a_Done_task_keeps_UpdatedAt_and_moves_the_version()
    {
        var group = await CreateGroup();
        var milestone = await CreateMilestone(group.Id);
        var task = await CreateTask(new { title = "t" });
        var done = await Complete(task.Id);

        // A normal edit is refused, the milestone endpoint is not.
        Assert.Equal(HttpStatusCode.Conflict, (await Send(HttpMethod.Patch, $"/api/tasks/{task.Id}", new { milestoneId = milestone.Id })).StatusCode);
        _api.Clock.Now = T0.AddDays(7);
        var response = await SetMilestone(task.Id, new { milestoneId = milestone.Id });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await Body<TaskResponse>(response);
        Assert.Equal(milestone.Id, body.MilestoneId);
        Assert.Equal(StatusType.Done, body.Status);
        Assert.Equal(done.UpdatedAt, body.UpdatedAt);
        Assert.Equal(done.CompletedAt, body.CompletedAt);
        Assert.NotEqual(done.Version, body.Version);
        Assert.Equal(Quoted(body.Version), response.Headers.ETag?.Tag);
        Assert.Equal(body.Version, (await GetTask(task.Id)).Version);

        var cleared = await Body<TaskResponse>(await SetMilestone(task.Id, new { milestoneId = (int?)null }));
        Assert.Null(cleared.MilestoneId);
        Assert.Equal(done.UpdatedAt, cleared.UpdatedAt);
    }

    [Fact]
    public async Task The_milestone_endpoint_changes_nothing_but_the_milestone_and_the_version_on_an_open_task_too()
    {
        var milestone = await CreateMilestone((await CreateGroup()).Id);
        var group = await CreateGroup();
        var task = await CreateTask(new { title = "t", tags = new[] { "x" }, groupIds = new[] { group.Id }, priority = 4 });
        _api.Clock.Now = T0.AddDays(1);

        var body = await Body<TaskResponse>(await SetMilestone(task.Id, new { milestoneId = milestone.Id }));

        Assert.Equal(task.UpdatedAt, body.UpdatedAt);
        Assert.Equal(["x"], body.Tags);
        Assert.Equal([group.Id], body.GroupIds);
        Assert.Equal(4, body.Priority);
    }

    [Fact]
    public async Task The_milestone_endpoint_validates_honours_If_Match_and_404s()
    {
        var milestone = await CreateMilestone((await CreateGroup()).Id);
        var task = await CreateTask(new { title = "t" });

        var unknown = await SetMilestone(task.Id, new { milestoneId = 2000000000 });
        Assert.Equal(HttpStatusCode.BadRequest, unknown.StatusCode);
        Assert.Contains(await ErrorFields(unknown), f => string.Equals(f, "MilestoneId", StringComparison.OrdinalIgnoreCase));

        // The field is required: an empty body is not a way to clear it, null is.
        Assert.Equal(HttpStatusCode.BadRequest, (await SetMilestone(task.Id, new { })).StatusCode);

        Assert.Equal(HttpStatusCode.PreconditionFailed, (await SetMilestone(task.Id, new { milestoneId = milestone.Id }, "\"0000000000000001\"")).StatusCode);
        Assert.Null((await GetTask(task.Id)).MilestoneId);

        Assert.Equal(HttpStatusCode.OK, (await SetMilestone(task.Id, new { milestoneId = milestone.Id }, Quoted(task.Version))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await SetMilestone(2000000000, new { milestoneId = milestone.Id })).StatusCode);
    }

    // ---- derived fields on groups ----------------------------------------------------------

    [Fact]
    public async Task A_group_shows_its_Active_milestone_and_the_one_reached_last()
    {
        var group = await CreateGroup();
        Assert.Null((await GetGroup(group.Id)).ActiveMilestoneId);
        Assert.Null((await GetGroup(group.Id)).LastReachedMilestoneId);

        var older = await CreateMilestone(group.Id, target: new DateTime(2026, 12, 1), status: "Active");
        var newer = await CreateMilestone(group.Id, target: new DateTime(2026, 12, 15));
        var shown = await GetGroup(group.Id);
        Assert.Equal(older.Id, shown.ActiveMilestoneId);
        Assert.Null(shown.LastReachedMilestoneId);

        _api.Clock.Now = T0.AddDays(1);
        await ReachOk(older.Id);
        shown = await GetGroup(group.Id);
        Assert.Null(shown.ActiveMilestoneId);
        Assert.Equal(older.Id, shown.LastReachedMilestoneId);

        // Activate the next one: "current dev" is it, "current released" is still the first.
        await Send(HttpMethod.Put, $"/api/milestones/{newer.Id}", new { name = newer.Name, groupId = group.Id, status = "Active", targetDate = "2026-12-15T00:00:00" });
        shown = await GetGroup(group.Id);
        Assert.Equal(newer.Id, shown.ActiveMilestoneId);
        Assert.Equal(older.Id, shown.LastReachedMilestoneId);

        // Reaching it later makes it the last reached, whatever the target dates say.
        _api.Clock.Now = T0.AddDays(2);
        await ReachOk(newer.Id);
        Assert.Equal(newer.Id, (await GetGroup(group.Id)).LastReachedMilestoneId);

        // Taking it back to Planned leaves the earlier one as the last reached.
        await Send(HttpMethod.Put, $"/api/milestones/{newer.Id}", new { name = newer.Name, groupId = group.Id });
        shown = await GetGroup(group.Id);
        Assert.Equal(older.Id, shown.LastReachedMilestoneId);
        Assert.Null(shown.ActiveMilestoneId);
    }

    [Fact]
    public async Task The_last_reached_milestone_is_the_latest_ReachedAt_not_the_highest_id_or_target_date()
    {
        var group = await CreateGroup();
        var first = await CreateMilestone(group.Id, target: new DateTime(2030, 1, 1));
        var second = await CreateMilestone(group.Id, target: new DateTime(2026, 1, 1));

        _api.Clock.Now = T0.AddDays(2);
        await ReachOk(first.Id);
        _api.Clock.Now = T0.AddDays(1);
        await ReachOk(second.Id);

        Assert.Equal(first.Id, (await GetGroup(group.Id)).LastReachedMilestoneId);
    }

    [Fact]
    public async Task Milestones_reached_at_the_same_moment_tie_on_the_higher_id()
    {
        var group = await CreateGroup();
        var first = await CreateMilestone(group.Id);
        var second = await CreateMilestone(group.Id);

        await ReachOk(first.Id);
        await ReachOk(second.Id);

        Assert.Equal(second.Id, (await GetGroup(group.Id)).LastReachedMilestoneId);
    }

    [Fact]
    public async Task The_derived_fields_are_on_every_group_response_and_ignored_on_input()
    {
        var group = await CreateGroup();
        var milestone = await CreateMilestone(group.Id, status: "Active");
        var other = await CreateMilestone(group.Id);

        var listed = (await _http.GetFromJsonAsync<List<GroupResponse>>("/api/groups", Json))!.Single(g => g.Id == group.Id);
        Assert.Equal(milestone.Id, listed.ActiveMilestoneId);

        // A PUT of the group answers with them as well, and can't change them.
        var put = await Send(HttpMethod.Put, $"/api/groups/{group.Id}", new { name = group.Name, activeMilestoneId = other.Id, lastReachedMilestoneId = other.Id });
        Assert.Equal(HttpStatusCode.OK, put.StatusCode);
        var updated = await Body<GroupResponse>(put);
        Assert.Equal(milestone.Id, updated.ActiveMilestoneId);
        Assert.Null(updated.LastReachedMilestoneId);

        // A milestone without a group belongs to no group's fields.
        var created = await Send(HttpMethod.Post, "/api/groups", new { name = NewName() });
        var fresh = await Body<GroupResponse>(created);
        Assert.Null(fresh.ActiveMilestoneId);
        Assert.Null(fresh.LastReachedMilestoneId);
    }

    [Fact]
    public async Task Listing_groups_does_not_query_once_per_group_for_the_milestone_fields()
    {
        async Task<int> CommandsForList()
        {
            var before = _api.Commands.Count;
            var groups = (await _http.GetFromJsonAsync<List<GroupResponse>>("/api/groups", Json))!;
            Assert.NotEmpty(groups);
            return _api.Commands.Count - before;
        }

        var first = await CreateGroup();
        await CreateMilestone(first.Id, status: "Active");
        var withFewGroups = await CommandsForList();

        // Many more groups, each with an Active and a Reached milestone: the number of commands must not grow.
        var expected = new Dictionary<int, (int Active, int Reached)>();
        for (var i = 0; i < 15; i++)
        {
            var group = await CreateGroup();
            var reached = await CreateMilestone(group.Id);
            _api.Clock.Now = T0.AddDays(i);
            await ReachOk(reached.Id);
            var active = await CreateMilestone(group.Id, status: "Active");
            expected[group.Id] = (active.Id, reached.Id);
        }
        var withManyGroups = await CommandsForList();

        Assert.True(withFewGroups >= 2, "The command counter is not seeing the app's queries.");
        Assert.Equal(withFewGroups, withManyGroups);

        var listed = (await _http.GetFromJsonAsync<List<GroupResponse>>("/api/groups", Json))!.ToDictionary(g => g.Id);
        foreach (var (groupId, (active, reached)) in expected)
        {
            Assert.Equal(active, listed[groupId].ActiveMilestoneId);
            Assert.Equal(reached, listed[groupId].LastReachedMilestoneId);
        }
    }
}
