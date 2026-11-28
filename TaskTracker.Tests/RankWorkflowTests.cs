using TaskTracker.Api.Dtos;
using TaskTracker.Api.Model;
using TaskTracker.Api.Service;
using TaskTracker.Tests.Fakes;

namespace TaskTracker.Tests;

/// <summary>The rank arithmetic, and the move rules checked against an in-memory repository (no HTTP, no SQL).</summary>
public class RankWorkflowTests
{
    private static readonly DateTime Now = new(2026, 11, 24, 10, 0, 0);

    private readonly FakeTaskRepository repo = new();
    private readonly TaskWorkflow workflow;

    public RankWorkflowTests()
    {
        var clock = new FixedClock(Now);
        workflow = new TaskWorkflow(repo, new TaskService(clock), clock);
    }

    private TaskItem Seed(string title, long rank, int? parentId = null, StatusType status = StatusType.ToDo)
    {
        var task = repo.Seed(title, status, parentId);
        task.Rank = rank;
        return task;
    }

    // The ids of one sibling list, in order.
    private List<int> Order(int? parentId = null) =>
        repo.All.Where(t => t.ParentId == parentId).OrderBy(t => t.Rank).ThenBy(t => t.Id).Select(t => t.Id).ToList();

    private static ServiceProblem AssertProblem<T>(ServiceResult<T> result, ProblemKind kind)
    {
        Assert.False(result.Succeeded);
        Assert.Equal(kind, result.Problem!.Kind);
        return result.Problem;
    }

    [Fact]
    public async Task A_renumber_does_not_undo_a_move_that_saved_while_it_was_worked_out()
    {
        // b and c have no gap between them, so moving d between them needs a renumber.
        var a = Seed("a", 1024);
        var b = Seed("b", 2048);
        var c = Seed("c", 2049);
        var d = Seed("d", 4096);

        // Another request moves a to the end and saves between the two reads of the list.
        repo.BeforeSiblingsForUpdate = () => a.Rank = 8192;

        AssertProblem(await workflow.MoveInListAsync(d.Id, new MoveTaskRequest { After = b.Id }), ProblemKind.Conflict);

        repo.BeforeSiblingsForUpdate = null;
        Assert.Equal([b.Id, c.Id, d.Id, a.Id], Order());   // the other move stands, nothing was renumbered
        Assert.Equal(0, repo.Saves);
    }

    // ---- Ranks -----------------------------------------------------------------------

    [Theory]
    [InlineData(null, null, 1024L)]          // alone in the list
    [InlineData(null, 5000L, 3976L)]         // before the first: a whole gap below it
    [InlineData(5000L, null, 6024L)]         // after the last: a whole gap above it
    [InlineData(1024L, 2048L, 1536L)]        // between two: the middle of their gap
    [InlineData(10L, 12L, 11L)]
    [InlineData(-4L, 4L, 0L)]
    [InlineData(10L, 11L, null)]             // no whole number strictly between
    [InlineData(10L, 10L, null)]             // equal ranks: the tie is broken by id, so nothing fits between
    [InlineData(12L, 10L, null)]             // out of order: nothing fits either
    public void Between_picks_a_rank_strictly_between_the_neighbours_or_none(long? lower, long? upper, long? expected) =>
        Assert.Equal(expected, Ranks.Between(lower, upper));

    [Fact]
    public void Between_does_not_overflow_at_the_ends_of_the_range()
    {
        // Less than a gap from the end: no room, so the list is renumbered instead of wrapping around.
        Assert.Null(Ranks.Between(null, long.MinValue + 10));
        Assert.Null(Ranks.Between(long.MaxValue - 10, null));
        Assert.Equal(long.MinValue, Ranks.Between(null, long.MinValue + Ranks.Gap));
        Assert.Equal(long.MaxValue, Ranks.Between(long.MaxValue - Ranks.Gap, null));

        // The width between the extremes does not fit in a long, but the middle does.
        Assert.Equal(-1, Ranks.Between(long.MinValue, long.MaxValue));
    }

    [Fact]
    public void Last_goes_a_gap_after_the_highest_rank_and_starts_a_list_at_one_gap()
    {
        Assert.Equal(1024, Ranks.Last(null));
        Assert.Equal(3072, Ranks.Last(2048));
        Assert.Equal(0, Ranks.Last(-1024));
        Assert.Equal(long.MaxValue, Ranks.Last(long.MaxValue - 5));
    }

    [Fact]
    public void At_numbers_a_renumbered_list_from_one_gap_up()
    {
        Assert.Equal([1024L, 2048L, 3072L], Enumerable.Range(0, 3).Select(Ranks.At));
    }

    // ---- create and reparent ---------------------------------------------------------

    [Fact]
    public async Task Create_puts_the_task_last_among_the_tasks_with_the_same_parent()
    {
        var parent = Seed("parent", 1024);
        Seed("a", 1024, parent.Id);
        Seed("b", 5000, parent.Id);
        Seed("elsewhere", 99999);

        var inParent = (await workflow.CreateAsync(new CreateTaskRequest { Title = "new", ParentId = parent.Id })).Value!;
        var topLevel = (await workflow.CreateAsync(new CreateTaskRequest { Title = "top" })).Value!;
        var first = (await workflow.CreateAsync(new CreateTaskRequest { Title = "first", ParentId = repo.Seed("other parent").Id })).Value!;

        Assert.Equal(6024, inParent.Rank);
        Assert.Equal(99999 + 1024, topLevel.Rank);
        Assert.Equal(1024, first.Rank);
    }

    [Fact]
    public async Task Update_goes_last_in_the_new_list_only_when_the_parent_changes()
    {
        var newParent = Seed("new parent", 1024);
        Seed("there", 4096, newParent.Id);
        var task = Seed("task", 7, null);
        var request = new UpdateTaskRequest { Title = "task", Status = StatusType.ToDo };

        // Same parent (none): keeps its rank.
        Assert.Equal(7, (await workflow.UpdateAsync(task.Id, request)).Value!.Rank);

        request.ParentId = newParent.Id;
        Assert.Equal(5120, (await workflow.UpdateAsync(task.Id, request)).Value!.Rank);

        // Same new parent again: not moved again.
        task.Rank = 100;
        Assert.Equal(100, (await workflow.UpdateAsync(task.Id, request)).Value!.Rank);
    }

    [Fact]
    public async Task Patch_goes_last_in_the_new_list_only_when_the_parent_changes()
    {
        var newParent = Seed("new parent", 1024);
        Seed("there", 4096, newParent.Id);
        var task = Seed("task", 7, null);

        var title = new TaskPatchRequest { Title = "renamed" };
        Assert.Equal(7, (await workflow.PatchAsync(task.Id, title)).Value!.Rank);

        var reparent = new TaskPatchRequest { ParentId = newParent.Id };
        Assert.Equal(5120, (await workflow.PatchAsync(task.Id, reparent)).Value!.Rank);
    }

    // ---- move ------------------------------------------------------------------------

    [Fact]
    public async Task Move_takes_the_middle_of_the_gap_and_writes_only_the_moved_task()
    {
        var a = Seed("a", 1024);
        var b = Seed("b", 2048);
        var c = Seed("c", 3072);

        var moved = (await workflow.MoveInListAsync(c.Id, new MoveTaskRequest { Before = b.Id })).Value!;

        Assert.Equal(1536, moved.Rank); // 1024 + (2048 - 1024) / 2
        Assert.Equal([a.Id, c.Id, b.Id], Order());
        Assert.Equal(1024, a.Rank);
        Assert.Equal(2048, b.Rank);
        Assert.Equal(1, repo.Saves);
    }

    [Fact]
    public async Task Move_leaves_UpdatedAt_alone()
    {
        var a = Seed("a", 1024);
        var b = Seed("b", 2048, status: StatusType.Done);
        var stamp = b.History.UpdatedAt;

        var moved = (await workflow.MoveInListAsync(b.Id, new MoveTaskRequest { Position = MovePosition.First })).Value!;

        Assert.Equal(stamp, moved.History.UpdatedAt);
        Assert.Equal(StatusType.Done, moved.Status);
        Assert.Equal([b.Id, a.Id], Order());
    }

    [Fact]
    public async Task Move_that_finds_no_gap_renumbers_the_whole_list_and_leaves_other_lists_alone()
    {
        var parent = Seed("parent", 1024);
        var a = Seed("a", 10, parent.Id);
        var b = Seed("b", 11, parent.Id);
        var c = Seed("c", 12, parent.Id);
        var other = Seed("other", 3);

        await workflow.MoveInListAsync(c.Id, new MoveTaskRequest { Before = b.Id });

        Assert.Equal([a.Id, c.Id, b.Id], Order(parent.Id));
        Assert.Equal([1024L, 2048L, 3072L], new[] { a.Rank, c.Rank, b.Rank });
        Assert.Equal(3, other.Rank);
        Assert.Equal(1024, parent.Rank);
    }

    [Fact]
    public async Task Move_to_where_the_task_already_is_saves_nothing()
    {
        var a = Seed("a", 1024);
        var b = Seed("b", 2048);
        var c = Seed("c", 3072);

        foreach (var (id, request) in new (int, MoveTaskRequest)[]
                 {
                     (a.Id, new MoveTaskRequest { Position = MovePosition.First }),
                     (c.Id, new MoveTaskRequest { Position = MovePosition.Last }),
                     (c.Id, new MoveTaskRequest()),
                     (a.Id, new MoveTaskRequest { Before = b.Id }),
                     (b.Id, new MoveTaskRequest { After = a.Id }),
                 })
            Assert.True((await workflow.MoveInListAsync(id, request)).Succeeded);

        Assert.Equal(0, repo.Saves);
        Assert.Equal([1024L, 2048L, 3072L], new[] { a.Rank, b.Rank, c.Rank });
    }

    [Fact]
    public async Task Move_to_where_the_task_already_is_among_equal_ranks_saves_nothing()
    {
        // Equal ranks are ordered by id, so a (lower id) is already directly before b.
        var a = Seed("a", 5);
        var b = Seed("b", 5);

        Assert.True((await workflow.MoveInListAsync(a.Id, new MoveTaskRequest { Before = b.Id })).Succeeded);
        Assert.Equal(0, repo.Saves);
    }

    [Fact]
    public async Task Move_refuses_itself_a_stranger_and_an_unknown_task()
    {
        var parent = Seed("parent", 1024);
        var a = Seed("a", 1024, parent.Id);
        var stranger = Seed("stranger", 1024);

        var self = AssertProblem(await workflow.MoveInListAsync(a.Id, new MoveTaskRequest { Before = a.Id }), ProblemKind.Validation);
        Assert.Contains("Before", self.Errors.Keys);

        var notSibling = AssertProblem(await workflow.MoveInListAsync(a.Id, new MoveTaskRequest { After = stranger.Id }), ProblemKind.Validation);
        Assert.Contains("After", notSibling.Errors.Keys);
        Assert.Contains("another parent", notSibling.Errors["After"].Single());

        var missing = AssertProblem(await workflow.MoveInListAsync(a.Id, new MoveTaskRequest { After = 999 }), ProblemKind.Validation);
        Assert.Contains("does not exist", missing.Errors["After"].Single());

        AssertProblem(await workflow.MoveInListAsync(999, new MoveTaskRequest()), ProblemKind.NotFound);
    }

    [Fact]
    public async Task A_stale_If_Match_is_refused_even_when_the_task_is_already_in_place()
    {
        var a = Seed("a", 1024);
        a.RowVersion = [0, 0, 0, 0, 0, 0, 0, 5];

        AssertProblem(await workflow.MoveInListAsync(a.Id, new MoveTaskRequest(), "\"0000000000000001\""), ProblemKind.PreconditionFailed);
    }

    [Fact]
    public void A_request_with_more_than_one_place_is_invalid()
    {
        Assert.Empty(new MoveTaskRequest().Validate(null!));
        Assert.Empty(new MoveTaskRequest { Before = 1 }.Validate(null!));
        Assert.Empty(new MoveTaskRequest { Position = MovePosition.Last }.Validate(null!));

        var both = Assert.Single(new MoveTaskRequest { Before = 1, After = 2 }.Validate(null!));
        Assert.Equal(["Before", "After"], both.MemberNames);

        var all = Assert.Single(new MoveTaskRequest { Before = 1, After = 2, Position = MovePosition.First }.Validate(null!));
        Assert.Equal(["Before", "After", "Position"], all.MemberNames);
    }
}
