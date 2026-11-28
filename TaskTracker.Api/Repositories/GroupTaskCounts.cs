using TaskTracker.Api.Data;

namespace TaskTracker.Api.Repositories
{
    /// <summary>
    /// How many tasks a group has: <c>Direct</c> counts the tasks put directly in it; <c>Total</c>
    /// counts the tasks in it or in any group below it, subtasks of those tasks included, each once.
    /// </summary>
    public readonly record struct GroupTaskCount(int Direct, int Total);

    /// <summary>
    /// Works out task counts for groups with a fixed number of queries however many groups there are
    /// (so listing groups never asks the database one question per group).
    /// <para>
    /// The total is done in memory on purpose. A task in two subgroups of the same group must count
    /// once, and a subtask counts in every group its parent is in, so the totals cannot be added up
    /// from the per-group counts; they need the actual task ids. See <see cref="GroupMembership"/>
    /// for how the ids are found and why no recursive SQL query is used.
    /// </para>
    /// </summary>
    public static class GroupTaskCounts
    {
        /// <summary>
        /// Counts for each of the given groups (ids that do not exist are left out). <paramref name="groups"/>
        /// must be every group, archived or not: a subgroup that is hidden from the list still holds tasks of its parent.
        /// </summary>
        public static async Task<Dictionary<int, GroupTaskCount>> ForAsync(
            TaskDbContext db, IReadOnlyList<GroupLink> groups, IReadOnlyCollection<int> groupIds, CancellationToken ct = default)
        {
            var result = new Dictionary<int, GroupTaskCount>();

            var tree = new GroupTree(groups);
            var subtrees = new Dictionary<int, HashSet<int>>();
            foreach (var id in groupIds.Distinct().Where(tree.Knows))
                subtrees[id] = tree.SubtreeOf(id);

            if (subtrees.Count == 0) return result;

            var membership = await GroupMembership.LoadAsync(db, subtrees.Values.SelectMany(s => s).ToHashSet(), ct);

            foreach (var (id, subtree) in subtrees)
                result[id] = new GroupTaskCount(membership.DirectCount(id), membership.InAny(subtree).Count);

            return result;
        }
    }
}
