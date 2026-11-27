using TaskTracker.Api.Model;

namespace TaskTracker.Api.Repositories
{
    /// <summary>A group plus how many tasks are in it (directly, and including its subgroups).</summary>
    public sealed record GroupWithCount(Group Group, GroupTaskCount Counts);

    /// <summary>Just enough of a group to walk up the parent chain without loading it all.</summary>
    public sealed record GroupParentLink(int? ParentId);

    /// <summary>
    /// Storage for <see cref="Group"/>s. Add and Remove only stage a change; nothing is
    /// written until <see cref="SaveChangesAsync"/>, so several changes can be saved together.
    /// </summary>
    public interface IGroupRepository
    {
        /// <summary>
        /// Every group, ordered by name (then id), with its task counts (two queries in all, however many groups there are). <paramref name="archived"/>
        /// keeps only archived (true) or only active (false) groups; null keeps both. Not tracked.
        /// </summary>
        Task<List<GroupWithCount>> ListAsync(bool? archived, CancellationToken ct = default);

        /// <summary>The group with this id, or null. Not tracked: use for read-only work.</summary>
        Task<Group?> GetAsync(int id, CancellationToken ct = default);

        /// <summary>The group with this id, or null. Tracked, so changes are saved by <see cref="SaveChangesAsync"/>.</summary>
        Task<Group?> GetForUpdateAsync(int id, CancellationToken ct = default);

        /// <summary>How many tasks are directly in the group, and in it or any group below it, subtasks included (each task once).</summary>
        Task<GroupTaskCount> CountTasksAsync(int id, CancellationToken ct = default);

        Task<bool> ExistsAsync(int id, CancellationToken ct = default);

        Task<bool> HasSubgroupsAsync(int id, CancellationToken ct = default);

        /// <summary>Whether any task is directly in the group.</summary>
        Task<bool> HasTasksAsync(int id, CancellationToken ct = default);

        /// <summary>The parent of a group, or null when the group does not exist.</summary>
        Task<GroupParentLink?> GetParentLinkAsync(int id, CancellationToken ct = default);

        /// <summary>
        /// Whether a group directly under <paramref name="parentId"/> (null = top level), other than
        /// <paramref name="exceptId"/>, already has this name, ignoring upper/lower case.
        /// </summary>
        Task<bool> NameTakenAsync(int? parentId, string name, int? exceptId, CancellationToken ct = default);

        void Add(Group group);

        void Remove(Group group);

        /// <summary>
        /// Makes the next save write the group's own row even if none of its columns changed, so its
        /// version moves on and the save checks the version it read.
        /// </summary>
        void MarkChanged(Group group);

        Task SaveChangesAsync(CancellationToken ct = default);
    }
}
