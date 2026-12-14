using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using TaskTracker.Api.Data;

namespace TaskTracker.Api.Infrastructure;

/// <summary>
/// Everything an account can see, as one hash: it differs after a change exactly when that account could notice it.
/// Read through the same query filters as every request, so what is private, filed or shared follows the same rules,
/// with nothing to keep in step per endpoint. A table the app shows belongs here.
/// </summary>
public static class ViewFingerprint
{
    /// <summary>
    /// The context has to be one of that account's, with <see cref="TaskDbContext.LoadAccessAsync"/> done. The
    /// admin also sees who is waiting to be approved.
    /// </summary>
    public static async Task<string> OfAsync(TaskDbContext db, bool admin, CancellationToken ct)
    {
        // A row version changes with any change to its row; the other tables only get rows added and removed.
        var view = new object[]
        {
            await db.Tasks.OrderBy(t => t.Id).Select(t => new { t.Id, t.RowVersion }).ToListAsync(ct),
            await db.Groups.OrderBy(g => g.Id).Select(g => new { g.Id, g.RowVersion, g.OwnerId }).ToListAsync(ct),
            await db.Milestones.OrderBy(m => m.Id).Select(m => new { m.Id, m.RowVersion }).ToListAsync(ct),
            await db.TaskGroups.OrderBy(m => m.TaskId).ThenBy(m => m.GroupId).Select(m => new { m.TaskId, m.GroupId }).ToListAsync(ct),
            await db.Filings.OrderBy(f => f.TaskId).ThenBy(f => f.GroupId).Select(f => new { f.TaskId, f.GroupId }).ToListAsync(ct),
            await db.Notes.OrderBy(n => n.Id).Select(n => n.Id).ToListAsync(ct),
            await db.Completions.OrderBy(c => c.Id).Select(c => c.Id).ToListAsync(ct),
            await db.Dependencies.OrderBy(d => d.TaskId).ThenBy(d => d.BlockedById).Select(d => new { d.TaskId, d.BlockedById }).ToListAsync(ct),
            await db.GroupMembers.OrderBy(m => m.GroupId).ThenBy(m => m.UserId).Select(m => new { m.GroupId, m.UserId, m.CoOwner }).ToListAsync(ct),
            // The names shown for the people of those groups.
            await db.Users
                .Where(u => db.Groups.Any(g => g.OwnerId == u.Id) || db.GroupMembers.Any(m => m.UserId == u.Id))
                .OrderBy(u => u.Id).Select(u => new { u.Id, u.Handle }).ToListAsync(ct),
            admin
                ? await db.Users.Where(u => u.RequestedAt != null).OrderBy(u => u.Id).Select(u => u.Id).ToListAsync(ct)
                : [],
        };
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(view))));
    }
}
