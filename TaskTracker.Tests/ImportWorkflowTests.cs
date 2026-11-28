using TaskTracker.Api.Dtos;
using TaskTracker.Api.Model;
using TaskTracker.Api.Service;
using TaskTracker.Tests.Fakes;

namespace TaskTracker.Tests;

/// <summary>Creating a Done task and importing a tree, against an in-memory repository (no HTTP, no SQL).</summary>
public class ImportWorkflowTests
{
    private static readonly DateTime Now = new(2026, 11, 24, 10, 0, 0);

    private readonly FakeTaskRepository repo = new();
    private readonly TaskWorkflow workflow;

    public ImportWorkflowTests()
    {
        var clock = new FixedClock(Now);
        workflow = new TaskWorkflow(repo, new TaskService(clock), clock);
    }

    [Fact]
    public async Task A_Done_task_and_its_log_entry_are_saved_together_under_its_real_id()
    {
        var completedAt = new DateTime(2025, 6, 1, 12, 0, 0);

        var result = await workflow.CreateAsync(new CreateTaskRequest { Title = "shipped", Status = StatusType.Done, CompletedAt = completedAt });

        var task = result.Value!;
        Assert.True(task.Id > 0);
        Assert.Equal(1, repo.Saves);
        var entry = Assert.Single(repo.Completions);
        Assert.Equal(task.Id, entry.TaskId);
        Assert.Equal(completedAt, entry.CompletedAt);
        Assert.False(entry.Skipped);
    }

    [Fact]
    public async Task A_Done_task_without_a_date_gets_no_log_entry()
    {
        var result = await workflow.CreateAsync(new CreateTaskRequest { Title = "shipped", Status = StatusType.Done });

        Assert.Equal((StatusType.Done, 1, (DateTime?)null), (result.Value!.Status, result.Value.CompletionCount, result.Value.History.CompletedAt));
        Assert.Empty(repo.Completions);
    }

    [Fact]
    public async Task An_import_saves_the_whole_tree_once_with_every_reference_pointing_at_the_real_rows()
    {
        repo.Groups.Add(new Group { Id = 7, Name = "home" });
        repo.GroupIds.Add(7);

        var result = await workflow.ImportAsync(new ImportRequest
        {
            CreateMissing = true,
            Tasks =
            [
                new ImportTaskRequest
                {
                    Title = "move house",
                    Key = "move",
                    BlockedBy = ["pack"],
                    Groups = ["home", "home/boxes"],
                    Milestone = "moving day",
                    Notes = [new ImportNoteRequest { Body = "  van booked  ", Kind = NoteKind.Log }],
                    Subtasks =
                    [
                        new ImportTaskRequest { Title = "pack", Key = "pack", Status = StatusType.Done, CompletedAt = Now.AddDays(-1) },
                        new ImportTaskRequest { Title = "clean" },
                    ],
                },
            ],
        });

        Assert.True(result.Succeeded);
        Assert.Equal(1, repo.Saves);
        var (move, pack, clean) = (result.Value!.Tasks[0], result.Value.Tasks[1], result.Value.Tasks[2]);
        Assert.All(result.Value.Tasks, t => Assert.True(t.Id > 0));
        Assert.Equal(move.Id, pack.ParentId);
        Assert.Equal(move.Id, clean.ParentId);
        Assert.True(pack.Rank < clean.Rank);
        Assert.Equal(pack.Id, Assert.Single(move.Dependencies).BlockedById);

        var boxes = Assert.Single(repo.Groups, g => g.Name == "boxes");
        Assert.Equal(7, boxes.ParentId);
        Assert.Equal(new[] { 7, boxes.Id }.Order(), move.Memberships.Select(m => m.GroupId).Order());
        var milestone = Assert.Single(repo.Milestones);
        Assert.Equal(milestone.Id, move.MilestoneId);
        Assert.Equal((1, 1), (result.Value.GroupsCreated, result.Value.MilestonesCreated));

        var note = Assert.Single(repo.Notes);
        Assert.Equal((move.Id, "van booked", NoteKind.Log, Now), (note.TaskId, note.Body, note.Kind, note.CreatedAt));
        Assert.Equal(pack.Id, Assert.Single(repo.Completions).TaskId);
        Assert.Equal(new Dictionary<int, string> { [move.Id] = "move", [pack.Id] = "pack" }, result.Value.Keys.ToDictionary(k => k.Value.Id, k => k.Key));
    }

    [Fact]
    public async Task An_import_with_any_problem_saves_nothing_and_reports_every_one_by_path()
    {
        var result = await workflow.ImportAsync(new ImportRequest
        {
            CreateMissing = true,
            Tasks =
            [
                new ImportTaskRequest { Title = "fine", Groups = ["new group"] },
                new ImportTaskRequest { Title = "parent", Subtasks = [new ImportTaskRequest { Title = new string('x', 201) }] },
                new ImportTaskRequest { Title = "loop", Key = "a", BlockedBy = ["a", "missing"] },
            ],
        });

        Assert.Equal(ProblemKind.Validation, result.Problem!.Kind);
        Assert.Equal(["tasks[1].subtasks[0].title", "tasks[2].blockedBy"], result.Problem.Errors.Keys);
        Assert.Equal(2, result.Problem.Errors["tasks[2].blockedBy"].Length);
        Assert.Equal(0, repo.Saves);
        Assert.Empty(repo.All);
        Assert.Empty(repo.Groups);
    }

    // ---- names: groups and milestones that the import itself creates ----------------------------

    // The example of TaskTracker.Api.http and the README: a group by path, a milestone named by the group's plain name.
    // (An empty repository: no groups, no milestones.)
    [Theory]
    [InlineData("TaskTracker/v0.2", "TaskTracker/v0.3", false)]
    [InlineData("TaskTracker/v0.2", "TaskTracker/v0.3", true)]
    [InlineData("coding/TaskTracker/v0.2", "coding/TaskTracker/v0.3", false)]
    [InlineData("coding/TaskTracker/v0.2", "coding/TaskTracker/v0.3", true)]
    public async Task The_shipped_example_on_an_empty_database_puts_the_milestones_in_the_one_TaskTracker_group_under_coding(
        string first, string second, bool milestoneOnlyTaskFirst)
    {
        ImportTaskRequest[] tasks =
        [
            new() { Title = "Release v0.2", Groups = ["coding/TaskTracker"], Milestone = first },
            new() { Title = "Release v0.3", Milestone = second },
        ];

        var result = await workflow.ImportAsync(new ImportRequest { CreateMissing = true, Tasks = [.. (milestoneOnlyTaskFirst ? tasks.Reverse() : tasks)] });

        Assert.True(result.Succeeded, string.Join("; ", result.Problem?.Errors.Values.SelectMany(m => m) ?? []));
        Assert.Equal((2, 2), (result.Value!.GroupsCreated, result.Value.MilestonesCreated));
        var coding = Assert.Single(repo.Groups, g => g.Name == "coding");
        var taskTracker = Assert.Single(repo.Groups, g => g.Name == "TaskTracker");
        Assert.Null(coding.ParentId);
        Assert.Equal(coding.Id, taskTracker.ParentId);
        Assert.All(repo.Milestones, m => Assert.Equal(taskTracker.Id, m.GroupId));
        Assert.Equal(["v0.2", "v0.3"], repo.Milestones.Select(m => m.Name).Order());
        Assert.All(result.Value.Tasks.Where(t => t.Title == "Release v0.2"), t => Assert.Equal([taskTracker.Id], t.Memberships.Select(m => m.GroupId)));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A_plain_group_name_matches_a_group_created_by_a_path_elsewhere_in_the_import_in_any_order(bool plainFirst)
    {
        ImportTaskRequest[] tasks =
        [
            new() { Title = "by path", Groups = ["area/project"] },
            new() { Title = "by plain name", Groups = ["Project"] },
        ];

        var result = await workflow.ImportAsync(new ImportRequest { CreateMissing = true, Tasks = [.. (plainFirst ? tasks.Reverse() : tasks)] });

        Assert.True(result.Succeeded);
        Assert.Equal(2, result.Value!.GroupsCreated);
        var project = Assert.Single(repo.Groups, g => g.Name == "project");
        Assert.Equal(repo.Groups.Single(g => g.Name == "area").Id, project.ParentId);
        Assert.All(result.Value.Tasks, t => Assert.Equal([project.Id], t.Memberships.Select(m => m.GroupId)));
    }

    [Fact]
    public async Task A_plain_group_name_that_an_existing_group_and_a_group_created_by_a_path_share_is_a_400_in_any_order()
    {
        repo.Groups.Add(new Group { Id = 7, Name = "project" });
        repo.GroupIds.Add(7);

        foreach (var order in new[] { new[] { "area/project", "project" }, ["project", "area/project"] })
        {
            var result = await workflow.ImportAsync(new ImportRequest
            {
                CreateMissing = true,
                Tasks = [.. order.Select(name => new ImportTaskRequest { Title = name, Groups = [name] })],
            });

            var (plain, path) = (Array.IndexOf(order, "project"), Array.IndexOf(order, "area/project"));
            Assert.Equal([$"tasks[{plain}].groups"], result.Problem!.Errors.Keys);
            Assert.Equal("Group 'project' is ambiguous: it matches area/project, project. Name it by its path.", Assert.Single(result.Problem.Errors[$"tasks[{plain}].groups"]));
            Assert.DoesNotContain($"tasks[{path}].groups", result.Problem.Errors.Keys);
        }

        Assert.Equal(0, repo.Saves);
        Assert.Single(repo.Groups);
    }

    [Fact]
    public async Task An_existing_group_or_milestone_with_a_slash_in_its_name_is_refused_and_never_split_into_new_groups()
    {
        repo.Groups.Add(new Group { Id = 7, Name = "Ops/2025" });
        repo.GroupIds.Add(7);
        repo.Milestones.Add(new Milestone { Id = 3, Name = "v1/final" });
        repo.MilestoneIds.Add(3);

        var result = await workflow.ImportAsync(new ImportRequest
        {
            CreateMissing = true,
            Tasks =
            [
                new ImportTaskRequest { Title = "group", Groups = ["ops/2025"] },
                new ImportTaskRequest { Title = "milestone", Milestone = "V1/Final" },
                new ImportTaskRequest { Title = "milestone in the group", Milestone = "Ops/2025/Q1" },
            ],
        });

        Assert.Equal(["tasks[0].groups", "tasks[1].milestone", "tasks[2].milestone"], result.Problem!.Errors.Keys);
        Assert.Contains("can't be named in an import", Assert.Single(result.Problem.Errors["tasks[0].groups"]));
        Assert.Contains("can't be named in an import", Assert.Single(result.Problem.Errors["tasks[1].milestone"]));
        Assert.Contains("Group 'Ops/2025' can't be named in an import", Assert.Single(result.Problem.Errors["tasks[2].milestone"]));
        Assert.Equal(0, repo.Saves);
        Assert.Single(repo.Groups);
        Assert.Single(repo.Milestones);
    }

    [Fact]
    public async Task A_path_that_only_starts_with_an_existing_name_that_holds_a_slash_is_still_a_path()
    {
        // "Ops/2025" exists; "Ops/2025/Q1" is not that name as a whole, so it is a path (Ops, 2025, Q1): see the README.
        repo.Groups.Add(new Group { Id = 7, Name = "Ops/2025" });
        repo.GroupIds.Add(7);

        var result = await workflow.ImportAsync(new ImportRequest { CreateMissing = true, Tasks = [new ImportTaskRequest { Title = "t", Groups = ["Ops/2025/Q1"] }] });

        Assert.True(result.Succeeded);
        Assert.Equal(3, result.Value!.GroupsCreated);
    }

    [Fact]
    public async Task A_task_may_name_one_group_in_many_spellings_but_not_more_than_20_groups()
    {
        var spellings = Enumerable.Range(0, 30).Select(i => i % 3 == 0 ? "Home" : i % 3 == 1 ? " home " : "HOME").ToList();
        var distinct = Enumerable.Range(0, 21).Select(i => $"g{i}").ToList();

        var fine = await workflow.ImportAsync(new ImportRequest { CreateMissing = true, Tasks = [new ImportTaskRequest { Title = "same group", Groups = [.. spellings] }] });
        var tooMany = await workflow.ImportAsync(new ImportRequest { CreateMissing = true, Tasks = [new ImportTaskRequest { Title = "21 groups", Groups = [.. distinct] }] });
        var exactly20 = await workflow.ImportAsync(new ImportRequest { CreateMissing = true, Tasks = [new ImportTaskRequest { Title = "20 groups", Groups = [.. distinct.Take(20)] }] });

        Assert.True(fine.Succeeded);
        Assert.Equal(1, fine.Value!.GroupsCreated);
        Assert.Equal("A task can be in at most 20 groups.", Assert.Single(tooMany.Problem!.Errors["tasks[0].groups"]));
        Assert.True(exactly20.Succeeded);
    }

    // ---- dates: "not in the future" allows for the user's time zone ----------------------------------

    [Fact]
    public async Task Dates_up_to_14_hours_ahead_of_the_server_are_not_in_the_future_and_later_ones_are()
    {
        var limit = Now + TaskWorkflow.FutureTolerance;
        Assert.Equal(TimeSpan.FromHours(14), TaskWorkflow.FutureTolerance);

        var fine = await workflow.ImportAsync(new ImportRequest
        {
            Tasks = [new ImportTaskRequest { Title = "just now, far east", CreatedAt = limit, Notes = [new ImportNoteRequest { Body = "n", CreatedAt = limit }] }],
        });
        var late = await workflow.ImportAsync(new ImportRequest
        {
            Tasks =
            [
                new ImportTaskRequest
                {
                    Title = "too far",
                    Status = StatusType.Done,
                    CreatedAt = limit.AddSeconds(1),
                    CompletedAt = limit.AddSeconds(1),
                    Notes = [new ImportNoteRequest { Body = "n", CreatedAt = limit.AddSeconds(1) }],
                },
            ],
        });

        Assert.True(fine.Succeeded);
        Assert.Equal(limit, fine.Value!.Tasks[0].History.CreatedAt);
        Assert.Equal(["tasks[0].createdAt", "tasks[0].completedAt", "tasks[0].notes[0].createdAt"], late.Problem!.Errors.Keys);
    }

    // ---- ValidationErrors ---------------------------------------------------------------------------

    [Fact]
    public void ValidationErrors_lists_fields_in_the_order_they_were_first_reported_with_their_messages_in_order()
    {
        var errors = new ValidationErrors();
        errors.Add("b", "1");
        errors.Add("a", "2");
        errors.Add("b", "3");
        errors.Add("c", "4");
        errors.Add("a", "5");

        var problem = errors.ToProblem();

        Assert.Equal(["b", "a", "c"], problem.Errors.Keys);
        Assert.Equal(["1", "3"], problem.Errors["b"]);
        Assert.Equal(["2", "5"], problem.Errors["a"]);
        Assert.Equal(["1", "3", "2", "5", "4"], errors.Messages);
    }

    [Fact]
    public void ValidationErrors_takes_a_lot_of_fields_without_slowing_down()
    {
        var errors = new ValidationErrors();
        var clock = System.Diagnostics.Stopwatch.StartNew();

        for (var i = 0; i < 200_000; i++)
            errors.Add($"tasks[{i % 50_000}].title", "x");

        Assert.Equal(50_000, errors.ToProblem().Errors.Count);
        Assert.True(clock.Elapsed < TimeSpan.FromSeconds(5), $"Took {clock.Elapsed}.");
    }
}
