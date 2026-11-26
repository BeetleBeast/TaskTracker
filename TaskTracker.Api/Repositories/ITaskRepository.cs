using TaskTracker.Api.Model;

namespace TaskTracker.Api.Repositories
{
    /// <summary>Optional filters for listing tasks. Filters that are set combine with AND.</summary>
    public sealed record TaskFilter(
        StatusType[]? Statuses = null,
        string? Tag = null,
        int? ParentId = null,
        bool TopLevelOnly = false,
        DateOnly? DueFrom = null,
        DateOnly? DueTo = null,
        string? Search = null,
        int Limit = 100,
        int Offset = 0);

    /// <summary>Just enough of a task to walk up the parent chain without loading it all.</summary>
    public sealed record ParentLink(int? ParentId);

    /// <summary>
    /// Storage for <see cref="TaskItem"/>s. Add and Remove only stage a change; nothing is
    /// written until <see cref="SaveChangesAsync"/>, so several changes can be saved together.
    /// </summary>
    public interface ITaskRepository
    {
        /// <summary>Filtered page of tasks, soonest due first, undated last. Not tracked.</summary>
        Task<List<TaskItem>> ListAsync(TaskFilter filter, CancellationToken ct = default);

        /// <summary>The task with this id, or null. Not tracked: use for read-only work.</summary>
        Task<TaskItem?> GetAsync(int id, CancellationToken ct = default);

        /// <summary>The task with this id, or null. Tracked, so changes are saved by <see cref="SaveChangesAsync"/>.</summary>
        Task<TaskItem?> GetForUpdateAsync(int id, CancellationToken ct = default);

        /// <summary>Tracked direct children of any of the given tasks.</summary>
        Task<List<TaskItem>> GetChildrenForUpdateAsync(IReadOnlyCollection<int> parentIds, CancellationToken ct = default);

        /// <summary>The parent of a task, or null when the task does not exist.</summary>
        Task<ParentLink?> GetParentLinkAsync(int id, CancellationToken ct = default);

        Task<bool> HasSubtasksAsync(int id, CancellationToken ct = default);

        void Add(TaskItem task);

        void Remove(TaskItem task);

        Task SaveChangesAsync(CancellationToken ct = default);
    }
}
