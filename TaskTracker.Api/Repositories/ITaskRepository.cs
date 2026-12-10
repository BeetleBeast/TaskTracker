using TaskTracker.Api.Model;

namespace TaskTracker.Api.Repositories
{
    /// <summary>
    /// Optional filters for listing tasks. Filters that are set combine with AND.
    /// Every tag and every group given must match; a group matches its own tasks, those of all its subgroups, and the subtasks (at any depth) of all of those.
    /// Date ranges (due, scheduled, follow-up) are whole days, inclusive. <c>RemindFrom</c>/<c>RemindTo</c> match a task with any
    /// reminder time (its date minus the reminder's minutes) in that range of wall-clock times, both ends inclusive, and an open
    /// end is open; Done and Cancelled tasks never match. <c>Assignee</c> is an exact match ignoring case (blank: no filter).
    /// <c>OverdueAt</c> is "now": when set, only tasks due before it that are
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
        int? MilestoneId = null,
        bool? Blocked = null,
        DateTime? RemindFrom = null,
        DateTime? RemindTo = null,
        string? Assignee = null);

    /// <summary>One page of tasks plus how many tasks match the filter in all.</summary>
    public sealed record TaskPage(List<TaskItem> Items, int Total);

    /// <summary>A tag (lower-cased) and how many tasks carry it.</summary>
    public sealed record TagCount(string Tag, int Count);

    /// <summary>A task's id and manual rank: all the order of its siblings needs.</summary>
    public sealed record TaskRank(int Id, long Rank);

    /// <summary>One page of a task's completion log plus how many entries it has in all.</summary>
    public sealed record CompletionPage(List<TaskCompletion> Items, int Total);

    /// <summary>
    /// What a task's response needs from other rows: what it is blocked by and what it blocks
    /// (<see cref="BlockedBy"/> and <see cref="Blocking"/> are ids, lowest first, and <see cref="OpenBlockers"/>
    /// are those of the blockers that are still open, neither Done nor Cancelled), and how many direct subtasks
    /// it has that are not Cancelled, and how many of those are Done.
    /// </summary>
    public sealed record TaskDependencyView(
        IReadOnlyList<int> BlockedBy, IReadOnlyList<int> OpenBlockers, IReadOnlyList<int> Blocking)
    {
        public static readonly TaskDependencyView None = new([], [], []);

        public int SubtaskCount { get; init; }

        public int SubtasksDone { get; init; }

        /// <summary>Whether at least one blocker is still open.</summary>
        public bool Blocked => OpenBlockers.Count > 0;
    }

    /// <summary>Just enough of a task to walk up the parent chain without loading it all.</summary>
    public sealed record ParentLink(int? ParentId, StatusType Status);

    /// <summary>A group's id, parent and name: enough to find a group by name or path.</summary>
    public sealed record GroupName(int Id, int? ParentId, string Name);

    /// <summary>A milestone's id, group and name: enough to find a milestone by name.</summary>
    public sealed record MilestoneName(int Id, int? GroupId, string Name);

    /// <summary>
    /// A task that finishes a milestone not yet Reached: the milestone, and its other open tasks (what the task waits on).
    /// </summary>
    public sealed record FinishHold(int MilestoneId, string MilestoneName, IReadOnlyList<int> OpenSiblings);

    /// <summary>
    /// A task and its subtasks as read for copying (see <see cref="ITaskRepository.GetTreeToCopyAsync"/>): untracked,
    /// the root first and every task after the task it is under, each with its group memberships and blocked-by rows
    /// loaded. <see cref="TooMany"/> means the tree is bigger than the limit asked for, and then <see cref="Tasks"/> is empty.
    /// <see cref="DroppedBlockers"/> are the ids of the blockers of the copied tasks that are below the root, at any depth,
    /// without being copied (a dropped Cancelled subtree, or every subtask when the subtasks are not copied): a copy must
    /// not keep them as blockers, since they stay open in the template.
    /// </summary>
    public sealed record TaskTree(List<TaskItem> Tasks, bool TooMany, HashSet<int> DroppedBlockers);

    /// <summary>
    /// Storage for <see cref="TaskItem"/>s. Add and Remove only stage a change; nothing is
    /// written until <see cref="SaveChangesAsync"/>, so several changes can be saved together.
    /// <para>
    /// A new task, group or milestone staged with a negative id has a temporary id: rows staged in the same
    /// save may point at it by that id (a subtask's ParentId, a blocked-by row, a note, a completion-log entry,
    /// a membership, a task's MilestoneId, a group's ParentId), and the save gives it its real id and fixes
    /// those references, so a whole tree of new rows goes in one save.
    /// </para>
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

        /// <summary>The task created with this Idempotency-Key, read like <see cref="GetAsync"/>; null if none.</summary>
        Task<TaskItem?> GetByClientKeyAsync(Guid clientKey, CancellationToken ct = default);

        /// <summary>
        /// The task with this id, or null. Tracked, so changes are saved by <see cref="SaveChangesAsync"/>.
        /// Pass <paramref name="withGroups"/> when the task's group memberships will be read or changed, and
        /// <paramref name="withBlockers"/> when its blocked-by list will be (anything that applies an update request).
        /// </summary>
        Task<TaskItem?> GetForUpdateAsync(int id, bool withGroups = false, bool withBlockers = false, CancellationToken ct = default);

        /// <summary>
        /// The tracked tasks with these ids (the ones that exist, in no particular order), in one query.
        /// <paramref name="withGroups"/> and <paramref name="withBlockers"/> are as for <see cref="GetForUpdateAsync"/>.
        /// </summary>
        Task<List<TaskItem>> GetManyForUpdateAsync(IReadOnlyCollection<int> ids, bool withGroups = false, bool withBlockers = false, CancellationToken ct = default);

        /// <summary>Tracked direct children of any of the given tasks.</summary>
        Task<List<TaskItem>> GetChildrenForUpdateAsync(IReadOnlyCollection<int> parentIds, CancellationToken ct = default);

        /// <summary>
        /// The task with this id and, when <paramref name="includeSubtasks"/>, its subtasks at every depth, for copying them:
        /// untracked, with group memberships and blocked-by rows loaded. Cancelled subtasks are left out with everything
        /// below them (a dropped step is not copied); the root is read whatever its status. Walks the tree a level at a time,
        /// so the queries are one per level plus a fixed number for the rest, never one per task, and stops reading as soon as
        /// the tree has more than <paramref name="maxTasks"/> tasks (<see cref="TaskTree.TooMany"/>). Also finds which blockers of the
        /// copied tasks are below the root without being copied (<see cref="TaskTree.DroppedBlockers"/>): their parent chains are
        /// followed up a step at a time, ids only, one query per step however many there are. Null when the task does not exist.
        /// </summary>
        Task<TaskTree?> GetTreeToCopyAsync(int rootId, bool includeSubtasks, int maxTasks, CancellationToken ct = default);

        /// <summary>The parent and status of a task, or null when the task does not exist.</summary>
        Task<ParentLink?> GetParentLinkAsync(int id, CancellationToken ct = default);

        Task<bool> ExistsAsync(int id, CancellationToken ct = default);

        Task<bool> HasSubtasksAsync(int id, CancellationToken ct = default);

        /// <summary>Whether any other task has this task as its linked task.</summary>
        Task<bool> HasLinkedTasksAsync(int id, CancellationToken ct = default);

        /// <summary>Ids of the direct subtasks that are still open (neither Done nor Cancelled), lowest first.</summary>
        Task<List<int>> GetOpenSubtaskIdsAsync(int id, CancellationToken ct = default);

        /// <summary>
        /// The ids of the direct subtasks that are still open (neither Done nor Cancelled), lowest first, of each of
        /// the given tasks, in one query. A task without open subtasks has no entry.
        /// </summary>
        Task<Dictionary<int, List<int>>> GetOpenSubtaskIdsByParentAsync(IReadOnlyCollection<int> parentIds, CancellationToken ct = default);

        /// <summary>Which of the given task ids exist.</summary>
        Task<List<int>> GetExistingTaskIdsAsync(IReadOnlyCollection<int> ids, CancellationToken ct = default);

        /// <summary>Which of the given task ids are open (neither Done nor Cancelled), lowest first.</summary>
        Task<List<int>> GetOpenTaskIdsAsync(IReadOnlyCollection<int> ids, CancellationToken ct = default);

        /// <summary>Ids of the tasks that block this one and are still open (neither Done nor Cancelled), lowest first.</summary>
        Task<List<int>> GetOpenBlockerIdsAsync(int id, CancellationToken ct = default);

        /// <summary>
        /// Every task that is blocked by this one, directly or through a chain of other blocked tasks. Making
        /// any of these a blocker of this task would close a loop. Walks the chain a level at a time (one
        /// query per level, served by the index on BlockedById) and remembers what it has seen, so it ends
        /// even if bad data holds a loop.
        /// </summary>
        Task<HashSet<int>> GetTasksBlockedByAsync(int id, CancellationToken ct = default);

        /// <summary>
        /// What each of the given tasks is blocked by and blocks, in a fixed number of queries however many
        /// tasks are asked about. A task with neither has no entry.
        /// </summary>
        Task<Dictionary<int, TaskDependencyView>> GetDependencyViewsAsync(IReadOnlyCollection<int> taskIds, CancellationToken ct = default);

        /// <summary>The milestone this task finishes, Reached or not, or null. Tracked, so changing it is saved with the task.</summary>
        Task<Milestone?> GetMilestoneFinishedByForUpdateAsync(int taskId, CancellationToken ct = default);

        /// <summary>The milestone with this id, or null. Not tracked.</summary>
        Task<Milestone?> GetMilestoneAsync(int id, CancellationToken ct = default);

        /// <summary>Tracked open tasks (neither Done nor Cancelled) of the milestone, other than <paramref name="exceptTaskId"/>, lowest id first.</summary>
        Task<List<TaskItem>> GetOpenMilestoneTasksForUpdateAsync(int milestoneId, int exceptTaskId, CancellationToken ct = default);

        /// <summary>For each of the given tasks that finishes a milestone not yet Reached, that hold, in a fixed number of queries.</summary>
        Task<Dictionary<int, FinishHold>> GetFinishHoldsAsync(IReadOnlyCollection<int> taskIds, CancellationToken ct = default);

        /// <summary>Whether a milestone with this id exists.</summary>
        Task<bool> MilestoneExistsAsync(int id, CancellationToken ct = default);

        /// <summary>The target date (null when it has none) of each of the given milestones that exists, in one query. A milestone that does not exist has no entry.</summary>
        Task<Dictionary<int, DateTime?>> GetMilestoneTargetDatesAsync(IReadOnlyCollection<int> ids, CancellationToken ct = default);

        /// <summary>Which of the given group ids exist.</summary>
        Task<List<int>> GetExistingGroupIdsAsync(IReadOnlyCollection<int> groupIds, CancellationToken ct = default);

        /// <summary>Every group's id, parent and name, in one query (for finding groups by name).</summary>
        Task<List<GroupName>> GetGroupNamesAsync(CancellationToken ct = default);

        /// <summary>Every milestone's id, group and name, in one query (for finding milestones by name).</summary>
        Task<List<MilestoneName>> GetMilestoneNamesAsync(CancellationToken ct = default);

        /// <summary>The rank for a task that goes last among the tasks with this parent (null: the top-level tasks).</summary>
        Task<long> NextRankAsync(int? parentId, CancellationToken ct = default);

        /// <summary>The ids and ranks of the tasks with this parent (null: the top-level tasks), in order: by rank, then id. Not tracked.</summary>
        Task<List<TaskRank>> GetSiblingRanksAsync(int? parentId, CancellationToken ct = default);

        /// <summary>The tracked tasks with this parent (null: the top-level tasks), in order: by rank, then id.</summary>
        Task<List<TaskItem>> GetSiblingsForUpdateAsync(int? parentId, CancellationToken ct = default);

        /// <summary>Stages a new task. A negative <see cref="TaskItem.Id"/> is a temporary id (see above).</summary>
        void Add(TaskItem task);

        /// <summary>Stages a new group (an import creating a missing one). A negative id is a temporary id.</summary>
        void AddGroup(Group group);

        /// <summary>Stages a new milestone (an import creating a missing one). A negative id is a temporary id.</summary>
        void AddMilestone(Milestone milestone);

        /// <summary>Stages a note, saved with the next <see cref="SaveChangesAsync"/>.</summary>
        void AddNote(TaskNote note);

        void Remove(TaskItem task);

        /// <summary>
        /// Stages the removal of every blocked-by row that names this task, in both directions (it blocks
        /// others, others block it), to be saved together with <see cref="Remove"/>.
        /// </summary>
        Task RemoveDependenciesOfAsync(int id, CancellationToken ct = default);

        /// <summary>Stages an entry for the completion log, saved with the next <see cref="SaveChangesAsync"/>.</summary>
        void AddCompletion(TaskCompletion completion);

        /// <summary>A page of the task's completion log, newest first (ties by id, newest first). Not tracked.</summary>
        Task<CompletionPage> ListCompletionsAsync(int taskId, int limit, int offset, CancellationToken ct = default);

        /// <summary>The time of the oldest entry in the task's completion log (a completion or a skip), or null when it has none. One query.</summary>
        Task<DateTime?> GetEarliestCompletionAsync(int taskId, CancellationToken ct = default);

        /// <summary>
        /// Makes the next save write the task's own row even if none of its columns changed (e.g. only
        /// its group memberships did), so its version moves on and the save checks the version it read.
        /// </summary>
        void MarkChanged(TaskItem task);

        Task SaveChangesAsync(CancellationToken ct = default);
    }
}
