using TaskTracker.Api.Model;

namespace TaskTracker.Api.Service;

/// <summary>One task that points at a milestone, as far as the milestone's numbers need it.</summary>
public record MilestoneTaskRow(int MilestoneId, int TaskId, StatusType Status, DateTime? CompletedAt, DateTime? MilestoneSetAt, string Title = "");

/// <summary>
/// What a milestone's row on the Dashboard shows, counted from its tasks: how many are done, open and cancelled,
/// how many open ones the finish task waits on, how many were added after the target date was set, and when it
/// lands at the pace of the last <see cref="ForecastDays"/> days.
/// </summary>
public record MilestoneStats(
    int Done,
    int Open,
    int Cancelled,
    int OpenBesideFinish,
    int AddedSinceTarget,
    int CompletedLast14Days,
    DateTime? ForecastDate,
    string? FinishTaskTitle = null)
{
    public const int ForecastDays = 14;

    /// <summary>Fewer completions than this in the window say too little about the pace to guess.</summary>
    public const int ForecastMinCompletions = 2;

    public static readonly MilestoneStats None = new(0, 0, 0, 0, 0, 0, null);

    /// <summary>The numbers for <paramref name="milestone"/> from the tasks that point at it.</summary>
    public static MilestoneStats From(Milestone milestone, IEnumerable<MilestoneTaskRow> tasks, DateTime now)
    {
        int done = 0, open = 0, cancelled = 0, besideFinish = 0, added = 0, recent = 0;
        string? finishTitle = null;
        var since = now.AddDays(-ForecastDays);

        foreach (var task in tasks)
        {
            if (task.TaskId == milestone.FinishTaskId) finishTitle = task.Title;

            switch (task.Status)
            {
                case StatusType.Done:
                    done++;
                    if (task.CompletedAt >= since) recent++;
                    break;
                case StatusType.Cancelled:
                    cancelled++;
                    break;
                default:
                    open++;
                    if (milestone.FinishTaskId is { } finish && task.TaskId != finish) besideFinish++;
                    break;
            }

            if (task.Status != StatusType.Cancelled && milestone.TargetSetAt is { } setAt && task.MilestoneSetAt > setAt)
                added++;
        }

        return new MilestoneStats(done, open, cancelled, besideFinish, added, recent, Forecast(open, recent, now), finishTitle);
    }

    /// <summary>
    /// The day the open tasks are done at the pace of the last <see cref="ForecastDays"/> days, rounded up to whole
    /// days. Null with nothing open, or with fewer than <see cref="ForecastMinCompletions"/> completions to go by.
    /// </summary>
    public static DateTime? Forecast(int open, int completedLast14Days, DateTime today)
    {
        if (open == 0 || completedLast14Days < ForecastMinCompletions) return null;

        var days = (int)Math.Ceiling(open * (double)ForecastDays / completedLast14Days);
        return today.Date.AddDays(days);
    }
}
