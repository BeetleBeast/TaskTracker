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
/// Milestones you can steer (V0.4.0): the finish task, progress set by hand, and what the server counts for a
/// milestone. Real HTTP into the real app and a real SQL Server; each test makes its own group.
/// </summary>
public class MilestoneFinishApiTests : IClassFixture<ApiFixture>
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    private static readonly DateTime T0 = new(2026, 12, 9, 9, 0, 0);

    private readonly ApiFixture _api;
    private readonly HttpClient _http;

    public MilestoneFinishApiTests(ApiFixture api)
    {
        _api = api;
        _http = api.CreateClient();
        _api.Clock.Now = T0;
    }

    // ---- helpers -------------------------------------------------------------------

    private static string NewName() => "m" + Guid.NewGuid().ToString("N")[..12];

    private Task<HttpResponseMessage> Send(HttpMethod method, string url, object? body = null)
    {
        var request = new HttpRequestMessage(method, url);
        if (body is not null) request.Content = JsonContent.Create(body, options: Json);
        return _http.SendAsync(request);
    }

    private static async Task<T> Body<T>(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<T>(Json))!;

    private static async Task<string?> ProblemTitle(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<ProblemDetails>())!.Title;

    private static async Task<string[]> ErrorFields(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errors").EnumerateObject().Select(p => p.Name).ToArray();

    private async Task<int> CreateGroup()
    {
        var response = await Send(HttpMethod.Post, "/api/groups", new { name = NewName() });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await Body<GroupResponse>(response)).Id;
    }

    private async Task<MilestoneResponse> CreateMilestone(int groupId, DateTime? target = null)
    {
        var response = await Send(HttpMethod.Post, "/api/milestones", new { name = NewName(), groupId, targetDate = target });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return await Body<MilestoneResponse>(response);
    }

    private async Task<MilestoneResponse> GetMilestone(int id) =>
        (await _http.GetFromJsonAsync<MilestoneResponse>($"/api/milestones/{id}", Json))!;

    private async Task<TaskResponse> CreateTask(int? milestoneId, string? recurrence = null)
    {
        var response = await Send(HttpMethod.Post, "/api/tasks", new
        {
            title = NewName(),
            milestoneId,
            recurrence,
            dueDate = recurrence is null ? (DateTime?)null : T0.AddDays(1),
        });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return await Body<TaskResponse>(response);
    }

    private async Task<TaskResponse> GetTask(int id) =>
        (await _http.GetFromJsonAsync<TaskResponse>($"/api/tasks/{id}", Json))!;

    private Task<HttpResponseMessage> Complete(int id, object? body = null) =>
        Send(HttpMethod.Post, $"/api/tasks/{id}/complete", body);

    private Task<HttpResponseMessage> SetMilestone(int taskId, int? milestoneId) =>
        Send(HttpMethod.Put, $"/api/tasks/{taskId}/milestone", new { milestoneId });

    private async Task<T> Db<T>(Func<TaskDbContext, Task<T>> read)
    {
        using var scope = _api.Services.CreateScope();
        return await read(scope.ServiceProvider.GetRequiredService<TaskDbContext>());
    }

    /// <summary>Makes the task the milestone's finish task straight in the database, past the API's checks.</summary>
    private Task SetFinishInDb(int milestoneId, int taskId) =>
        Db(db => db.Milestones.Where(m => m.Id == milestoneId).ExecuteUpdateAsync(u => u.SetProperty(m => m.FinishTaskId, taskId)));

    private Task<int?> FinishInDb(int milestoneId) =>
        Db(db => db.Milestones.Where(m => m.Id == milestoneId).Select(m => m.FinishTaskId).SingleAsync());

    // ---- task 1: what the database keeps ---------------------------------------------

    [Fact]
    public async Task A_task_given_a_milestone_gets_MilestoneSetAt()
    {
        var group = await CreateGroup();
        var first = await CreateMilestone(group);
        var second = await CreateMilestone(group);

        var task = await CreateTask(first.Id);
        Assert.Equal(T0, await Db(db => db.Tasks.Where(t => t.Id == task.Id).Select(t => t.MilestoneSetAt).SingleAsync()));

        _api.Clock.Now = T0.AddHours(3);
        Assert.Equal(HttpStatusCode.OK, (await SetMilestone(task.Id, second.Id)).StatusCode);
        Assert.Equal(T0.AddHours(3), await Db(db => db.Tasks.Where(t => t.Id == task.Id).Select(t => t.MilestoneSetAt).SingleAsync()));

        Assert.Equal(HttpStatusCode.OK, (await SetMilestone(task.Id, null)).StatusCode);
        Assert.Null(await Db(db => db.Tasks.Where(t => t.Id == task.Id).Select(t => t.MilestoneSetAt).SingleAsync()));

        var loose = await CreateTask(null);
        Assert.Null(await Db(db => db.Tasks.Where(t => t.Id == loose.Id).Select(t => t.MilestoneSetAt).SingleAsync()));
    }

    [Fact]
    public async Task Moving_the_finish_task_to_another_milestone_clears_FinishTaskId()
    {
        var group = await CreateGroup();
        var milestone = await CreateMilestone(group);
        var other = await CreateMilestone(group);
        var task = await CreateTask(milestone.Id);
        await SetFinishInDb(milestone.Id, task.Id);

        Assert.Equal(HttpStatusCode.OK, (await SetMilestone(task.Id, other.Id)).StatusCode);

        Assert.Null(await FinishInDb(milestone.Id));
    }

    [Fact]
    public async Task Cancelling_the_finish_task_clears_FinishTaskId()
    {
        var group = await CreateGroup();
        var milestone = await CreateMilestone(group);
        var task = await CreateTask(milestone.Id);
        await SetFinishInDb(milestone.Id, task.Id);

        Assert.Equal(HttpStatusCode.OK, (await Send(HttpMethod.Post, $"/api/tasks/{task.Id}/cancel")).StatusCode);

        Assert.Null(await FinishInDb(milestone.Id));
    }

    [Fact]
    public async Task Deleting_the_finish_task_clears_FinishTaskId()
    {
        var group = await CreateGroup();
        var milestone = await CreateMilestone(group);
        var task = await CreateTask(milestone.Id);
        await SetFinishInDb(milestone.Id, task.Id);

        Assert.Equal(HttpStatusCode.NoContent, (await Send(HttpMethod.Delete, $"/api/tasks/{task.Id}")).StatusCode);

        Assert.Null(await FinishInDb(milestone.Id));
    }

    // ---- task 2: the milestone's fields and numbers ------------------------------------

    private Task<HttpResponseMessage> Update(MilestoneResponse m, object extra) =>
        Send(HttpMethod.Put, $"/api/milestones/{m.Id}", Merge(new { name = m.Name, groupId = m.GroupId, targetDate = m.TargetDate }, extra));

    private static Dictionary<string, object?> Merge(object a, object b)
    {
        var result = JsonSerializer.SerializeToElement(a, Json).EnumerateObject().ToDictionary(p => p.Name, p => (object?)p.Value);
        foreach (var p in JsonSerializer.SerializeToElement(b, Json).EnumerateObject()) result[p.Name] = p.Value;
        return result;
    }

    [Fact]
    public async Task The_response_carries_the_counts_and_the_forecast()
    {
        var group = await CreateGroup();
        var milestone = await CreateMilestone(group, target: T0.AddDays(5));
        var tasks = new List<TaskResponse>();
        for (var i = 0; i < 5; i++) tasks.Add(await CreateTask(milestone.Id));
        Assert.Equal(HttpStatusCode.OK, (await Complete(tasks[0].Id)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Complete(tasks[1].Id)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Send(HttpMethod.Post, $"/api/tasks/{tasks[2].Id}/cancel")).StatusCode);

        var read = await GetMilestone(milestone.Id);

        Assert.Equal(2, read.Done);
        Assert.Equal(2, read.Open);
        Assert.Equal(1, read.Cancelled);
        Assert.Equal(2, read.CompletedLast14Days);
        Assert.Equal(T0, read.TargetSetAt);
        // 2 open at 2 per 14 days: 14 days.
        Assert.Equal(T0.Date.AddDays(14), read.ForecastDate);
        // All attached at T0, the moment the target was set: none came after it.
        Assert.Equal(0, read.AddedSinceTarget);

        var listed = (await _http.GetFromJsonAsync<List<MilestoneResponse>>($"/api/milestones?groupId={group}", Json))!.Single();
        Assert.Equal(2, listed.Done);
    }

    [Fact]
    public async Task Tasks_attached_after_the_target_was_set_count_as_added()
    {
        var group = await CreateGroup();
        var milestone = await CreateMilestone(group, target: T0.AddDays(5));
        await CreateTask(milestone.Id);

        _api.Clock.Now = T0.AddHours(1);
        await CreateTask(milestone.Id);
        await CreateTask(milestone.Id);

        Assert.Equal(2, (await GetMilestone(milestone.Id)).AddedSinceTarget);
    }

    [Fact]
    public async Task Changing_the_target_date_moves_TargetSetAt_and_clearing_it_clears_it()
    {
        var group = await CreateGroup();
        var milestone = await CreateMilestone(group);
        Assert.Null(milestone.TargetSetAt);

        _api.Clock.Now = T0.AddDays(1);
        var dated = await Body<MilestoneResponse>(await Update(milestone, new { targetDate = T0.AddDays(10) }));
        Assert.Equal(T0.AddDays(1), dated.TargetSetAt);

        // Saving the same date again keeps it.
        _api.Clock.Now = T0.AddDays(2);
        var same = await Body<MilestoneResponse>(await Update(dated, new { description = "x" }));
        Assert.Equal(T0.AddDays(1), same.TargetSetAt);

        var cleared = await Body<MilestoneResponse>(await Update(same, new { targetDate = (DateTime?)null }));
        Assert.Null(cleared.TargetSetAt);
    }

    [Fact]
    public async Task ProgressOverride_is_saved_and_over_100_is_a_400()
    {
        var group = await CreateGroup();
        var milestone = await CreateMilestone(group);

        var set = await Body<MilestoneResponse>(await Update(milestone, new { progressOverride = 40 }));
        Assert.Equal(40, set.ProgressOverride);

        var tooMuch = await Update(set, new { progressOverride = 101 });
        Assert.Equal(HttpStatusCode.BadRequest, tooMuch.StatusCode);
        Assert.Contains("ProgressOverride", await ErrorFields(tooMuch));

        var cleared = await Body<MilestoneResponse>(await Update(set, new { progressOverride = (int?)null }));
        Assert.Null(cleared.ProgressOverride);
    }

    [Fact]
    public async Task FinishTaskId_is_saved_when_the_task_points_at_the_milestone()
    {
        var group = await CreateGroup();
        var milestone = await CreateMilestone(group);
        var task = await CreateTask(milestone.Id);
        await CreateTask(milestone.Id);

        var set = await Body<MilestoneResponse>(await Update(milestone, new { finishTaskId = task.Id }));

        Assert.Equal(task.Id, set.FinishTaskId);
        Assert.Equal(1, set.OpenBesideFinish);
        Assert.Equal(task.Title, set.FinishTaskTitle);
    }

    [Fact]
    public async Task FinishTaskId_must_point_at_the_milestone()
    {
        var group = await CreateGroup();
        var milestone = await CreateMilestone(group);
        var other = await CreateMilestone(group);
        var elsewhere = await CreateTask(other.Id);

        var wrong = await Update(milestone, new { finishTaskId = elsewhere.Id });
        Assert.Equal(HttpStatusCode.BadRequest, wrong.StatusCode);
        Assert.Contains("FinishTaskId", await ErrorFields(wrong));

        var missing = await Update(milestone, new { finishTaskId = 2_000_000_000 });
        Assert.Equal(HttpStatusCode.BadRequest, missing.StatusCode);

        var onCreate = await Send(HttpMethod.Post, "/api/milestones", new { name = NewName(), groupId = group, finishTaskId = elsewhere.Id });
        Assert.Equal(HttpStatusCode.BadRequest, onCreate.StatusCode);
    }

    [Fact]
    public async Task A_repeating_or_cancelled_task_cannot_be_the_finish_task()
    {
        var group = await CreateGroup();
        var milestone = await CreateMilestone(group);
        var repeating = await CreateTask(milestone.Id, recurrence: "FREQ=WEEKLY");
        var cancelled = await CreateTask(milestone.Id);
        Assert.Equal(HttpStatusCode.OK, (await Send(HttpMethod.Post, $"/api/tasks/{cancelled.Id}/cancel")).StatusCode);

        Assert.Equal(HttpStatusCode.BadRequest, (await Update(milestone, new { finishTaskId = repeating.Id })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Update(milestone, new { finishTaskId = cancelled.Id })).StatusCode);
    }

    [Fact]
    public async Task Reach_with_an_open_finish_task_is_a_409()
    {
        var group = await CreateGroup();
        var milestone = await CreateMilestone(group);
        var task = await CreateTask(milestone.Id);
        await Update(milestone, new { finishTaskId = task.Id });

        var reach = await Send(HttpMethod.Post, $"/api/milestones/{milestone.Id}/reach");

        Assert.Equal(HttpStatusCode.Conflict, reach.StatusCode);
        Assert.Equal("Complete its finish task instead", await ProblemTitle(reach));
    }

    // ---- task 3: finishing the finish task --------------------------------------------------

    private async Task<(MilestoneResponse Milestone, TaskResponse Finish)> WithFinishTask(int group, DateTime? target = null)
    {
        var milestone = await CreateMilestone(group, target);
        var finish = await CreateTask(milestone.Id);
        var updated = await Update(milestone, new { finishTaskId = finish.Id });
        Assert.Equal(HttpStatusCode.OK, updated.StatusCode);
        return (await Body<MilestoneResponse>(updated), finish);
    }

    private async Task<List<NoteResponse>> Notes(int taskId) =>
        (await _http.GetFromJsonAsync<NoteListResponse>($"/api/tasks/{taskId}/notes", Json))!.Items.ToList();

    [Fact]
    public async Task Completing_the_finish_task_with_nothing_else_open_reaches_the_milestone()
    {
        var group = await CreateGroup();
        var (milestone, finish) = await WithFinishTask(group);
        var done = await CreateTask(milestone.Id);
        Assert.Equal(HttpStatusCode.OK, (await Complete(done.Id)).StatusCode);

        _api.Clock.Now = T0.AddHours(2);
        var completed = await Complete(finish.Id);

        Assert.Equal(HttpStatusCode.OK, completed.StatusCode);
        var reached = await GetMilestone(milestone.Id);
        Assert.Equal(MilestoneStatus.Reached, reached.Status);
        Assert.Equal(T0.AddHours(2), reached.ReachedAt);
    }

    [Fact]
    public async Task Completing_the_finish_task_with_open_siblings_is_a_409_and_changes_nothing()
    {
        var group = await CreateGroup();
        var (milestone, finish) = await WithFinishTask(group);
        var open = await CreateTask(milestone.Id);

        var refused = await Complete(finish.Id);

        Assert.Equal(HttpStatusCode.Conflict, refused.StatusCode);
        Assert.Equal("Milestone has open tasks", await ProblemTitle(refused));
        Assert.Equal(StatusType.ToDo, (await GetTask(finish.Id)).Status);
        Assert.Equal(MilestoneStatus.Planned, (await GetMilestone(milestone.Id)).Status);
        Assert.Equal(milestone.Id, (await GetTask(open.Id)).MilestoneId);
    }

    [Fact]
    public async Task MoveOpenTasksTo_moves_the_siblings_with_a_note_then_completes_and_reaches()
    {
        var group = await CreateGroup();
        var (milestone, finish) = await WithFinishTask(group);
        var next = await CreateMilestone(group);
        var open = await CreateTask(milestone.Id);
        var done = await CreateTask(milestone.Id);
        Assert.Equal(HttpStatusCode.OK, (await Complete(done.Id)).StatusCode);

        var completed = await Complete(finish.Id, new { moveOpenTasksTo = next.Id });

        Assert.Equal(HttpStatusCode.OK, completed.StatusCode);
        Assert.Equal(StatusType.Done, (await GetTask(finish.Id)).Status);
        Assert.Equal(MilestoneStatus.Reached, (await GetMilestone(milestone.Id)).Status);
        Assert.Equal(next.Id, (await GetTask(open.Id)).MilestoneId);
        Assert.Equal(milestone.Id, (await GetTask(done.Id)).MilestoneId);
        Assert.Contains(await Notes(open.Id), n => n.Body == $"Moved from milestone '{milestone.Name}' when it was reached.");
    }

    [Fact]
    public async Task MoveOpenTasksTo_a_reached_or_missing_milestone_is_a_400()
    {
        var group = await CreateGroup();
        var (milestone, finish) = await WithFinishTask(group);
        await CreateTask(milestone.Id);
        var reached = await CreateMilestone(group);
        Assert.Equal(HttpStatusCode.OK, (await Send(HttpMethod.Post, $"/api/milestones/{reached.Id}/reach")).StatusCode);

        var toReached = await Complete(finish.Id, new { moveOpenTasksTo = reached.Id });
        Assert.Equal(HttpStatusCode.BadRequest, toReached.StatusCode);
        Assert.Contains("MoveOpenTasksTo", await ErrorFields(toReached));

        Assert.Equal(HttpStatusCode.BadRequest, (await Complete(finish.Id, new { moveOpenTasksTo = 2_000_000_000 })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await Complete(finish.Id, new { moveOpenTasksTo = milestone.Id })).StatusCode);
        Assert.Equal(StatusType.ToDo, (await GetTask(finish.Id)).Status);
    }

    [Fact]
    public async Task Reopening_the_finish_task_unreaches_the_milestone()
    {
        var group = await CreateGroup();
        var (milestone, finish) = await WithFinishTask(group);
        Assert.Equal(HttpStatusCode.OK, (await Complete(finish.Id)).StatusCode);
        Assert.Equal(MilestoneStatus.Reached, (await GetMilestone(milestone.Id)).Status);

        Assert.Equal(HttpStatusCode.OK, (await Send(HttpMethod.Post, $"/api/tasks/{finish.Id}/reopen")).StatusCode);

        var back = await GetMilestone(milestone.Id);
        Assert.Equal(MilestoneStatus.Planned, back.Status);
        Assert.Null(back.ReachedAt);
        Assert.Equal(finish.Id, back.FinishTaskId);
    }

    [Fact]
    public async Task Bulk_complete_with_the_finish_task_and_all_its_siblings_reaches_it()
    {
        var group = await CreateGroup();
        var (milestone, finish) = await WithFinishTask(group);
        var a = await CreateTask(milestone.Id);
        var b = await CreateTask(milestone.Id);

        // The finish task first: the batch still completes it after the others.
        var response = await Send(HttpMethod.Post, "/api/tasks/bulk/complete", new { ids = new[] { finish.Id, a.Id, b.Id } });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(MilestoneStatus.Reached, (await GetMilestone(milestone.Id)).Status);
    }

    [Fact]
    public async Task Bulk_complete_with_a_sibling_left_out_is_refused()
    {
        var group = await CreateGroup();
        var (milestone, finish) = await WithFinishTask(group);
        var a = await CreateTask(milestone.Id);
        var left = await CreateTask(milestone.Id);

        var response = await Send(HttpMethod.Post, "/api/tasks/bulk/complete", new { ids = new[] { finish.Id, a.Id } });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var detail = (await response.Content.ReadFromJsonAsync<ProblemDetails>())!.Detail!;
        Assert.Contains($"Task {finish.Id} finishes milestone '{milestone.Name}', which still has open tasks: {left.Id}.", detail);
        Assert.Equal(StatusType.ToDo, (await GetTask(a.Id)).Status);
        Assert.Equal(MilestoneStatus.Planned, (await GetMilestone(milestone.Id)).Status);
        Assert.Equal(StatusType.ToDo, (await GetTask(left.Id)).Status);
    }
}
