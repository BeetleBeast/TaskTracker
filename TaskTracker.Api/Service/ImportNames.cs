using TaskTracker.Api.Model;
using TaskTracker.Api.Repositories;

namespace TaskTracker.Api.Service;

/// <summary>The group or milestone a name stands for (its id, negative for one the import creates), or why it stands for none.</summary>
public readonly record struct NameMatch(int Id, string? Problem)
{
    public static NameMatch Found(int id) => new(id, null);

    public static NameMatch Refused(string problem) => new(0, problem);
}

/// <summary>
/// Finds the groups and milestones an import names, from every group and milestone read up front (one query
/// each), and, with <c>createMissing</c>, plans the missing ones (<see cref="NewGroups"/>, <see cref="NewMilestones"/>)
/// with temporary ids. Names are compared ignoring case, as the database's unique indexes compare them.
/// <list type="bullet">
/// <item>A group path ("coding/TaskTracker") is followed from the top level down. Each missing part is a problem, or
/// with createMissing a new group under the one before it.</item>
/// <item>A group name without a "/" must match exactly one group, anywhere in the tree: one that exists, or one the
/// import creates along a path. Several is a problem that lists their paths; none is a problem, or with createMissing a
/// new top-level group.</item>
/// <item>A milestone name without a "/" must match exactly one existing milestone, in any group or none. Several is a
/// problem that lists them; none is a problem, or with createMissing a new Planned milestone without a group.</item>
/// <item>"Group/name" is the milestone of that name in the group named before the last "/" (itself a group name or
/// path, found as above). Missing is a problem, or with createMissing a new Planned milestone in that group.</item>
/// <item>A "/" always separates. A name that holds one (a group or milestone made before the API refused them) can't be
/// told apart from a path, so a text that is exactly such a name is a problem, and is never split into new groups.</item>
/// </list>
/// The answer never depends on the order names are asked in, because it is worked out in two passes. The constructor
/// takes every name the import will ask about and does the first: it plans every path (a group's, and the group part
/// of a milestone's) that createMissing creates. Asking for a plain group name is the second, and matches the groups
/// that exist and the groups the first pass planned, so <c>"coding/TaskTracker"</c> and a milestone
/// <c>"TaskTracker/v0.2"</c> mean one group, whichever comes first. Each missing group and milestone is planned once
/// however often it is named.
/// </summary>
public sealed class ImportNames
{
    private const char Separator = '/';
    private const int TopLevel = 0; // the parent key of top-level groups, and the group key of a milestone without one (real ids start at 1, temporary ones are negative)
    private const int MaxDepth = 1000;

    private readonly bool createMissing;
    private readonly Func<int> nextTemporaryId;

    // Every group, existing and planned.
    private readonly Dictionary<int, GroupName> groupById = [];
    private readonly Dictionary<string, List<int>> groupIdsByName = new(StringComparer.OrdinalIgnoreCase);

    // The groups under each parent (TopLevel for the top), existing and planned, by name.
    private readonly Dictionary<int, Dictionary<string, int>> children = [];

    // The existing milestones by name, and every milestone, existing and planned, by group (TopLevel for none) and name.
    private readonly Dictionary<string, List<MilestoneName>> existingMilestonesByName = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<int, Dictionary<string, int>> milestonesIn = [];

    // The names of existing groups and milestones that hold a "/".
    private readonly HashSet<string> slashGroupNames = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> slashMilestoneNames = new(StringComparer.OrdinalIgnoreCase);

    /// <param name="groups">Every group that exists.</param>
    /// <param name="milestones">Every milestone that exists.</param>
    /// <param name="createMissing">Whether a name that matches nothing is created.</param>
    /// <param name="nextTemporaryId">The next stand-in id (negative) for a group or milestone to create.</param>
    /// <param name="groupNames">Every group name the import will ask about (see <see cref="Group"/>).</param>
    /// <param name="milestoneNames">Every milestone name the import will ask about (see <see cref="Milestone"/>).</param>
    public ImportNames(
        IReadOnlyList<GroupName> groups, IReadOnlyList<MilestoneName> milestones, bool createMissing, Func<int> nextTemporaryId,
        IEnumerable<string?> groupNames, IEnumerable<string?> milestoneNames)
    {
        this.createMissing = createMissing;
        this.nextTemporaryId = nextTemporaryId;

        foreach (var group in groups)
        {
            Index(group);
            if (group.Name.Contains(Separator))
                slashGroupNames.Add(group.Name);
        }

        foreach (var milestone in milestones)
        {
            if (!existingMilestonesByName.TryGetValue(milestone.Name, out var same))
                existingMilestonesByName[milestone.Name] = same = [];
            same.Add(milestone);

            MilestonesIn(milestone.GroupId ?? TopLevel).TryAdd(milestone.Name, milestone.Id);
            if (milestone.Name.Contains(Separator))
                slashMilestoneNames.Add(milestone.Name);
        }

        PlanPaths(groupNames, milestoneNames);
    }

    /// <summary>The groups the import creates, parents before their subgroups.</summary>
    public List<Group> NewGroups { get; } = [];

    /// <summary>The milestones the import creates.</summary>
    public List<Milestone> NewMilestones { get; } = [];

    public NameMatch Group(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
            return NameMatch.Refused("A group name can't be empty.");

        var text = name.Trim();
        if (!text.Contains(Separator))
            return PlainGroup(text);

        if (slashGroupNames.Contains(text))
            return NameMatch.Refused(
                $"Group '{text}' can't be named in an import: a group with exactly that name exists, but an import reads '/' as the separator of a path. " +
                "Rename the group (a group name can't contain '/'), or put the tasks in it afterwards with PUT /api/tasks/{id}/groups.");

        return GroupPath(text);
    }

    public NameMatch Milestone(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
            return NameMatch.Refused("A milestone name can't be empty.");

        var text = name.Trim();
        if (!text.Contains(Separator))
            return PlainMilestone(text);

        if (slashMilestoneNames.Contains(text))
            return NameMatch.Refused(
                $"Milestone '{text}' can't be named in an import: a milestone with exactly that name exists, but an import reads '/' as the separator of Group/name. " +
                "Rename the milestone (a milestone name can't contain '/'), or aim the tasks at it afterwards with PUT /api/tasks/{id}/milestone.");

        var (groupPart, milestoneName) = SplitMilestone(text);
        if (groupPart.Length == 0 || milestoneName.Length == 0)
            return NameMatch.Refused($"'{text}' is not a valid milestone name: write it as name, or Group/name.");

        var group = Group(groupPart);
        if (group.Problem is { } problem)
            return NameMatch.Refused($"Milestone '{text}': {problem}");

        return MilestoneIn(group.Id, milestoneName, $"Group '{groupPart}' has no milestone '{milestoneName}'.");
    }

    // The first pass: plans every group path the names hold, so a plain name asked for later sees the groups they create.
    // What goes wrong is not kept (asking again gives the same answer): only the groups planned along the way are.
    private void PlanPaths(IEnumerable<string?> groupNames, IEnumerable<string?> milestoneNames)
    {
        if (!createMissing) return;

        foreach (var name in groupNames)
            if (name?.Trim() is { } text && text.Contains(Separator))
                Group(text);

        foreach (var name in milestoneNames)
        {
            if (name?.Trim() is not { } text || !text.Contains(Separator) || slashMilestoneNames.Contains(text)) continue;

            if (SplitMilestone(text).GroupPart is { } groupPart && groupPart.Contains(Separator))
                Group(groupPart);
        }
    }

    // "TaskTracker/v0.2" -> ("TaskTracker", "v0.2"): at the last "/", the part before it being the group's name or path.
    private static (string GroupPart, string Name) SplitMilestone(string text)
    {
        var last = text.LastIndexOf(Separator);
        return (text[..last].Trim(), text[(last + 1)..].Trim());
    }

    private NameMatch PlainGroup(string name)
    {
        if (groupIdsByName.TryGetValue(name, out var matches))
        {
            if (matches.Count == 1)
                return NameMatch.Found(matches[0]);

            return NameMatch.Refused(
                $"Group '{name}' is ambiguous: it matches {string.Join(", ", matches.Select(PathOf).Order(StringComparer.OrdinalIgnoreCase))}. Name it by its path.");
        }

        return createMissing
            ? ChildOrNew(TopLevel, name)
            : NameMatch.Refused($"Group '{name}' does not exist. Send createMissing: true to create it.");
    }

    private NameMatch GroupPath(string path)
    {
        var parts = path.Split(Separator).Select(p => p.Trim()).ToList();
        if (parts.Any(p => p.Length == 0))
            return NameMatch.Refused($"'{path}' is not a valid group path: every part between the slashes needs a name.");

        var parent = TopLevel;
        for (var i = 0; i < parts.Count; i++)
        {
            if (Child(parent, parts[i]) is { } found)
            {
                parent = found;
                continue;
            }

            if (!createMissing)
                return NameMatch.Refused(i == 0
                    ? $"Group path '{path}' does not exist: there is no top-level group '{parts[0]}'. Send createMissing: true to create it."
                    : $"Group path '{path}' does not exist: '{string.Join(Separator, parts.Take(i))}' has no subgroup '{parts[i]}'. Send createMissing: true to create it.");

            var created = ChildOrNew(parent, parts[i]);
            if (created.Problem is not null) return created;
            parent = created.Id;
        }

        return NameMatch.Found(parent);
    }

    private NameMatch PlainMilestone(string name)
    {
        if (existingMilestonesByName.TryGetValue(name, out var matches))
        {
            if (matches.Count == 1)
                return NameMatch.Found(matches[0].Id);

            return NameMatch.Refused(
                $"Milestone '{name}' is ambiguous: it matches {string.Join(", ", matches.Select(Describe).Order(StringComparer.OrdinalIgnoreCase))}. Put its group in front, e.g. Group/{name}.");
        }

        return MilestoneIn(null, name, $"Milestone '{name}' does not exist.");
    }

    // The milestone of that name in that group (null: none), existing or planned; or, with createMissing, a new one.
    private NameMatch MilestoneIn(int? groupId, string name, string missing)
    {
        var inGroup = MilestonesIn(groupId ?? TopLevel);
        if (inGroup.TryGetValue(name, out var found))
            return NameMatch.Found(found);

        if (!createMissing)
            return NameMatch.Refused($"{missing} Send createMissing: true to create it.");

        if (name.Length > Model.Milestone.MaxNameLength)
            return NameMatch.Refused($"Milestone names can be at most {Model.Milestone.MaxNameLength} characters, so '{name}' can't be created.");

        var milestone = new Milestone { Id = nextTemporaryId(), Name = name, Status = MilestoneStatus.Planned, GroupId = groupId };
        NewMilestones.Add(milestone);
        inGroup[name] = milestone.Id;
        return NameMatch.Found(milestone.Id);
    }

    // The group of that name under `parent`, existing or planned, or null.
    private int? Child(int parent, string name) =>
        children.TryGetValue(parent, out var named) && named.TryGetValue(name, out var id) ? id : null;

    // The group of that name under `parent`, or a new one planned there.
    private NameMatch ChildOrNew(int parent, string name)
    {
        if (Child(parent, name) is { } found)
            return NameMatch.Found(found);

        if (name.Length > Model.Group.MaxNameLength)
            return NameMatch.Refused($"Group names can be at most {Model.Group.MaxNameLength} characters, so '{name}' can't be created.");

        var group = new Group { Id = nextTemporaryId(), Name = name, ParentId = parent == TopLevel ? null : parent };
        NewGroups.Add(group);
        Index(new GroupName(group.Id, group.ParentId, group.Name));
        return NameMatch.Found(group.Id);
    }

    // Makes a group, existing or planned, findable by id, by name and under its parent.
    private void Index(GroupName group)
    {
        groupById[group.Id] = group;

        if (!groupIdsByName.TryGetValue(group.Name, out var same))
            groupIdsByName[group.Name] = same = [];
        same.Add(group.Id);

        var parent = group.ParentId ?? TopLevel;
        if (!children.TryGetValue(parent, out var named))
            children[parent] = named = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        named.TryAdd(group.Name, group.Id);
    }

    private Dictionary<string, int> MilestonesIn(int groupKey)
    {
        if (!milestonesIn.TryGetValue(groupKey, out var named))
            milestonesIn[groupKey] = named = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        return named;
    }

    // "coding/TaskTracker": a group's names from the top down, for a group that exists or one the import plans.
    private string PathOf(int groupId)
    {
        var names = new List<string>();
        for (int? id = groupId; id is { } current && names.Count <= MaxDepth && groupById.TryGetValue(current, out var group); id = group.ParentId)
            names.Add(group.Name);

        names.Reverse();
        return string.Join(Separator, names);
    }

    private string Describe(MilestoneName milestone) =>
        milestone.GroupId is { } groupId ? $"{PathOf(groupId)}/{milestone.Name}" : $"{milestone.Name} (no group)";
}
