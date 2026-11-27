using TaskTracker.Api.Model;
using TaskTracker.Api.Repositories;

namespace TaskTracker.Tests.Fakes;

/// <summary>
/// In-memory <see cref="IGroupRepository"/> for unit tests. Groups are kept by reference, and
/// task memberships are just a count per group. Add and Remove are staged until
/// <see cref="SaveChangesAsync"/>, and <see cref="Saves"/> counts the saves.
/// </summary>
public sealed class FakeGroupRepository : IGroupRepository
{
    private readonly Dictionary<int, Group> stored = [];
    private readonly List<Group> added = [];
    private readonly List<Group> removed = [];
    private int nextId = 1;

    /// <summary>How many tasks are directly in each group; groups not listed have none.</summary>
    public Dictionary<int, int> TaskCounts { get; } = [];

    public int Saves { get; private set; }

    public IReadOnlyCollection<Group> All => stored.Values;

    public Group Seed(string name, int? parentId = null)
    {
        var group = new Group { Id = nextId++, Name = name, ParentId = parentId };
        stored[group.Id] = group;
        return group;
    }

    public Task<List<GroupWithCount>> ListAsync(bool? archived, CancellationToken ct = default) =>
        throw new NotSupportedException("Listing is covered by the API tests.");

    public Task<Group?> GetAsync(int id, CancellationToken ct = default) =>
        Task.FromResult(stored.GetValueOrDefault(id));

    public Task<Group?> GetForUpdateAsync(int id, CancellationToken ct = default) =>
        Task.FromResult(stored.GetValueOrDefault(id));

    public Task<GroupTaskCount> CountTasksAsync(int id, CancellationToken ct = default) =>
        Task.FromResult(new GroupTaskCount(TaskCounts.GetValueOrDefault(id), TaskCounts.GetValueOrDefault(id)));

    /// <summary>How many milestones each group has; groups not listed have none.</summary>
    public Dictionary<int, int> MilestoneCounts { get; } = [];

    public Task<Dictionary<int, GroupMilestones>> GetMilestonesAsync(IReadOnlyCollection<int> groupIds, CancellationToken ct = default) =>
        Task.FromResult(new Dictionary<int, GroupMilestones>());

    public Task<bool> HasMilestonesAsync(int id, CancellationToken ct = default) =>
        Task.FromResult(MilestoneCounts.GetValueOrDefault(id) > 0);

    public Task<bool> ExistsAsync(int id, CancellationToken ct = default) =>
        Task.FromResult(stored.ContainsKey(id));

    public Task<bool> HasSubgroupsAsync(int id, CancellationToken ct = default) =>
        Task.FromResult(stored.Values.Any(g => g.ParentId == id));

    public Task<bool> HasTasksAsync(int id, CancellationToken ct = default) =>
        Task.FromResult(TaskCounts.GetValueOrDefault(id) > 0);

    public Task<GroupParentLink?> GetParentLinkAsync(int id, CancellationToken ct = default) =>
        Task.FromResult(stored.GetValueOrDefault(id) is { } g ? new GroupParentLink(g.ParentId) : null);

    public Task<bool> NameTakenAsync(int? parentId, string name, int? exceptId, CancellationToken ct = default) =>
        Task.FromResult(stored.Values.Any(g =>
            g.ParentId == parentId && g.Id != exceptId && string.Equals(g.Name, name, StringComparison.OrdinalIgnoreCase)));

    public void Add(Group group) => added.Add(group);

    public void Remove(Group group) => removed.Add(group);

    public void MarkChanged(Group group)
    {
    }

    public Task SaveChangesAsync(CancellationToken ct = default)
    {
        foreach (var group in added)
        {
            group.Id = nextId++;
            stored[group.Id] = group;
        }
        foreach (var group in removed) stored.Remove(group.Id);
        added.Clear();
        removed.Clear();
        Saves++;
        return Task.CompletedTask;
    }
}
