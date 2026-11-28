using TaskTracker.Api.Model;

namespace TaskTracker.Api.Service;

/// <summary>
/// The arithmetic behind the manual order of siblings (<see cref="TaskItem.Rank"/>). Siblings are
/// ordered by (Rank, Id). Ranks start <see cref="Gap"/> apart, so placing a task between two
/// neighbours takes the middle of their gap and writes only that task; only when a gap has run out
/// (two neighbours less than 2 apart, which takes about ten moves into the same spot) is the whole
/// sibling list renumbered with fresh gaps.
/// </summary>
public static class Ranks
{
    public const long Gap = TaskItem.RankGap;

    /// <summary>The rank for a task that goes after every sibling whose highest rank is <paramref name="highest"/> (null: no siblings).</summary>
    public static long Last(long? highest) =>
        highest is not { } h ? Gap : h <= long.MaxValue - Gap ? h + Gap : long.MaxValue;

    /// <summary>
    /// A rank strictly between <paramref name="lower"/> and <paramref name="upper"/> (the ranks of the
    /// neighbours the task goes between; null for no neighbour on that side), or null when there is no
    /// room and the list has to be renumbered. A task at either end gets a full <see cref="Gap"/>.
    /// </summary>
    public static long? Between(long? lower, long? upper)
    {
        switch (lower, upper)
        {
            case (null, null):
                return Gap;
            case (null, { } hi):
                return hi >= long.MinValue + Gap ? hi - Gap : null;
            case ({ } lo, null):
                return lo <= long.MaxValue - Gap ? lo + Gap : null;
            case ({ } lo, { } hi):
                var width = (Int128)hi - lo;
                return width >= 2 ? lo + (long)(width / 2) : null;
        }
    }

    /// <summary>The rank of the task at this zero-based place in a renumbered list.</summary>
    public static long At(int index) => (index + 1) * Gap;
}
