using Microsoft.EntityFrameworkCore;
using TaskTracker.Api.Data;
using TaskTracker.Api.Model;

namespace TaskTracker.Api.Repositories
{
    public class GroupRepository(TaskDbContext db) : IGroupRepository
    {
        public async Task<List<GroupWithCount>> ListAsync(bool? archived, CancellationToken ct = default)
        {
            IQueryable<Group> query = db.Groups.AsNoTracking();

            if (archived is { } wanted)
                query = query.Where(g => g.Archived == wanted);

            var groups = await query
                .OrderBy(g => g.Name)
                .ThenBy(g => g.Id)
                .ToListAsync(ct);

            // Counts for every listed group at once: two queries in all, not one per group.
            var counts = await GroupTaskCounts.ForAsync(db, groups.Select(g => g.Id).ToList(), ct);

            return groups.Select(g => new GroupWithCount(g, counts[g.Id])).ToList();
        }

        public Task<Group?> GetAsync(int id, CancellationToken ct = default) =>
            db.Groups.AsNoTracking().FirstOrDefaultAsync(g => g.Id == id, ct);

        public Task<Group?> GetForUpdateAsync(int id, CancellationToken ct = default) =>
            db.Groups.FirstOrDefaultAsync(g => g.Id == id, ct);

        public async Task<GroupTaskCount> CountTasksAsync(int id, CancellationToken ct = default) =>
            (await GroupTaskCounts.ForAsync(db, [id], ct)).GetValueOrDefault(id);

        public Task<bool> ExistsAsync(int id, CancellationToken ct = default) =>
            db.Groups.AnyAsync(g => g.Id == id, ct);

        public Task<bool> HasSubgroupsAsync(int id, CancellationToken ct = default) =>
            db.Groups.AnyAsync(g => g.ParentId == id, ct);

        public Task<bool> HasTasksAsync(int id, CancellationToken ct = default) =>
            db.TaskGroups.AnyAsync(m => m.GroupId == id, ct);

        public Task<GroupParentLink?> GetParentLinkAsync(int id, CancellationToken ct = default) =>
            db.Groups.AsNoTracking()
                .Where(g => g.Id == id)
                .Select(g => new GroupParentLink(g.ParentId))
                .FirstOrDefaultAsync(ct);

        public Task<bool> NameTakenAsync(int? parentId, string name, int? exceptId, CancellationToken ct = default)
        {
            // SQL Server compares text ignoring case by default (and the unique index agrees), but
            // lower-casing both sides keeps this check from depending on the database collation.
            var lowered = name.ToLower();
            return db.Groups.AnyAsync(
                g => g.ParentId == parentId && g.Id != exceptId && g.Name.ToLower() == lowered, ct);
        }

        public void Add(Group group) => db.Groups.Add(group);

        public void Remove(Group group) => db.Groups.Remove(group);

        // Name is always sent, so the UPDATE runs and its row version check applies.
        public void MarkChanged(Group group) => db.Entry(group).Property(g => g.Name).IsModified = true;

        public Task SaveChangesAsync(CancellationToken ct = default) => db.SaveChangesAsync(ct);
    }
}
