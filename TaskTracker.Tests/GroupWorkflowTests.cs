using TaskTracker.Api.Dtos;
using TaskTracker.Api.Model;
using TaskTracker.Api.Repositories;
using TaskTracker.Api.Service;
using TaskTracker.Tests.Fakes;

namespace TaskTracker.Tests;

/// <summary>The group rules, checked against an in-memory repository (no HTTP, no SQL).</summary>
public class GroupWorkflowTests
{
    private readonly FakeGroupRepository repo = new();
    private readonly GroupWorkflow workflow;

    public GroupWorkflowTests() => workflow = new GroupWorkflow(repo);

    private static GroupRequest Request(string name, int? parentId = null) => new() { Name = name, ParentId = parentId };

    private static ServiceProblem AssertProblem<T>(ServiceResult<T> result, ProblemKind kind)
    {
        Assert.False(result.Succeeded);
        Assert.Equal(kind, result.Problem!.Kind);
        return result.Problem;
    }

    private static string ParentError(ServiceProblem problem) =>
        Assert.Single(Assert.Contains("ParentId", problem.Errors));

    // ---- create ----------------------------------------------------------------------

    [Fact]
    public async Task Create_saves_the_group_with_no_tasks()
    {
        var parent = repo.Seed("coding");

        var result = await workflow.CreateAsync(Request("  TaskTracker  ", parent.Id));

        Assert.True(result.Succeeded);
        var (group, counts) = result.Value!;
        Assert.NotEqual(0, group.Id);
        Assert.Equal(parent.Id, group.ParentId);
        Assert.Equal(new GroupTaskCount(0, 0), counts);
        Assert.Equal(1, repo.Saves);
    }

    [Fact]
    public async Task Create_under_a_missing_parent_is_a_validation_problem()
    {
        var problem = AssertProblem(await workflow.CreateAsync(Request("x", parentId: 8)), ProblemKind.Validation);

        Assert.Equal("Group 8 does not exist.", ParentError(problem));
        Assert.Equal(0, repo.Saves);
    }

    [Fact]
    public async Task A_sibling_with_the_same_name_ignoring_case_and_spaces_is_a_conflict()
    {
        var parent = repo.Seed("coding");
        repo.Seed("TaskTracker", parent.Id);

        var problem = AssertProblem(await workflow.CreateAsync(Request(" tasktracker ", parent.Id)), ProblemKind.Conflict);

        Assert.Equal("Group name already used", problem.Title);
        Assert.Equal("A group called \"tasktracker\" already exists under the same parent.", problem.Detail);
        Assert.Equal(0, repo.Saves);
    }

    [Fact]
    public async Task Top_level_names_are_unique_too()
    {
        repo.Seed("home");

        AssertProblem(await workflow.CreateAsync(Request("Home")), ProblemKind.Conflict);
    }

    [Fact]
    public async Task The_same_name_is_fine_under_another_parent()
    {
        var work = repo.Seed("work");
        var home = repo.Seed("home");
        repo.Seed("admin", work.Id);

        var result = await workflow.CreateAsync(Request("admin", home.Id));

        Assert.True(result.Succeeded);
    }

    [Fact]
    public async Task A_bad_parent_is_reported_before_a_name_clash()
    {
        repo.Seed("home");

        // "home" clashes at the top level, but the parent problem wins and is a 400, not a 409.
        var problem = AssertProblem(await workflow.CreateAsync(Request("home", parentId: 99)), ProblemKind.Validation);

        Assert.Equal("Group 99 does not exist.", ParentError(problem));
    }

    // ---- update ----------------------------------------------------------------------

    [Fact]
    public async Task Updating_a_missing_group_is_not_found()
    {
        AssertProblem(await workflow.UpdateAsync(3, Request("x")), ProblemKind.NotFound);
    }

    [Fact]
    public async Task A_group_cannot_be_its_own_parent()
    {
        var group = repo.Seed("coding");

        var problem = AssertProblem(await workflow.UpdateAsync(group.Id, Request("coding", group.Id)), ProblemKind.Validation);

        Assert.Equal("A group cannot be its own parent.", ParentError(problem));
        Assert.Null(group.ParentId);
    }

    [Fact]
    public async Task A_group_cannot_move_under_its_own_subgroup()
    {
        var root = repo.Seed("root");
        var child = repo.Seed("child", root.Id);
        var grandchild = repo.Seed("grandchild", child.Id);

        var problem = AssertProblem(await workflow.UpdateAsync(root.Id, Request("root", grandchild.Id)), ProblemKind.Validation);

        Assert.Equal("That group is one of this group's own subgroups, which would create a loop.", ParentError(problem));
    }

    [Fact]
    public async Task A_chain_deeper_than_the_limit_is_refused()
    {
        Group? previous = null;
        for (var i = 0; i <= GroupWorkflow.MaxNesting + 1; i++)
            previous = repo.Seed($"level {i}", previous?.Id);

        var problem = AssertProblem(await workflow.CreateAsync(Request("deep", previous!.Id)), ProblemKind.Validation);

        Assert.Equal("Groups are nested too deeply.", ParentError(problem));
    }

    [Fact]
    public async Task A_group_keeping_its_own_name_does_not_clash_with_itself()
    {
        var group = repo.Seed("home");
        repo.TaskCounts[group.Id] = 3;

        var result = await workflow.UpdateAsync(group.Id, new GroupRequest { Name = "HOME", Color = "#00ff00" });

        Assert.True(result.Succeeded);
        Assert.Equal("HOME", group.Name);
        Assert.Equal(3, result.Value!.Counts.Direct);
        Assert.Equal(1, repo.Saves);
    }

    [Fact]
    public async Task Renaming_onto_a_sibling_is_a_conflict()
    {
        var a = repo.Seed("a");
        repo.Seed("b");

        AssertProblem(await workflow.UpdateAsync(a.Id, Request("B")), ProblemKind.Conflict);
        Assert.Equal("a", a.Name);
    }

    // ---- delete ----------------------------------------------------------------------

    [Fact]
    public async Task Deleting_a_missing_group_is_not_found()
    {
        Assert.Equal(ProblemKind.NotFound, (await workflow.DeleteAsync(1)).Problem?.Kind);
    }

    [Fact]
    public async Task A_group_with_subgroups_cannot_be_deleted()
    {
        var parent = repo.Seed("coding");
        repo.Seed("TaskTracker", parent.Id);

        var result = await workflow.DeleteAsync(parent.Id);

        Assert.Equal("Group has subgroups", result.Problem?.Title);
        Assert.Contains(parent, repo.All);
    }

    [Fact]
    public async Task A_group_with_tasks_cannot_be_deleted()
    {
        var group = repo.Seed("home");
        repo.TaskCounts[group.Id] = 1;

        var result = await workflow.DeleteAsync(group.Id);

        Assert.Equal("Group has tasks", result.Problem?.Title);
    }

    [Fact]
    public async Task A_group_with_milestones_cannot_be_deleted()
    {
        var group = repo.Seed("TaskTracker");
        repo.MilestoneCounts[group.Id] = 1;

        var result = await workflow.DeleteAsync(group.Id);

        Assert.Equal("Group has milestones", result.Problem?.Title);
        Assert.Contains(group, repo.All);
    }

    [Fact]
    public async Task An_empty_group_is_deleted()
    {
        var group = repo.Seed("old");

        var result = await workflow.DeleteAsync(group.Id);

        Assert.True(result.Succeeded);
        Assert.DoesNotContain(group, repo.All);
    }
}
