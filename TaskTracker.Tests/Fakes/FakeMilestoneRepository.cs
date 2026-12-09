using TaskTracker.Api.Model;
using TaskTracker.Api.Repositories;
using TaskTracker.Api.Service;

namespace TaskTracker.Tests.Fakes;

/// <summary>
/// In-memory <see cref="IMilestoneRepository"/> for unit tests. Milestones and tasks are kept by
/// reference, so a "tracked" row is simply the stored object. Add, Remove and AddNote are staged until
/// <see cref="SaveChangesAsync"/>, like the real one, and <see cref="Saves"/> counts the saves.
/// </summary>
public sealed class FakeMilestoneRepository : IMilestoneRepository
{
    private readonly Dictionary<int, Milestone> stored = [];
    private readonly List<Milestone> added = [];
    private readonly List<Milestone> removed = [];
    private readonly List<TaskNote> notes = [];
    private readonly List<TaskNote> addedNotes = [];
    private int nextId = 1;
    private int nextTaskId = 1;
    private int nextNoteId = 1;

    /// <summary>Ids of the groups that exist, for <see cref="GroupExistsAsync"/>.</summary>
    public HashSet<int> GroupIds { get; } = [];

    /// <summary>The tasks, which only matter for the milestone they point at and their status.</summary>
    public List<TaskItem> Tasks { get; } = [];

    public int Saves { get; private set; }

    public IReadOnlyCollection<Milestone> All => stored.Values;

    /// <summary>The saved notes, in the order they were saved.</summary>
    public IReadOnlyList<TaskNote> Notes => notes;

    public Milestone Seed(string name, int? groupId = null, MilestoneStatus status = MilestoneStatus.Planned, DateTime? target = null)
    {
        var milestone = new Milestone { Id = nextId++, Name = name, GroupId = groupId, Status = status, TargetDate = target };
        if (status == MilestoneStatus.Reached) milestone.ReachedAt = new DateTime(2026, 1, 1);
        stored[milestone.Id] = milestone;
        return milestone;
    }

    public TaskItem SeedTask(int milestoneId, StatusType status = StatusType.ToDo)
    {
        var task = new TaskItem { Id = nextTaskId++, Title = $"task {nextTaskId}", Status = status, MilestoneId = milestoneId };
        Tasks.Add(task);
        return task;
    }

    public Task<List<Milestone>> ListAsync(int? groupId, MilestoneStatus[]? statuses, CancellationToken ct = default) =>
        throw new NotSupportedException("Listing is covered by the API tests.");

    public Task<Milestone?> GetAsync(int id, CancellationToken ct = default) =>
        Task.FromResult(stored.GetValueOrDefault(id));

    public Task<Milestone?> GetForUpdateAsync(int id, CancellationToken ct = default) =>
        Task.FromResult(stored.GetValueOrDefault(id));

    public Task<TaskItem?> GetTaskAsync(int id, CancellationToken ct = default) =>
        Task.FromResult(Tasks.FirstOrDefault(t => t.Id == id));

    public Task<List<MilestoneTaskRow>> GetTaskRowsAsync(IReadOnlyCollection<int> milestoneIds, CancellationToken ct = default) =>
        Task.FromResult(Tasks
            .Where(t => t.MilestoneId is { } m && milestoneIds.Contains(m))
            .Select(t => new MilestoneTaskRow(t.MilestoneId!.Value, t.Id, t.Status, t.History.CompletedAt, t.MilestoneSetAt, t.Title))
            .ToList());

    public Task<bool> ExistsAsync(int id, CancellationToken ct = default) =>
        Task.FromResult(stored.ContainsKey(id));

    public Task<bool> GroupExistsAsync(int groupId, CancellationToken ct = default) =>
        Task.FromResult(GroupIds.Contains(groupId));

    public Task<bool> NameTakenAsync(int? groupId, string name, int? exceptId, CancellationToken ct = default) =>
        Task.FromResult(stored.Values.Any(m =>
            m.GroupId == groupId && m.Id != exceptId && string.Equals(m.Name, name, StringComparison.OrdinalIgnoreCase)));


    public Task<bool> HasTasksAsync(int id, CancellationToken ct = default) =>
        Task.FromResult(Tasks.Any(t => t.MilestoneId == id));

    public Task<List<TaskItem>> GetOpenTasksForUpdateAsync(int id, CancellationToken ct = default) =>
        Task.FromResult(Tasks
            .Where(t => t.MilestoneId == id && t.Status is not (StatusType.Done or StatusType.Cancelled))
            .OrderBy(t => t.Id)
            .ToList());

    public Task<Milestone?> FindNextAsync(int? groupId, int exceptId, DateTime? notBefore, CancellationToken ct = default) =>
        Task.FromResult(stored.Values
            .Where(m => m.GroupId == groupId && m.Id != exceptId && m.Status != MilestoneStatus.Reached)
            .Where(m => notBefore == null || m.TargetDate == null || m.TargetDate >= notBefore)
            .OrderBy(m => m.TargetDate == null).ThenBy(m => m.TargetDate).ThenBy(m => m.Id)
            .FirstOrDefault());

    public void Add(Milestone milestone) => added.Add(milestone);

    public void Remove(Milestone milestone) => removed.Add(milestone);

    public void AddNote(TaskNote note) => addedNotes.Add(note);

    public void MarkChanged(Milestone milestone)
    {
    }

    public Task SaveChangesAsync(CancellationToken ct = default)
    {
        foreach (var milestone in added)
        {
            milestone.Id = nextId++;
            stored[milestone.Id] = milestone;
        }
        foreach (var milestone in removed) stored.Remove(milestone.Id);
        foreach (var note in addedNotes)
        {
            note.Id = nextNoteId++;
            notes.Add(note);
        }
        added.Clear();
        removed.Clear();
        addedNotes.Clear();
        Saves++;
        return Task.CompletedTask;
    }
}
