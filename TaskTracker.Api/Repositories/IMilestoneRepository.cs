using TaskTracker.Api.Model;
using TaskTracker.Api.Service;

namespace TaskTracker.Api.Repositories
{
    /// <summary>
    /// Storage for <see cref="Milestone"/>s. Add and Remove only stage a change; nothing is
    /// written until <see cref="SaveChangesAsync"/>, so several changes (a milestone, the tasks
    /// moved off it and their notes) can be saved together.
    /// </summary>
    public interface IMilestoneRepository
    {
        /// <summary>
        /// Milestones sorted by target date (none last), then id. <paramref name="groupId"/> keeps one group's
        /// milestones, and <paramref name="statuses"/> (any when null or empty) only those with one of them. Not tracked.
        /// </summary>
        Task<List<Milestone>> ListAsync(int? groupId, MilestoneStatus[]? statuses, CancellationToken ct = default);

        /// <summary>The milestone with this id, or null. Not tracked: use for read-only work.</summary>
        Task<Milestone?> GetAsync(int id, CancellationToken ct = default);

        /// <summary>The milestone with this id, or null. Tracked, so changes are saved by <see cref="SaveChangesAsync"/>.</summary>
        Task<Milestone?> GetForUpdateAsync(int id, CancellationToken ct = default);

        Task<bool> ExistsAsync(int id, CancellationToken ct = default);

        Task<bool> GroupExistsAsync(int groupId, CancellationToken ct = default);

        /// <summary>
        /// Whether a milestone in <paramref name="groupId"/> (null = no group), other than <paramref name="exceptId"/>,
        /// already has this name, ignoring upper/lower case.
        /// </summary>
        Task<bool> NameTakenAsync(int? groupId, string name, int? exceptId, CancellationToken ct = default);


        /// <summary>The task with this id, or null. Not tracked.</summary>
        Task<TaskItem?> GetTaskAsync(int id, CancellationToken ct = default);

        /// <summary>Every task pointing at one of the milestones, as far as <see cref="MilestoneStats"/> needs it.</summary>
        Task<List<MilestoneTaskRow>> GetTaskRowsAsync(IReadOnlyCollection<int> milestoneIds, CancellationToken ct = default);

        /// <summary>Whether any task points at the milestone.</summary>
        Task<bool> HasTasksAsync(int id, CancellationToken ct = default);

        /// <summary>Tracked tasks that point at the milestone and are open (neither Done nor Cancelled), lowest id first.</summary>
        Task<List<TaskItem>> GetOpenTasksForUpdateAsync(int id, CancellationToken ct = default);

        /// <summary>
        /// The next milestone after <paramref name="exceptId"/>: in <paramref name="groupId"/> (null = no group),
        /// not Reached, earliest target date (none last), then lowest id. With <paramref name="notBefore"/> (the
        /// reached milestone's own target date), milestones dated before it don't count, so an old forgotten
        /// one never takes the work; undated ones still do. Null when there is none. Not tracked.
        /// </summary>
        Task<Milestone?> FindNextAsync(int? groupId, int exceptId, DateTime? notBefore, CancellationToken ct = default);

        void Add(Milestone milestone);

        void Remove(Milestone milestone);

        /// <summary>Stages a note on a task, saved with the next <see cref="SaveChangesAsync"/>.</summary>
        void AddNote(TaskNote note);

        /// <summary>
        /// Makes the next save write the milestone's own row even if none of its columns changed, so its
        /// version moves on and the save checks the version it read.
        /// </summary>
        void MarkChanged(Milestone milestone);

        Task SaveChangesAsync(CancellationToken ct = default);
    }
}
