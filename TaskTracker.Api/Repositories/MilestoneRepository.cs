using Microsoft.EntityFrameworkCore;
using TaskTracker.Api.Data;
using TaskTracker.Api.Infrastructure;
using TaskTracker.Api.Model;
using TaskTracker.Api.Service;

namespace TaskTracker.Api.Repositories
{
    public class MilestoneRepository(TaskDbContext db, ICurrentUser? currentUser = null) : IMilestoneRepository
    {
        public Task<List<Milestone>> ListAsync(int? groupId, MilestoneStatus[]? statuses, CancellationToken ct = default)
        {
            IQueryable<Milestone> query = db.Milestones.AsNoTracking();

            if (groupId is { } group)
                query = query.Where(m => m.GroupId == group);

            if (statuses is { Length: > 0 })
                query = query.Where(m => statuses.Contains(m.Status));

            return Sorted(query).ToListAsync(ct);
        }

        // Soonest target first, milestones without a date last, ties by id. "TargetDate IS NULL" as its
        // own first sort key puts the undated ones after every dated one.
        private static IOrderedQueryable<Milestone> Sorted(IQueryable<Milestone> query) =>
            query.OrderBy(m => m.TargetDate == null).ThenBy(m => m.TargetDate).ThenBy(m => m.Id);

        public Task<Milestone?> GetAsync(int id, CancellationToken ct = default) =>
            db.Milestones.AsNoTracking().FirstOrDefaultAsync(m => m.Id == id, ct);

        public Task<Milestone?> GetForUpdateAsync(int id, CancellationToken ct = default) =>
            db.Milestones.FirstOrDefaultAsync(m => m.Id == id, ct);

        public Task<bool> ExistsAsync(int id, CancellationToken ct = default) =>
            db.Milestones.AnyAsync(m => m.Id == id, ct);

        public Task<bool> GroupExistsAsync(int groupId, CancellationToken ct = default) =>
            db.Groups.AnyAsync(g => g.Id == groupId, ct);

        public Task<bool> NameTakenAsync(int? groupId, string name, int? exceptId, CancellationToken ct = default)
        {
            // SQL Server compares text ignoring case by default (and the unique index agrees), but
            // lower-casing both sides keeps this check from depending on the database collation.
            var lowered = name.ToLower();
            return db.Milestones.AnyAsync(
                m => m.GroupId == groupId && m.Id != exceptId && m.Name.ToLower() == lowered, ct);
        }


        public Task<TaskItem?> GetTaskAsync(int id, CancellationToken ct = default) =>
            db.Tasks.AsNoTracking().FirstOrDefaultAsync(t => t.Id == id, ct);

        public Task<List<MilestoneTaskRow>> GetTaskRowsAsync(IReadOnlyCollection<int> milestoneIds, CancellationToken ct = default)
        {
            var ids = milestoneIds.ToArray();
            return db.Tasks.AsNoTracking()
                .Where(t => t.MilestoneId != null && ids.Contains(t.MilestoneId.Value))
                .Select(t => new MilestoneTaskRow(t.MilestoneId!.Value, t.Id, t.Status, t.History.CompletedAt, t.MilestoneSetAt, t.Title))
                .ToListAsync(ct);
        }

        public Task<bool> HasTasksAsync(int id, CancellationToken ct = default) =>
            db.Tasks.AnyAsync(t => t.MilestoneId == id, ct);

        public Task<List<TaskItem>> GetOpenTasksForUpdateAsync(int id, CancellationToken ct = default) =>
            db.Tasks
                .Where(t => t.MilestoneId == id && t.Status != StatusType.Done && t.Status != StatusType.Cancelled)
                .OrderBy(t => t.Id)
                .ToListAsync(ct);

        public Task<Milestone?> FindNextAsync(int? groupId, int exceptId, DateTime? notBefore, CancellationToken ct = default) =>
            Sorted(db.Milestones.AsNoTracking()
                    .Where(m => m.GroupId == groupId && m.Id != exceptId && m.Status != MilestoneStatus.Reached)
                    .Where(m => notBefore == null || m.TargetDate == null || m.TargetDate >= notBefore))
                .FirstOrDefaultAsync(ct);

        public void Add(Milestone milestone)
        {
            milestone.OwnerId = (currentUser ?? NoCurrentUser.Instance).Id;
            db.Milestones.Add(milestone);
        }

        public void Remove(Milestone milestone) => db.Milestones.Remove(milestone);

        public void AddNote(TaskNote note) => db.Notes.Add(note);

        // Name is always sent, so the UPDATE runs and its row version check applies.
        public void MarkChanged(Milestone milestone) => db.Entry(milestone).Property(m => m.Name).IsModified = true;

        public Task SaveChangesAsync(CancellationToken ct = default) => db.SaveChangesAsync(ct);
    }
}
