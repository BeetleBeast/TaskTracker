using TaskTracker.Api.Model;
using TaskTracker.Api.Repositories;
using TaskTracker.Api.Service;

namespace TaskTracker.Tests;

/// <summary>How an import finds groups and milestones by name, and plans the missing ones (no HTTP, no SQL).</summary>
public class ImportNamesTests
{
    // coding (1) / TaskTracker (2); work (3) / TaskTracker (4); home (5)
    private static readonly GroupName[] Groups =
    [
        new(1, null, "coding"), new(2, 1, "TaskTracker"), new(3, null, "work"), new(4, 3, "TaskTracker"), new(5, null, "home"),
    ];

    // v1 in coding/TaskTracker (10) and in work/TaskTracker (11); someday without a group (12)
    private static readonly MilestoneName[] Milestones = [new(10, 2, "v1"), new(11, 4, "v1"), new(12, null, "someday")];

    // `groups` and `milestones` are every name the import will ask about, as the workflow gives them (it matters with createMissing).
    private static ImportNames Names(bool createMissing = false, string[]? groups = null, string[]? milestones = null,
        GroupName[]? existingGroups = null, MilestoneName[]? existingMilestones = null)
    {
        var next = -100;
        return new ImportNames(existingGroups ?? Groups, existingMilestones ?? Milestones, createMissing, () => next--, groups ?? [], milestones ?? []);
    }

    // What an import would create, as paths: "group coding/apps" and "milestone coding/apps/v1" (group-less: "milestone v1"), sorted.
    private static string[] Plan(ImportNames names, params GroupName[] existing)
    {
        var byId = existing.Select(g => (g.Id, g.ParentId, g.Name))
            .Concat(names.NewGroups.Select(g => (g.Id, g.ParentId, g.Name)))
            .ToDictionary(g => g.Id);

        string PathOf(int id) => byId[id].ParentId is { } parent ? $"{PathOf(parent)}/{byId[id].Name}" : byId[id].Name;

        return names.NewGroups.Select(g => $"group {PathOf(g.Id)}")
            .Concat(names.NewMilestones.Select(m => m.GroupId is { } group ? $"milestone {PathOf(group)}/{m.Name}" : $"milestone {m.Name}"))
            .Order().ToArray();
    }

    [Theory]
    [InlineData("home", 5)]
    [InlineData("  HOME ", 5)]
    [InlineData("coding/TaskTracker", 2)]
    [InlineData("Work / taskTracker", 4)]
    [InlineData("coding", 1)]
    public void A_group_is_found_by_its_name_or_its_path_ignoring_case(string name, int id) =>
        Assert.Equal(NameMatch.Found(id), Names().Group(name));

    [Fact]
    public void A_name_that_matches_several_groups_lists_their_paths()
    {
        var problem = Names(createMissing: true).Group("tasktracker").Problem;

        Assert.Equal("Group 'tasktracker' is ambiguous: it matches coding/TaskTracker, work/TaskTracker. Name it by its path.", problem);
    }

    [Theory]
    [InlineData("TaskTracker/coding")] // a path starts at the top level
    [InlineData("nope")]
    [InlineData("coding/nope")]
    public void An_unknown_group_is_a_problem_without_createMissing(string name) =>
        Assert.Contains("createMissing", Names().Group(name).Problem);

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("coding//TaskTracker")]
    [InlineData("/coding")]
    public void A_blank_name_or_an_empty_path_part_is_a_problem_even_with_createMissing(string name) =>
        Assert.NotNull(Names(createMissing: true, groups: [name]).Group(name).Problem);

    [Fact]
    public void CreateMissing_plans_each_missing_group_once_along_its_path_whatever_the_order()
    {
        var names = Names(createMissing: true, groups: ["coding/apps/mobile", "CODING/Apps/Mobile", "garden", "garden/beds", "Garden"]);

        var leaf = names.Group("coding/apps/mobile");
        var again = names.Group("CODING/Apps/Mobile");
        var top = names.Group("garden");
        var underTop = names.Group("garden/beds");
        var plainAgain = names.Group("Garden");

        Assert.Equal(leaf, again);
        Assert.Equal(top, plainAgain);
        Assert.Equal(["apps", "mobile", "garden", "beds"], names.NewGroups.Select(g => g.Name));
        var (apps, mobile, garden, beds) = (names.NewGroups[0], names.NewGroups[1], names.NewGroups[2], names.NewGroups[3]);
        Assert.Equal(1, apps.ParentId);
        Assert.Equal(apps.Id, mobile.ParentId);
        Assert.Null(garden.ParentId);
        Assert.Equal(garden.Id, beds.ParentId);
        Assert.Equal(mobile.Id, leaf.Id);
        Assert.Equal(beds.Id, underTop.Id);
        Assert.All(names.NewGroups, g => Assert.True(g.Id < 0));
    }

    [Fact]
    public void A_plain_name_matches_a_group_the_import_creates_along_a_path_whichever_is_asked_first()
    {
        string[] asked = ["home/kitchen", "kitchen"];

        foreach (var order in new[] { asked, asked.Reverse().ToArray() })
        {
            var names = Names(createMissing: true, groups: order);
            var results = order.ToDictionary(n => n, names.Group);

            // One new group, home/kitchen: the plain name is it, not a second, top-level kitchen.
            Assert.Equal(["group home/kitchen"], Plan(names, Groups));
            Assert.Equal(results["home/kitchen"], results["kitchen"]);
            Assert.Equal(names.NewGroups.Single().Id, results["kitchen"].Id);
            Assert.Equal(5, names.NewGroups.Single().ParentId);
        }
    }

    [Fact]
    public void A_plain_name_that_matches_an_existing_group_and_a_planned_one_is_ambiguous_whichever_is_asked_first()
    {
        string[] asked = ["work/home", "home"];

        foreach (var order in new[] { asked, asked.Reverse().ToArray() })
        {
            var names = Names(createMissing: true, groups: order);

            Assert.Equal("Group 'home' is ambiguous: it matches home, work/home. Name it by its path.", names.Group("home").Problem);
            Assert.Equal(["group work/home"], Plan(names, Groups));
        }
    }

    [Fact]
    public void A_plain_name_two_planned_groups_and_an_existing_one_share_lists_all_their_paths()
    {
        string[] asked = ["TaskTracker", "garden/TaskTracker"];

        foreach (var order in new[] { asked, asked.Reverse().ToArray() })
            Assert.Equal(
                "Group 'TaskTracker' is ambiguous: it matches coding/TaskTracker, garden/TaskTracker, work/TaskTracker. Name it by its path.",
                Names(createMissing: true, groups: order).Group("TaskTracker").Problem);
    }

    [Fact]
    public void The_shipped_example_on_an_empty_database_puts_the_milestone_in_the_group_its_path_creates()
    {
        // groups: ["coding/TaskTracker"] and milestone: "TaskTracker/v0.2" (or v0.3), as in TaskTracker.Api.http and the README.
        string[] groups = ["coding/TaskTracker"];
        string[] milestones = ["TaskTracker/v0.2", "TaskTracker/v0.3"];
        var next = -1;
        var names = new ImportNames([], [], createMissing: true, () => next--, groups, milestones);

        var group = names.Group("coding/TaskTracker");
        var first = names.Milestone("TaskTracker/v0.2");
        var second = names.Milestone("TaskTracker/v0.3");

        Assert.Null(group.Problem);
        Assert.Null(first.Problem);
        Assert.Null(second.Problem);
        Assert.Equal(["group coding", "group coding/TaskTracker", "milestone coding/TaskTracker/v0.2", "milestone coding/TaskTracker/v0.3"], Plan(names));
        Assert.All(names.NewMilestones, m => Assert.Equal(group.Id, m.GroupId));
    }

    [Fact]
    public void What_an_import_plans_is_the_same_in_every_order_of_the_names()
    {
        string[] groups = ["coding/TaskTracker", "TaskTracker", "kitchen", "home/kitchen", "garden", "garden/beds", "work/home"];
        string[] milestones = ["TaskTracker/v0.2", "v1", "coding/apps/v3", "apps/v4", "beds/v5", "someday", "coding/TaskTracker/v6"];

        var plans = new HashSet<string>();
        var answers = new HashSet<string>();
        var random = new Random(7);
        for (var round = 0; round < 80; round++)
        {
            var announcedGroups = groups.OrderBy(_ => random.Next()).ToArray();
            var announcedMilestones = milestones.OrderBy(_ => random.Next()).ToArray();
            var names = Names(createMissing: true, groups: announcedGroups, milestones: announcedMilestones);

            // Asked in yet another order, groups and milestones mixed.
            var answer = new List<string>();
            foreach (var name in groups.OrderBy(_ => random.Next()))
                answer.Add($"G {name} -> {Describe(names.Group(name), names, Groups)}");
            foreach (var name in milestones.OrderBy(_ => random.Next()))
                answer.Add($"M {name} -> {Describe(names.Milestone(name), names, Groups)}");

            plans.Add(string.Join("|", Plan(names, Groups)));
            answers.Add(string.Join("|", answer.Order()));
        }

        // The same groups and milestones are created, and every name means the same one, in every order.
        Assert.Single(plans);
        Assert.Single(answers);
        Assert.Contains("group home/kitchen", plans.Single());
        Assert.DoesNotContain("group kitchen", plans.Single());

        static string Describe(NameMatch match, ImportNames names, GroupName[] existing)
        {
            if (match.Problem is { } problem) return problem;

            var groupPaths = existing.Select(g => (g.Id, g.ParentId, g.Name)).Concat(names.NewGroups.Select(g => (g.Id, g.ParentId, g.Name))).ToDictionary(g => g.Id);
            string PathOf(int id) => groupPaths[id].ParentId is { } parent ? $"{PathOf(parent)}/{groupPaths[id].Name}" : groupPaths[id].Name;

            return groupPaths.ContainsKey(match.Id) ? $"group {PathOf(match.Id)}" : $"milestone {names.NewMilestones.FirstOrDefault(m => m.Id == match.Id)?.Name ?? match.Id.ToString()}";
        }
    }

    [Fact]
    public void A_group_with_a_slash_in_its_name_cannot_be_named_and_is_never_split_into_new_groups()
    {
        GroupName[] existing = [new(20, null, "Ops/2025"), new(21, null, "Ops")];
        var names = Names(createMissing: true, groups: ["ops/2025"], existingGroups: existing);

        var problem = names.Group("ops/2025").Problem;

        Assert.Contains("Group 'ops/2025' can't be named in an import", problem);
        Assert.Contains("a group name can't contain '/'", problem);
        Assert.Empty(names.NewGroups);
    }

    [Fact]
    public void A_milestone_with_a_slash_in_its_name_or_in_its_group_cannot_be_named_and_nothing_is_created()
    {
        GroupName[] groups = [new(20, null, "Ops/2025")];
        MilestoneName[] milestones = [new(30, null, "x/y")];
        var names = Names(createMissing: true, milestones: ["x/y", "Ops/2025/Q1"], existingGroups: groups, existingMilestones: milestones);

        var wholeName = names.Milestone("X/Y").Problem;
        Assert.Contains("Milestone 'X/Y' can't be named in an import", wholeName);
        Assert.Contains("a milestone name can't contain '/'", wholeName);

        // The group "Ops/2025" has a slash too: "Ops/2025/Q1" can't be told from group Ops, subgroup 2025, milestone Q1.
        Assert.Contains("Group 'Ops/2025' can't be named in an import", names.Milestone("Ops/2025/Q1").Problem);

        Assert.Empty(names.NewGroups);
        Assert.Empty(names.NewMilestones);
    }

    [Fact]
    public void A_missing_group_name_longer_than_a_group_name_can_be_is_a_problem() =>
        Assert.Contains("at most 100", Names(createMissing: true).Group(new string('g', 101)).Problem);

    [Theory]
    [InlineData("someday", 12)]
    [InlineData("SOMEDAY", 12)]
    [InlineData("coding/TaskTracker/v1", 10)]
    [InlineData("work/TaskTracker / V1", 11)]
    public void A_milestone_is_found_by_its_name_or_its_group_and_name(string name, int id) =>
        Assert.Equal(NameMatch.Found(id), Names().Milestone(name));

    [Fact]
    public void A_milestone_name_in_several_groups_lists_them_and_its_group_name_must_be_unique_too()
    {
        Assert.Equal(
            "Milestone 'v1' is ambiguous: it matches coding/TaskTracker/v1, work/TaskTracker/v1. Put its group in front, e.g. Group/v1.",
            Names().Milestone("v1").Problem);

        // "TaskTracker/v1": the group part is itself ambiguous.
        Assert.Contains("ambiguous", Names().Milestone("TaskTracker/v1").Problem);
    }

    [Fact]
    public void CreateMissing_plans_a_missing_milestone_Planned_without_a_group_or_in_the_group_named()
    {
        var names = Names(createMissing: true, milestones: ["v2", "V2", "coding/TaskTracker/v2", "garden/spring"]);

        var plain = names.Milestone("v2");
        var plainAgain = names.Milestone("V2");
        var grouped = names.Milestone("coding/TaskTracker/v2");
        var inNewGroup = names.Milestone("garden/spring");

        Assert.Equal(plain, plainAgain);
        Assert.Equal(["v2", "v2", "spring"], names.NewMilestones.Select(m => m.Name));
        Assert.All(names.NewMilestones, m => Assert.Equal(MilestoneStatus.Planned, m.Status));
        Assert.Null(names.NewMilestones[0].GroupId);
        Assert.Equal(2, names.NewMilestones[1].GroupId);
        Assert.Equal(grouped.Id, names.NewMilestones[1].Id);
        var garden = Assert.Single(names.NewGroups);
        Assert.Equal(garden.Id, names.NewMilestones[2].GroupId);
        Assert.Equal(inNewGroup.Id, names.NewMilestones[2].Id);
    }

    [Fact]
    public void Without_createMissing_an_unknown_milestone_or_its_group_is_a_problem()
    {
        Assert.Contains("does not exist", Names().Milestone("v9").Problem);
        Assert.Contains("has no milestone 'v9'", Names().Milestone("home/v9").Problem);
        Assert.Contains("Group 'garden' does not exist", Names().Milestone("garden/v1").Problem);
    }
}
