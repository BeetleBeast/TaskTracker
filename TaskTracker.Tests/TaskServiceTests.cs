using TaskTracker.Api.Model;
using TaskTracker.Api.Service;

namespace TaskTracker.Tests;

public class TaskServiceTests
{
    // 2026-11-24 is a Tuesday.
    private static readonly DateTime Today = new(2026, 11, 24);

    private sealed class FixedClock(DateTime localNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(DateTime.SpecifyKind(localNow, DateTimeKind.Utc));
        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
    }

    private static TaskService ServiceAt(DateTime now) => new(new FixedClock(now));

    private static TaskItem NewTask(
        DateTime? due = null,
        DateTime? scheduled = null,
        string? rule = null,
        RepeatFrom repeatFrom = RepeatFrom.Schedule) => new()
    {
        Id = 1,
        Title = "test",
        DueDate = due,
        ScheduledDate = scheduled,
        Recurrence = rule,
        RepeatFrom = repeatFrom,
    };

    // ---- planned after the deadline ------------------------------------------------

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Next_occurrence_of_a_task_planned_late_is_planned_on_its_due_day(bool skip)
    {
        var task = NewTask(due: new DateTime(2026, 11, 23, 23, 59, 0), scheduled: new DateTime(2026, 11, 26), rule: "FREQ=WEEKLY");
        var service = ServiceAt(new DateTime(2026, 11, 23, 18, 0, 0));
        if (skip) service.Skip(task); else service.Complete(task);

        Assert.Equal(new DateTime(2026, 11, 30, 23, 59, 0), task.DueDate);
        Assert.Equal(new DateTime(2026, 11, 30), task.ScheduledDate);
    }

    [Fact]
    public void Next_occurrence_of_a_task_planned_early_keeps_the_gap()
    {
        var task = NewTask(due: new DateTime(2026, 11, 23), scheduled: new DateTime(2026, 11, 21), rule: "FREQ=WEEKLY");
        ServiceAt(new DateTime(2026, 11, 23, 18, 0, 0)).Complete(task);

        Assert.Equal(new DateTime(2026, 11, 28), task.ScheduledDate);
    }

    // ---- non-recurring -------------------------------------------------------------

    [Fact]
    public void Complete_without_recurrence_marks_done_and_records_history()
    {
        var task = NewTask(due: Today);
        ServiceAt(Today.AddHours(10)).Complete(task);

        Assert.Equal(StatusType.Done, task.Status);
        Assert.Equal(1, task.CompletionCount);
        Assert.Equal(Today.AddHours(10), task.History.CompletedAt);
        Assert.Equal(Today.AddHours(10), task.History.UpdatedAt);
        Assert.Equal(Today, task.DueDate); // untouched
    }

    [Theory]
    [InlineData(StatusType.Done)]
    [InlineData(StatusType.Cancelled)]
    public void Complete_throws_for_finished_tasks_and_leaves_them_alone(StatusType status)
    {
        var task = NewTask(due: Today, rule: "FREQ=DAILY");
        task.Status = status;

        Assert.Throws<InvalidOperationException>(() => ServiceAt(Today).Complete(task));
        Assert.Equal(0, task.CompletionCount);
        Assert.Equal(Today, task.DueDate);
    }

    [Fact]
    public void NextOccurrence_is_null_without_recurrence()
    {
        Assert.Null(ServiceAt(Today).NextOccurrence(NewTask(due: Today)));
    }

    // ---- Skip ----------------------------------------------------------------------

    [Fact]
    public void Skipping_a_completion_mode_task_early_moves_past_the_skipped_occurrence()
    {
        // Due tomorrow at 09:00, skipped today: the next date is the day after tomorrow, not tomorrow again.
        var task = NewTask(due: Today.AddDays(1).AddHours(9), rule: "FREQ=DAILY;COUNT=5", repeatFrom: RepeatFrom.Completion);

        var finished = ServiceAt(Today.AddHours(10)).Skip(task);

        Assert.False(finished);
        Assert.Equal(Today.AddDays(2).AddHours(9), task.DueDate);
        Assert.Equal("FREQ=DAILY;COUNT=4", task.Recurrence);
        Assert.Equal(0, task.CompletionCount);
        Assert.Null(task.History.CompletedAt);
    }

    [Fact]
    public void Skipping_a_weekly_completion_mode_task_early_never_moves_it_back()
    {
        var due = Today.AddDays(16); // 2026-12-10
        var task = NewTask(due: due, rule: "FREQ=WEEKLY", repeatFrom: RepeatFrom.Completion);

        ServiceAt(Today).Skip(task);

        Assert.Equal(due.AddDays(7), task.DueDate);
    }

    [Fact]
    public void Skipping_a_completion_mode_task_late_counts_from_now_like_a_completion()
    {
        var task = NewTask(due: Today.AddDays(-3).AddHours(9), rule: "FREQ=DAILY", repeatFrom: RepeatFrom.Completion);

        ServiceAt(Today.AddHours(10)).Skip(task);

        Assert.Equal(Today.AddDays(1).AddHours(9), task.DueDate);
    }

    [Fact]
    public void Skipping_past_UNTIL_finishes_the_task_without_counting_a_completion()
    {
        var task = NewTask(due: Today, rule: "FREQ=DAILY;UNTIL=20261124T235959");

        var finished = ServiceAt(Today.AddHours(10)).Skip(task);

        Assert.True(finished);
        Assert.Equal(StatusType.Done, task.Status);
        Assert.Equal(0, task.CompletionCount);
        Assert.Null(task.History.CompletedAt);
    }

    // ---- Schedule mode -------------------------------------------------------------

    [Fact]
    public void Schedule_on_time_moves_to_next_week()
    {
        var task = NewTask(due: new DateTime(2026, 11, 23), rule: "FREQ=WEEKLY;BYDAY=MO"); // Mon
        ServiceAt(new DateTime(2026, 11, 23, 18, 0, 0)).Complete(task);

        Assert.Equal(new DateTime(2026, 11, 30), task.DueDate);
        Assert.Equal(StatusType.ToDo, task.Status);
        Assert.Equal(1, task.CompletionCount);
    }

    [Fact]
    public void Schedule_completing_early_still_lands_on_the_next_occurrence_not_drifts()
    {
        // Due Mon Nov 30, completed on Tue Nov 24: next is Dec 7, not Dec 1.
        var task = NewTask(due: new DateTime(2026, 11, 30), rule: "FREQ=WEEKLY;BYDAY=MO");
        ServiceAt(Today).Complete(task);

        Assert.Equal(new DateTime(2026, 12, 7), task.DueDate);
    }

    [Fact]
    public void Schedule_completing_late_jumps_to_next_future_occurrence()
    {
        // Due Mon Nov 2, completed Tue Nov 24: skips Nov 9, 16, 23 and lands on Nov 30.
        var task = NewTask(due: new DateTime(2026, 11, 2), rule: "FREQ=WEEKLY;BYDAY=MO");
        ServiceAt(Today).Complete(task);

        Assert.Equal(new DateTime(2026, 11, 30), task.DueDate);
    }

    [Fact]
    public void Schedule_daily_completed_late_never_lands_on_today()
    {
        var task = NewTask(due: new DateTime(2026, 11, 20), rule: "FREQ=DAILY");
        ServiceAt(Today).Complete(task);

        Assert.Equal(new DateTime(2026, 11, 25), task.DueDate);
    }

    [Fact]
    public void Schedule_keeps_time_of_day()
    {
        var task = NewTask(due: new DateTime(2026, 11, 23, 9, 30, 0), rule: "FREQ=WEEKLY;BYDAY=MO");
        ServiceAt(new DateTime(2026, 11, 23, 12, 0, 0)).Complete(task);

        Assert.Equal(new DateTime(2026, 11, 30, 9, 30, 0), task.DueDate);
    }

    [Fact]
    public void Schedule_moves_scheduled_date_by_the_same_delta_as_due()
    {
        var task = NewTask(
            due: new DateTime(2026, 11, 27),       // Fri
            scheduled: new DateTime(2026, 11, 25), // 2 days earlier
            rule: "FREQ=WEEKLY;BYDAY=FR");
        ServiceAt(Today).Complete(task);

        Assert.Equal(new DateTime(2026, 12, 4), task.DueDate);
        Assert.Equal(new DateTime(2026, 12, 2), task.ScheduledDate);
    }

    [Fact]
    public void Schedule_uses_scheduled_date_as_anchor_when_there_is_no_due_date()
    {
        var task = NewTask(scheduled: new DateTime(2026, 11, 23), rule: "FREQ=WEEKLY;BYDAY=MO");
        ServiceAt(new DateTime(2026, 11, 23)).Complete(task);

        Assert.Null(task.DueDate);
        Assert.Equal(new DateTime(2026, 11, 30), task.ScheduledDate);
    }

    [Fact]
    public void Schedule_monthly_on_the_31st_skips_short_months()
    {
        var task = NewTask(due: new DateTime(2027, 1, 31), rule: "FREQ=MONTHLY;BYMONTHDAY=31");
        ServiceAt(new DateTime(2027, 1, 31)).Complete(task);

        Assert.Equal(new DateTime(2027, 3, 31), task.DueDate);
    }

    [Fact]
    public void Schedule_accepts_an_RRULE_prefix()
    {
        var task = NewTask(due: new DateTime(2026, 11, 23), rule: "RRULE:FREQ=WEEKLY;BYDAY=MO");
        ServiceAt(new DateTime(2026, 11, 23)).Complete(task);

        Assert.Equal(new DateTime(2026, 11, 30), task.DueDate);
    }

    // ---- Completion mode -----------------------------------------------------------

    [Fact]
    public void Completion_mode_counts_from_the_day_it_was_done()
    {
        // "7 days after I last did it" - the old due date is irrelevant.
        var task = NewTask(due: new DateTime(2026, 11, 1), rule: "FREQ=DAILY;INTERVAL=7",
            repeatFrom: RepeatFrom.Completion);
        ServiceAt(Today).Complete(task);

        Assert.Equal(new DateTime(2026, 12, 1), task.DueDate);
        Assert.Equal(StatusType.ToDo, task.Status);
    }

    [Fact]
    public void Completion_mode_keeps_time_of_day_and_offset_to_scheduled()
    {
        var task = NewTask(
            due: new DateTime(2026, 11, 1, 17, 0, 0),
            scheduled: new DateTime(2026, 10, 31, 17, 0, 0),
            rule: "FREQ=DAILY;INTERVAL=7",
            repeatFrom: RepeatFrom.Completion);
        ServiceAt(Today.AddHours(8)).Complete(task);

        Assert.Equal(new DateTime(2026, 12, 1, 17, 0, 0), task.DueDate);
        Assert.Equal(new DateTime(2026, 11, 30, 17, 0, 0), task.ScheduledDate);
    }

    // ---- COUNT / UNTIL -------------------------------------------------------------

    [Fact]
    public void Count_is_decremented_in_the_stored_rule_and_ends_in_Done()
    {
        var svc = ServiceAt(new DateTime(2026, 11, 23));
        var task = NewTask(due: new DateTime(2026, 11, 23), rule: "FREQ=WEEKLY;BYDAY=MO;COUNT=3");

        svc.Complete(task); // 1st of 3
        Assert.Equal(new DateTime(2026, 11, 30), task.DueDate);
        Assert.Equal("FREQ=WEEKLY;BYDAY=MO;COUNT=2", task.Recurrence);
        Assert.Equal(StatusType.ToDo, task.Status);

        svc = ServiceAt(new DateTime(2026, 11, 30));
        svc.Complete(task); // 2nd of 3
        Assert.Equal(new DateTime(2026, 12, 7), task.DueDate);
        Assert.Equal("FREQ=WEEKLY;BYDAY=MO;COUNT=1", task.Recurrence);

        svc = ServiceAt(new DateTime(2026, 12, 7));
        svc.Complete(task); // 3rd of 3
        Assert.Equal(StatusType.Done, task.Status);
        Assert.Equal(3, task.CompletionCount);
        Assert.Equal(new DateTime(2026, 12, 7), task.DueDate); // stays on the last occurrence
    }

    [Fact]
    public void Count_is_consumed_by_skipped_occurrences()
    {
        // Mon Nov 2 with 5 left; completed Nov 24. Nov 9, 16, 23 are skipped, Nov 30 is next.
        var task = NewTask(due: new DateTime(2026, 11, 2), rule: "FREQ=WEEKLY;BYDAY=MO;COUNT=5");
        ServiceAt(Today).Complete(task);

        Assert.Equal(new DateTime(2026, 11, 30), task.DueDate);
        Assert.Equal("FREQ=WEEKLY;BYDAY=MO;COUNT=1", task.Recurrence);
    }

    [Fact]
    public void Count_that_runs_out_while_catching_up_ends_the_series()
    {
        var task = NewTask(due: new DateTime(2026, 11, 2), rule: "FREQ=WEEKLY;BYDAY=MO;COUNT=3");
        ServiceAt(Today).Complete(task);

        Assert.Equal(StatusType.Done, task.Status);
    }

    [Fact]
    public void Completion_mode_count_is_decremented_and_ends_in_Done()
    {
        var task = NewTask(due: Today, rule: "FREQ=DAILY;INTERVAL=7;COUNT=2", repeatFrom: RepeatFrom.Completion);
        var svc = ServiceAt(Today);

        svc.Complete(task);
        Assert.Equal(new DateTime(2026, 12, 1), task.DueDate);
        Assert.Equal("FREQ=DAILY;INTERVAL=7;COUNT=1", task.Recurrence);

        ServiceAt(new DateTime(2026, 12, 1)).Complete(task);
        Assert.Equal(StatusType.Done, task.Status);
    }

    [Fact]
    public void Until_in_the_past_ends_the_series()
    {
        var task = NewTask(due: new DateTime(2026, 11, 23), rule: "FREQ=WEEKLY;BYDAY=MO;UNTIL=20261125T000000Z");
        ServiceAt(new DateTime(2026, 11, 23)).Complete(task);

        Assert.Equal(StatusType.Done, task.Status);
    }

    [Fact]
    public void Until_in_the_future_keeps_going()
    {
        var task = NewTask(due: new DateTime(2026, 11, 23), rule: "FREQ=WEEKLY;BYDAY=MO;UNTIL=20261231T000000Z");
        ServiceAt(new DateTime(2026, 11, 23)).Complete(task);

        Assert.Equal(StatusType.ToDo, task.Status);
        Assert.Equal(new DateTime(2026, 11, 30), task.DueDate);
    }

    // ---- errors leave the task untouched --------------------------------------------

    [Theory]
    [InlineData("not a rule")]
    [InlineData("BYDAY=MO")]
    [InlineData("FREQ=SECONDLY")]
    [InlineData("FREQ=NEVER")]
    public void Invalid_or_unsupported_rule_throws_and_changes_nothing(string rule)
    {
        var task = NewTask(due: Today, rule: rule);

        Assert.Throws<InvalidOperationException>(() => ServiceAt(Today).Complete(task));
        Assert.Equal(StatusType.ToDo, task.Status);
        Assert.Equal(0, task.CompletionCount);
        Assert.Null(task.History.CompletedAt);
        Assert.Equal(Today, task.DueDate);
        Assert.Equal(rule, task.Recurrence);
    }

    [Fact]
    public void Recurring_task_without_any_date_throws_and_changes_nothing()
    {
        var task = NewTask(rule: "FREQ=DAILY");

        Assert.Throws<InvalidOperationException>(() => ServiceAt(Today).Complete(task));
        Assert.Equal(StatusType.ToDo, task.Status);
        Assert.Equal(0, task.CompletionCount);
    }

    // ---- sub-daily rules (hourly, every minute) ------------------------------------

    private static readonly DateTime Nine = Today.AddHours(9);

    [Fact]
    public void Every_five_minutes_moves_to_the_next_slot()
    {
        var task = NewTask(due: Nine, rule: "FREQ=MINUTELY;INTERVAL=5");
        ServiceAt(Nine).Complete(task);

        Assert.Equal(StatusType.ToDo, task.Status);
        Assert.Equal(Nine.AddMinutes(5), task.DueDate);
    }

    [Fact]
    public void Every_minute_is_allowed()
    {
        var task = NewTask(due: Nine, rule: "FREQ=MINUTELY");
        ServiceAt(Nine).Complete(task);

        Assert.Equal(Nine.AddMinutes(1), task.DueDate);
    }

    [Fact]
    public void A_late_sub_daily_task_skips_to_the_next_future_slot()
    {
        var task = NewTask(due: Nine, rule: "FREQ=MINUTELY;INTERVAL=5");
        ServiceAt(Nine.AddMinutes(12)).Complete(task); // missed 09:05 and 09:10

        Assert.Equal(Nine.AddMinutes(15), task.DueDate);
    }

    [Fact]
    public void An_early_sub_daily_task_keeps_the_schedule()
    {
        var task = NewTask(due: Nine, rule: "FREQ=MINUTELY;INTERVAL=5");
        ServiceAt(Nine.AddMinutes(-10)).Complete(task);

        Assert.Equal(Nine.AddMinutes(5), task.DueDate);
    }

    [Fact]
    public void Hourly_from_completion_counts_from_the_minute_it_was_done()
    {
        var task = NewTask(due: Nine, rule: "FREQ=HOURLY;INTERVAL=4", repeatFrom: RepeatFrom.Completion);
        ServiceAt(Nine.AddMinutes(27).AddSeconds(40)).Complete(task);

        Assert.Equal(Nine.AddMinutes(27).AddHours(4), task.DueDate);
    }

    [Fact]
    public void Sub_daily_move_keeps_the_gap_between_scheduled_and_due()
    {
        var task = NewTask(due: Nine.AddHours(1), scheduled: Nine, rule: "FREQ=HOURLY");
        ServiceAt(Nine).Complete(task);

        Assert.Equal(Nine.AddHours(2), task.DueDate);
        Assert.Equal(Nine.AddHours(1), task.ScheduledDate);
    }

    [Fact]
    public void Sub_daily_count_counts_down_and_missed_slots_use_it_up()
    {
        var onTime = NewTask(due: Nine, rule: "FREQ=MINUTELY;INTERVAL=5;COUNT=3");
        ServiceAt(Nine).Complete(onTime);
        Assert.Equal("FREQ=MINUTELY;INTERVAL=5;COUNT=2", onTime.Recurrence);

        // Three slots (09:05, 09:10, 09:15) pass before it is completed, which is all three left.
        var late = NewTask(due: Nine, rule: "FREQ=MINUTELY;INTERVAL=5;COUNT=3");
        ServiceAt(Nine.AddMinutes(12)).Complete(late);
        Assert.Equal(StatusType.Done, late.Status);
    }

    [Fact]
    public void An_every_minute_task_left_for_a_week_can_still_be_completed()
    {
        var task = NewTask(due: Nine.AddDays(-7), rule: "FREQ=MINUTELY");
        ServiceAt(Nine).Complete(task);

        Assert.Equal(Nine.AddMinutes(1), task.DueDate);
    }

    // ---- NextOccurrence ------------------------------------------------------------

    [Fact]
    public void NextOccurrence_returns_the_date_without_modifying_the_task()
    {
        var task = NewTask(due: new DateTime(2026, 11, 23), rule: "FREQ=WEEKLY;BYDAY=MO;COUNT=3");

        var next = ServiceAt(new DateTime(2026, 11, 23)).NextOccurrence(task);

        Assert.Equal(new DateTime(2026, 11, 30), next);
        Assert.Equal(new DateTime(2026, 11, 23), task.DueDate);
        Assert.Equal("FREQ=WEEKLY;BYDAY=MO;COUNT=3", task.Recurrence);
        Assert.Equal(0, task.CompletionCount);
    }

    [Fact]
    public void NextOccurrence_is_null_when_the_rule_is_exhausted()
    {
        var task = NewTask(due: new DateTime(2026, 12, 7), rule: "FREQ=WEEKLY;BYDAY=MO;COUNT=1");

        Assert.Null(ServiceAt(new DateTime(2026, 12, 7)).NextOccurrence(task));
    }
}
