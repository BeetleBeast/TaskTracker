namespace TaskTracker.Api.Service;

/// <summary>
/// Puts the tasks of a batch in an order they can be worked through: whatever must go before another
/// task does. A task with nothing left to wait for goes next, and of those the one sent first, so the
/// order is the same for the same request every time.
/// </summary>
public static class BatchOrder
{
    /// <summary>
    /// Orders <paramref name="ids"/> (in the order they were sent, no repeats) given the pairs
    /// (Before, After) that say one must go before another; a pair naming an id that is not in the batch
    /// is ignored. Returns the ids that could be placed, in order, and the ones that could not: those in
    /// a loop of tasks that wait for each other, and those that wait for such a task.
    /// </summary>
    public static (List<int> Order, List<int> Stuck) Sort(IReadOnlyList<int> ids, IEnumerable<(int Before, int After)> mustGoBefore)
    {
        var place = new Dictionary<int, int>();
        for (var i = 0; i < ids.Count; i++)
            place[ids[i]] = i;

        var waitingFor = ids.ToDictionary(id => id, _ => 0);
        var next = ids.ToDictionary(id => id, _ => new List<int>());
        foreach (var (before, after) in mustGoBefore.Distinct())
        {
            if (before == after || !place.ContainsKey(before) || !place.ContainsKey(after)) continue;

            next[before].Add(after);
            waitingFor[after]++;
        }

        // Ready tasks, first sent first.
        var ready = new SortedSet<int>(ids.Where(id => waitingFor[id] == 0), Comparer<int>.Create((a, b) => place[a].CompareTo(place[b])));
        var order = new List<int>(ids.Count);
        while (ready.Count > 0)
        {
            var id = ready.Min;
            ready.Remove(id);
            order.Add(id);

            foreach (var after in next[id])
                if (--waitingFor[after] == 0)
                    ready.Add(after);
        }

        return (order, ids.Where(id => waitingFor[id] > 0).ToList());
    }
}
