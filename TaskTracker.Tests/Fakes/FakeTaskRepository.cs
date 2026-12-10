using TaskTracker.Api.Model;
using TaskTracker.Api.Repositories;
using TaskTracker.Api.Service;

namespace TaskTracker.Tests.Fakes;

/// <summary>
/// In-memory <see cref="ITaskRepository"/> for unit tests. Tasks are kept by reference, so a
/// "tracked" task is simply the stored object. Add, Remove and AddCompletion are staged until
/// <see cref="SaveChangesAsync"/>, like the real one, and <see cref="Saves"/> counts the saves.
/// New rows staged with a negative (temporary) id get a real one at the save, and every staged
/// reference to the temporary id is changed to it, as EF does.
/// </summary>
public sealed class FakeTaskRepository : ITaskRepository
{
    private readonly Dictionary<int, TaskItem> stored = [];
    private readonly List<TaskItem> added = [];
    private readonly List<TaskItem> removed = [];
    private readonly List<int> removedDependenciesOf = [];
    private readonly List<TaskCompletion> completions = [];
    private readonly List<TaskCompletion> addedCompletions = [];
    private readonly List<Group> addedGroups = [];
    private readonly List<Milestone> addedMilestones = [];
    private readonly List<TaskNote> addedNotes = [];
    private readonly List<TaskNote> notes = [];
    private int nextId = 1;
    private int nextCompletionId = 1;

    /// <summary>Ids of the groups that exist, for <see cref="GetExistingGroupIdsAsync"/>.</summary>
    public HashSet<int> GroupIds { get; } = [];

    /// <summary>Ids of the milestones that exist, for <see cref="MilestoneExistsAsync"/>.</summary>
    public HashSet<int> MilestoneIds { get; } = [];

    /// <summary>The groups whose names <see cref="GetGroupNamesAsync"/> returns (their ids are added to <see cref="GroupIds"/> too).</summary>
    public List<Group> Groups { get; } = [];

    /// <summary>The milestones whose names <see cref="GetMilestoneNamesAsync"/> returns (their ids are added to <see cref="MilestoneIds"/> too).</summary>
    public List<Milestone> Milestones { get; } = [];

    /// <summary>The saved notes, in the order they were saved.</summary>
    public IReadOnlyList<TaskNote> Notes => notes;

    public int Saves { get; private set; }

    public IReadOnlyCollection<TaskItem> All => stored.Values;

    /// <summary>The saved completion log entries, in the order they were saved.</summary>
    public IReadOnlyList<TaskCompletion> Completions => completions;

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

    public Task<TaskItem?> GetByClientKeyAsync(Guid clientKey, CancellationToken ct = default) =>
        Task.FromResult(stored.Values.FirstOrDefault(t => t.ClientKey == clientKey));

    public Task<TaskItem?> GetForUpdateAsync(int id, bool withGroups = false, bool withBlockers = false, CancellationToken ct = default) =>
        Task.FromResult(stored.GetValueOrDefault(id));

    public Task<List<TaskItem>> GetManyForUpdateAsync(IReadOnlyCollection<int> ids, bool withGroups = false, bool withBlockers = false, CancellationToken ct = default) =>
        Task.FromResult(ids.Where(stored.ContainsKey).Select(id => stored[id]).ToList());

    public Task<List<TaskItem>> GetChildrenForUpdateAsync(IReadOnlyCollection<int> parentIds, CancellationToken ct = default) =>
        Task.FromResult(stored.Values.Where(t => t.ParentId is { } p && parentIds.Contains(p)).OrderBy(t => t.Id).ToList());

    public Task<TaskTree?> GetTreeToCopyAsync(int rootId, bool includeSubtasks, int maxTasks, CancellationToken ct = default)
    {
        if (!stored.TryGetValue(rootId, out var root))
            return Task.FromResult<TaskTree?>(null);

        var found = new List<TaskItem> { root };
        for (var next = 0; includeSubtasks && next < found.Count; next++)
        {
            var parent = found[next];
            found.AddRange(stored.Values.Where(t => t.ParentId == parent.Id && t.Status != StatusType.Cancelled).OrderBy(t => t.Id));
            if (found.Count > maxTasks)
                return Task.FromResult<TaskTree?>(new TaskTree([], TooMany: true, []));
        }

        // Everything below the root, copied or not, to tell which blockers of the copy are dropped ones.
        var below = new HashSet<int>();
        for (var pending = new Queue<int>([rootId]); pending.Count > 0;)
        {
            var parent = pending.Dequeue();
            foreach (var child in stored.Values.Where(t => t.ParentId == parent))
                if (below.Add(child.Id))
                    pending.Enqueue(child.Id);
        }

        var copied = found.Select(t => t.Id).ToHashSet();
        var dropped = found.SelectMany(t => t.Dependencies).Select(d => d.BlockedById).Where(b => below.Contains(b) && !copied.Contains(b)).ToHashSet();
        return Task.FromResult<TaskTree?>(new TaskTree(found, TooMany: false, dropped));
    }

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

    public Task<Dictionary<int, List<int>>> GetOpenSubtaskIdsByParentAsync(IReadOnlyCollection<int> parentIds, CancellationToken ct = default) =>
        Task.FromResult(stored.Values
            .Where(t => t.ParentId is { } p && parentIds.Contains(p) && t.Status is not (StatusType.Done or StatusType.Cancelled))
            .GroupBy(t => t.ParentId!.Value)
            .ToDictionary(g => g.Key, g => g.Select(t => t.Id).Order().ToList()));

    // Blocked-by rows are read from each task's own Dependencies list, which is where the real one's are.
    private IEnumerable<TaskDependency> Rows => stored.Values.SelectMany(t => t.Dependencies);

    private bool IsOpen(int id) => stored.TryGetValue(id, out var t) && t.Status is not (StatusType.Done or StatusType.Cancelled);

    public Task<List<int>> GetExistingTaskIdsAsync(IReadOnlyCollection<int> ids, CancellationToken ct = default) =>
        Task.FromResult(ids.Where(stored.ContainsKey).ToList());

    public Task<List<int>> GetOpenTaskIdsAsync(IReadOnlyCollection<int> ids, CancellationToken ct = default) =>
        Task.FromResult(ids.Where(IsOpen).Order().ToList());

    public Task<List<int>> GetOpenBlockerIdsAsync(int id, CancellationToken ct = default) =>
        Task.FromResult(stored.GetValueOrDefault(id)?.Dependencies.Select(d => d.BlockedById).Where(IsOpen).Order().ToList() ?? []);

    public Task<HashSet<int>> GetTasksBlockedByAsync(int id, CancellationToken ct = default)
    {
        var seen = new HashSet<int>();
        var pending = new Queue<int>([id]);
        while (pending.Count > 0)
        {
            var current = pending.Dequeue();
            foreach (var row in Rows.Where(r => r.BlockedById == current))
                if (seen.Add(row.TaskId))
                    pending.Enqueue(row.TaskId);
        }

        return Task.FromResult(seen);
    }

    public Task<Dictionary<int, TaskDependencyView>> GetDependencyViewsAsync(IReadOnlyCollection<int> taskIds, CancellationToken ct = default)
    {
        var views = new Dictionary<int, TaskDependencyView>();
        foreach (var id in taskIds.Distinct())
        {
            var blockedBy = stored.GetValueOrDefault(id)?.Dependencies.Select(d => d.BlockedById).Order().ToList() ?? [];
            var blocking = Rows.Where(r => r.BlockedById == id).Select(r => r.TaskId).Order().ToList();
            if (blockedBy.Count > 0 || blocking.Count > 0)
                views[id] = new TaskDependencyView(blockedBy, blockedBy.Where(IsOpen).ToList(), blocking);
        }

        return Task.FromResult(views);
    }

    public Task<Milestone?> GetMilestoneFinishedByForUpdateAsync(int taskId, CancellationToken ct = default) =>
        Task.FromResult(Milestones.FirstOrDefault(m => m.FinishTaskId == taskId));

    public Task<Milestone?> GetMilestoneAsync(int id, CancellationToken ct = default) =>
        Task.FromResult(Milestones.FirstOrDefault(m => m.Id == id));

    public Task<List<TaskItem>> GetOpenMilestoneTasksForUpdateAsync(int milestoneId, int exceptTaskId, CancellationToken ct = default) =>
        Task.FromResult(stored.Values
            .Where(t => t.MilestoneId == milestoneId && t.Id != exceptTaskId && t.Status is not (StatusType.Done or StatusType.Cancelled))
            .OrderBy(t => t.Id)
            .ToList());

    public Task<Dictionary<int, FinishHold>> GetFinishHoldsAsync(IReadOnlyCollection<int> taskIds, CancellationToken ct = default) =>
        Task.FromResult(Milestones
            .Where(m => m.FinishTaskId is { } f && taskIds.Contains(f) && m.Status != MilestoneStatus.Reached)
            .ToDictionary(
                m => m.FinishTaskId!.Value,
                m => new FinishHold(m.Id, m.Name, stored.Values
                    .Where(t => t.MilestoneId == m.Id && t.Id != m.FinishTaskId && t.Status is not (StatusType.Done or StatusType.Cancelled))
                    .Select(t => t.Id).Order().ToList())));

    public Task<bool> MilestoneExistsAsync(int id, CancellationToken ct = default) =>
        Task.FromResult(MilestoneIds.Contains(id));

    public Task<Dictionary<int, DateTime?>> GetMilestoneTargetDatesAsync(IReadOnlyCollection<int> ids, CancellationToken ct = default) =>
        Task.FromResult(ids.Distinct().Where(MilestoneIds.Contains)
            .ToDictionary(id => id, id => Milestones.FirstOrDefault(m => m.Id == id)?.TargetDate));

    public Task<List<int>> GetExistingGroupIdsAsync(IReadOnlyCollection<int> groupIds, CancellationToken ct = default) =>
        Task.FromResult(groupIds.Where(GroupIds.Contains).ToList());

    public Task<List<GroupName>> GetGroupNamesAsync(CancellationToken ct = default) =>
        Task.FromResult(Groups.Select(g => new GroupName(g.Id, g.ParentId, g.Name)).ToList());

    public Task<List<MilestoneName>> GetMilestoneNamesAsync(CancellationToken ct = default) =>
        Task.FromResult(Milestones.Select(m => new MilestoneName(m.Id, m.GroupId, m.Name)).ToList());

    public Task<long> NextRankAsync(int? parentId, CancellationToken ct = default) =>
        Task.FromResult(Ranks.Last(stored.Values.Where(t => t.ParentId == parentId).Select(t => (long?)t.Rank).Max()));

    public Task<List<TaskRank>> GetSiblingRanksAsync(int? parentId, CancellationToken ct = default) =>
        Task.FromResult(stored.Values.Where(t => t.ParentId == parentId)
            .OrderBy(t => t.Rank).ThenBy(t => t.Id)
            .Select(t => new TaskRank(t.Id, t.Rank))
            .ToList());

    /// <summary>Runs just before <see cref="GetSiblingsForUpdateAsync"/> reads, to simulate another request saving in between.</summary>
    public Action? BeforeSiblingsForUpdate { get; set; }

    public Task<List<TaskItem>> GetSiblingsForUpdateAsync(int? parentId, CancellationToken ct = default)
    {
        BeforeSiblingsForUpdate?.Invoke();
        return Task.FromResult(stored.Values.Where(t => t.ParentId == parentId).OrderBy(t => t.Rank).ThenBy(t => t.Id).ToList());
    }

    public void Add(TaskItem task) => added.Add(task);

    public void AddGroup(Group group) => addedGroups.Add(group);

    public void AddMilestone(Milestone milestone) => addedMilestones.Add(milestone);

    public void AddNote(TaskNote note) => addedNotes.Add(note);

    public void Remove(TaskItem task) => removed.Add(task);

    // Staged until the save, like the real one: the rows that name the task go with it.
    public Task RemoveDependenciesOfAsync(int id, CancellationToken ct = default)
    {
        removedDependenciesOf.Add(id);
        return Task.CompletedTask;
    }

    public void AddCompletion(TaskCompletion completion) => addedCompletions.Add(completion);

    public Task<CompletionPage> ListCompletionsAsync(int taskId, int limit, int offset, CancellationToken ct = default)
    {
        var mine = completions.Where(c => c.TaskId == taskId).OrderByDescending(c => c.CompletedAt).ThenByDescending(c => c.Id).ToList();
        return Task.FromResult(new CompletionPage(mine.Skip(offset).Take(limit).ToList(), mine.Count));
    }

    public Task<DateTime?> GetEarliestCompletionAsync(int taskId, CancellationToken ct = default) =>
        Task.FromResult(completions.Where(c => c.TaskId == taskId).Select(c => (DateTime?)c.CompletedAt).Min());

    public void MarkChanged(TaskItem task)
    {
    }

    public Task SaveChangesAsync(CancellationToken ct = default)
    {
        // Real ids for the new rows, and every staged reference to a temporary (negative) id changed to the real one.
        var groupIds = new Dictionary<int, int>();
        foreach (var group in addedGroups)
        {
            var id = Math.Max(GroupIds.DefaultIfEmpty(0).Max(), Groups.Select(g => g.Id).DefaultIfEmpty(0).Max()) + 1;
            if (group.Id < 0) groupIds[group.Id] = id;
            group.Id = id;
            Groups.Add(group);
            GroupIds.Add(id);
        }
        foreach (var group in addedGroups)
            group.ParentId = Real(groupIds, group.ParentId);

        var milestoneIds = new Dictionary<int, int>();
        foreach (var milestone in addedMilestones)
        {
            var id = Math.Max(MilestoneIds.DefaultIfEmpty(0).Max(), Milestones.Select(m => m.Id).DefaultIfEmpty(0).Max()) + 1;
            if (milestone.Id < 0) milestoneIds[milestone.Id] = id;
            milestone.Id = id;
            milestone.GroupId = Real(groupIds, milestone.GroupId);
            Milestones.Add(milestone);
            MilestoneIds.Add(id);
        }

        var taskIds = new Dictionary<int, int>();
        foreach (var task in added.Where(t => t.Id < 0))
        {
            taskIds[task.Id] = nextId;
            task.Id = 0;
            Seed(task);
        }
        foreach (var task in added)
        {
            Seed(task);
            task.ParentId = Real(taskIds, task.ParentId);
            task.LinkedTaskId = Real(taskIds, task.LinkedTaskId);
            task.MilestoneId = Real(milestoneIds, task.MilestoneId);
            foreach (var row in task.Dependencies)
            {
                row.TaskId = task.Id;
                row.BlockedById = Real(taskIds, row.BlockedById)!.Value;
            }
            foreach (var row in task.Memberships)
            {
                row.TaskId = task.Id;
                row.GroupId = Real(groupIds, row.GroupId)!.Value;
            }
        }
        foreach (var completion in addedCompletions)
            completion.TaskId = Real(taskIds, completion.TaskId)!.Value;
        foreach (var note in addedNotes)
        {
            note.TaskId = Real(taskIds, note.TaskId)!.Value;
            note.Id = notes.Count + 1;
            notes.Add(note);
        }
        foreach (var id in removedDependenciesOf)
            foreach (var task in stored.Values)
                task.Dependencies.RemoveAll(d => d.TaskId == id || d.BlockedById == id);
        removedDependenciesOf.Clear();
        foreach (var task in removed) stored.Remove(task.Id);
        foreach (var completion in addedCompletions)
        {
            completion.Id = nextCompletionId++;
            completions.Add(completion);
        }
        added.Clear();
        removed.Clear();
        addedCompletions.Clear();
        addedGroups.Clear();
        addedMilestones.Clear();
        addedNotes.Clear();
        Saves++;
        return Task.CompletedTask;
    }

    private static int? Real(Dictionary<int, int> ids, int? id) => id is { } value && ids.TryGetValue(value, out var real) ? real : id;
}
