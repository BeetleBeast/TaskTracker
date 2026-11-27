using TaskTracker.Api.Model;

namespace TaskTracker.Api.Repositories
{
    /// <summary>
    /// Optional filters for listing tasks. Filters that are set combine with AND.
    /// Every tag and every group given must match; a group matches its own tasks, those of all its subgroups, and the subtasks (at any depth) of all of those.
    /// Date ranges (due, scheduled, follow-up) are whole days, inclusive. <c>OverdueAt</c> is "now": when set, only tasks due before it that are
    /// not Done or Cancelled are returned (the caller supplies it so the repository needs no clock).
    /// The default sort (DueDate, Asc) is soonest due first with undated tasks last. Whatever the sort, tasks that lack
    /// the sorted field (no due date, no scheduled date, no priority) come last in either direction, and ties are
    /// broken by Id in the same direction as the sort, so paging is stable.
    /// </summary>
    public sealed record TaskFilter(
        StatusType[]? Statuses = null,
        string[]? Tags = null,
        int[]? GroupIds = null,
        int? ParentId = null,
        int? LinkedTaskId = null,
        bool TopLevelOnly = false,
        DateOnly? DueFrom = null,
        DateOnly? DueTo = null,
        string? Search = null,
        int Limit = 100,
        int Offset = 0,
        DateOnly? ScheduledFrom = null,
        DateOnly? ScheduledTo = null,
        int? MinPriority = null,
        int? MaxPriority = null,
        DateTime? OverdueAt = null,
        SearchScope SearchIn = SearchScope.TitleAndDescription,
        TaskSort Sort = TaskSort.DueDate,
        SortOrder Order = SortOrder.Asc,
        DateOnly? FollowUpFrom = null,
        DateOnly? FollowUpTo = null,
        int? MilestoneId = null);

    /// <summary>One page of tasks plus how many tasks match the filter in all.</summary>
    public sealed record TaskPage(List<TaskItem> Items, int Total);

    /// <summary>A tag (lower-cased) and how many tasks carry it.</summary>
    public sealed record TagCount(string Tag, int Count);

    /// <summary>One page of a task's completion log plus how many entries it has in all.</summary>
    public sealed record CompletionPage(List<TaskCompletion> Items, int Total);

    /// <summary>Just enough of a task to walk up the parent chain without loading it all.</summary>
    public sealed record ParentLink(int? ParentId, StatusType Status);

    /// <summary>
    /// Storage for <see cref="TaskItem"/>s. Add and Remove only stage a change; nothing is
    /// written until <see cref="SaveChangesAsync"/>, so several changes can be saved together.
    /// </summary>
    public interface ITaskRepository
    {
        /// <summary>Filtered, sorted page of tasks (soonest due first, undated last, unless the filter says otherwise), with their group memberships. Not tracked.</summary>
        Task<TaskPage> ListAsync(TaskFilter filter, CancellationToken ct = default);

        /// <summary>
        /// Every tag in use, lower-cased (tags are matched ignoring case), with the number of tasks that have it,
        /// most used first, then alphabetical. Only tasks with one of <paramref name="statuses"/> (any when empty) and
        /// in all of <paramref name="groupIds"/> (subgroups and subtasks included, like the task list) are counted.
        /// </summary>
        Task<List<TagCount>> ListTagCountsAsync(StatusType[]? statuses, int[]? groupIds, CancellationToken ct = default);

        /// <summary>The task with this id and its group memberships, or null. Not tracked: use for read-only work.</summary>
        Task<TaskItem?> GetAsync(int id, CancellationToken ct = default);

        /// <summary>
        /// The task with this id, or null. Tracked, so changes are saved by <see cref="SaveChangesAsync"/>.
        /// Pass <paramref name="withGroups"/> when the task's group memberships will be read or changed.
        /// </summary>
        Task<TaskItem?> GetForUpdateAsync(int id, bool withGroups = false, CancellationToken ct = default);

        /// <summary>Tracked direct children of any of the given tasks.</summary>
        Task<List<TaskItem>> GetChildrenForUpdateAsync(IReadOnlyCollection<int> parentIds, CancellationToken ct = default);

        /// <summary>The parent and status of a task, or null when the task does not exist.</summary>
        Task<ParentLink?> GetParentLinkAsync(int id, CancellationToken ct = default);

        Task<bool> ExistsAsync(int id, CancellationToken ct = default);

        Task<bool> HasSubtasksAsync(int id, CancellationToken ct = default);

        /// <summary>Whether any other task has this task as its linked task.</summary>
        Task<bool> HasLinkedTasksAsync(int id, CancellationToken ct = default);

        /// <summary>Ids of the direct subtasks that are still open (neither Done nor Cancelled), lowest first.</summary>
        Task<List<int>> GetOpenSubtaskIdsAsync(int id, CancellationToken ct = default);

        /// <summary>Whether a milestone with this id exists.</summary>
        Task<bool> MilestoneExistsAsync(int id, CancellationToken ct = default);

        /// <summary>Which of the given group ids exist.</summary>
        Task<List<int>> GetExistingGroupIdsAsync(IReadOnlyCollection<int> groupIds, CancellationToken ct = default);

        void Add(TaskItem task);

        void Remove(TaskItem task);

        /// <summary>Stages an entry for the completion log, saved with the next <see cref="SaveChangesAsync"/>.</summary>
        void AddCompletion(TaskCompletion completion);

        /// <summary>A page of the task's completion log, newest first (ties by id, newest first). Not tracked.</summary>
        Task<CompletionPage> ListCompletionsAsync(int taskId, int limit, int offset, CancellationToken ct = default);

        /// <summary>
        /// Makes the next save write the task's own row even if none of its columns changed (e.g. only
        /// its group memberships did), so its version moves on and the save checks the version it read.
        /// </summary>
        void MarkChanged(TaskItem task);

        Task SaveChangesAsync(CancellationToken ct = default);
    }
}
