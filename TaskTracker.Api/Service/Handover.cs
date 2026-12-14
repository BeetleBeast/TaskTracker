using Microsoft.EntityFrameworkCore;
using TaskTracker.Api.Data;
using TaskTracker.Api.Model;
using TaskTracker.Api.Repositories;

namespace TaskTracker.Api.Service;

/// <summary>
/// Gives a shared project to one of its members: the group and everything in it becomes theirs, cut loose from the old
/// owner's other things, and the old owner stays on as a co-owner. All of it or none of it, and nothing is deleted
/// except the connections.
/// <para>
/// It moves rows between accounts, which no request otherwise may, so it works on the database directly, past the
/// account filters. Whoever calls it has checked that they may.
/// </para>
/// </summary>
public class Handover(TaskDbContext db)
{
    public async Task<ServiceResult> RunAsync(int groupId, string newOwnerId, CancellationToken ct = default)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);

        var group = await db.Groups.IgnoreQueryFilters().AsNoTracking().SingleOrDefaultAsync(g => g.Id == groupId, ct);
        if (group?.OwnerId is not { } from) return ServiceProblem.NotFound();

        var members = await db.GroupMembers.IgnoreQueryFilters().AsNoTracking().Where(m => m.GroupId == groupId).ToListAsync(ct);
        if (members.All(m => m.UserId != newOwnerId))
            return ServiceProblem.Validation("MemberId", "A project is handed to one of its members.");

        if (await db.Groups.IgnoreQueryFilters().AnyAsync(g => g.OwnerId == newOwnerId && g.ParentId == null && g.Name == group.Name, ct))
            return ServiceProblem.Conflict("Group name already used",
                $"The new owner already has a group called \"{group.Name}\". Rename one of the two first.");

        var links = await db.Groups.IgnoreQueryFilters().AsNoTracking().Where(g => g.OwnerId == from)
            .Select(g => new GroupLink(g.Id, g.ParentId)).ToListAsync(ct);
        var tree = new GroupTree(links);
        var inside = tree.SubtreeOf(groupId).ToArray();

        var direct = await db.TaskGroups.IgnoreQueryFilters().AsNoTracking()
            .Where(m => db.Groups.IgnoreQueryFilters().Any(g => g.Id == m.GroupId && g.OwnerId == from))
            .Select(m => new { m.GroupId, m.TaskId }).ToListAsync(ct);
        var subtasks = (await db.Tasks.IgnoreQueryFilters().AsNoTracking().Where(t => t.OwnerId == from && t.ParentId != null)
                .Select(t => new { t.Id, t.ParentId }).ToListAsync(ct))
            .ToLookup(t => t.ParentId!.Value, t => t.Id);

        // The tasks in these groups and all their subtasks: what "in the project" means.
        HashSet<int> TasksIn(IReadOnlyCollection<int> groups)
        {
            var found = new HashSet<int>();
            var pending = new Queue<int>(direct.Where(m => groups.Contains(m.GroupId)).Select(m => m.TaskId));
            while (pending.Count > 0)
            {
                var id = pending.Dequeue();
                if (!found.Add(id)) continue;
                foreach (var child in subtasks[id])
                    pending.Enqueue(child);
            }
            return found;
        }

        var tasks = TasksIn(inside);
        var fromGroups = links.Select(g => g.Id).ToArray();
        var others = await db.GroupMembers.IgnoreQueryFilters().Where(m => fromGroups.Contains(m.GroupId) && m.GroupId != groupId)
            .Select(m => m.GroupId).Distinct().ToListAsync(ct);
        foreach (var other in others)
            if (TasksIn(tree.SubtreeOf(other).ToArray()).Overlaps(tasks))
                return ServiceProblem.Conflict("A task is in two shared projects",
                    "A task of this project is in another shared project too. Take it out of one of them first.");

        var moved = tasks.ToArray();
        var milestones = await db.Milestones.IgnoreQueryFilters()
            .Where(m => m.OwnerId == from && m.GroupId != null && inside.Contains(m.GroupId.Value))
            .Select(m => m.Id).ToArrayAsync(ct);

        // The history of a task keeps the old owner's milestone names; those that stay behind are taken out of it.
        var along = await db.Milestones.IgnoreQueryFilters().Where(m => milestones.Contains(m.Id)).Select(m => m.Name).ToListAsync(ct);
        var logs = await db.Notes.IgnoreQueryFilters().Where(n => moved.Contains(n.TaskId) && n.Kind == NoteKind.Log).ToListAsync(ct);
        foreach (var note in logs)
            if (MovedNote.NameIn(note.Body) is { } name && !along.Contains(name))
                note.Body = MovedNote.Unnamed;

        // What the new owner filed becomes theirs for real, unless their group has people in it: filing never shows a
        // task to anyone further.
        var filed = await db.Filings.IgnoreQueryFilters().AsNoTracking()
            .Where(f => moved.Contains(f.TaskId) && db.Groups.IgnoreQueryFilters().Any(g => g.Id == f.GroupId && g.OwnerId == newOwnerId))
            .ToListAsync(ct);
        var shown = await SharedGroupsOfAsync(newOwnerId, ct);

        // Cut every connection that leaves the project, in both directions.
        await db.Filings.IgnoreQueryFilters()
            .Where(f => inside.Contains(f.GroupId)
                || (moved.Contains(f.TaskId) && db.Groups.IgnoreQueryFilters().Any(g => g.Id == f.GroupId && g.OwnerId == newOwnerId)))
            .ExecuteDeleteAsync(ct);
        await db.TaskGroups.IgnoreQueryFilters()
            .Where(m => moved.Contains(m.TaskId) && !inside.Contains(m.GroupId)).ExecuteDeleteAsync(ct);
        await db.Dependencies.IgnoreQueryFilters()
            .Where(d => (moved.Contains(d.TaskId) && !moved.Contains(d.BlockedById))
                || (!moved.Contains(d.TaskId) && moved.Contains(d.BlockedById)))
            .ExecuteDeleteAsync(ct);

        var all = db.Tasks.IgnoreQueryFilters().Where(t => t.OwnerId == from);
        await all.Where(t => t.ParentId != null
                && ((moved.Contains(t.Id) && !moved.Contains(t.ParentId.Value)) || (!moved.Contains(t.Id) && moved.Contains(t.ParentId.Value))))
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.ParentId, (int?)null), ct);
        await all.Where(t => t.LinkedTaskId != null
                && ((moved.Contains(t.Id) && !moved.Contains(t.LinkedTaskId.Value)) || (!moved.Contains(t.Id) && moved.Contains(t.LinkedTaskId.Value))))
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.LinkedTaskId, (int?)null), ct);
        await all.Where(t => t.MilestoneId != null
                && ((moved.Contains(t.Id) && !milestones.Contains(t.MilestoneId.Value)) || (!moved.Contains(t.Id) && milestones.Contains(t.MilestoneId.Value))))
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.MilestoneId, (int?)null).SetProperty(t => t.MilestoneSetAt, (DateTime?)null), ct);
        await db.Milestones.IgnoreQueryFilters()
            .Where(m => m.OwnerId == from && m.FinishTaskId != null
                && ((milestones.Contains(m.Id) && !moved.Contains(m.FinishTaskId.Value)) || (!milestones.Contains(m.Id) && moved.Contains(m.FinishTaskId.Value))))
            .ExecuteUpdateAsync(s => s.SetProperty(m => m.FinishTaskId, (int?)null), ct);
        await db.Groups.IgnoreQueryFilters().Where(g => g.Id == groupId)
            .ExecuteUpdateAsync(s => s.SetProperty(g => g.ParentId, (int?)null), ct);

        // Top-level tasks go after what the new owner already has, in the order they were in; subtasks keep theirs,
        // since all their siblings come with them.
        long? last = await db.Tasks.IgnoreQueryFilters().Where(t => t.OwnerId == newOwnerId && t.ParentId == null)
            .MaxAsync(t => (long?)t.Rank, ct);
        var top = await db.Tasks.IgnoreQueryFilters().AsNoTracking().Where(t => moved.Contains(t.Id) && t.ParentId == null)
            .OrderBy(t => t.Rank).ThenBy(t => t.Id).Select(t => t.Id).ToListAsync(ct);
        foreach (var id in top)
        {
            var rank = Ranks.Last(last);
            await db.Tasks.IgnoreQueryFilters().Where(t => t.Id == id).ExecuteUpdateAsync(s => s.SetProperty(t => t.Rank, rank), ct);
            last = rank;
        }

        // The keys of queued creates belong to the old owner's list.
        await db.Tasks.IgnoreQueryFilters().Where(t => moved.Contains(t.Id))
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.OwnerId, newOwnerId).SetProperty(t => t.ClientKey, (Guid?)null), ct);
        await db.Groups.IgnoreQueryFilters().Where(g => inside.Contains(g.Id))
            .ExecuteUpdateAsync(s => s.SetProperty(g => g.OwnerId, newOwnerId), ct);
        await db.Milestones.IgnoreQueryFilters().Where(m => milestones.Contains(m.Id))
            .ExecuteUpdateAsync(s => s.SetProperty(m => m.OwnerId, newOwnerId), ct);

        await db.GroupMembers.IgnoreQueryFilters().Where(m => m.GroupId == groupId && m.UserId == newOwnerId).ExecuteDeleteAsync(ct);
        db.GroupMembers.Add(new GroupMember { GroupId = groupId, UserId = from, CoOwner = true });
        db.TaskGroups.AddRange(filed.Where(f => !shown.Contains(f.GroupId))
            .Select(f => new TaskGroup { TaskId = f.TaskId, GroupId = f.GroupId }));
        await db.SaveChangesAsync(ct);

        await transaction.CommitAsync(ct);
        return ServiceResult.Success();
    }

    // The account's groups that somebody else can see into: shared ones and everything below them.
    private async Task<HashSet<int>> SharedGroupsOfAsync(string userId, CancellationToken ct)
    {
        var links = await db.Groups.IgnoreQueryFilters().AsNoTracking().Where(g => g.OwnerId == userId)
            .Select(g => new GroupLink(g.Id, g.ParentId)).ToListAsync(ct);
        var ids = links.Select(g => g.Id).ToArray();
        var roots = await db.GroupMembers.IgnoreQueryFilters().Where(m => ids.Contains(m.GroupId))
            .Select(m => m.GroupId).Distinct().ToListAsync(ct);
        var tree = new GroupTree(links);
        return roots.SelectMany(tree.SubtreeOf).ToHashSet();
    }
}
