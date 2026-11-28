using TaskTracker.Api.Dtos;
using TaskTracker.Api.Model;
using TaskTracker.Api.Service;
using TaskTracker.Tests.Fakes;

namespace TaskTracker.Tests;

/// <summary>The task rules, checked against an in-memory repository (no HTTP, no SQL).</summary>
public class TaskWorkflowTests
{
    // 2026-11-24 is a Tuesday.
    private static readonly DateTime Now = new(2026, 11, 24, 10, 0, 0);

    private readonly FakeTaskRepository repo = new();
    private readonly TaskWorkflow workflow;

    public TaskWorkflowTests()
    {
        var clock = new FixedClock(Now);
        workflow = new TaskWorkflow(repo, new TaskService(clock), clock);
    }

    private static CreateTaskRequest NewRequest(
        int? parentId = null, int? linkedTaskId = null, List<int>? groupIds = null, StatusType status = StatusType.ToDo) => new()
    {
        Title = "new",
        Status = status,
        ParentId = parentId,
        LinkedTaskId = linkedTaskId,
        GroupIds = groupIds,
    };

    private static UpdateTaskRequest Edit(
        int? parentId = null, int? linkedTaskId = null, List<int>? groupIds = null, StatusType status = StatusType.ToDo) => new()
    {
        Title = "edited",
        Status = status,
        ParentId = parentId,
        LinkedTaskId = linkedTaskId,
        GroupIds = groupIds,
    };

    private static ServiceProblem AssertProblem<T>(ServiceResult<T> result, ProblemKind kind)
    {
        Assert.False(result.Succeeded);
        Assert.Equal(kind, result.Problem!.Kind);
        return result.Problem;
    }

    private static string SingleError(ServiceProblem problem, string field) =>
        Assert.Single(Assert.Contains(field, problem.Errors));

    // ---- create: references ----------------------------------------------------------

    [Fact]
    public async Task Create_with_valid_references_saves_the_task()
    {
        var parent = repo.Seed("parent");
        var earlier = repo.Seed("earlier", StatusType.Done);
        repo.GroupIds.UnionWith([1, 2]);

        var result = await workflow.CreateAsync(NewRequest(parent.Id, earlier.Id, [2, 1, 2]));

        Assert.True(result.Succeeded);
        var task = result.Value!;
        Assert.NotEqual(0, task.Id);
        Assert.Equal(parent.Id, task.ParentId);
        Assert.Equal([1, 2], task.Memberships.Select(m => m.GroupId).Order());
        Assert.Equal(Now, task.History.CreatedAt);
        Assert.Equal(1, repo.Saves);
    }

    [Fact]
    public async Task Create_under_a_missing_parent_is_a_validation_problem()
    {
        var problem = AssertProblem(await workflow.CreateAsync(NewRequest(parentId: 42)), ProblemKind.Validation);

        Assert.Equal("Task 42 does not exist.", SingleError(problem, "ParentId"));
        Assert.Equal(0, repo.Saves);
        Assert.Empty(repo.All);
    }

    [Fact]
    public async Task Create_under_a_Done_parent_is_refused()
    {
        var parent = repo.Seed("finished", StatusType.Done);

        var problem = AssertProblem(await workflow.CreateAsync(NewRequest(parentId: parent.Id)), ProblemKind.Validation);

        Assert.Equal($"Task {parent.Id} is Done, so it can't take new open subtasks.", SingleError(problem, "ParentId"));
    }

    [Fact]
    public async Task A_Done_subtask_may_go_under_a_Done_parent()
    {
        var grandparent = repo.Seed("finished", StatusType.Done);
        var parent = repo.Seed("also finished", StatusType.Done, parentId: grandparent.Id);

        var result = await workflow.CreateAsync(NewRequest(parentId: parent.Id, status: StatusType.Done));

        Assert.True(result.Succeeded);
        Assert.Equal(parent.Id, result.Value!.ParentId);
    }

    [Fact]
    public async Task A_Cancelled_subtask_may_go_under_a_Done_parent()
    {
        var parent = repo.Seed("finished", StatusType.Done);

        var result = await workflow.CreateAsync(NewRequest(parentId: parent.Id, status: StatusType.Cancelled));

        Assert.True(result.Succeeded);
    }

    [Fact]
    public async Task A_Done_ancestor_above_an_open_parent_matters_too()
    {
        var grandparent = repo.Seed("finished", StatusType.Done);
        var parent = repo.Seed("open", parentId: grandparent.Id);

        var problem = AssertProblem(await workflow.CreateAsync(NewRequest(parentId: parent.Id)), ProblemKind.Validation);

        Assert.Equal($"Task {grandparent.Id}, above this task, is Done, so it can't take on open work. Reopen it first.", SingleError(problem, "ParentId"));
    }

    [Fact]
    public async Task A_Cancelled_subtask_may_go_under_a_parent_whose_own_parent_is_Done()
    {
        var grandparent = repo.Seed("finished", StatusType.Done);
        var parent = repo.Seed("dropped", StatusType.Cancelled, parentId: grandparent.Id);

        Assert.True((await workflow.CreateAsync(NewRequest(parentId: parent.Id, status: StatusType.Cancelled))).Succeeded);
    }

    [Fact]
    public async Task Reopening_walks_every_ancestor_not_just_the_parent()
    {
        // A Done task under a Cancelled one under a Done one: reopening it would leave open work
        // (ToDo) beneath a Done task, with only a Cancelled task in between.
        var grandparent = repo.Seed("finished", StatusType.Done);
        var parent = repo.Seed("dropped", StatusType.Cancelled, parentId: grandparent.Id);
        var child = repo.Seed("did it", StatusType.Done, parentId: parent.Id);

        var result = await workflow.MoveAsync(child.Id, StatusMoves.Reopen);

        var problem = AssertProblem(result, ProblemKind.Conflict);
        Assert.Equal("Task cannot be reopened", problem.Title);
        Assert.Contains($"Task {grandparent.Id}", problem.Detail);
        Assert.Equal(StatusType.Done, child.Status);

        // Once the top of the chain is open again, the reopen goes through.
        Assert.True((await workflow.MoveAsync(grandparent.Id, StatusMoves.Reopen)).Succeeded);
        Assert.True((await workflow.MoveAsync(child.Id, StatusMoves.Reopen)).Succeeded);
        Assert.Equal(StatusType.ToDo, child.Status);
    }

    [Fact]
    public async Task Reopening_a_Cancelled_task_checks_every_ancestor_too()
    {
        var grandparent = repo.Seed("finished", StatusType.Done);
        var parent = repo.Seed("dropped", StatusType.Cancelled, parentId: grandparent.Id);
        var child = repo.Seed("dropped too", StatusType.Cancelled, parentId: parent.Id);

        AssertProblem(await workflow.MoveAsync(child.Id, StatusMoves.Reopen), ProblemKind.Conflict);
    }

    [Fact]
    public async Task Create_linked_to_a_missing_task_is_a_validation_problem()
    {
        var problem = AssertProblem(await workflow.CreateAsync(NewRequest(linkedTaskId: 7)), ProblemKind.Validation);

        Assert.Equal("Task 7 does not exist.", SingleError(problem, "LinkedTaskId"));
    }

    [Fact]
    public async Task One_missing_group_is_named()
    {
        repo.GroupIds.Add(1);

        var problem = AssertProblem(await workflow.CreateAsync(NewRequest(groupIds: [1, 5])), ProblemKind.Validation);

        Assert.Equal("Group 5 does not exist.", SingleError(problem, "GroupIds"));
    }

    [Fact]
    public async Task Several_missing_groups_are_listed_once_each_in_order()
    {
        var problem = AssertProblem(await workflow.CreateAsync(NewRequest(groupIds: [9, 3, 9])), ProblemKind.Validation);

        Assert.Equal("Groups 3, 9 do not exist.", SingleError(problem, "GroupIds"));
    }

    [Fact]
    public async Task Every_bad_reference_is_reported_together()
    {
        var problem = AssertProblem(
            await workflow.CreateAsync(NewRequest(parentId: 40, linkedTaskId: 41, groupIds: [42])),
            ProblemKind.Validation);

        Assert.Equal(["ParentId", "LinkedTaskId", "GroupIds"], problem.Errors.Keys);
    }

    // ---- update: parent loops and the Done rule -------------------------------------

    [Fact]
    public async Task A_task_cannot_be_its_own_parent()
    {
        var task = repo.Seed("task");

        var problem = AssertProblem(await workflow.UpdateAsync(task.Id, Edit(parentId: task.Id)), ProblemKind.Validation);

        Assert.Equal("A task cannot be its own parent.", SingleError(problem, "ParentId"));
        Assert.Equal("task", task.Title);
    }

    [Fact]
    public async Task A_task_cannot_move_under_its_own_subtask()
    {
        var root = repo.Seed("root");
        var child = repo.Seed("child", parentId: root.Id);
        var grandchild = repo.Seed("grandchild", parentId: child.Id);

        var problem = AssertProblem(await workflow.UpdateAsync(root.Id, Edit(parentId: grandchild.Id)), ProblemKind.Validation);

        Assert.Equal("That task is one of this task's own subtasks, which would create a loop.", SingleError(problem, "ParentId"));
        Assert.Null(root.ParentId);
    }

    [Fact]
    public async Task A_chain_deeper_than_the_limit_is_refused()
    {
        TaskItem? previous = null;
        for (var i = 0; i <= TaskWorkflow.MaxNesting + 1; i++)
            previous = repo.Seed($"level {i}", parentId: previous?.Id);

        var problem = AssertProblem(await workflow.CreateAsync(NewRequest(parentId: previous!.Id)), ProblemKind.Validation);

        Assert.Equal("Subtasks are nested too deeply.", SingleError(problem, "ParentId"));
    }

    [Fact]
    public async Task A_task_cannot_be_linked_to_itself()
    {
        var task = repo.Seed("task");

        var problem = AssertProblem(await workflow.UpdateAsync(task.Id, Edit(linkedTaskId: task.Id)), ProblemKind.Validation);

        Assert.Equal("A task cannot be linked to itself.", SingleError(problem, "LinkedTaskId"));
    }

    [Fact]
    public async Task Updating_a_missing_task_is_not_found()
    {
        AssertProblem(await workflow.UpdateAsync(99, Edit()), ProblemKind.NotFound);
    }

    [Fact]
    public async Task A_Done_task_cannot_be_updated_even_with_bad_references()
    {
        var task = repo.Seed("done", StatusType.Done);

        // The 409 comes before reference checks, so a bad parent does not turn it into a 400.
        var problem = AssertProblem(await workflow.UpdateAsync(task.Id, Edit(parentId: 99)), ProblemKind.Conflict);

        Assert.Equal("Task is Done", problem.Title);
        Assert.Equal("done", task.Title);
        Assert.Equal(0, repo.Saves);
    }

    [Fact]
    public async Task A_valid_update_is_applied_and_saved()
    {
        var task = repo.Seed("task");

        var result = await workflow.UpdateAsync(task.Id, Edit(status: StatusType.InProgress));

        Assert.True(result.Succeeded);
        Assert.Equal("edited", task.Title);
        Assert.Equal(StatusType.InProgress, task.Status);
        Assert.Equal(Now, task.History.UpdatedAt);
        Assert.Equal(1, repo.Saves);
    }

    // ---- delete ----------------------------------------------------------------------

    [Fact]
    public async Task Deleting_a_missing_task_is_not_found()
    {
        var result = await workflow.DeleteAsync(99);

        Assert.Equal(ProblemKind.NotFound, result.Problem?.Kind);
    }

    [Fact]
    public async Task A_task_with_subtasks_cannot_be_deleted()
    {
        var parent = repo.Seed("parent");
        repo.Seed("child", parentId: parent.Id);

        var result = await workflow.DeleteAsync(parent.Id);

        Assert.Equal(ProblemKind.Conflict, result.Problem?.Kind);
        Assert.Equal("Task has subtasks", result.Problem!.Title);
        Assert.Contains(parent, repo.All);
    }

    [Fact]
    public async Task A_task_others_link_to_cannot_be_deleted()
    {
        var original = repo.Seed("original", StatusType.Done);
        repo.Seed("follow-up", linkedTaskId: original.Id);

        var result = await workflow.DeleteAsync(original.Id);

        Assert.Equal("Task is linked from other tasks", result.Problem?.Title);
    }

    [Fact]
    public async Task A_free_task_is_deleted()
    {
        var task = repo.Seed("task");

        var result = await workflow.DeleteAsync(task.Id);

        Assert.True(result.Succeeded);
        Assert.DoesNotContain(task, repo.All);
    }

    // ---- set groups ------------------------------------------------------------------

    [Fact]
    public async Task Groups_can_be_set_on_a_Done_task_without_touching_UpdatedAt()
    {
        var task = repo.Seed("done", StatusType.Done);
        var updatedAt = task.History.UpdatedAt;
        repo.GroupIds.UnionWith([1, 2]);

        var result = await workflow.SetGroupsAsync(task.Id, new SetTaskGroupsRequest { GroupIds = [2, 1] });

        Assert.True(result.Succeeded);
        Assert.Equal([1, 2], task.Memberships.Select(m => m.GroupId).Order());
        Assert.Equal(updatedAt, task.History.UpdatedAt);
    }

    [Fact]
    public async Task Setting_an_unknown_group_is_a_validation_problem()
    {
        var task = repo.Seed("task");

        var problem = AssertProblem(
            await workflow.SetGroupsAsync(task.Id, new SetTaskGroupsRequest { GroupIds = [4] }),
            ProblemKind.Validation);

        Assert.Equal("Group 4 does not exist.", SingleError(problem, "GroupIds"));
        Assert.Empty(task.Memberships);
    }

    [Fact]
    public async Task Setting_groups_on_a_missing_task_is_not_found()
    {
        AssertProblem(await workflow.SetGroupsAsync(5, new SetTaskGroupsRequest { GroupIds = [] }), ProblemKind.NotFound);
    }

    // ---- complete --------------------------------------------------------------------

    [Fact]
    public async Task Completing_a_plain_task_makes_it_Done()
    {
        var task = repo.Seed("task");

        var result = await workflow.CompleteAsync(task.Id);

        Assert.True(result.Succeeded);
        Assert.Equal(StatusType.Done, task.Status);
        Assert.Equal(1, repo.Saves);
    }

    [Fact]
    public async Task Open_subtasks_block_completion_and_are_named()
    {
        var parent = repo.Seed("parent");
        var a = repo.Seed("a", StatusType.Backlog, parent.Id);
        repo.Seed("b", StatusType.Done, parent.Id);
        repo.Seed("c", StatusType.Cancelled, parent.Id);
        var d = repo.Seed("d", StatusType.InProgress, parent.Id);

        var problem = AssertProblem(await workflow.CompleteAsync(parent.Id), ProblemKind.Conflict);

        Assert.Equal("Task has open subtasks", problem.Title);
        Assert.Equal($"Complete or cancel its subtasks first: {a.Id}, {d.Id}.", problem.Detail);
        Assert.Equal(StatusType.ToDo, parent.Status);
        Assert.Equal(0, repo.Saves);
    }

    [Fact]
    public async Task Completing_an_already_Done_task_is_a_conflict()
    {
        var task = repo.Seed("done", StatusType.Done);

        var problem = AssertProblem(await workflow.CompleteAsync(task.Id), ProblemKind.Conflict);

        Assert.Equal("Task cannot be completed", problem.Title);
        Assert.Equal($"Task {task.Id} is already Done.", problem.Detail);
    }

    [Fact]
    public async Task A_recurrence_that_cannot_be_used_is_a_conflict_and_nothing_is_saved()
    {
        // Recurring, but with no date to count from.
        var task = repo.Seed(new TaskItem { Id = 0, Title = "broken", Recurrence = "FREQ=DAILY" });

        var problem = AssertProblem(await workflow.CompleteAsync(task.Id), ProblemKind.Conflict);

        Assert.Equal("Task cannot be completed", problem.Title);
        Assert.Equal(0, task.CompletionCount);
        Assert.Equal(0, repo.Saves);
    }

    [Fact]
    public async Task Completing_a_recurring_task_resets_its_subtasks_at_every_depth()
    {
        var earlier = Now.AddDays(-3);
        var parent = repo.Seed(new TaskItem { Id = 0, Title = "weekly", DueDate = Now.Date, Recurrence = "FREQ=WEEKLY" });

        TaskItem Child(string title, StatusType status, int parentId) =>
            repo.Seed(new TaskItem { Id = 0, Title = title, Status = status, ParentId = parentId, History = { UpdatedAt = earlier } });

        var done = Child("done", StatusType.Done, parent.Id);
        var cancelled = Child("cancelled", StatusType.Cancelled, parent.Id);
        var inProgress = Child("in progress", StatusType.InProgress, done.Id);
        var backlog = Child("backlog", StatusType.Backlog, done.Id);
        var deepDone = Child("deep", StatusType.Done, inProgress.Id);

        // Only Done/Cancelled direct children, so completion is allowed.
        var result = await workflow.CompleteAsync(parent.Id);

        Assert.True(result.Succeeded);
        Assert.Equal(StatusType.ToDo, parent.Status);
        Assert.Equal(Now.Date.AddDays(7), parent.DueDate);

        Assert.Equal(StatusType.ToDo, done.Status);
        Assert.Equal(StatusType.ToDo, inProgress.Status);
        Assert.Equal(StatusType.ToDo, deepDone.Status);
        Assert.Equal(Now, deepDone.History.UpdatedAt);

        Assert.Equal(StatusType.Cancelled, cancelled.Status);
        Assert.Equal(StatusType.Backlog, backlog.Status);
        Assert.Equal(earlier, backlog.History.UpdatedAt);

        Assert.Equal(1, repo.Saves);
    }

    [Fact]
    public async Task When_the_series_runs_out_subtasks_are_left_alone()
    {
        var parent = repo.Seed(new TaskItem { Id = 0, Title = "last one", DueDate = Now.Date, Recurrence = "FREQ=DAILY;COUNT=1" });
        var child = repo.Seed("child", StatusType.Done, parent.Id);

        var result = await workflow.CompleteAsync(parent.Id);

        Assert.True(result.Succeeded);
        Assert.Equal(StatusType.Done, parent.Status);
        Assert.Equal(StatusType.Done, child.Status);
    }

    // ---- completion log --------------------------------------------------------------

    [Fact]
    public async Task Completing_writes_one_log_entry_for_the_occurrence_in_the_same_save()
    {
        var due = new DateTime(2026, 11, 23, 9, 0, 0);
        var task = repo.Seed(new TaskItem { Id = 0, Title = "weekly", DueDate = due, ScheduledDate = due.AddDays(-2), Recurrence = "FREQ=WEEKLY" });

        var result = await workflow.CompleteAsync(task.Id, note: "  went fine  ");

        Assert.True(result.Succeeded);
        var entry = Assert.Single(repo.Completions);
        Assert.Equal(task.Id, entry.TaskId);
        Assert.Equal(Now, entry.CompletedAt);
        Assert.Equal(task.History.CompletedAt, entry.CompletedAt);
        Assert.False(entry.Skipped);
        Assert.Equal("went fine", entry.Note);
        Assert.Equal(due, entry.DueDate);                    // the occurrence that was done,
        Assert.Equal(due.AddDays(-2), entry.ScheduledDate);
        Assert.Equal(due.AddDays(7), task.DueDate);          // not the one the task moved on to
        Assert.Equal(1, repo.Saves);
    }

    [Fact]
    public async Task A_plain_task_gets_a_log_entry_too_and_a_blank_note_is_stored_as_null()
    {
        var task = repo.Seed("task");

        Assert.True((await workflow.CompleteAsync(task.Id, note: "   ")).Succeeded);

        var entry = Assert.Single(repo.Completions);
        Assert.Null(entry.Note);
        Assert.Null(entry.DueDate);
        Assert.Null(entry.ScheduledDate);
    }

    [Fact]
    public async Task A_note_longer_than_the_limit_after_trimming_is_a_validation_problem_and_nothing_changes()
    {
        var task = repo.Seed("task");

        var problem = AssertProblem(await workflow.CompleteAsync(task.Id, note: new string('x', 4001)), ProblemKind.Validation);

        Assert.Contains("4000", SingleError(problem, "Note"));
        Assert.Equal(StatusType.ToDo, task.Status);
        Assert.Empty(repo.Completions);
        Assert.Equal(0, repo.Saves);

        Assert.True((await workflow.CompleteAsync(task.Id, note: "  " + new string('x', 4000) + "  ")).Succeeded);
        Assert.Equal(4000, Assert.Single(repo.Completions).Note!.Length);
    }

    [Fact]
    public async Task A_refused_completion_writes_no_log_entry()
    {
        var task = repo.Seed("done", StatusType.Done);

        AssertProblem(await workflow.CompleteAsync(task.Id), ProblemKind.Conflict);

        Assert.Empty(repo.Completions);
    }

    // ---- skip ------------------------------------------------------------------------

    [Fact]
    public async Task Skipping_moves_a_recurring_task_on_without_counting_it()
    {
        var lastDone = Now.AddDays(-7);
        var task = repo.Seed(new TaskItem
        {
            Id = 0, Title = "weekly", DueDate = Now.Date, Recurrence = "FREQ=WEEKLY;COUNT=3", Status = StatusType.InProgress,
            CompletionCount = 4, History = { CompletedAt = lastDone },
        });

        var result = await workflow.SkipAsync(task.Id, note: "away");

        Assert.True(result.Succeeded);
        Assert.Equal(StatusType.ToDo, task.Status);
        Assert.Equal(Now.Date.AddDays(7), task.DueDate);
        Assert.Equal("FREQ=WEEKLY;COUNT=2", task.Recurrence); // a skip uses up an occurrence
        Assert.Equal(4, task.CompletionCount);
        Assert.Equal(lastDone, task.History.CompletedAt);
        Assert.Equal(Now, task.History.UpdatedAt);

        var entry = Assert.Single(repo.Completions);
        Assert.True(entry.Skipped);
        Assert.Equal("away", entry.Note);
        Assert.Equal(Now, entry.CompletedAt);
        Assert.Equal(Now.Date, entry.DueDate);
        Assert.Equal(1, repo.Saves);
    }

    [Fact]
    public async Task A_one_off_task_cannot_be_skipped()
    {
        var task = repo.Seed("one-off");

        var problem = AssertProblem(await workflow.SkipAsync(task.Id), ProblemKind.Conflict);

        Assert.Equal("Task cannot be skipped", problem.Title);
        Assert.Equal(StatusType.ToDo, task.Status);
        Assert.Empty(repo.Completions);
        Assert.Equal(0, repo.Saves);
    }

    [Fact]
    public async Task Open_subtasks_do_not_block_a_skip_and_are_reset_for_the_next_occurrence()
    {
        var parent = repo.Seed(new TaskItem { Id = 0, Title = "weekly", DueDate = Now.Date, Recurrence = "FREQ=WEEKLY" });
        var inProgress = repo.Seed("in progress", StatusType.InProgress, parent.Id);
        var todo = repo.Seed("todo", StatusType.ToDo, parent.Id);

        var result = await workflow.SkipAsync(parent.Id);

        Assert.True(result.Succeeded);
        Assert.Equal(Now.Date.AddDays(7), parent.DueDate);
        Assert.Equal(StatusType.ToDo, inProgress.Status);
        Assert.Equal(StatusType.ToDo, todo.Status);
    }

    [Fact]
    public async Task Skipping_the_last_occurrence_makes_the_task_Done_without_counting_it()
    {
        var task = repo.Seed(new TaskItem { Id = 0, Title = "last one", DueDate = Now.Date, Recurrence = "FREQ=DAILY;COUNT=1" });

        var result = await workflow.SkipAsync(task.Id);

        Assert.True(result.Succeeded);
        Assert.Equal(StatusType.Done, task.Status);
        Assert.Equal(0, task.CompletionCount);
        Assert.Null(task.History.CompletedAt);
        Assert.True(Assert.Single(repo.Completions).Skipped);
    }

    [Fact]
    public async Task Open_subtasks_block_skipping_the_last_occurrence()
    {
        var parent = repo.Seed(new TaskItem { Id = 0, Title = "last one", DueDate = Now.Date, Recurrence = "FREQ=DAILY;COUNT=1" });
        var open = repo.Seed("open", StatusType.ToDo, parent.Id);

        var problem = AssertProblem(await workflow.SkipAsync(parent.Id), ProblemKind.Conflict);

        Assert.Equal("Task has open subtasks", problem.Title);
        Assert.Contains(open.Id.ToString(), problem.Detail);
        Assert.Equal(StatusType.ToDo, parent.Status);
        Assert.Equal(Now.Date, parent.DueDate);
        Assert.Empty(repo.Completions);
        Assert.Equal(0, repo.Saves);
    }

    [Fact]
    public async Task A_Done_or_Cancelled_recurring_task_cannot_be_skipped()
    {
        var done = repo.Seed(new TaskItem { Id = 0, Title = "done", Status = StatusType.Done, DueDate = Now.Date, Recurrence = "FREQ=DAILY" });
        var cancelled = repo.Seed(new TaskItem { Id = 0, Title = "cancelled", Status = StatusType.Cancelled, DueDate = Now.Date, Recurrence = "FREQ=DAILY" });

        Assert.Equal("Task cannot be skipped", AssertProblem(await workflow.SkipAsync(done.Id), ProblemKind.Conflict).Title);
        Assert.Equal("Task cannot be skipped", AssertProblem(await workflow.SkipAsync(cancelled.Id), ProblemKind.Conflict).Title);
        Assert.Empty(repo.Completions);
    }

    // ---- reopening a Done task -------------------------------------------------------

    // The same list the reopen endpoint passes.
    private static readonly StatusType[] ReopenFrom = [StatusType.Cancelled, StatusType.Backlog, StatusType.Done];

    private Task<ServiceResult<TaskItem>> Reopen(int id) =>
        workflow.MoveAsync(id, StatusType.ToDo, ReopenFrom, "reopened", "Only a Cancelled, Backlog or Done task can be reopened.");

    [Fact]
    public async Task Reopening_a_Done_task_makes_it_ToDo_and_keeps_its_completion_history()
    {
        var completedAt = Now.AddDays(-1);
        var task = repo.Seed(new TaskItem { Id = 0, Title = "done", Status = StatusType.Done, CompletionCount = 2, History = { CompletedAt = completedAt } });

        var result = await Reopen(task.Id);

        Assert.True(result.Succeeded);
        Assert.Equal(StatusType.ToDo, task.Status);
        Assert.Equal(2, task.CompletionCount);
        Assert.Equal(completedAt, task.History.CompletedAt);
        Assert.Equal(Now, task.History.UpdatedAt);
        Assert.Equal(1, repo.Saves);
    }

    [Fact]
    public async Task A_Done_subtask_of_a_Done_parent_cannot_be_reopened()
    {
        var parent = repo.Seed("parent", StatusType.Done);
        var child = repo.Seed("child", StatusType.Done, parent.Id);

        var problem = AssertProblem(await Reopen(child.Id), ProblemKind.Conflict);

        Assert.Equal("Task cannot be reopened", problem.Title);
        Assert.Equal(StatusType.Done, child.Status);
        Assert.Equal(0, repo.Saves);
    }

    [Fact]
    public async Task Reopening_a_Done_parent_leaves_its_subtasks_as_they_are()
    {
        var parent = repo.Seed("parent", StatusType.Done);
        var child = repo.Seed("child", StatusType.Done, parent.Id);

        Assert.True((await Reopen(parent.Id)).Succeeded);

        Assert.Equal(StatusType.ToDo, parent.Status);
        Assert.Equal(StatusType.Done, child.Status);
    }

    [Theory]
    [InlineData(StatusType.InProgress)]
    [InlineData(StatusType.Cancelled)]
    public async Task Other_moves_still_cannot_start_from_Done(StatusType to)
    {
        var task = repo.Seed("done", StatusType.Done);

        var problem = AssertProblem(
            await workflow.MoveAsync(task.Id, to, [StatusType.Backlog, StatusType.ToDo, StatusType.InProgress], "moved", "Not from Done."),
            ProblemKind.Conflict);

        Assert.Equal("Task is Done", problem.Title);
        Assert.Contains("Reopen it first", problem.Detail);
        Assert.Equal(StatusType.Done, task.Status);
    }

    [Fact]
    public async Task A_reopened_recurring_task_whose_series_ran_out_finishes_when_completed_again()
    {
        var task = repo.Seed(new TaskItem { Id = 0, Title = "last one", DueDate = Now.Date, Recurrence = "FREQ=DAILY;COUNT=1" });
        Assert.True((await workflow.CompleteAsync(task.Id)).Succeeded);
        Assert.Equal(StatusType.Done, task.Status);

        Assert.True((await Reopen(task.Id)).Succeeded);
        Assert.Equal(StatusType.ToDo, task.Status);
        Assert.Equal("FREQ=DAILY;COUNT=1", task.Recurrence);
        Assert.Equal(Now.Date, task.DueDate);

        Assert.True((await workflow.CompleteAsync(task.Id)).Succeeded);
        Assert.Equal(StatusType.Done, task.Status);
        Assert.Equal(2, task.CompletionCount);
        Assert.Equal(2, repo.Completions.Count);
    }
}
