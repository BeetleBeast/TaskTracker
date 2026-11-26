using Microsoft.EntityFrameworkCore;
using TaskTracker.Api.Data;
using TaskTracker.Api.Model;

namespace TaskTracker.Api.Repositories
{
    public class TaskRepository(TaskDbContext db) : ITaskRepository
    {
        public async Task<List<TaskItem>> ListAsync(TaskFilter filter, CancellationToken ct = default)
        {
            IQueryable<TaskItem> query = db.Tasks.AsNoTracking();

            if (filter.Statuses is { Length: > 0 } statuses)
                query = query.Where(t => statuses.Contains(t.Status));

            if (!string.IsNullOrWhiteSpace(filter.Tag))
            {
                var wanted = filter.Tag.Trim();
                query = query.Where(t => t.Tags.Contains(wanted));
            }

            if (filter.ParentId is { } parent)
                query = query.Where(t => t.ParentId == parent);

            if (filter.TopLevelOnly)
                query = query.Where(t => t.ParentId == null);

            // Dates are whole days, so DueTo includes everything due that day.
            if (filter.DueFrom is { } from)
            {
                var start = from.ToDateTime(TimeOnly.MinValue);
                query = query.Where(t => t.DueDate >= start);
            }

            if (filter.DueTo is { } to)
            {
                var end = to.AddDays(1).ToDateTime(TimeOnly.MinValue);
                query = query.Where(t => t.DueDate < end);
            }

            if (!string.IsNullOrWhiteSpace(filter.Search))
            {
                var text = filter.Search.Trim();
                query = query.Where(t => t.Title.Contains(text));
            }

            return await query
                .OrderBy(t => t.DueDate == null)
                .ThenBy(t => t.DueDate)
                .ThenBy(t => t.Id)
                .Skip(filter.Offset)
                .Take(filter.Limit)
                .ToListAsync(ct);
        }

        public Task<TaskItem?> GetAsync(int id, CancellationToken ct = default) =>
            db.Tasks.AsNoTracking().FirstOrDefaultAsync(t => t.Id == id, ct);

        public Task<TaskItem?> GetForUpdateAsync(int id, CancellationToken ct = default) =>
            db.Tasks.FirstOrDefaultAsync(t => t.Id == id, ct);

        public Task<List<TaskItem>> GetChildrenForUpdateAsync(IReadOnlyCollection<int> parentIds, CancellationToken ct = default) =>
            db.Tasks
                .Where(t => t.ParentId != null && parentIds.Contains(t.ParentId.Value))
                .ToListAsync(ct);

        public Task<ParentLink?> GetParentLinkAsync(int id, CancellationToken ct = default) =>
            db.Tasks.AsNoTracking()
                .Where(t => t.Id == id)
                .Select(t => new ParentLink(t.ParentId))
                .FirstOrDefaultAsync(ct);

        public Task<bool> HasSubtasksAsync(int id, CancellationToken ct = default) =>
            db.Tasks.AnyAsync(t => t.ParentId == id, ct);

        public void Add(TaskItem task) => db.Tasks.Add(task);

        public void Remove(TaskItem task) => db.Tasks.Remove(task);

        public Task SaveChangesAsync(CancellationToken ct = default) => db.SaveChangesAsync(ct);
    }
}
