using Microsoft.EntityFrameworkCore;
using TaskTracker.Api.Data;

namespace TaskTracker.Api.Repositories
{
    /// <summary>One group and the group it is nested inside, just enough to walk the group tree.</summary>
    public sealed record GroupLink(int Id, int? ParentId);

    /// <summary>
    /// The group tree, in memory: which groups are below which. Built from the (Id, ParentId) pairs
    /// of every group, which are small.
    /// </summary>
    public sealed class GroupTree
    {
        private readonly HashSet<int> known;
        private readonly ILookup<int, int> childrenOf;

        public GroupTree(IEnumerable<GroupLink> groups)
        {
            var all = groups.ToList();
            known = all.Select(g => g.Id).ToHashSet();
            childrenOf = all.Where(g => g.ParentId is not null).ToLookup(g => g.ParentId!.Value, g => g.Id);
        }

        /// <summary>Whether a group with this id exists.</summary>
        public bool Knows(int groupId) => known.Contains(groupId);

        /// <summary>The group itself plus every group below it, at any depth. Tracks what it has seen, so even loops in bad data end.</summary>
        public HashSet<int> SubtreeOf(int groupId)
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

    /// <summary>
    /// Who is in which group, including membership that is inherited. Only the direct rows
    /// (<c>TaskGroups</c>) are stored. A task is also in every group its parent task is in, and
    /// in every group above those, so a task counts as in a group when it is put there directly
    /// or is a subtask, at any depth, of a task that is. Nothing inherited is written anywhere:
    /// it is worked out here, when it is needed.
    /// <para>
    /// Loading costs two queries however many groups or tasks there are: the direct memberships of
    /// the groups asked about (served by the index on GroupId), and the parent of every subtask
    /// (served by the index on ParentId, so only subtask rows are read). The walks then happen in
    /// memory. A recursive SQL query could do the walk instead, but SQL Server stops one at 100
    /// levels by default (tasks and groups may nest deeper) and loops forever without that limit
    /// if bad data ever forms a cycle. Here the walk remembers what it has seen, so neither can happen.
    /// </para>
    /// </summary>
    public sealed class GroupMembership
    {
        private readonly Dictionary<int, HashSet<int>> directlyIn;
        private readonly ILookup<int, int> subtasksOf;

        private GroupMembership(Dictionary<int, HashSet<int>> directlyIn, ILookup<int, int> subtasksOf)
        {
            this.directlyIn = directlyIn;
            this.subtasksOf = subtasksOf;
        }

        /// <summary>
        /// Loads what is needed to answer for the given groups: their direct memberships and the
        /// subtask links of all tasks.
        /// Scale note: this reads the (Id, ParentId) of every subtask on each call, and the caller
        /// sends the resulting id set back as one OPENJSON parameter (EF Core's Contains on a list,
        /// which needs SQL Server compatibility level 130 or higher). Fine for a personal list; if
        /// subtasks reach tens of thousands, walk down level by level from the direct members instead.
        /// </summary>
        public static async Task<GroupMembership> LoadAsync(TaskDbContext db, IReadOnlyCollection<int> groupIds, CancellationToken ct = default)
        {
            var directlyIn = new Dictionary<int, HashSet<int>>();
            if (groupIds.Count > 0)
            {
                var ids = groupIds.ToArray();
                // Shared tasks the reader filed in a group of their own count as in it, for them only.
                var rows = await db.TaskGroups.AsNoTracking()
                    .Where(m => ids.Contains(m.GroupId))
                    .Select(m => new { m.GroupId, m.TaskId })
                    .Concat(db.Filings.AsNoTracking()
                        .Where(f => ids.Contains(f.GroupId))
                        .Select(f => new { f.GroupId, f.TaskId }))
                    .ToListAsync(ct);

                directlyIn = rows
                    .GroupBy(r => r.GroupId)
                    .ToDictionary(g => g.Key, g => g.Select(r => r.TaskId).ToHashSet());
            }

            var subtasks = await db.Tasks.AsNoTracking()
                .Where(t => t.ParentId != null)
                .Select(t => new { t.Id, t.ParentId })
                .ToListAsync(ct);

            var subtasksOf = subtasks.ToLookup(t => t.ParentId!.Value, t => t.Id);

            return new GroupMembership(directlyIn, subtasksOf);
        }

        /// <summary>How many tasks were put directly in this group (inherited membership not counted).</summary>
        public int DirectCount(int groupId) =>
            directlyIn.TryGetValue(groupId, out var tasks) ? tasks.Count : 0;

        /// <summary>
        /// Every task in any of the given groups, each once: the tasks put directly in them, and
        /// their subtasks at any depth. The groups must have been passed to <see cref="LoadAsync"/>.
        /// </summary>
        public HashSet<int> InAny(IEnumerable<int> groupIds)
        {
            var result = new HashSet<int>();
            var pending = new Queue<int>();

            foreach (var group in groupIds)
                if (directlyIn.TryGetValue(group, out var tasks))
                    foreach (var task in tasks)
                        if (result.Add(task))
                            pending.Enqueue(task);

            while (pending.Count > 0)
                foreach (var child in subtasksOf[pending.Dequeue()])
                    if (result.Add(child))
                        pending.Enqueue(child);

            return result;
        }
    }
}
