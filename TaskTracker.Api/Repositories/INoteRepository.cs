using TaskTracker.Api.Model;

namespace TaskTracker.Api.Repositories
{
    /// <summary>One page of a task's notes plus how many it has in all.</summary>
    public sealed record NotePage(List<TaskNote> Items, int Total);

    /// <summary>
    /// Storage for <see cref="TaskNote"/>s. Notes are append-only, so there is no update or remove.
    /// Nothing is written until <see cref="SaveChangesAsync"/>.
    /// </summary>
    public interface INoteRepository
    {
        Task<bool> TaskExistsAsync(int taskId, CancellationToken ct = default);

        /// <summary>A page of the task's notes, oldest first (ties by id). Not tracked.</summary>
        Task<NotePage> ListAsync(int taskId, int limit, int offset, CancellationToken ct = default);

        /// <summary>The note, or null when this task has no note with that id. Not tracked.</summary>
        Task<TaskNote?> GetAsync(int taskId, int noteId, CancellationToken ct = default);

        void Add(TaskNote note);

        Task SaveChangesAsync(CancellationToken ct = default);
    }
}
