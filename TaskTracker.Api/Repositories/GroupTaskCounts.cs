using Microsoft.EntityFrameworkCore;
using TaskTracker.Api.Data;

namespace TaskTracker.Api.Repositories
{
    /// <summary>How many tasks a group has: directly in it, and in it or any group below it.</summary>
    public readonly record struct GroupTaskCount(int Direct, int Total);

    /// <summary>
    /// Works out task counts for groups in two queries however many groups there are (so listing
    /// groups never asks the database one question per group).
    /// <para>
    /// The total is done in memory on purpose. A task in two subgroups of the same group must
    /// count once, so the totals cannot be added up from the per-group counts; they need the actual
    /// task ids. A recursive SQL query could do it, but SQL Server stops one at 100 levels by
    /// default (groups may nest deeper) and loops forever without that limit if bad data ever
    /// forms a cycle. Here the walk remembers what it has seen, so neither can happen. The cost
    /// is reading the (GroupId, TaskId) pairs of the groups involved, which the index on GroupId
    /// serves without touching the tasks table.
    /// </para>
    /// </summary>
    public static class GroupTaskCounts
    {
        /// <summary>Counts for each of the given groups (ids that do not exist are left out).</summary>
        public static async Task<Dictionary<int, GroupTaskCount>> ForAsync(
            TaskDbContext db, IReadOnlyCollection<int> groupIds, CancellationToken ct = default)
        {
            var result = new Dictionary<int, GroupTaskCount>();
            if (groupIds.Count == 0) return result;

            // Every group, archived or not: a subgroup that is hidden from the list still holds tasks of its parent.
            var links = await db.Groups.AsNoTracking()
                .Select(g => new { g.Id, g.ParentId })
                .ToListAsync(ct);
            var childrenOf = links.Where(l => l.ParentId != null).ToLookup(l => l.ParentId!.Value, l => l.Id);
            var known = links.Select(l => l.Id).ToHashSet();

            var subtrees = new Dictionary<int, HashSet<int>>();
            foreach (var id in groupIds.Distinct().Where(known.Contains))
                subtrees[id] = WithDescendants(id, childrenOf);

            var involved = subtrees.Values.SelectMany(s => s).ToHashSet();

            IQueryable<Model.TaskGroup> memberships = db.TaskGroups.AsNoTracking();
            if (involved.Count < known.Count) // everything involved: no need to send a long id list
            {
                var ids = involved.ToArray();
                memberships = memberships.Where(m => ids.Contains(m.GroupId));
            }

            var tasksIn = (await memberships.Select(m => new { m.GroupId, m.TaskId }).ToListAsync(ct))
                .GroupBy(m => m.GroupId)
                .ToDictionary(g => g.Key, g => g.Select(m => m.TaskId).ToHashSet());

            foreach (var (id, subtree) in subtrees)
            {
                var direct = tasksIn.TryGetValue(id, out var own) ? own.Count : 0;

                var all = new HashSet<int>();
                foreach (var member in subtree)
                    if (tasksIn.TryGetValue(member, out var tasks))
                        all.UnionWith(tasks);

                result[id] = new GroupTaskCount(direct, all.Count);
            }

            return result;
        }

        // The group itself plus every group below it, at any depth. Tracks what it has seen, so
        // even loops in bad data end.
        private static HashSet<int> WithDescendants(int groupId, ILookup<int, int> childrenOf)
        {
            var result = new HashSet<int> { groupId };
            var pending = new Queue<int>([groupId]);
            while (pending.Count > 0)
                foreach (var child in childrenOf[pending.Dequeue()])
                    if (result.Add(child))
                        pending.Enqueue(child);

            return result;
        }
    }
}
