using TaskTracker.Api.Model;
using TaskTracker.Api.Service;

namespace TaskTracker.Tests;

/// <summary>What the server counts for a milestone, worked out from its tasks (no HTTP, no SQL).</summary>
public class MilestoneStatsTests
{
    private static readonly DateTime Now = new(2026, 12, 9, 9, 0, 0);

    private static MilestoneTaskRow Row(int id, StatusType status, DateTime? completedAt = null, DateTime? setAt = null) =>
        new(1, id, status, completedAt, setAt);

    [Fact]
    public void Forecast_needs_two_completions()
    {
        Assert.Null(MilestoneStats.Forecast(open: 3, completedLast14Days: 1, Now));
        Assert.NotNull(MilestoneStats.Forecast(open: 3, completedLast14Days: 2, Now));
    }

    [Fact]
    public void Forecast_rounds_days_up()
    {
        // 3 open at 4 per 14 days: 10.5 days, so 11.
        Assert.Equal(new DateTime(2026, 12, 20), MilestoneStats.Forecast(open: 3, completedLast14Days: 4, Now));
        // 2 open at 14 per 14 days: exactly 2 days.
        Assert.Equal(new DateTime(2026, 12, 11), MilestoneStats.Forecast(open: 2, completedLast14Days: 14, Now));
    }

    [Fact]
    public void Forecast_is_null_with_nothing_open()
    {
        Assert.Null(MilestoneStats.Forecast(open: 0, completedLast14Days: 10, Now));
    }

    [Fact]
    public void Stats_count_done_open_cancelled_and_beside_finish()
    {
        var milestone = new Milestone { Id = 1, Name = "v1", FinishTaskId = 4 };
        var rows = new[]
        {
            Row(1, StatusType.Done, Now.AddDays(-1)),
            Row(2, StatusType.Done, Now.AddDays(-20)),
            Row(3, StatusType.InProgress),
            Row(4, StatusType.ToDo),
            Row(5, StatusType.Cancelled),
            Row(6, StatusType.Waiting),
        };

        var stats = MilestoneStats.From(milestone, rows, Now);

        Assert.Equal(2, stats.Done);
        Assert.Equal(3, stats.Open);
        Assert.Equal(1, stats.Cancelled);
        Assert.Equal(2, stats.OpenBesideFinish);
        Assert.Equal(1, stats.CompletedLast14Days);
        Assert.Null(stats.ForecastDate);
    }

    [Fact]
    public void OpenBesideFinish_is_zero_without_a_finish_task()
    {
        var stats = MilestoneStats.From(new Milestone { Id = 1, Name = "v1" }, [Row(1, StatusType.ToDo)], Now);

        Assert.Equal(0, stats.OpenBesideFinish);
    }

    [Fact]
    public void AddedSinceTarget_counts_tasks_attached_after_the_target_was_set()
    {
        var milestone = new Milestone { Id = 1, Name = "v1", TargetDate = Now.AddDays(5), TargetSetAt = Now.AddDays(-3) };
        var rows = new[]
        {
            Row(1, StatusType.ToDo, setAt: Now.AddDays(-4)),
            Row(2, StatusType.ToDo, setAt: Now.AddDays(-1)),
            Row(3, StatusType.Done, Now, setAt: Now.AddDays(-2)),
            Row(4, StatusType.Cancelled, setAt: Now.AddDays(-1)),
            Row(5, StatusType.ToDo, setAt: null),
        };

        Assert.Equal(2, MilestoneStats.From(milestone, rows, Now).AddedSinceTarget);
        Assert.Equal(0, MilestoneStats.From(new Milestone { Id = 1, Name = "v1" }, rows, Now).AddedSinceTarget);
    }
}
