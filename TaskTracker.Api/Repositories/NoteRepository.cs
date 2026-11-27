using Microsoft.EntityFrameworkCore;
using TaskTracker.Api.Data;
using TaskTracker.Api.Model;

namespace TaskTracker.Api.Repositories
{
    public class NoteRepository(TaskDbContext db) : INoteRepository
    {
        public Task<bool> TaskExistsAsync(int taskId, CancellationToken ct = default) =>
            db.Tasks.AnyAsync(t => t.Id == taskId, ct);

        public async Task<NotePage> ListAsync(int taskId, int limit, int offset, CancellationToken ct = default)
        {
            var query = db.Notes.AsNoTracking().Where(n => n.TaskId == taskId);

            var total = await query.CountAsync(ct);
            var items = await query
                .OrderBy(n => n.CreatedAt).ThenBy(n => n.Id)
                .Skip(offset)
                .Take(limit)
                .ToListAsync(ct);

            return new NotePage(items, total);
        }

        public Task<TaskNote?> GetAsync(int taskId, int noteId, CancellationToken ct = default) =>
            db.Notes.AsNoTracking().FirstOrDefaultAsync(n => n.TaskId == taskId && n.Id == noteId, ct);

        public void Add(TaskNote note) => db.Notes.Add(note);

        public Task SaveChangesAsync(CancellationToken ct = default) => db.SaveChangesAsync(ct);
    }
}
