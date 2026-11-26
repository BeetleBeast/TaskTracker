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

            return await query
                .OrderBy(g => g.Name)
                .ThenBy(g => g.Id)
                .Select(g => new GroupWithCount(g, db.TaskGroups.Count(m => m.GroupId == g.Id)))
                .ToListAsync(ct);
        }

        public Task<Group?> GetAsync(int id, CancellationToken ct = default) =>
            db.Groups.AsNoTracking().FirstOrDefaultAsync(g => g.Id == id, ct);

        public Task<Group?> GetForUpdateAsync(int id, CancellationToken ct = default) =>
            db.Groups.FirstOrDefaultAsync(g => g.Id == id, ct);

        public Task<int> CountTasksAsync(int id, CancellationToken ct = default) =>
            db.TaskGroups.CountAsync(m => m.GroupId == id, ct);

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

        public Task SaveChangesAsync(CancellationToken ct = default) => db.SaveChangesAsync(ct);
    }
}
