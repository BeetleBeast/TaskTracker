using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using TaskTracker.Api.Data;
using TaskTracker.Api.Infrastructure;
using TaskTracker.Api.Model;
using TaskTracker.Api.Service;

namespace TaskTracker.Api.Repositories
{
    public class TaskRepository(TaskDbContext db, ICurrentUser? currentUser = null) : ITaskRepository
    {
        public async Task<TaskPage> ListAsync(TaskFilter filter, CancellationToken ct = default)
        {
            IQueryable<TaskItem> query = db.Tasks.AsNoTracking();

            query = await FilterByStatusAndGroupsAsync(query, filter.Statuses, filter.GroupIds, ct);

            // Every tag given must be on the task.
            var wantedTags = (filter.Tags ?? []).Select(t => t.Trim()).Where(t => t.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase);
            foreach (var wanted in wantedTags)
                query = query.Where(t => t.Tags.Contains(wanted));

            if (filter.ParentId is { } parent)
                query = query.Where(t => t.ParentId == parent && db.Tasks.Any(p => p.Id == parent));

            // Filtering by something you may not see finds nothing, as filtering by something that does not exist does.
            if (filter.LinkedTaskId is { } linked)
                query = query.Where(t => t.LinkedTaskId == linked && db.Tasks.Any(l => l.Id == linked));

            if (filter.MilestoneId is { } milestone)
                query = query.Where(t => t.MilestoneId == milestone && db.Milestones.Any(m => m.Id == milestone));

            // Blocked: at least one blocker is open (neither Done nor Cancelled), whatever the task's own status.
            if (filter.Blocked is { } blocked)
            {
                var unseen = await OpenSharedBlockersAsync(ct);
                query = blocked
                    ? query.Where(t => db.Dependencies.Any(d => d.TaskId == t.Id && (unseen.Contains(d.BlockedById) || db.Tasks.Any(b => b.Id == d.BlockedById && b.Status != StatusType.Done && b.Status != StatusType.Cancelled))))
                    : query.Where(t => !db.Dependencies.Any(d => d.TaskId == t.Id && (unseen.Contains(d.BlockedById) || db.Tasks.Any(b => b.Id == d.BlockedById && b.Status != StatusType.Done && b.Status != StatusType.Cancelled))));
            }

            // Reminded: a task with a reminder time in the range. The times are worked out in SQL (see RemindedIds), so the
            // rest of the query, its paging and its total, apply to them as to any other filter.
            if (filter.RemindFrom is not null || filter.RemindTo is not null)
            {
                var reminded = RemindedIds(filter.RemindFrom ?? DateTime.MinValue, filter.RemindTo ?? DateTime.MaxValue);
                query = query.Where(t => reminded.Contains(t.Id));
            }

            // Who it is for or who did it: an exact match, ignoring case (the database's collation ignores the case). Blank: no filter.
            if (!string.IsNullOrWhiteSpace(filter.Assignee))
            {
                var assignee = filter.Assignee.Trim();
                query = query.Where(t => t.Assignee == assignee);
            }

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

            // Same whole-day rule for the planned date.
            if (filter.ScheduledFrom is { } scheduledFrom)
            {
                var start = scheduledFrom.ToDateTime(TimeOnly.MinValue);
                query = query.Where(t => t.ScheduledDate >= start);
            }

            if (filter.ScheduledTo is { } scheduledTo)
            {
                var end = scheduledTo.AddDays(1).ToDateTime(TimeOnly.MinValue);
                query = query.Where(t => t.ScheduledDate < end);
            }

            // And for the follow-up date. Only Waiting tasks have one, so this lists the waits to chase up.
            if (filter.FollowUpFrom is { } followUpFrom)
            {
                var start = followUpFrom.ToDateTime(TimeOnly.MinValue);
                query = query.Where(t => t.FollowUpDate >= start);
            }

            if (filter.FollowUpTo is { } followUpTo)
            {
                var end = followUpTo.AddDays(1).ToDateTime(TimeOnly.MinValue);
                query = query.Where(t => t.FollowUpDate < end);
            }

            // A task without a priority never matches a priority bound.
            if (filter.MinPriority is { } minPriority)
                query = query.Where(t => t.Priority >= minPriority);

            if (filter.MaxPriority is { } maxPriority)
                query = query.Where(t => t.Priority <= maxPriority);

            // Overdue: the due moment has passed (compared exactly, not by whole days) and the task is still
            // open (any status but Done and Cancelled, so Waiting and InReview tasks can be overdue too).
            if (filter.OverdueAt is { } now)
                query = query.Where(t => t.DueDate < now && t.Status != StatusType.Done && t.Status != StatusType.Cancelled);

            if (!string.IsNullOrWhiteSpace(filter.Search))
            {
                var text = filter.Search.Trim();
                query = filter.SearchIn == SearchScope.Title
                    ? query.Where(t => t.Title.Contains(text))
                    : query.Where(t => t.Title.Contains(text) || (t.Description != null && t.Description.Contains(text)));
            }

            var total = await query.CountAsync(ct);

            var items = await Sorted(query.Include(t => t.Memberships), filter.Sort, filter.Order == SortOrder.Desc)
                .Skip(filter.Offset)
                .Take(filter.Limit)
                .ToListAsync(ct);

            return new TaskPage(items, total);
        }

        // The ids of the tasks with a reminder time from `from` to `to` (both ends inclusive), as one SQL statement that
        // the list query uses as a subquery. Each reminder is a row of its task's JSON array (OPENJSON), and its time is
        // the task's dueDate or scheduledDate moved back by its minutesBefore. Done and Cancelled tasks are never reminded.
        // The date is only moved back when that stays after the year 1 (DATEADD would fail there, and such a time doesn't
        // exist: TimesOf leaves it out too).
        private IQueryable<int> RemindedIds(DateTime from, DateTime to) => db.Database.SqlQuery<int>($"""
            SELECT x.[Id] AS [Value]
            FROM (
                SELECT t.[Id],
                       CASE WHEN r.[Of] = N'Scheduled' THEN t.[ScheduledDate] ELSE t.[DueDate] END AS [Date],
                       r.[MinutesBefore] AS [Minutes]
                FROM [dbo].[Tasks] AS t
                CROSS APPLY OPENJSON(t.[Reminders]) WITH ([MinutesBefore] INT '$.MinutesBefore', [Of] NVARCHAR(20) '$.Of') AS r
                WHERE t.[Status] NOT IN (N'Done', N'Cancelled')
            ) AS x
            WHERE CASE WHEN x.[Date] >= DATEADD(MINUTE, x.[Minutes], CAST('0001-01-01' AS DATETIME2))
                       THEN DATEADD(MINUTE, -x.[Minutes], x.[Date]) END
                  BETWEEN {from} AND {to}
            """);

        // The tags are a JSON array inside the Tasks row (an NVARCHAR(MAX) column), so there is no
        // tag table to count over. Three ways to count them:
        //   - load every task and count in C#: simple, but drags every row across for a few numbers;
        //   - a hand-written OPENJSON query: fast, but a second place where the tag rules live;
        //   - let EF unpack the array (SelectMany over the primitive collection), which is the same
        //     OPENJSON ... CROSS APPLY the `tag` filter in ListAsync already uses.
        // This takes the third: the database does the counting, and tags are compared with the
        // same collation as the `tag` filter, so a count here is exactly what `tag=<that tag>`
        // would return (the filter ignores case, so "Home" and "home" are one tag).
        // A task is counted once per tag even if its stored array repeats a spelling, so the
        // count is the number of tasks, never the number of mentions.
        // The tag comes back lower-cased: tasks may spell the same tag differently, and the
        // database has no "first spelling wins", so one fixed spelling is the only stable answer.
        public async Task<List<TagCount>> ListTagCountsAsync(StatusType[]? statuses, int[]? groupIds, CancellationToken ct = default)
        {
            var tasks = await FilterByStatusAndGroupsAsync(db.Tasks.AsNoTracking(), statuses, groupIds, ct);

            var rows = await tasks
                .SelectMany(t => t.Tags, (t, tag) => new { t.Id, Tag = tag.ToLower() })
                .GroupBy(x => x.Tag)
                .Select(g => new { Tag = g.Key, Count = g.Select(x => x.Id).Distinct().Count() })
                .OrderByDescending(x => x.Count)
                .ThenBy(x => x.Tag)
                .ToListAsync(ct);

            return rows.Select(r => new TagCount(r.Tag, r.Count)).ToList();
        }

        // The status and group filters shared by the task list and the tag counts, so both mean the same thing.
        private async Task<IQueryable<TaskItem>> FilterByStatusAndGroupsAsync(
            IQueryable<TaskItem> query, StatusType[]? statuses, int[]? groupIds, CancellationToken ct)
        {
            if (statuses is { Length: > 0 })
                query = query.Where(t => statuses.Contains(t.Status));

            // Every group given must match. A group matches its own tasks, those of all its subgroups,
            // and the subtasks (at any depth) of all of those. The membership is worked out in memory
            // from the direct rows and the task and group trees (see GroupMembership).
            var wantedGroups = (groupIds ?? []).Distinct().ToList();
            if (wantedGroups.Count > 0)
            {
                var links = await db.Groups.AsNoTracking()
                    .Select(g => new GroupLink(g.Id, g.ParentId))
                    .ToListAsync(ct);
                var tree = new GroupTree(links);

                var subtrees = wantedGroups.Select(tree.SubtreeOf).ToList();
                var membership = await GroupMembership.LoadAsync(db, subtrees.SelectMany(s => s).ToHashSet(), ct);

                foreach (var subtree in subtrees)
                {
                    var taskIds = membership.InAny(subtree).ToArray();
                    query = query.Where(t => taskIds.Contains(t.Id));
                }
            }

            return query;
        }

        public Task<TaskItem?> GetAsync(int id, CancellationToken ct = default) =>
            db.Tasks.AsNoTracking().Include(t => t.Memberships).FirstOrDefaultAsync(t => t.Id == id, ct);

        public Task<TaskItem?> GetByClientKeyAsync(Guid clientKey, CancellationToken ct = default) =>
            db.Tasks.AsNoTracking().Include(t => t.Memberships).FirstOrDefaultAsync(t => t.ClientKey == clientKey, ct);

        public Task<TaskItem?> GetForUpdateAsync(int id, bool withGroups = false, bool withBlockers = false, CancellationToken ct = default)
        {
            IQueryable<TaskItem> query = db.Tasks;
            if (withGroups)
                query = query.Include(t => t.Memberships);
            if (withBlockers)
                query = query.Include(t => t.Dependencies);

            return query.FirstOrDefaultAsync(t => t.Id == id, ct);
        }

        public Task<List<TaskItem>> GetManyForUpdateAsync(
            IReadOnlyCollection<int> ids, bool withGroups = false, bool withBlockers = false, CancellationToken ct = default)
        {
            IQueryable<TaskItem> query = db.Tasks;
            if (withGroups)
                query = query.Include(t => t.Memberships);
            if (withBlockers)
                query = query.Include(t => t.Dependencies);

            // Split, so a batch of tasks with several groups and blockers each doesn't fetch every
            // group-blocker combination: one query per collection, still a fixed number whatever the size.
            return query.Where(t => ids.Contains(t.Id)).AsSplitQuery().ToListAsync(ct);
        }

        public Task<List<TaskItem>> GetChildrenForUpdateAsync(IReadOnlyCollection<int> parentIds, CancellationToken ct = default) =>
            db.Tasks
                .Where(t => t.ParentId != null && parentIds.Contains(t.ParentId.Value))
                .ToListAsync(ct);

        public async Task<TaskTree?> GetTreeToCopyAsync(int rootId, bool includeSubtasks, int maxTasks, CancellationToken ct = default)
        {
            var root = await db.Tasks.AsNoTracking().FirstOrDefaultAsync(t => t.Id == rootId, ct);
            if (root is null) return null;

            // A level at a time: the children of every task of the level in one query. Stopped as soon as a level
            // would take the tree past the limit, so a huge tree is never read whole.
            var found = new List<TaskItem> { root };
            var level = new List<int> { rootId };
            for (var depth = 0; includeSubtasks && level.Count > 0 && depth <= TaskWorkflow.MaxNesting; depth++)
            {
                var parents = level;
                var room = maxTasks - found.Count;
                var children = await db.Tasks.AsNoTracking()
                    .Where(t => t.ParentId != null && parents.Contains(t.ParentId.Value) && t.Status != StatusType.Cancelled)
                    .OrderBy(t => t.Id)
                    .Take(room + 1)
                    .ToListAsync(ct);

                if (children.Count > room) return new TaskTree([], TooMany: true, []);

                found.AddRange(children);
                level = children.Select(c => c.Id).ToList();
            }

            // Their groups and blockers, for all of them at once.
            var ids = found.Select(t => t.Id).ToList();
            var memberships = (await db.TaskGroups.AsNoTracking().Where(m => ids.Contains(m.TaskId)).ToListAsync(ct)).ToLookup(m => m.TaskId);
            var blockers = (await db.Dependencies.AsNoTracking().Where(d => ids.Contains(d.TaskId)).ToListAsync(ct)).ToLookup(d => d.TaskId);
            foreach (var task in found)
            {
                task.Memberships = memberships[task.Id].ToList();
                task.Dependencies = blockers[task.Id].ToList();
            }

            // The blockers that are not copied but are below the root all the same.
            var copied = ids.ToHashSet();
            var outside = found.SelectMany(t => t.Dependencies).Select(d => d.BlockedById).Where(b => !copied.Contains(b)).ToHashSet();
            var dropped = await FindBelowAsync(rootId, copied, outside, ct);

            return new TaskTree(found, TooMany: false, dropped);
        }

        // Which of the candidates are descendants of the root, at any depth: each is followed up its chain of parents, one
        // query per step for all the candidates still climbing (ids only, never one per task), until the chain reaches the
        // root (or a task of the copy, which is under the root), or ends. Bounded by the nesting limit. A candidate
        // that is the root itself or in the copy is not asked about.
        private async Task<HashSet<int>> FindBelowAsync(int rootId, HashSet<int> copied, HashSet<int> candidates, CancellationToken ct)
        {
            var below = new HashSet<int>();
            var climbing = candidates.ToDictionary(id => id, id => id); // candidate -> the task whose parent is looked at next
            for (var step = 0; climbing.Count > 0 && step <= TaskWorkflow.MaxNesting + 1; step++)
            {
                var cursors = climbing.Values.Distinct().ToList();
                var parents = await db.Tasks.AsNoTracking()
                    .Where(t => cursors.Contains(t.Id))
                    .Select(t => new { t.Id, t.ParentId })
                    .ToDictionaryAsync(t => t.Id, t => t.ParentId, ct);

                foreach (var (candidate, cursor) in climbing.ToList())
                {
                    if (!parents.TryGetValue(cursor, out var parent) || parent is not { } up)
                        climbing.Remove(candidate); // a top-level task, or one deleted meanwhile: not below the root
                    else if (up == rootId || copied.Contains(up))
                    {
                        below.Add(candidate);
                        climbing.Remove(candidate);
                    }
                    else
                        climbing[candidate] = up;
                }
            }

            return below;
        }

        public Task<ParentLink?> GetParentLinkAsync(int id, CancellationToken ct = default) =>
            db.Tasks.AsNoTracking()
                .Where(t => t.Id == id)
                .Select(t => new ParentLink(t.ParentId, t.Status))
                .FirstOrDefaultAsync(ct);

        public Task<bool> ExistsAsync(int id, CancellationToken ct = default) =>
            db.Tasks.AnyAsync(t => t.Id == id, ct);

        public Task<bool> HasSubtasksAsync(int id, CancellationToken ct = default) =>
            db.Tasks.AnyAsync(t => t.ParentId == id, ct);

        public Task<bool> HasLinkedTasksAsync(int id, CancellationToken ct = default) =>
            db.Tasks.AnyAsync(t => t.LinkedTaskId == id, ct);

        public Task<List<int>> GetOpenSubtaskIdsAsync(int id, CancellationToken ct = default) =>
            db.Tasks.AsNoTracking()
                .Where(t => t.ParentId == id && t.Status != StatusType.Done && t.Status != StatusType.Cancelled)
                .OrderBy(t => t.Id)
                .Select(t => t.Id)
                .ToListAsync(ct);

        public async Task<Dictionary<int, List<int>>> GetOpenSubtaskIdsByParentAsync(IReadOnlyCollection<int> parentIds, CancellationToken ct = default)
        {
            var rows = await db.Tasks.AsNoTracking()
                .Where(t => t.ParentId != null && parentIds.Contains(t.ParentId.Value) && t.Status != StatusType.Done && t.Status != StatusType.Cancelled)
                .OrderBy(t => t.Id)
                .Select(t => new { ParentId = t.ParentId!.Value, t.Id })
                .ToListAsync(ct);

            return rows.GroupBy(r => r.ParentId).ToDictionary(g => g.Key, g => g.Select(r => r.Id).ToList());
        }

        public Task<List<int>> GetExistingTaskIdsAsync(IReadOnlyCollection<int> ids, CancellationToken ct = default) =>
            db.Tasks.AsNoTracking()
                .Where(t => ids.Contains(t.Id))
                .Select(t => t.Id)
                .ToListAsync(ct);

        public Task<List<int>> GetOpenTaskIdsAsync(IReadOnlyCollection<int> ids, CancellationToken ct = default) =>
            db.Tasks.AsNoTracking()
                .Where(t => ids.Contains(t.Id) && t.Status != StatusType.Done && t.Status != StatusType.Cancelled)
                .OrderBy(t => t.Id)
                .Select(t => t.Id)
                .ToListAsync(ct);

        public Task<List<int>> GetOpenBlockerIdsAsync(int id, CancellationToken ct = default) =>
            db.Dependencies.AsNoTracking()
                .Where(d => d.TaskId == id)
                .Join(db.Tasks, d => d.BlockedById, t => t.Id, (d, t) => t)
                .Where(t => t.Status != StatusType.Done && t.Status != StatusType.Cancelled)
                .OrderBy(t => t.Id)
                .Select(t => t.Id)
                .ToListAsync(ct);

        public async Task<HashSet<int>> GetTasksBlockedByAsync(int id, CancellationToken ct = default)
        {
            var seen = new HashSet<int>();
            var level = new List<int> { id };

            // Bounded, like the parent walk: no real chain of dependencies is this long.
            for (var depth = 0; level.Count > 0 && depth <= TaskWorkflow.MaxNesting; depth++)
            {
                var frontier = level;
                var next = await db.Dependencies.AsNoTracking()
                    .Where(d => frontier.Contains(d.BlockedById))
                    .Select(d => d.TaskId)
                    .ToListAsync(ct);

                level = next.Where(seen.Add).ToList();
            }

            return seen;
        }

        // The open tasks that block a shared task, read without the account filter: one the reader may not see blocks
        // it all the same. Empty, and no query, when nothing is shared.
        private async Task<int[]> OpenSharedBlockersAsync(CancellationToken ct)
        {
            if (db.Access is not { TaskIds.Length: > 0 } access) return [];
            var shared = access.TaskIds;
            return await db.Tasks.IgnoreQueryFilters()
                .Where(t => t.Status != StatusType.Done && t.Status != StatusType.Cancelled
                    && db.Dependencies.Any(d => d.BlockedById == t.Id && shared.Contains(d.TaskId)))
                .Select(t => t.Id)
                .ToArrayAsync(ct);
        }

        public async Task<Dictionary<int, TaskDependencyView>> GetDependencyViewsAsync(IReadOnlyCollection<int> taskIds, CancellationToken ct = default)
        {
            var ids = taskIds.Distinct().ToList();
            if (ids.Count == 0) return [];

            // What blocks them, with the blocker's status, so "still open" is known without a query per task. A blocker
            // the reader may not see still blocks, so its status is read without the account filter.
            var waits = await (
                    from d in db.Dependencies
                    where ids.Contains(d.TaskId)
                    join blocker in db.Tasks on d.BlockedById equals blocker.Id into visible
                    from blocker in visible.DefaultIfEmpty()
                    select new { d.TaskId, d.BlockedById, Status = (StatusType?)blocker.Status })
                .AsNoTracking()
                .ToListAsync(ct);
            var hidden = waits.Where(d => d.Status is null).Select(d => d.BlockedById).Distinct().ToList();
            var statuses = hidden.Count == 0 ? [] : await db.Tasks.IgnoreQueryFilters().AsNoTracking()
                .Where(t => hidden.Contains(t.Id))
                .ToDictionaryAsync(t => t.Id, t => t.Status, ct);
            var blockedBy = waits.Select(d => new { d.TaskId, d.BlockedById, Status = d.Status ?? statuses[d.BlockedById] }).ToList();

            // What they block.
            var blocking = await db.Dependencies.AsNoTracking()
                .Where(d => ids.Contains(d.BlockedById))
                .Select(d => new { d.BlockedById, d.TaskId })
                .ToListAsync(ct);

            // Their direct subtasks, counted in the database; Cancelled ones are no part of the work.
            var subtasks = await db.Tasks.AsNoTracking()
                .Where(s => s.ParentId != null && ids.Contains(s.ParentId.Value) && s.Status != StatusType.Cancelled)
                .GroupBy(s => s.ParentId!.Value)
                .Select(g => new { ParentId = g.Key, Total = g.Count(), Done = g.Count(s => s.Status == StatusType.Done) })
                .ToDictionaryAsync(g => g.ParentId, ct);

            var blockedByOf = blockedBy.ToLookup(r => r.TaskId);
            var blockingOf = blocking.ToLookup(r => r.BlockedById, r => r.TaskId);

            var views = new Dictionary<int, TaskDependencyView>();
            foreach (var id in ids)
            {
                var mine = blockedByOf[id].ToList();
                var blocks = blockingOf[id].Order().ToList();
                var counted = subtasks.GetValueOrDefault(id);
                if (mine.Count == 0 && blocks.Count == 0 && counted is null) continue;

                views[id] = new TaskDependencyView(
                    mine.Select(r => r.BlockedById).Order().ToList(),
                    mine.Where(r => StatusMoves.IsOpen(r.Status)).Select(r => r.BlockedById).Order().ToList(),
                    blocks)
                {
                    SubtaskCount = counted?.Total ?? 0,
                    SubtasksDone = counted?.Done ?? 0,
                };
            }

            return views;
        }

        public Task<Milestone?> GetMilestoneFinishedByForUpdateAsync(int taskId, CancellationToken ct = default) =>
            db.Milestones.FirstOrDefaultAsync(m => m.FinishTaskId == taskId, ct);

        public Task<Milestone?> GetMilestoneAsync(int id, CancellationToken ct = default) =>
            db.Milestones.AsNoTracking().FirstOrDefaultAsync(m => m.Id == id, ct);

        public Task<List<TaskItem>> GetOpenMilestoneTasksForUpdateAsync(int milestoneId, int exceptTaskId, CancellationToken ct = default) =>
            db.Tasks
                .Where(t => t.MilestoneId == milestoneId && t.Id != exceptTaskId && t.Status != StatusType.Done && t.Status != StatusType.Cancelled)
                .OrderBy(t => t.Id)
                .ToListAsync(ct);

        public async Task<Dictionary<int, FinishHold>> GetFinishHoldsAsync(IReadOnlyCollection<int> taskIds, CancellationToken ct = default)
        {
            var ids = taskIds.ToArray();
            var milestones = await db.Milestones.AsNoTracking()
                .Where(m => m.FinishTaskId != null && ids.Contains(m.FinishTaskId.Value) && m.Status != MilestoneStatus.Reached)
                .Select(m => new { m.Id, m.Name, FinishTaskId = m.FinishTaskId!.Value })
                .ToListAsync(ct);
            if (milestones.Count == 0) return [];

            var milestoneIds = milestones.Select(m => m.Id).ToArray();
            var open = (await db.Tasks.AsNoTracking()
                    .Where(t => t.MilestoneId != null && milestoneIds.Contains(t.MilestoneId.Value)
                        && t.Status != StatusType.Done && t.Status != StatusType.Cancelled)
                    .Select(t => new { t.Id, MilestoneId = t.MilestoneId!.Value })
                    .ToListAsync(ct))
                .ToLookup(t => t.MilestoneId, t => t.Id);

            return milestones.ToDictionary(
                m => m.FinishTaskId,
                m => new FinishHold(m.Id, m.Name, open[m.Id].Where(id => id != m.FinishTaskId).Order().ToList()));
        }

        public Task<bool> MilestoneExistsAsync(int id, CancellationToken ct = default) =>
            db.Milestones.AnyAsync(m => m.Id == id, ct);

        public async Task<Dictionary<int, DateTime?>> GetMilestoneTargetDatesAsync(IReadOnlyCollection<int> ids, CancellationToken ct = default) =>
            (await db.Milestones.AsNoTracking()
                .Where(m => ids.Contains(m.Id))
                .Select(m => new { m.Id, m.TargetDate })
                .ToListAsync(ct))
            .ToDictionary(m => m.Id, m => m.TargetDate);

        public Task<List<int>> GetExistingGroupIdsAsync(IReadOnlyCollection<int> groupIds, CancellationToken ct = default) =>
            db.Groups.AsNoTracking()
                .Where(g => groupIds.Contains(g.Id))
                .Select(g => g.Id)
                .ToListAsync(ct);

        public Task<List<GroupName>> GetGroupNamesAsync(CancellationToken ct = default) =>
            db.Groups.AsNoTracking()
                .Select(g => new GroupName(g.Id, g.ParentId, g.Name))
                .ToListAsync(ct);

        public Task<List<MilestoneName>> GetMilestoneNamesAsync(CancellationToken ct = default) =>
            db.Milestones.AsNoTracking()
                .Select(m => new MilestoneName(m.Id, m.GroupId, m.Name))
                .ToListAsync(ct);

        public async Task<long> NextRankAsync(int? parentId, CancellationToken ct = default) =>
            Ranks.Last(await db.Tasks.Where(t => t.ParentId == parentId).MaxAsync(t => (long?)t.Rank, ct));

        public Task<List<TaskRank>> GetSiblingRanksAsync(int? parentId, CancellationToken ct = default) =>
            db.Tasks.AsNoTracking()
                .Where(t => t.ParentId == parentId)
                .OrderBy(t => t.Rank).ThenBy(t => t.Id)
                .Select(t => new TaskRank(t.Id, t.Rank))
                .ToListAsync(ct);

        public Task<List<TaskItem>> GetSiblingsForUpdateAsync(int? parentId, CancellationToken ct = default) =>
            db.Tasks
                .Where(t => t.ParentId == parentId)
                .OrderBy(t => t.Rank).ThenBy(t => t.Id)
                .ToListAsync(ct);

        private string? CurrentOwnerId => (currentUser ?? NoCurrentUser.Instance).Id;

        public void Add(TaskItem task)
        {
            task.OwnerId = CurrentOwnerId;
            Stage(db.Tasks.Add(task), task.Id);
        }

        public void AddGroup(Group group)
        {
            group.OwnerId = CurrentOwnerId;
            Stage(db.Groups.Add(group), group.Id);
        }

        public void AddMilestone(Milestone milestone)
        {
            milestone.OwnerId = CurrentOwnerId;
            Stage(db.Milestones.Add(milestone), milestone.Id);
        }

        public void AddNote(TaskNote note) => db.Notes.Add(note);

        // A negative id is a stand-in that other new rows point at: marked temporary, EF doesn't send it
        // (the identity column gives the real one) and, once it has the real id, writes that into every
        // tracked row whose foreign key holds the stand-in. Real ids start at 1, so a stand-in never clashes.
        private static void Stage<T>(Microsoft.EntityFrameworkCore.ChangeTracking.EntityEntry<T> entry, int id) where T : class
        {
            if (id < 0)
                entry.Property("Id").IsTemporary = true;
        }

        public void Remove(TaskItem task) => db.Tasks.Remove(task);

        public async Task RemoveDependenciesOfAsync(int id, CancellationToken ct = default)
        {
            // Tracked, so the deletes go in the same save as the task's own.
            var rows = await db.Dependencies
                .Where(d => d.TaskId == id || d.BlockedById == id)
                .ToListAsync(ct);

            db.Dependencies.RemoveRange(rows);
        }

        public void AddCompletion(TaskCompletion completion) => db.Completions.Add(completion);

        public async Task<CompletionPage> ListCompletionsAsync(int taskId, int limit, int offset, CancellationToken ct = default)
        {
            var query = db.Completions.AsNoTracking().Where(c => c.TaskId == taskId);

            var total = await query.CountAsync(ct);
            var items = await query
                .OrderByDescending(c => c.CompletedAt).ThenByDescending(c => c.Id)
                .Skip(offset)
                .Take(limit)
                .ToListAsync(ct);

            return new CompletionPage(items, total);
        }

        public Task<DateTime?> GetEarliestCompletionAsync(int taskId, CancellationToken ct = default) =>
            db.Completions.AsNoTracking()
                .Where(c => c.TaskId == taskId)
                .MinAsync(c => (DateTime?)c.CompletedAt, ct);

        public void MarkChanged(TaskItem task)
        {
            // Writing Title back as it is costs nothing and makes EF issue the UPDATE (with its
            // rowversion check) that it would otherwise skip. RowVersion itself can't be written.
            var entry = db.Entry(task);
            if (entry.State == EntityState.Unchanged)
                entry.Property(t => t.Title).IsModified = true;
        }

        public Task SaveChangesAsync(CancellationToken ct = default) => db.SaveChangesAsync(ct);

        // Orders by the chosen field, then by Id in the same direction so rows with equal values
        // (or none at all) never swap places between pages. A task without the field (null due
        // date, scheduled date or priority) goes last whichever way you sort: a missing date is
        // not "earliest", and "latest due first" should not start with the undated tasks.
        private static IOrderedQueryable<TaskItem> Sorted(IQueryable<TaskItem> query, TaskSort sort, bool desc)
        {
            var ordered = sort switch
            {
                TaskSort.DueDate => OrderNullsLast(query, t => t.DueDate, desc),
                TaskSort.ScheduledDate => OrderNullsLast(query, t => t.ScheduledDate, desc),
                TaskSort.Priority => OrderNullsLast(query, t => t.Priority, desc),
                TaskSort.CreatedAt => desc ? query.OrderByDescending(t => t.History.CreatedAt) : query.OrderBy(t => t.History.CreatedAt),
                TaskSort.UpdatedAt => desc ? query.OrderByDescending(t => t.History.UpdatedAt) : query.OrderBy(t => t.History.UpdatedAt),
                TaskSort.Title => desc ? query.OrderByDescending(t => t.Title) : query.OrderBy(t => t.Title),
                TaskSort.Rank => desc ? query.OrderByDescending(t => t.Rank) : query.OrderBy(t => t.Rank),
                _ => throw new ArgumentOutOfRangeException(nameof(sort), sort, "Unknown sort."),
            };

            return desc ? ordered.ThenByDescending(t => t.Id) : ordered.ThenBy(t => t.Id);
        }

        private static IOrderedQueryable<TaskItem> OrderNullsLast<TKey>(
            IQueryable<TaskItem> query, Expression<Func<TaskItem, TKey?>> key, bool desc) where TKey : struct
        {
            // "key IS NULL" as its own first sort key puts the nulls after every real value.
            var isNull = Expression.Lambda<Func<TaskItem, bool>>(
                Expression.Equal(key.Body, Expression.Constant(null, typeof(TKey?))), key.Parameters);

            var first = query.OrderBy(isNull);
            return desc ? first.ThenByDescending(key) : first.ThenBy(key);
        }
    }
}
