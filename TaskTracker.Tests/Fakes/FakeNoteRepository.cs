using TaskTracker.Api.Model;
using TaskTracker.Api.Repositories;

namespace TaskTracker.Tests.Fakes;

/// <summary>
/// In-memory <see cref="INoteRepository"/> for unit tests. Tasks are just a set of ids. Add is
/// staged until <see cref="SaveChangesAsync"/>, and <see cref="Saves"/> counts the saves.
/// </summary>
public sealed class FakeNoteRepository : INoteRepository
{
    private readonly List<TaskNote> stored = [];
    private readonly List<TaskNote> added = [];
    private int nextId = 1;

    public HashSet<int> TaskIds { get; } = [];

    public int Saves { get; private set; }

    public IReadOnlyList<TaskNote> All => stored;

    public Task<bool> TaskExistsAsync(int taskId, CancellationToken ct = default) =>
        Task.FromResult(TaskIds.Contains(taskId));

    public Task<NotePage> ListAsync(int taskId, int limit, int offset, CancellationToken ct = default)
    {
        var mine = stored.Where(n => n.TaskId == taskId).OrderBy(n => n.CreatedAt).ThenBy(n => n.Id).ToList();
        return Task.FromResult(new NotePage(mine.Skip(offset).Take(limit).ToList(), mine.Count));
    }

    public Task<TaskNote?> GetAsync(int taskId, int noteId, CancellationToken ct = default) =>
        Task.FromResult(stored.FirstOrDefault(n => n.TaskId == taskId && n.Id == noteId));

    public void Add(TaskNote note) => added.Add(note);

    public Task SaveChangesAsync(CancellationToken ct = default)
    {
        foreach (var note in added)
        {
            note.Id = nextId++;
            stored.Add(note);
        }
        added.Clear();
        Saves++;
        return Task.CompletedTask;
    }
}
