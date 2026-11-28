using System.ComponentModel.DataAnnotations;
using TaskTracker.Api.Dtos;
using TaskTracker.Api.Model;
using TaskTracker.Api.Service;
using TaskTracker.Tests.Fakes;

namespace TaskTracker.Tests;

/// <summary>The milestone rules, checked against an in-memory repository (no HTTP, no SQL).</summary>
public class MilestoneWorkflowTests
{
    private static readonly DateTime Now = new(2026, 11, 24, 9, 30, 0);

    private readonly FakeMilestoneRepository repo = new();
    private readonly MilestoneWorkflow workflow;

    public MilestoneWorkflowTests()
    {
        repo.GroupIds.Add(1);
        repo.GroupIds.Add(2);
        workflow = new MilestoneWorkflow(repo, new FixedClock(Now));
    }

    private static MilestoneRequest Request(string name, int? groupId = null, MilestoneStatus status = MilestoneStatus.Planned) =>
        new() { Name = name, GroupId = groupId, Status = status };

    private static ServiceProblem AssertProblem<T>(ServiceResult<T> result, ProblemKind kind)
    {
        Assert.False(result.Succeeded);
        Assert.Equal(kind, result.Problem!.Kind);
        return result.Problem;
    }

    private static List<ValidationResult> Validate(object model)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(model, new ValidationContext(model), results, validateAllProperties: true);
        return results;
    }

    // ---- request validation (attributes) -----------------------------------------------

    [Fact]
    public void The_request_limits_are_100_50_and_500_characters()
    {
        Assert.Empty(Validate(new MilestoneRequest { Name = new string('n', 100), Kind = new string('k', 50), Description = new string('d', 500) }));

        Assert.Contains(Validate(new MilestoneRequest { Name = new string('n', 101) }), r => r.MemberNames.Contains("Name"));
        Assert.Contains(Validate(new MilestoneRequest { Name = "n", Kind = new string('k', 51) }), r => r.MemberNames.Contains("Kind"));
        Assert.Contains(Validate(new MilestoneRequest { Name = "n", Description = new string('d', 501) }), r => r.MemberNames.Contains("Description"));
        Assert.Contains(Validate(new MilestoneRequest { Name = "" }), r => r.MemberNames.Contains("Name"));
    }

    // ---- create ------------------------------------------------------------------------

    [Fact]
    public async Task Create_saves_a_trimmed_Planned_milestone_with_a_floating_target_date()
    {
        var request = new MilestoneRequest
        {
            Name = "  v0.29.1  ",
            Kind = "  release  ",
            Description = " first fix ",
            TargetDate = DateTime.SpecifyKind(new DateTime(2026, 12, 1, 17, 0, 0), DateTimeKind.Utc),
            GroupId = 1,
        };

        var result = await workflow.CreateAsync(request);

        Assert.True(result.Succeeded);
        var milestone = result.Value!;
        Assert.NotEqual(0, milestone.Id);
        Assert.Equal("v0.29.1", milestone.Name);
        Assert.Equal("release", milestone.Kind);
        Assert.Equal("first fix", milestone.Description);
        Assert.Equal(new DateTime(2026, 12, 1, 17, 0, 0), milestone.TargetDate);
        Assert.Equal(DateTimeKind.Unspecified, milestone.TargetDate!.Value.Kind);
        Assert.Equal(MilestoneStatus.Planned, milestone.Status);
        Assert.Null(milestone.ReachedAt);
        Assert.Equal(1, milestone.GroupId);
        Assert.Equal(1, repo.Saves);
    }

    [Fact]
    public async Task Blank_kind_and_description_are_stored_as_null()
    {
        var request = Request("m");
        request.Kind = "  ";
        request.Description = "";

        var milestone = (await workflow.CreateAsync(request)).Value!;

        Assert.Null(milestone.Kind);
        Assert.Null(milestone.Description);
    }

    [Fact]
    public async Task Create_cannot_start_Reached()
    {
        var problem = AssertProblem(await workflow.CreateAsync(Request("m", 1, MilestoneStatus.Reached)), ProblemKind.Validation);

        Assert.Contains("Status", problem.Errors);
        Assert.Equal(0, repo.Saves);
    }

    [Fact]
    public async Task Create_in_a_missing_group_is_a_validation_problem()
    {
        var problem = AssertProblem(await workflow.CreateAsync(Request("m", groupId: 9)), ProblemKind.Validation);

        Assert.Equal("Group 9 does not exist.", Assert.Single(Assert.Contains("GroupId", problem.Errors)));
        Assert.Equal(0, repo.Saves);
    }

    [Fact]
    public async Task A_name_a_sibling_uses_ignoring_case_and_spaces_is_a_conflict()
    {
        repo.Seed("V0.29.1", groupId: 1);

        var problem = AssertProblem(await workflow.CreateAsync(Request(" v0.29.1 ", 1)), ProblemKind.Conflict);

        Assert.Equal("Milestone name already used", problem.Title);
        Assert.Equal(0, repo.Saves);
    }

    [Fact]
    public async Task The_same_name_is_fine_in_another_group_or_in_no_group()
    {
        repo.Seed("v1", groupId: 1);

        Assert.True((await workflow.CreateAsync(Request("v1", 2))).Succeeded);
        Assert.True((await workflow.CreateAsync(Request("v1"))).Succeeded);
        AssertProblem(await workflow.CreateAsync(Request("V1")), ProblemKind.Conflict);
    }

    [Fact]
    public async Task A_group_can_have_only_one_Active_milestone()
    {
        repo.Seed("v1", groupId: 1, status: MilestoneStatus.Active);

        var problem = AssertProblem(await workflow.CreateAsync(Request("v2", 1, MilestoneStatus.Active)), ProblemKind.Conflict);

        Assert.Equal("Group already has an active milestone", problem.Title);
        Assert.Equal(0, repo.Saves);

        // Planned alongside it is fine, and so is an Active one in another group or in no group.
        Assert.True((await workflow.CreateAsync(Request("v2", 1))).Succeeded);
        Assert.True((await workflow.CreateAsync(Request("v3", 2, MilestoneStatus.Active))).Succeeded);
        Assert.True((await workflow.CreateAsync(Request("v4", null, MilestoneStatus.Active))).Succeeded);
    }

    [Fact]
    public async Task Milestones_without_a_group_count_as_one_group_for_the_Active_rule()
    {
        repo.Seed("loose", groupId: null, status: MilestoneStatus.Active);

        AssertProblem(await workflow.CreateAsync(Request("another", null, MilestoneStatus.Active)), ProblemKind.Conflict);
    }

    // ---- update ------------------------------------------------------------------------

    [Fact]
    public async Task Update_replaces_every_field_and_a_left_out_one_is_cleared()
    {
        var milestone = repo.Seed("v1", groupId: 1, target: new DateTime(2026, 12, 1));
        milestone.Kind = "release";
        milestone.Description = "old";

        var result = await workflow.UpdateAsync(milestone.Id, Request("v1.1", 2));

        Assert.True(result.Succeeded);
        Assert.Equal("v1.1", milestone.Name);
        Assert.Null(milestone.Kind);
        Assert.Null(milestone.Description);
        Assert.Null(milestone.TargetDate);
        Assert.Equal(2, milestone.GroupId);
        Assert.Equal(1, repo.Saves);
    }

    [Fact]
    public async Task Update_of_an_unknown_milestone_is_not_found()
    {
        AssertProblem(await workflow.UpdateAsync(99, Request("x")), ProblemKind.NotFound);
        Assert.Equal(0, repo.Saves);
    }

    [Fact]
    public async Task Update_keeps_its_own_name_and_conflicts_with_a_sibling_s()
    {
        var one = repo.Seed("one", groupId: 1);
        repo.Seed("two", groupId: 1);

        Assert.True((await workflow.UpdateAsync(one.Id, Request("ONE", 1))).Succeeded);
        AssertProblem(await workflow.UpdateAsync(one.Id, Request("two", 1)), ProblemKind.Conflict);
    }

    [Fact]
    public async Task Update_cannot_make_a_milestone_Reached()
    {
        var milestone = repo.Seed("v1", groupId: 1, status: MilestoneStatus.Active);

        var problem = AssertProblem(await workflow.UpdateAsync(milestone.Id, Request("v1", 1, MilestoneStatus.Reached)), ProblemKind.Validation);

        Assert.Contains("Status", problem.Errors);
        Assert.Equal(MilestoneStatus.Active, milestone.Status);
    }

    [Fact]
    public async Task Update_can_activate_but_not_a_second_one_in_the_group()
    {
        var one = repo.Seed("one", groupId: 1, status: MilestoneStatus.Active);
        var two = repo.Seed("two", groupId: 1);

        AssertProblem(await workflow.UpdateAsync(two.Id, Request("two", 1, MilestoneStatus.Active)), ProblemKind.Conflict);
        Assert.Equal(MilestoneStatus.Planned, two.Status);

        // The Active one itself can be saved as Active again, and once it is Planned the other can take over.
        Assert.True((await workflow.UpdateAsync(one.Id, Request("one", 1, MilestoneStatus.Active))).Succeeded);
        Assert.True((await workflow.UpdateAsync(one.Id, Request("one", 1))).Succeeded);
        Assert.True((await workflow.UpdateAsync(two.Id, Request("two", 1, MilestoneStatus.Active))).Succeeded);
    }

    [Fact]
    public async Task Moving_a_milestone_into_a_group_that_has_an_Active_one_is_a_conflict_when_it_is_Active()
    {
        repo.Seed("there", groupId: 2, status: MilestoneStatus.Active);
        var here = repo.Seed("here", groupId: 1, status: MilestoneStatus.Active);

        AssertProblem(await workflow.UpdateAsync(here.Id, Request("here", 2, MilestoneStatus.Active)), ProblemKind.Conflict);
    }

    [Fact]
    public async Task A_Reached_milestone_can_be_edited_and_stays_Reached_with_its_ReachedAt()
    {
        var milestone = repo.Seed("v1", groupId: 1, status: MilestoneStatus.Reached);
        var reachedAt = milestone.ReachedAt;

        var request = Request("v1 final", 1, MilestoneStatus.Reached);
        request.Description = "shipped";
        Assert.True((await workflow.UpdateAsync(milestone.Id, request)).Succeeded);

        Assert.Equal(MilestoneStatus.Reached, milestone.Status);
        Assert.Equal(reachedAt, milestone.ReachedAt);
        Assert.Equal("shipped", milestone.Description);
    }

    [Theory]
    [InlineData(MilestoneStatus.Planned)]
    [InlineData(MilestoneStatus.Active)]
    public async Task A_Reached_milestone_can_go_back_to_Planned_or_Active_which_clears_ReachedAt(MilestoneStatus back)
    {
        var milestone = repo.Seed("v1", groupId: 1, status: MilestoneStatus.Reached);

        Assert.True((await workflow.UpdateAsync(milestone.Id, Request("v1", 1, back))).Succeeded);

        Assert.Equal(back, milestone.Status);
        Assert.Null(milestone.ReachedAt);
    }

    // ---- delete ------------------------------------------------------------------------

    [Fact]
    public async Task Delete_removes_a_milestone_no_task_points_at()
    {
        var milestone = repo.Seed("v1");

        Assert.True((await workflow.DeleteAsync(milestone.Id)).Succeeded);

        Assert.Empty(repo.All);
    }

    [Theory]
    [InlineData(StatusType.ToDo)]
    [InlineData(StatusType.Done)]
    [InlineData(StatusType.Cancelled)]
    public async Task Delete_is_a_conflict_while_any_task_points_at_the_milestone(StatusType status)
    {
        var milestone = repo.Seed("v1");
        repo.SeedTask(milestone.Id, status);

        var result = await workflow.DeleteAsync(milestone.Id);

        Assert.Equal(ProblemKind.Conflict, result.Problem!.Kind);
        Assert.Equal("Milestone has tasks", result.Problem.Title);
        Assert.Single(repo.All);
        Assert.Equal(0, repo.Saves);
    }

    [Fact]
    public async Task Delete_of_an_unknown_milestone_is_not_found()
    {
        Assert.Equal(ProblemKind.NotFound, (await workflow.DeleteAsync(99)).Problem!.Kind);
    }

    // ---- reach -------------------------------------------------------------------------

    [Fact]
    public async Task Reach_with_no_open_tasks_just_reaches_it_even_with_no_next_milestone()
    {
        var milestone = repo.Seed("v1", groupId: 1, status: MilestoneStatus.Active);
        repo.SeedTask(milestone.Id, StatusType.Done);
        repo.SeedTask(milestone.Id, StatusType.Cancelled);

        var result = await workflow.ReachAsync(milestone.Id);

        Assert.True(result.Succeeded);
        Assert.Equal(MilestoneStatus.Reached, milestone.Status);
        Assert.Equal(Now, milestone.ReachedAt);
        Assert.Empty(repo.Notes);
        Assert.All(repo.Tasks, t => Assert.Equal(milestone.Id, t.MilestoneId));
        Assert.Equal(1, repo.Saves);
    }

    [Fact]
    public async Task Reach_moves_open_tasks_of_every_open_status_to_the_next_milestone_and_leaves_Done_and_Cancelled_alone()
    {
        var current = repo.Seed("v0.29.1", groupId: 1, status: MilestoneStatus.Active, target: new DateTime(2026, 12, 1));
        var next = repo.Seed("v0.30.0", groupId: 1, target: new DateTime(2026, 12, 15));
        var todo = repo.SeedTask(current.Id, StatusType.ToDo);
        var backlog = repo.SeedTask(current.Id, StatusType.Backlog);
        var inProgress = repo.SeedTask(current.Id, StatusType.InProgress);
        var done = repo.SeedTask(current.Id, StatusType.Done);
        var cancelled = repo.SeedTask(current.Id, StatusType.Cancelled);
        var elsewhere = repo.SeedTask(next.Id, StatusType.ToDo);

        var result = await workflow.ReachAsync(current.Id);

        Assert.True(result.Succeeded);
        Assert.All(new[] { todo, backlog, inProgress, elsewhere }, t => Assert.Equal(next.Id, t.MilestoneId));
        Assert.Equal(current.Id, done.MilestoneId);
        Assert.Equal(current.Id, cancelled.MilestoneId);
        Assert.Equal(MilestoneStatus.Reached, current.Status);
        Assert.Equal(Now, current.ReachedAt);
        Assert.Equal(1, repo.Saves);
    }

    [Fact]
    public async Task Reach_adds_one_Log_note_per_moved_task_naming_the_milestone()
    {
        var current = repo.Seed("v0.29.1", groupId: 1);
        repo.Seed("v0.30.0", groupId: 1);
        var one = repo.SeedTask(current.Id);
        var two = repo.SeedTask(current.Id, StatusType.InProgress);
        repo.SeedTask(current.Id, StatusType.Done);

        await workflow.ReachAsync(current.Id);

        Assert.Equal(2, repo.Notes.Count);
        Assert.Equal([one.Id, two.Id], repo.Notes.Select(n => n.TaskId).Order());
        Assert.All(repo.Notes, n =>
        {
            Assert.Equal(NoteKind.Log, n.Kind);
            Assert.Equal("Moved from milestone 'v0.29.1' when it was reached.", n.Body);
            Assert.Equal(Now, n.CreatedAt);
        });
    }

    [Fact]
    public async Task Reach_leaves_the_moved_tasks_UpdatedAt_alone()
    {
        var current = repo.Seed("v1", groupId: 1);
        repo.Seed("v2", groupId: 1);
        var task = repo.SeedTask(current.Id);
        var before = task.History.UpdatedAt;

        await workflow.ReachAsync(current.Id);

        Assert.Equal(before, task.History.UpdatedAt);
    }

    [Fact]
    public async Task The_next_milestone_is_in_the_same_group_not_Reached_and_the_earliest_with_undated_ones_last()
    {
        var current = repo.Seed("current", groupId: 1, status: MilestoneStatus.Active);
        repo.Seed("other group", groupId: 2, target: new DateTime(2026, 1, 1));
        repo.Seed("no group", groupId: null, target: new DateTime(2026, 1, 1));
        repo.Seed("already reached", groupId: 1, status: MilestoneStatus.Reached, target: new DateTime(2026, 2, 1));
        repo.Seed("undated", groupId: 1);
        var later = repo.Seed("later", groupId: 1, target: new DateTime(2027, 1, 1));
        var sooner = repo.Seed("sooner", groupId: 1, target: new DateTime(2026, 12, 1));
        var task = repo.SeedTask(current.Id);

        await workflow.ReachAsync(current.Id);

        Assert.Equal(sooner.Id, task.MilestoneId);
        Assert.NotEqual(later.Id, task.MilestoneId);
    }

    [Fact]
    public async Task Ties_on_the_target_date_go_to_the_lowest_id_and_undated_milestones_are_picked_by_id()
    {
        var current = repo.Seed("current", groupId: 1);
        var first = repo.Seed("a", groupId: 1, target: new DateTime(2026, 12, 1));
        repo.Seed("b", groupId: 1, target: new DateTime(2026, 12, 1));
        var task = repo.SeedTask(current.Id);

        await workflow.ReachAsync(current.Id);
        Assert.Equal(first.Id, task.MilestoneId);

        var noDates = repo.Seed("loose one", groupId: 2);
        var otherNoDates = repo.Seed("loose two", groupId: 2);
        var other = repo.SeedTask(noDates.Id);
        await workflow.ReachAsync(noDates.Id);
        Assert.Equal(otherNoDates.Id, other.MilestoneId);
    }

    [Fact]
    public async Task Reach_honours_an_explicit_target_even_in_another_group_or_with_an_earlier_next()
    {
        var current = repo.Seed("current", groupId: 1);
        repo.Seed("would be next", groupId: 1, target: new DateTime(2026, 12, 1));
        var chosen = repo.Seed("chosen", groupId: 2, target: new DateTime(2030, 1, 1));
        var task = repo.SeedTask(current.Id);

        var result = await workflow.ReachAsync(current.Id, moveOpenTasksTo: chosen.Id);

        Assert.True(result.Succeeded);
        Assert.Equal(chosen.Id, task.MilestoneId);
    }

    [Fact]
    public async Task The_next_milestone_is_never_one_dated_before_the_reached_one()
    {
        var current = repo.Seed("v2", groupId: 1, target: new DateTime(2026, 12, 1));
        repo.Seed("forgotten", groupId: 1, target: new DateTime(2026, 6, 1));
        var sameDay = repo.Seed("same day", groupId: 1, target: new DateTime(2026, 12, 1));
        repo.Seed("later", groupId: 1, target: new DateTime(2027, 1, 1));
        var task = repo.SeedTask(current.Id);

        Assert.True((await workflow.ReachAsync(current.Id)).Succeeded);

        Assert.Equal(sameDay.Id, task.MilestoneId);
    }

    [Fact]
    public async Task Only_earlier_milestones_left_means_there_is_no_next_but_an_undated_one_counts()
    {
        var current = repo.Seed("v2", groupId: 1, target: new DateTime(2026, 12, 1));
        repo.Seed("forgotten", groupId: 1, target: new DateTime(2026, 6, 1));
        repo.SeedTask(current.Id);

        AssertProblem(await workflow.ReachAsync(current.Id), ProblemKind.Conflict);

        var someday = repo.Seed("someday", groupId: 1);
        var other = repo.SeedTask(current.Id);
        Assert.True((await workflow.ReachAsync(current.Id)).Succeeded);
        Assert.Equal(someday.Id, other.MilestoneId);
    }

    [Fact]
    public async Task Reach_with_open_tasks_and_no_next_milestone_is_a_409_that_changes_nothing()
    {
        var current = repo.Seed("v1", groupId: 1, status: MilestoneStatus.Active);
        repo.Seed("reached already", groupId: 1, status: MilestoneStatus.Reached);
        repo.Seed("other group", groupId: 2);
        var task = repo.SeedTask(current.Id);

        var problem = AssertProblem(await workflow.ReachAsync(current.Id), ProblemKind.Conflict);

        Assert.Contains("moveOpenTasksTo", problem.Detail);
        Assert.Equal(MilestoneStatus.Active, current.Status);
        Assert.Null(current.ReachedAt);
        Assert.Equal(current.Id, task.MilestoneId);
        Assert.Empty(repo.Notes);
        Assert.Equal(0, repo.Saves);
    }

    [Fact]
    public async Task An_explicit_target_rescues_the_case_with_no_next_milestone()
    {
        var current = repo.Seed("v1", groupId: 1);
        var elsewhere = repo.Seed("elsewhere", groupId: 2);
        var task = repo.SeedTask(current.Id);

        Assert.True((await workflow.ReachAsync(current.Id, elsewhere.Id)).Succeeded);

        Assert.Equal(elsewhere.Id, task.MilestoneId);
    }

    [Fact]
    public async Task A_bad_explicit_target_is_a_validation_problem_and_nothing_is_saved()
    {
        var current = repo.Seed("v1", groupId: 1);
        var reached = repo.Seed("old", groupId: 1, status: MilestoneStatus.Reached);
        var task = repo.SeedTask(current.Id);

        foreach (var target in new[] { current.Id, 99, reached.Id })
        {
            var problem = AssertProblem(await workflow.ReachAsync(current.Id, target), ProblemKind.Validation);
            Assert.Contains("MoveOpenTasksTo", problem.Errors);
        }

        Assert.Equal(MilestoneStatus.Planned, current.Status);
        Assert.Equal(current.Id, task.MilestoneId);
        Assert.Equal(0, repo.Saves);
    }

    [Fact]
    public async Task Reaching_an_already_Reached_milestone_changes_nothing()
    {
        var milestone = repo.Seed("v1", groupId: 1, status: MilestoneStatus.Reached);
        var reachedAt = milestone.ReachedAt;
        repo.Seed("next", groupId: 1);
        var task = repo.SeedTask(milestone.Id);

        var result = await workflow.ReachAsync(milestone.Id);

        Assert.True(result.Succeeded);
        Assert.Equal(reachedAt, milestone.ReachedAt);
        Assert.Equal(milestone.Id, task.MilestoneId);
        Assert.Empty(repo.Notes);
        Assert.Equal(0, repo.Saves);
    }

    [Fact]
    public async Task Reach_of_an_unknown_milestone_is_not_found()
    {
        AssertProblem(await workflow.ReachAsync(99), ProblemKind.NotFound);
    }

    [Fact]
    public async Task Reach_with_a_stale_If_Match_is_a_412_and_changes_nothing()
    {
        var milestone = repo.Seed("v1", groupId: 1);
        milestone.RowVersion = [0, 0, 0, 0, 0, 0, 0, 7];

        var stale = AssertProblem(await workflow.ReachAsync(milestone.Id, null, "\"0000000000000001\""), ProblemKind.PreconditionFailed);

        Assert.Equal("Milestone has changed", stale.Title);
        Assert.Equal(MilestoneStatus.Planned, milestone.Status);
        Assert.True((await workflow.ReachAsync(milestone.Id, null, "\"0000000000000007\"")).Succeeded);
    }
}

/// <summary>The task side of milestones: the milestone check and PUT /api/tasks/{id}/milestone (no HTTP, no SQL).</summary>
public class TaskMilestoneWorkflowTests
{
    private static readonly DateTime Now = new(2026, 11, 24, 9, 30, 0);

    private readonly FakeTaskRepository repo = new();
    private readonly TaskWorkflow workflow;

    public TaskMilestoneWorkflowTests()
    {
        repo.MilestoneIds.Add(7);
        var clock = new FixedClock(Now);
        workflow = new TaskWorkflow(repo, new TaskService(clock), clock);
    }

    [Fact]
    public async Task SetMilestone_works_on_a_Done_task_without_touching_UpdatedAt()
    {
        var task = repo.Seed("done", StatusType.Done);
        var updatedAt = task.History.UpdatedAt;

        var result = await workflow.SetMilestoneAsync(task.Id, new SetTaskMilestoneRequest { MilestoneId = 7 });

        Assert.True(result.Succeeded);
        Assert.Equal(7, task.MilestoneId);
        Assert.Equal(StatusType.Done, task.Status);
        Assert.Equal(updatedAt, task.History.UpdatedAt);
        Assert.Equal(1, repo.Saves);
    }

    [Fact]
    public async Task SetMilestone_with_null_takes_the_task_off_its_milestone()
    {
        var task = repo.Seed("t");
        task.MilestoneId = 7;

        Assert.True((await workflow.SetMilestoneAsync(task.Id, new SetTaskMilestoneRequest { MilestoneId = null })).Succeeded);

        Assert.Null(task.MilestoneId);
    }

    [Fact]
    public async Task SetMilestone_to_an_unknown_milestone_is_a_validation_problem_and_nothing_is_saved()
    {
        var task = repo.Seed("t");

        var result = await workflow.SetMilestoneAsync(task.Id, new SetTaskMilestoneRequest { MilestoneId = 8 });

        Assert.Equal(ProblemKind.Validation, result.Problem!.Kind);
        Assert.Equal("Milestone 8 does not exist.", Assert.Single(Assert.Contains("MilestoneId", result.Problem.Errors)));
        Assert.Null(task.MilestoneId);
        Assert.Equal(0, repo.Saves);
    }

    [Fact]
    public async Task SetMilestone_on_an_unknown_task_is_not_found()
    {
        var result = await workflow.SetMilestoneAsync(5, new SetTaskMilestoneRequest { MilestoneId = 7 });

        Assert.Equal(ProblemKind.NotFound, result.Problem!.Kind);
    }

    [Fact]
    public async Task Update_and_patch_check_the_milestone_exists()
    {
        var task = repo.Seed("t");

        var update = await workflow.UpdateAsync(task.Id, new UpdateTaskRequest { Title = "t", Status = StatusType.ToDo, MilestoneId = 8 });
        Assert.Contains("MilestoneId", update.Problem!.Errors);

        var good = await workflow.UpdateAsync(task.Id, new UpdateTaskRequest { Title = "t", Status = StatusType.ToDo, MilestoneId = 7 });
        Assert.True(good.Succeeded);
        Assert.Equal(7, task.MilestoneId);

        var json = new System.Text.Json.JsonSerializerOptions(System.Text.Json.JsonSerializerDefaults.Web);
        var patch = System.Text.Json.JsonSerializer.Deserialize<TaskPatchRequest>("""{ "milestoneId": 9 }""", json)!;
        var patched = await workflow.PatchAsync(task.Id, patch);
        Assert.Contains("MilestoneId", patched.Problem!.Errors);
        Assert.Equal(7, task.MilestoneId);
    }

    [Fact]
    public void The_milestone_travels_through_create_update_patch_and_the_response()
    {
        var task = new CreateTaskRequest { Title = "t", MilestoneId = 7 }.ToEntity(Now);
        Assert.Equal(7, task.MilestoneId);
        Assert.Equal(7, task.ToResponse().MilestoneId);

        var merged = task.ToUpdateRequest();
        Assert.Equal(7, merged.MilestoneId);

        var json = new System.Text.Json.JsonSerializerOptions(System.Text.Json.JsonSerializerDefaults.Web);
        System.Text.Json.JsonSerializer.Deserialize<TaskPatchRequest>("""{ "title": "x" }""", json)!.ApplyTo(merged);
        Assert.Equal(7, merged.MilestoneId);

        System.Text.Json.JsonSerializer.Deserialize<TaskPatchRequest>("""{ "milestoneId": null }""", json)!.ApplyTo(merged);
        Assert.Null(merged.MilestoneId);

        merged.ApplyTo(task, Now);
        Assert.Null(task.MilestoneId);
    }
}
