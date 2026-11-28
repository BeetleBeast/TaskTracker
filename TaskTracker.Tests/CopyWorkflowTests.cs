using TaskTracker.Api.Dtos;
using TaskTracker.Api.Model;
using TaskTracker.Api.Service;
using TaskTracker.Tests.Fakes;

namespace TaskTracker.Tests;

/// <summary>Copying a task tree against an in-memory repository (no HTTP, no SQL).</summary>
public class CopyWorkflowTests
{
    private static readonly DateTime Now = new(2026, 11, 24, 10, 0, 0);

    private readonly FakeTaskRepository repo = new();
    private readonly TaskWorkflow workflow;

    public CopyWorkflowTests()
    {
        var clock = new FixedClock(Now);
        workflow = new TaskWorkflow(repo, new TaskService(clock), clock);
    }

    private TaskItem Seed(string title, int? parentId = null, StatusType status = StatusType.ToDo, DateTime? due = null, long rank = 0, params int[] blockedBy)
    {
        var task = repo.Seed(new TaskItem { Title = title, ParentId = parentId, Status = status, DueDate = due, Rank = rank });
        foreach (var id in blockedBy)
            task.Dependencies.Add(new TaskDependency { TaskId = task.Id, BlockedById = id });
        return task;
    }

    [Fact]
    public async Task A_copy_is_saved_once_with_real_ids_and_blockers_pointing_at_the_copies()
    {
        var outside = Seed("outside");
        var root = Seed("root");
        var design = Seed("design", root.Id, rank: 2048);
        var build = Seed("build", root.Id, rank: 1024, blockedBy: [design.Id, outside.Id]);
        var seeded = repo.All.Count;

        var result = await workflow.CopyAsync(root.Id, new CopyTaskRequest());

        Assert.True(result.Succeeded);
        Assert.Equal(1, repo.Saves);
        var copies = result.Value!;
        // Siblings in rank order: build (1024) before design (2048).
        Assert.Equal(["root", "build", "design"], copies.Select(t => t.Title));
        Assert.Equal(seeded + 3, repo.All.Count);
        Assert.All(copies, t => Assert.True(t.Id > seeded));
        Assert.Equal(copies[0].Id, copies[1].ParentId);
        Assert.Equal(copies[0].Id, copies[2].ParentId);
        Assert.Equal(new[] { copies[2].Id, outside.Id }.Order(), copies[1].Dependencies.Select(d => d.BlockedById).Order());
        Assert.All(copies[1].Dependencies, d => Assert.Equal(copies[1].Id, d.TaskId));
        Assert.True(copies[1].Rank < copies[2].Rank);
        // The template is as it was.
        Assert.Equal(new[] { design.Id, outside.Id }.Order(), build.Dependencies.Select(d => d.BlockedById).Order());
    }

    [Fact]
    public async Task The_dates_move_by_the_difference_between_the_anchors()
    {
        var root = Seed("root", due: new DateTime(2026, 12, 1));
        Seed("step", root.Id, due: new DateTime(2026, 11, 17));

        var result = await workflow.CopyAsync(root.Id, new CopyTaskRequest { AnchorDate = new DateTime(2027, 1, 1) });

        Assert.Equal([new DateTime(2027, 1, 1), new DateTime(2026, 12, 18)], result.Value!.Select(t => t.DueDate));
    }

    [Fact]
    public async Task A_milestone_is_looked_up_once_for_both_anchors()
    {
        repo.Milestones.Add(new Milestone { Id = 1, Name = "old", TargetDate = new DateTime(2026, 12, 1) });
        repo.Milestones.Add(new Milestone { Id = 2, Name = "new", TargetDate = new DateTime(2026, 12, 15) });
        repo.MilestoneIds.UnionWith([1, 2]);
        var root = Seed("root", due: new DateTime(2026, 12, 10));
        root.MilestoneId = 1;

        var result = await workflow.CopyAsync(root.Id, new CopyTaskRequest { MilestoneId = 2 });

        var copy = Assert.Single(result.Value!);
        Assert.Equal((new DateTime(2026, 12, 24), 2), (copy.DueDate, copy.MilestoneId));
    }

    [Fact]
    public async Task A_move_out_of_range_is_a_validation_problem_and_nothing_is_saved()
    {
        var root = Seed("root", due: new DateTime(2026, 12, 1));

        var result = await workflow.CopyAsync(root.Id, new CopyTaskRequest { AnchorDate = new DateTime(9999, 12, 31) });
        Assert.True(result.Succeeded); // the root itself lands exactly on the anchor

        Seed("far", root.Id, due: new DateTime(9990, 1, 1));
        var tooFar = await workflow.CopyAsync(root.Id, new CopyTaskRequest { AnchorDate = new DateTime(9999, 12, 31) });

        Assert.Equal(ProblemKind.Validation, tooFar.Problem!.Kind);
        Assert.Contains(nameof(CopyTaskRequest.AnchorDate), tooFar.Problem.Errors.Keys);
        Assert.Equal(1, repo.Saves);
    }

    [Fact]
    public async Task An_unknown_task_is_not_found_and_a_big_tree_is_refused_before_anything_is_staged()
    {
        Assert.Equal(ProblemKind.NotFound, (await workflow.CopyAsync(404, new CopyTaskRequest())).Problem!.Kind);

        var root = Seed("root");
        for (var i = 0; i < CopyTaskRequest.MaxTasks; i++)
            Seed($"step {i}", root.Id);

        var result = await workflow.CopyAsync(root.Id, new CopyTaskRequest());

        Assert.Equal(ProblemKind.Validation, result.Problem!.Kind);
        Assert.Equal(0, repo.Saves);
        Assert.Single((await workflow.CopyAsync(root.Id, new CopyTaskRequest { IncludeSubtasks = false })).Value!);
    }

    private static IEnumerable<int> Blockers(TaskItem task) => task.Dependencies.Select(d => d.BlockedById).Order();

    [Fact]
    public async Task Blockers_below_the_root_that_are_not_copied_are_dropped_and_the_others_stay()
    {
        var outside = Seed("outside");
        var root = Seed("root");
        var qa = Seed("QA", root.Id);
        var venueB = Seed("Venue B", root.Id, StatusType.Cancelled);
        var callB = Seed("Call B", venueB.Id);
        var deep = Seed("Quote B", callB.Id);
        root.Dependencies.Add(new TaskDependency { TaskId = root.Id, BlockedById = qa.Id });
        var book = Seed("Book", root.Id, blockedBy: [callB.Id, deep.Id, outside.Id, qa.Id]);

        // The whole tree: Venue B and everything under it is dropped, so are the blockers pointing at it.
        var whole = (await workflow.CopyAsync(root.Id, new CopyTaskRequest())).Value!;
        var (copyOfRoot, copyOfQa, copyOfBook) = (whole[0], whole.Single(t => t.Title == "QA"), whole.Single(t => t.Title == "Book"));
        Assert.Equal([copyOfQa.Id], Blockers(copyOfRoot));
        Assert.Equal(new[] { copyOfQa.Id, outside.Id }.Order(), Blockers(copyOfBook));

        // The root alone: every subtask is below it and not copied.
        var alone = (await workflow.CopyAsync(root.Id, new CopyTaskRequest { IncludeSubtasks = false })).Value!;
        Assert.Empty(Assert.Single(alone).Dependencies);

        // The template is as it was.
        Assert.Equal(new[] { callB.Id, deep.Id, outside.Id, qa.Id }.Order(), Blockers(book));
        Assert.Equal([qa.Id], Blockers(root));
    }

    [Fact]
    public async Task A_blocker_that_is_a_sibling_outside_the_copied_sub_checklist_is_kept()
    {
        var project = Seed("project");
        var sibling = Seed("sibling", project.Id);
        var root = Seed("sub-checklist", project.Id, blockedBy: [sibling.Id]);

        var copy = Assert.Single((await workflow.CopyAsync(root.Id, new CopyTaskRequest())).Value!);

        Assert.Equal([sibling.Id], Blockers(copy));
    }

    [Fact]
    public async Task The_UNTIL_of_a_rule_moves_with_the_dates()
    {
        var root = Seed("root", due: new DateTime(2026, 12, 1, 9, 0, 0));
        root.Recurrence = "FREQ=WEEKLY;UNTIL=20261231";
        var step = Seed("step", root.Id, due: new DateTime(2026, 12, 2, 9, 0, 0));
        step.Recurrence = "FREQ=DAILY;COUNT=3";

        var copies = (await workflow.CopyAsync(root.Id, new CopyTaskRequest { AnchorDate = new DateTime(2027, 6, 1, 9, 0, 0) })).Value!;

        Assert.Equal(["FREQ=WEEKLY;UNTIL=20270701", "FREQ=DAILY;COUNT=3"], copies.Select(t => t.Recurrence));
        Assert.Equal(new DateTime(2027, 6, 1, 9, 0, 0), copies[0].DueDate);
    }

    [Theory]
    [InlineData("FREQ=DAILY", 5, "FREQ=DAILY")]
    [InlineData("FREQ=DAILY;COUNT=4", 5, "FREQ=DAILY;COUNT=4")]
    [InlineData("FREQ=DAILY;UNTIL=20261231", 0, "FREQ=DAILY;UNTIL=20261231")]
    [InlineData("FREQ=DAILY;UNTIL=20261231", 1, "FREQ=DAILY;UNTIL=20270101")]
    [InlineData("FREQ=DAILY;UNTIL=20261231", -365, "FREQ=DAILY;UNTIL=20251231")]
    [InlineData("rrule:freq=daily;until=20261231t180000z", 1, "rrule:freq=daily;until=20270101T180000Z")]
    [InlineData("FREQ=DAILY;UNTIL=99991231", -1, "FREQ=DAILY;UNTIL=99991230")]
    public void ShiftUntil_moves_only_the_UNTIL_and_keeps_its_format(string rule, int days, string expected)
    {
        Assert.Equal(expected, TaskService.ShiftUntil(rule, TimeSpan.FromDays(days)));
    }

    [Fact]
    public void ShiftUntil_is_null_when_the_new_UNTIL_is_out_of_range()
    {
        Assert.Null(TaskService.ShiftUntil("FREQ=DAILY;UNTIL=99991231", TimeSpan.FromDays(1)));
        Assert.Null(TaskService.ShiftUntil("FREQ=DAILY;UNTIL=00010101T000000", TimeSpan.FromDays(-1)));
    }
}
