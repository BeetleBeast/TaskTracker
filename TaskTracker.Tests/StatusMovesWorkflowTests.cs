using TaskTracker.Api.Dtos;
using TaskTracker.Api.Model;
using TaskTracker.Api.Service;
using TaskTracker.Tests.Fakes;

namespace TaskTracker.Tests;

/// <summary>
/// The status moves (start, wait, review, cancel, reopen) and the Waiting and InReview statuses,
/// checked against an in-memory repository (no HTTP, no SQL).
/// </summary>
public class StatusMovesWorkflowTests
{
    // 2026-11-24 is a Tuesday.
    private static readonly DateTime Now = new(2026, 11, 24, 10, 0, 0);
    private static readonly DateTime Earlier = Now.AddDays(-3);
    private static readonly DateTime FollowUp = new(2026, 11, 27, 9, 0, 0);

    private readonly FakeTaskRepository repo = new();
    private readonly TaskWorkflow workflow;

    public StatusMovesWorkflowTests()
    {
        var clock = new FixedClock(Now);
        workflow = new TaskWorkflow(repo, new TaskService(clock), clock);
    }

    // The moves by endpoint name, as the controller uses them.
    private static readonly Dictionary<string, StatusMove> Moves = new()
    {
        ["start"] = StatusMoves.Start,
        ["wait"] = StatusMoves.Wait,
        ["review"] = StatusMoves.Review,
        ["cancel"] = StatusMoves.Cancel,
        ["reopen"] = StatusMoves.Reopen,
    };

    private Task<ServiceResult<TaskItem>> Move(string move, int id) =>
        move == "wait" ? workflow.WaitAsync(id, null) : workflow.MoveAsync(id, Moves[move]);

    // A task in `status`, last changed `Earlier`. A Waiting one has a wait.
    private TaskItem Seed(StatusType status, int? parentId = null, string? recurrence = null)
    {
        var task = new TaskItem
        {
            Id = 0,
            Title = status.ToString(),
            Status = status,
            ParentId = parentId,
            Recurrence = recurrence,
            DueDate = recurrence is null ? null : Now.Date,
            History = { CreatedAt = Earlier, UpdatedAt = Earlier },
        };
        if (status == StatusType.Waiting)
        {
            task.WaitingOn = "Sam's reply";
            task.FollowUpDate = FollowUp;
        }
        return repo.Seed(task);
    }

    private static WaitRequest WaitBody(string? waitingOn = null, DateTime? followUpDate = null, bool sendWaitingOn = true, bool sendFollowUp = true)
    {
        var body = new WaitRequest();
        if (sendWaitingOn) body.WaitingOn = waitingOn;
        if (sendFollowUp) body.FollowUpDate = followUpDate;
        return body;
    }

    private static ServiceProblem AssertProblem<T>(ServiceResult<T> result, ProblemKind kind)
    {
        Assert.False(result.Succeeded);
        Assert.Equal(kind, result.Problem!.Kind);
        return result.Problem;
    }

    private static void AssertNoWait(TaskItem task)
    {
        Assert.Null(task.WaitingOn);
        Assert.Null(task.FollowUpDate);
    }

    // ---- the transition table --------------------------------------------------------

    public static TheoryData<string, StatusType> AllowedMoves()
    {
        var data = new TheoryData<string, StatusType>();
        foreach (var (name, move) in Moves)
            foreach (var from in move.From)
                data.Add(name, from);
        return data;
    }

    public static TheoryData<string, StatusType> RefusedMoves()
    {
        var data = new TheoryData<string, StatusType>();
        foreach (var (name, move) in Moves)
            foreach (var from in Enum.GetValues<StatusType>())
                if (from != move.To && !move.From.Contains(from))
                    data.Add(name, from);
        return data;
    }

    [Fact]
    public void The_moves_allow_exactly_the_documented_statuses()
    {
        Assert.Equal([StatusType.Backlog, StatusType.ToDo, StatusType.Waiting, StatusType.InReview], StatusMoves.Start.From);
        Assert.Equal([StatusType.Backlog, StatusType.ToDo, StatusType.InProgress, StatusType.InReview], StatusMoves.Wait.From);
        Assert.Equal([StatusType.ToDo, StatusType.InProgress, StatusType.Waiting], StatusMoves.Review.From);
        Assert.Equal(StatusMoves.Open, StatusMoves.Cancel.From);
        Assert.Equal([StatusType.Cancelled, StatusType.Backlog, StatusType.Done], StatusMoves.Reopen.From);

        Assert.Equal(
            [StatusType.Backlog, StatusType.ToDo, StatusType.InProgress, StatusType.Waiting, StatusType.InReview],
            StatusMoves.Open);
        Assert.All(Enum.GetValues<StatusType>(), s => Assert.Equal(StatusMoves.Open.Contains(s), StatusMoves.IsOpen(s)));
    }

    [Theory]
    [MemberData(nameof(AllowedMoves))]
    public async Task Every_allowed_move_changes_the_status_and_updatedAt_only(string move, StatusType from)
    {
        var task = Seed(from);

        var result = await Move(move, task.Id);

        Assert.True(result.Succeeded, result.Problem?.Detail);
        Assert.Equal(Moves[move].To, task.Status);
        Assert.Equal(Now, task.History.UpdatedAt);
        Assert.Equal(Earlier, task.History.CreatedAt);
        AssertNoWait(task); // left Waiting (wait fields cleared), or came to Waiting without a body
        Assert.Equal(1, repo.Saves);
    }

    [Theory]
    [MemberData(nameof(RefusedMoves))]
    public async Task Every_other_move_is_a_conflict_and_changes_nothing(string move, StatusType from)
    {
        var task = Seed(from);

        var problem = AssertProblem(await Move(move, task.Id), ProblemKind.Conflict);

        Assert.Equal(from == StatusType.Done ? "Task is Done" : $"Task cannot be {Moves[move].Done}", problem.Title);
        Assert.Equal(from, task.Status);
        Assert.Equal(Earlier, task.History.UpdatedAt);
        Assert.Equal(from == StatusType.Waiting ? "Sam's reply" : null, task.WaitingOn);
        Assert.Equal(0, repo.Saves);
    }

    [Theory]
    [InlineData("start")]
    [InlineData("wait")]
    [InlineData("review")]
    [InlineData("cancel")]
    [InlineData("reopen")]
    public async Task A_move_to_where_the_task_already_is_returns_it_unchanged(string move)
    {
        var task = Seed(Moves[move].To);

        var result = await Move(move, task.Id);

        Assert.Same(task, result.Value);
        Assert.Equal(Earlier, task.History.UpdatedAt);
        Assert.Equal(0, repo.Saves);
        if (move == "wait")
        {
            Assert.Equal("Sam's reply", task.WaitingOn); // no body: the wait stays as it is
            Assert.Equal(FollowUp, task.FollowUpDate);
        }
    }

    [Fact]
    public async Task The_new_moves_on_a_missing_task_are_not_found()
    {
        AssertProblem(await workflow.WaitAsync(99, WaitBody("x")), ProblemKind.NotFound);
        AssertProblem(await workflow.MoveAsync(99, StatusMoves.Review), ProblemKind.NotFound);
    }

    [Fact]
    public async Task A_stale_If_Match_on_wait_or_review_is_a_precondition_failure()
    {
        var task = Seed(StatusType.ToDo);
        task.RowVersion = [0, 0, 0, 0, 0, 0, 0, 7];

        AssertProblem(await workflow.WaitAsync(task.Id, WaitBody("x"), "\"0000000000000001\""), ProblemKind.PreconditionFailed);
        AssertProblem(await workflow.MoveAsync(task.Id, StatusMoves.Review, "\"0000000000000001\""), ProblemKind.PreconditionFailed);
        Assert.Equal(StatusType.ToDo, task.Status);

        Assert.True((await workflow.MoveAsync(task.Id, StatusMoves.Review, "\"0000000000000007\"")).Succeeded);
        Assert.Equal(StatusType.InReview, task.Status);
    }

    // ---- wait and its fields -------------------------------------------------------

    [Fact]
    public async Task Wait_sets_the_fields_from_the_body_trimmed_and_as_wall_clock_time()
    {
        var task = Seed(StatusType.InProgress);

        var result = await workflow.WaitAsync(task.Id, WaitBody("  the plumber  ", DateTime.SpecifyKind(FollowUp, DateTimeKind.Utc)));

        Assert.True(result.Succeeded);
        Assert.Equal(StatusType.Waiting, task.Status);
        Assert.Equal("the plumber", task.WaitingOn);
        Assert.Equal(FollowUp, task.FollowUpDate);
        Assert.Equal(DateTimeKind.Unspecified, task.FollowUpDate!.Value.Kind);
        Assert.Equal(Now, task.History.UpdatedAt);
    }

    [Fact]
    public async Task Blank_waitingOn_is_stored_as_null()
    {
        var task = Seed(StatusType.ToDo);

        Assert.True((await workflow.WaitAsync(task.Id, WaitBody("   ", null))).Succeeded);

        Assert.Equal(StatusType.Waiting, task.Status);
        AssertNoWait(task);
    }

    [Fact]
    public async Task Wait_again_with_the_same_values_is_already_there()
    {
        var task = Seed(StatusType.Waiting);

        var result = await workflow.WaitAsync(task.Id, WaitBody(" Sam's reply ", FollowUp));

        Assert.Same(task, result.Value);
        Assert.Equal(Earlier, task.History.UpdatedAt);
        Assert.Equal(0, repo.Saves);
    }

    [Fact]
    public async Task Wait_on_a_Waiting_task_with_new_values_changes_them()
    {
        var task = Seed(StatusType.Waiting);
        var later = FollowUp.AddDays(3);

        var result = await workflow.WaitAsync(task.Id, WaitBody("the client", later));

        Assert.True(result.Succeeded);
        Assert.Equal(StatusType.Waiting, task.Status);
        Assert.Equal("the client", task.WaitingOn);
        Assert.Equal(later, task.FollowUpDate);
        Assert.Equal(Now, task.History.UpdatedAt);
        Assert.Equal(1, repo.Saves);
    }

    [Fact]
    public async Task Wait_body_fields_left_out_are_kept_and_null_clears()
    {
        var task = Seed(StatusType.Waiting);

        // Only the date is sent: the text stays.
        Assert.True((await workflow.WaitAsync(task.Id, WaitBody(followUpDate: FollowUp.AddDays(1), sendWaitingOn: false))).Succeeded);
        Assert.Equal("Sam's reply", task.WaitingOn);
        Assert.Equal(FollowUp.AddDays(1), task.FollowUpDate);

        // Only the text, as null: it is cleared and the date stays.
        Assert.True((await workflow.WaitAsync(task.Id, WaitBody(null, sendFollowUp: false))).Succeeded);
        Assert.Null(task.WaitingOn);
        Assert.Equal(FollowUp.AddDays(1), task.FollowUpDate);

        // An empty body: nothing to change.
        var saves = repo.Saves;
        Assert.Same(task, (await workflow.WaitAsync(task.Id, new WaitRequest())).Value);
        Assert.Equal(saves, repo.Saves);
    }

    [Fact]
    public async Task WaitingOn_longer_than_the_limit_after_trimming_is_a_validation_problem()
    {
        var task = Seed(StatusType.ToDo);

        var problem = AssertProblem(await workflow.WaitAsync(task.Id, WaitBody(new string('x', TaskItem.MaxWaitingOnLength + 1))), ProblemKind.Validation);

        Assert.Contains(nameof(WaitRequest.WaitingOn), problem.Errors.Keys);
        Assert.Equal(StatusType.ToDo, task.Status);
        Assert.Equal(0, repo.Saves);

        // Exactly the limit, with spaces around it, is fine.
        var fits = " " + new string('x', TaskItem.MaxWaitingOnLength) + " ";
        Assert.True((await workflow.WaitAsync(task.Id, WaitBody(fits))).Succeeded);
        Assert.Equal(TaskItem.MaxWaitingOnLength, task.WaitingOn!.Length);
    }

    [Fact]
    public async Task Wait_on_a_Done_task_is_locked_even_with_a_body()
    {
        var task = Seed(StatusType.Done);

        Assert.Equal("Task is Done", AssertProblem(await workflow.WaitAsync(task.Id, WaitBody("x")), ProblemKind.Conflict).Title);
        AssertNoWait(task);
    }

    // ---- leaving Waiting clears the wait ---------------------------------------------

    [Fact]
    public async Task Completing_a_Waiting_or_InReview_task_works_and_clears_the_wait()
    {
        var waiting = Seed(StatusType.Waiting);
        var inReview = Seed(StatusType.InReview);

        Assert.True((await workflow.CompleteAsync(waiting.Id)).Succeeded);
        Assert.True((await workflow.CompleteAsync(inReview.Id)).Succeeded);

        Assert.Equal(StatusType.Done, waiting.Status);
        Assert.Equal(StatusType.Done, inReview.Status);
        AssertNoWait(waiting);
        Assert.Equal(2, repo.Completions.Count);
    }

    [Fact]
    public async Task Completing_or_skipping_a_Waiting_recurring_task_moves_it_on_without_its_wait()
    {
        var completed = Seed(StatusType.Waiting, recurrence: "FREQ=WEEKLY");
        var skipped = Seed(StatusType.Waiting, recurrence: "FREQ=WEEKLY");

        Assert.True((await workflow.CompleteAsync(completed.Id)).Succeeded);
        Assert.True((await workflow.SkipAsync(skipped.Id)).Succeeded);

        foreach (var task in new[] { completed, skipped })
        {
            Assert.Equal(StatusType.ToDo, task.Status);
            Assert.Equal(Now.Date.AddDays(7), task.DueDate);
            AssertNoWait(task);
        }
    }

    [Fact]
    public async Task Skipping_an_InReview_recurring_task_works()
    {
        var task = Seed(StatusType.InReview, recurrence: "FREQ=DAILY");

        Assert.True((await workflow.SkipAsync(task.Id)).Succeeded);

        Assert.Equal(StatusType.ToDo, task.Status);
        Assert.Equal(0, task.CompletionCount);
    }

    [Fact]
    public async Task Patching_only_the_status_away_from_Waiting_clears_the_wait()
    {
        var task = Seed(StatusType.Waiting);

        var result = await workflow.PatchAsync(task.Id, new TaskPatchRequest { Status = StatusType.ToDo });

        Assert.True(result.Succeeded);
        Assert.Equal(StatusType.ToDo, task.Status);
        AssertNoWait(task);
    }

    [Fact]
    public async Task A_PUT_that_keeps_a_task_Waiting_keeps_only_the_wait_it_sends()
    {
        var task = Seed(StatusType.Waiting);

        var result = await workflow.UpdateAsync(task.Id, new UpdateTaskRequest { Title = "still waiting", Status = StatusType.Waiting, WaitingOn = "the bank" });

        Assert.True(result.Succeeded);
        Assert.Equal("the bank", task.WaitingOn);
        Assert.Null(task.FollowUpDate); // left out of a PUT, so cleared
    }

    // ---- the wait fields need a Waiting task -----------------------------------------

    [Fact]
    public async Task Patching_wait_fields_onto_a_task_that_is_not_Waiting_is_a_validation_problem()
    {
        var task = Seed(StatusType.InProgress);

        var problem = AssertProblem(
            await workflow.PatchAsync(task.Id, new TaskPatchRequest { WaitingOn = "Sam", FollowUpDate = FollowUp }),
            ProblemKind.Validation);

        Assert.Contains(nameof(TaskInput.WaitingOn), problem.Errors.Keys);
        Assert.Contains(nameof(TaskInput.FollowUpDate), problem.Errors.Keys);
        AssertNoWait(task);
        Assert.Equal(0, repo.Saves);
    }

    [Fact]
    public async Task Patching_a_Waiting_task_away_from_Waiting_while_sending_a_wait_is_a_validation_problem()
    {
        var task = Seed(StatusType.Waiting);

        var problem = AssertProblem(
            await workflow.PatchAsync(task.Id, new TaskPatchRequest { Status = StatusType.InProgress, FollowUpDate = FollowUp }),
            ProblemKind.Validation);

        Assert.Equal(new[] { nameof(TaskInput.FollowUpDate) }, problem.Errors.Keys);
        Assert.Equal(StatusType.Waiting, task.Status);
    }

    [Fact]
    public async Task Patching_null_wait_fields_is_fine_on_any_task()
    {
        var task = Seed(StatusType.ToDo);

        Assert.True((await workflow.PatchAsync(task.Id, new TaskPatchRequest { WaitingOn = null, FollowUpDate = null })).Succeeded);
        Assert.True((await workflow.PatchAsync(task.Id, new TaskPatchRequest { WaitingOn = "  " })).Succeeded); // blank counts as none
        AssertNoWait(task);
    }

    [Fact]
    public async Task A_patch_that_moves_the_task_to_Waiting_may_set_the_wait()
    {
        var task = Seed(StatusType.ToDo);

        var result = await workflow.PatchAsync(task.Id, new TaskPatchRequest { Status = StatusType.Waiting, WaitingOn = " Sam ", FollowUpDate = FollowUp });

        Assert.True(result.Succeeded);
        Assert.Equal(StatusType.Waiting, task.Status);
        Assert.Equal("Sam", task.WaitingOn);
        Assert.Equal(FollowUp, task.FollowUpDate);
    }

    [Fact]
    public async Task Patching_the_wait_of_a_Waiting_task_changes_only_what_is_sent()
    {
        var task = Seed(StatusType.Waiting);

        Assert.True((await workflow.PatchAsync(task.Id, new TaskPatchRequest { WaitingOn = "the client" })).Succeeded);

        Assert.Equal(StatusType.Waiting, task.Status);
        Assert.Equal("the client", task.WaitingOn);
        Assert.Equal(FollowUp, task.FollowUpDate);
    }

    // ---- subtasks --------------------------------------------------------------------

    [Theory]
    [InlineData(StatusType.Waiting)]
    [InlineData(StatusType.InReview)]
    public async Task Waiting_and_InReview_subtasks_block_completing_their_parent(StatusType status)
    {
        var parent = Seed(StatusType.ToDo);
        var child = Seed(status, parent.Id);

        var problem = AssertProblem(await workflow.CompleteAsync(parent.Id), ProblemKind.Conflict);

        Assert.Equal("Task has open subtasks", problem.Title);
        Assert.Contains(child.Id.ToString(), problem.Detail);
        Assert.Equal(StatusType.ToDo, parent.Status);
    }

    [Fact]
    public async Task Completing_a_recurring_parent_puts_deeper_Waiting_and_InReview_subtasks_back_to_ToDo_without_their_wait()
    {
        // Only direct subtasks block a completion, so the open ones sit under a Done one.
        var parent = Seed(StatusType.ToDo, recurrence: "FREQ=WEEKLY");
        var done = Seed(StatusType.Done, parent.Id);
        var waiting = Seed(StatusType.Waiting, done.Id);
        var inReview = Seed(StatusType.InReview, done.Id);

        Assert.True((await workflow.CompleteAsync(parent.Id)).Succeeded);

        foreach (var child in new[] { done, waiting, inReview })
        {
            Assert.Equal(StatusType.ToDo, child.Status);
            AssertNoWait(child);
            Assert.Equal(Now, child.History.UpdatedAt);
        }
    }

    [Fact]
    public async Task Skipping_a_recurring_parent_puts_Waiting_and_InReview_subtasks_back_to_ToDo_without_their_wait()
    {
        // Open subtasks don't block a skip, so they can be direct subtasks here.
        var parent = Seed(StatusType.ToDo, recurrence: "FREQ=WEEKLY");
        var waiting = Seed(StatusType.Waiting, parent.Id);
        var inReview = Seed(StatusType.InReview, parent.Id);
        var deepWaiting = Seed(StatusType.Waiting, inReview.Id);
        var backlog = Seed(StatusType.Backlog, parent.Id);

        Assert.True((await workflow.SkipAsync(parent.Id)).Succeeded);

        foreach (var child in new[] { waiting, inReview, deepWaiting })
        {
            Assert.Equal(StatusType.ToDo, child.Status);
            AssertNoWait(child);
            Assert.Equal(Now, child.History.UpdatedAt);
        }
        Assert.Equal(StatusType.Backlog, backlog.Status);
        Assert.Equal(Earlier, backlog.History.UpdatedAt);
    }

    [Theory]
    [InlineData(StatusType.Waiting)]
    [InlineData(StatusType.InReview)]
    public async Task A_Waiting_or_InReview_task_cannot_go_under_a_Done_parent(StatusType status)
    {
        var parent = Seed(StatusType.Done);
        var task = Seed(StatusType.ToDo);

        var problem = AssertProblem(
            await workflow.PatchAsync(task.Id, new TaskPatchRequest { ParentId = parent.Id, Status = status }),
            ProblemKind.Validation);

        Assert.Contains(nameof(TaskInput.ParentId), problem.Errors.Keys);
        Assert.Null(task.ParentId);
    }
}
