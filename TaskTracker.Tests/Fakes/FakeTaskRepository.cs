using TaskTracker.Api.Model;
using TaskTracker.Api.Repositories;

namespace TaskTracker.Tests.Fakes;

/// <summary>
/// In-memory <see cref="ITaskRepository"/> for unit tests. Tasks are kept by reference, so a
/// "tracked" task is simply the stored object. Add and Remove are staged until
/// <see cref="SaveChangesAsync"/>, like the real one, and <see cref="Saves"/> counts the saves.
/// </summary>
public sealed class FakeTaskRepository : ITaskRepository
{
    private readonly Dictionary<int, TaskItem> stored = [];
    private readonly List<TaskItem> added = [];
    private readonly List<TaskItem> removed = [];
    private int nextId = 1;

    /// <summary>Ids of the groups that exist, for <see cref="GetExistingGroupIdsAsync"/>.</summary>
    public HashSet<int> GroupIds { get; } = [];

    public int Saves { get; private set; }

    public IReadOnlyCollection<TaskItem> All => stored.Values;

    /// <summary>Stores a task straight away, giving it an id if it has none.</summary>
    public TaskItem Seed(TaskItem task)
    {
        if (task.Id == 0) task.Id = nextId;
        nextId = Math.Max(nextId, task.Id + 1);
        stored[task.Id] = task;
        return task;
    }

    public TaskItem Seed(string title, StatusType status = StatusType.ToDo, int? parentId = null, int? linkedTaskId = null) =>
        Seed(new TaskItem { Id = 0, Title = title, Status = status, ParentId = parentId, LinkedTaskId = linkedTaskId });

    public Task<TaskPage> ListAsync(TaskFilter filter, CancellationToken ct = default) =>
        throw new NotSupportedException("Listing is covered by the persistence tests.");

    public Task<List<TagCount>> ListTagCountsAsync(StatusType[]? statuses, int[]? groupIds, CancellationToken ct = default) =>
        throw new NotSupportedException("Tag counts are covered by the persistence tests.");

    public Task<TaskItem?> GetAsync(int id, CancellationToken ct = default) =>
        Task.FromResult(stored.GetValueOrDefault(id));

    public Task<TaskItem?> GetForUpdateAsync(int id, bool withGroups = false, CancellationToken ct = default) =>
        Task.FromResult(stored.GetValueOrDefault(id));

    public Task<List<TaskItem>> GetChildrenForUpdateAsync(IReadOnlyCollection<int> parentIds, CancellationToken ct = default) =>
        Task.FromResult(stored.Values.Where(t => t.ParentId is { } p && parentIds.Contains(p)).OrderBy(t => t.Id).ToList());

    public Task<ParentLink?> GetParentLinkAsync(int id, CancellationToken ct = default) =>
        Task.FromResult(stored.GetValueOrDefault(id) is { } t ? new ParentLink(t.ParentId, t.Status) : null);

    public Task<bool> ExistsAsync(int id, CancellationToken ct = default) =>
        Task.FromResult(stored.ContainsKey(id));

    public Task<bool> HasSubtasksAsync(int id, CancellationToken ct = default) =>
        Task.FromResult(stored.Values.Any(t => t.ParentId == id));

    public Task<bool> HasLinkedTasksAsync(int id, CancellationToken ct = default) =>
        Task.FromResult(stored.Values.Any(t => t.LinkedTaskId == id));

    public Task<List<int>> GetOpenSubtaskIdsAsync(int id, CancellationToken ct = default) =>
        Task.FromResult(stored.Values
            .Where(t => t.ParentId == id && t.Status is not (StatusType.Done or StatusType.Cancelled))
            .Select(t => t.Id)
            .Order()
            .ToList());

    public Task<List<int>> GetExistingGroupIdsAsync(IReadOnlyCollection<int> groupIds, CancellationToken ct = default) =>
        Task.FromResult(groupIds.Where(GroupIds.Contains).ToList());

    public void Add(TaskItem task) => added.Add(task);

    public void Remove(TaskItem task) => removed.Add(task);

    public void MarkChanged(TaskItem task)
    {
    }

    public Task SaveChangesAsync(CancellationToken ct = default)
    {
        foreach (var task in added) Seed(task);
        foreach (var task in removed) stored.Remove(task.Id);
        added.Clear();
        removed.Clear();
        Saves++;
        return Task.CompletedTask;
    }
}
