namespace TaskTracker.Api.Service;

/// <summary>
/// <c>Recurrence</c> section: limits on the work one <c>complete</c> request may spend finding a task's next date.
/// The defaults keep every legitimate catch-up working (an every-minute task left alone for just under two years).
/// Lower them on an exposed API; a task that hits a limit is refused with 409 and left untouched.
/// </summary>
public sealed class RecurrenceOptions
{
    public const string Section = "Recurrence";

    /// <summary>Most occurrences scanned for one completion. An every-minute rule needs about 525,600 per year.</summary>
    public int MaxOccurrencesScanned { get; set; } = 1_000_000;

    /// <summary>Longest a single completion may spend scanning, in milliseconds. 0 turns the time limit off.</summary>
    public int ScanTimeBudgetMs { get; set; } = 10_000;
}
