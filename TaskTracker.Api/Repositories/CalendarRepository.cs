using Microsoft.EntityFrameworkCore;
using TaskTracker.Api.Data;
using TaskTracker.Api.Infrastructure;
using TaskTracker.Api.Model;

namespace TaskTracker.Api.Repositories
{
    public interface ICalendarRepository
    {
        /// <summary>The current account's feed, or null when it is switched off.</summary>
        Task<CalendarFeed?> GetFeedAsync(CancellationToken ct = default);

        /// <summary>Switches the feed on with this secret, in place of any earlier one.</summary>
        Task ReplaceFeedAsync(byte[] tokenHash, DateTime now, CancellationToken ct = default);

        Task DeleteFeedAsync(CancellationToken ct = default);

        /// <summary>Whichever account's feed has this secret, or null: the address is how its owner is known.</summary>
        Task<CalendarFeed?> FindByTokenAsync(byte[] tokenHash, CancellationToken ct = default);

        /// <summary>The open tasks that have a due or a scheduled date, subtasks included.</summary>
        Task<List<TaskItem>> ListDatedOpenTasksAsync(CancellationToken ct = default);

        Task<TaskItem?> FindTaskAsync(int id, CancellationToken ct = default);
    }

    public class CalendarRepository(TaskDbContext db, ICurrentUser currentUser) : ICalendarRepository
    {
        public Task<CalendarFeed?> GetFeedAsync(CancellationToken ct = default) =>
            db.CalendarFeeds.AsNoTracking().OrderByDescending(f => f.CreatedAt).FirstOrDefaultAsync(ct);

        public async Task ReplaceFeedAsync(byte[] tokenHash, DateTime now, CancellationToken ct = default)
        {
            try
            {
                await DeleteAndAddAsync(tokenHash, now, ct);
            }
            catch (DbUpdateException)
            {
                // Another request added a row in between: the later secret wins, like any replacement.
                db.ChangeTracker.Clear();
                await DeleteAndAddAsync(tokenHash, now, ct);
            }
        }

        private async Task DeleteAndAddAsync(byte[] tokenHash, DateTime now, CancellationToken ct)
        {
            await using var transaction = await db.Database.BeginTransactionAsync(ct);
            await db.CalendarFeeds.ExecuteDeleteAsync(ct);
            db.CalendarFeeds.Add(new CalendarFeed { OwnerId = currentUser.Id, TokenHash = tokenHash, CreatedAt = now });
            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
        }

        public Task DeleteFeedAsync(CancellationToken ct = default) => db.CalendarFeeds.ExecuteDeleteAsync(ct);

        public Task<CalendarFeed?> FindByTokenAsync(byte[] tokenHash, CancellationToken ct = default) =>
            db.CalendarFeeds.IgnoreQueryFilters().AsNoTracking().SingleOrDefaultAsync(f => f.TokenHash == tokenHash, ct);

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
