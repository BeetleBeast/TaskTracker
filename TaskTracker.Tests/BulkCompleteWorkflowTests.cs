using TaskTracker.Api.Model;
using TaskTracker.Api.Service;
using TaskTracker.Tests.Fakes;

namespace TaskTracker.Tests;

/// <summary>Completing several tasks at once, against an in-memory repository (no HTTP, no SQL).</summary>
public class BulkCompleteWorkflowTests
{
    private static readonly DateTime Now = new(2026, 11, 24, 10, 0, 0);

    private readonly FakeTaskRepository repo = new();
    private readonly TaskWorkflow workflow;

    public BulkCompleteWorkflowTests()
    {
        var clock = new FixedClock(Now);
        workflow = new TaskWorkflow(repo, new TaskService(clock), clock);
    }

    private TaskItem Blocking(TaskItem task, params TaskItem[] blockers)
    {
        task.Dependencies.AddRange(blockers.Select(b => new TaskDependency { TaskId = task.Id, BlockedById = b.Id }));
        return task;
    }

    [Fact]
    public async Task A_batch_is_completed_in_one_save_in_the_order_sent()
    {
        var first = repo.Seed("first");
        var second = repo.Seed("second", StatusType.InProgress);

        var result = await workflow.CompleteManyAsync([second.Id, first.Id, second.Id], "note");

        Assert.True(result.Succeeded);
        Assert.Equal([second.Id, first.Id], result.Value!.Select(t => t.Id));
        Assert.Equal(1, repo.Saves);
        Assert.Equal(2, repo.Completions.Count);
        Assert.All(repo.Completions, c => Assert.Equal("note", c.Note));
        Assert.All(repo.All, t => Assert.Equal(StatusType.Done, t.Status));
    }

    [Fact]
    public async Task Children_go_before_parents_and_blockers_before_what_they_block_whatever_the_order_sent()
    {
        var grandparent = repo.Seed("grandparent");
        var parent = repo.Seed("parent", parentId: grandparent.Id);
        var child = repo.Seed("child", parentId: parent.Id);
        var blocker = repo.Seed("blocker");
        var blocked = Blocking(repo.Seed("blocked", parentId: grandparent.Id), blocker);

        var result = await workflow.CompleteManyAsync([grandparent.Id, blocked.Id, parent.Id, blocker.Id, child.Id], null);

        Assert.True(result.Succeeded);
        Assert.Equal(1, repo.Saves);
        // Of what can go next, the one sent first goes first: the blocker, then what it freed, and so on up.
        Assert.Equal([blocker.Id, blocked.Id, child.Id, parent.Id, grandparent.Id], repo.Completions.Select(c => c.TaskId));
    }

    [Fact]
    public async Task Tasks_that_cannot_be_completed_are_all_listed_and_nothing_is_saved()
    {
        var fine = repo.Seed("fine");
        var done = repo.Seed("done", StatusType.Done);
        var cancelled = repo.Seed("cancelled", StatusType.Cancelled);
        var blocker = repo.Seed("blocker");
        var blocked = Blocking(repo.Seed("blocked"), blocker);
        var parent = repo.Seed("parent");
        var child = repo.Seed("child", parentId: parent.Id);

        var result = await workflow.CompleteManyAsync([fine.Id, done.Id, cancelled.Id, blocked.Id, parent.Id], null);

        var problem = result.Problem!;
        Assert.Equal(ProblemKind.Conflict, problem.Kind);
        Assert.Equal("Some tasks cannot be completed", problem.Title);
        Assert.Equal(new[] { done.Id, cancelled.Id, blocked.Id, parent.Id }.Select(i => i.ToString()), problem.Errors.Keys);
        Assert.Contains($"{blocker.Id}", Assert.Single(problem.Errors[blocked.Id.ToString()]));
        Assert.Contains($"{child.Id}", Assert.Single(problem.Errors[parent.Id.ToString()]));
        Assert.Equal(0, repo.Saves);
        Assert.Empty(repo.Completions);
    }

    [Fact]
    public async Task Unknown_ids_and_a_long_note_are_validation_problems_and_nothing_is_saved()
    {
        var real = repo.Seed("real");

        var result = await workflow.CompleteManyAsync([real.Id, 40, 30], new string('x', 4001));

        var problem = result.Problem!;
        Assert.Equal(ProblemKind.Validation, problem.Kind);
        Assert.Equal(["Tasks 30, 40 do not exist."], problem.Errors["Ids"]);
        Assert.Single(problem.Errors["Note"]);
        Assert.Equal(0, repo.Saves);
    }

    [Fact]
    public async Task Tasks_that_wait_for_each_other_in_the_batch_are_refused_and_the_rest_is_not_saved()
    {
        var a = repo.Seed("a");
        var b = Blocking(repo.Seed("b"), a);
        Blocking(a, b);
        var free = repo.Seed("free");

        var result = await workflow.CompleteManyAsync([a.Id, b.Id, free.Id], null);

        Assert.Equal([a.Id.ToString(), b.Id.ToString()], result.Problem!.Errors.Keys);
        Assert.Equal(0, repo.Saves);
        Assert.Empty(repo.Completions);
    }
}
