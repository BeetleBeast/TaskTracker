using Microsoft.EntityFrameworkCore;
using TaskTracker.Api.Data;
using TaskTracker.Api.Model;

namespace TaskTracker.Api.Repositories
{
    public interface ICalendarRepository
    {
        /// <summary>The feed, or null when it is switched off.</summary>
        Task<CalendarFeed?> GetFeedAsync(CancellationToken ct = default);

        /// <summary>Switches the feed on with this secret, in place of any earlier one.</summary>
        Task ReplaceFeedAsync(byte[] tokenHash, DateTime now, CancellationToken ct = default);

        Task DeleteFeedAsync(CancellationToken ct = default);

        /// <summary>The open tasks that have a due or a scheduled date, subtasks included.</summary>
        Task<List<TaskItem>> ListDatedOpenTasksAsync(CancellationToken ct = default);

        Task<TaskItem?> FindTaskAsync(int id, CancellationToken ct = default);
    }

    public class CalendarRepository(TaskDbContext db) : ICalendarRepository
    {
        public Task<CalendarFeed?> GetFeedAsync(CancellationToken ct = default) =>
            db.CalendarFeeds.AsNoTracking().SingleOrDefaultAsync(ct);

        public async Task ReplaceFeedAsync(byte[] tokenHash, DateTime now, CancellationToken ct = default)
        {
            if (await UpdateAsync(tokenHash, now, ct) > 0) return;

            db.CalendarFeeds.Add(new CalendarFeed { TokenHash = tokenHash, CreatedAt = now });
            try
            {
                await db.SaveChangesAsync(ct);
            }
            catch (DbUpdateException)
            {
                // Another request added the row in between: the later secret wins, like any replacement.
                db.ChangeTracker.Clear();
                if (await UpdateAsync(tokenHash, now, ct) == 0) throw;
            }
        }

        private Task<int> UpdateAsync(byte[] tokenHash, DateTime now, CancellationToken ct) =>
            db.CalendarFeeds.ExecuteUpdateAsync(
                set => set.SetProperty(f => f.TokenHash, tokenHash).SetProperty(f => f.CreatedAt, now), ct);

        public Task DeleteFeedAsync(CancellationToken ct = default) => db.CalendarFeeds.ExecuteDeleteAsync(ct);

        public Task<List<TaskItem>> ListDatedOpenTasksAsync(CancellationToken ct = default) =>
            db.Tasks.AsNoTracking()
                .Where(t => t.Status != StatusType.Done && t.Status != StatusType.Cancelled
                    && (t.DueDate != null || t.ScheduledDate != null))
                .OrderBy(t => t.Id)
                .ToListAsync(ct);

        public Task<TaskItem?> FindTaskAsync(int id, CancellationToken ct = default) =>
            db.Tasks.AsNoTracking().SingleOrDefaultAsync(t => t.Id == id, ct);
    }
}
