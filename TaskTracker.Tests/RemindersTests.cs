using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using System.Text.Json.Serialization;
using TaskTracker.Api.Dtos;
using TaskTracker.Api.Model;
using TaskTracker.Api.Service;
using TaskTracker.Tests.Fakes;

namespace TaskTracker.Tests;

/// <summary>Reminders: validation, merging, sorting, the times they fire at and what a recurrence does to them (no HTTP, no SQL).</summary>
public class ReminderRuleTests
{
    private static readonly DateTime Now = new(2026, 11, 24, 9, 0, 0);

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    private static List<ValidationResult> Validate(object model)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(model, new ValidationContext(model), results, validateAllProperties: true);
        return results;
    }

    private static ReminderDto R(int? minutes, ReminderAnchor? of = null) => new() { MinutesBefore = minutes, Of = of };

    private static CreateTaskRequest Create(params ReminderDto[] reminders) => new() { Title = "t", Reminders = [.. reminders] };

    private static void AssertInvalid(object model, string field) =>
        Assert.Contains(Validate(model), r => r.MemberNames.Contains(field));

    // ---- validation -------------------------------------------------------------------

    [Fact]
    public void Valid_reminders_pass_including_the_bounds()
    {
        Assert.Empty(Validate(Create(R(0), R(525600, ReminderAnchor.Scheduled), R(60, ReminderAnchor.Due))));
        Assert.Empty(Validate(new UpdateTaskRequest { Title = "t", Status = StatusType.ToDo, Reminders = [R(15)] }));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(525601)]
    public void Minutes_outside_zero_to_one_year_are_rejected(int minutes) =>
        AssertInvalid(Create(R(minutes)), nameof(TaskInput.Reminders));

    [Fact]
    public void Missing_minutes_is_rejected()
    {
        var results = Validate(Create(R(null)));

        Assert.Contains(results, r => r.ErrorMessage!.Contains("minutesBefore is required"));
    }

    [Fact]
    public void A_null_entry_and_an_unknown_anchor_are_rejected()
    {
        AssertInvalid(new CreateTaskRequest { Title = "t", Reminders = [null!] }, nameof(TaskInput.Reminders));
        AssertInvalid(Create(R(60, (ReminderAnchor)7)), nameof(TaskInput.Reminders));
    }

    [Fact]
    public void At_most_five_distinct_reminders_are_allowed()
    {
        var six = Enumerable.Range(1, 6).Select(i => R(i * 10)).ToArray();
        AssertInvalid(Create(six), nameof(TaskInput.Reminders));
        Assert.Empty(Validate(Create(six.Take(5).ToArray())));
    }

    [Fact]
    public void Duplicates_are_merged_before_the_limit_is_counted()
    {
        // Seven entries, but five distinct reminders: 60 is sent twice (once with the default anchor, Due), and 10 twice.
        var reminders = new[] { R(10), R(20), R(30), R(40), R(60, ReminderAnchor.Due), R(60), R(10) };

        Assert.Empty(Validate(Create(reminders)));
    }

    [Fact]
    public void An_update_is_checked_with_the_same_rules_as_a_create()
    {
        AssertInvalid(new UpdateTaskRequest { Title = "t", Status = StatusType.ToDo, Reminders = [R(-5)] }, nameof(TaskInput.Reminders));
    }

    // ---- merging and sorting -----------------------------------------------------------

    [Fact]
    public void Of_defaults_to_Due_duplicates_merge_and_the_list_is_sorted()
    {
        var stored = Create(
            R(1440, ReminderAnchor.Scheduled),
            R(60, ReminderAnchor.Scheduled),
            R(60),
            R(60, ReminderAnchor.Due),
            R(0, ReminderAnchor.Scheduled)).ToEntity(Now).Reminders;

        Assert.Equal(
            [
                new Reminder(0, ReminderAnchor.Scheduled),
                new Reminder(60, ReminderAnchor.Due),
                new Reminder(60, ReminderAnchor.Scheduled),
                new Reminder(1440, ReminderAnchor.Scheduled),
            ],
            stored);
    }

    // ---- the times they fire at --------------------------------------------------------

    [Fact]
    public void Reminder_times_are_the_dates_minus_the_minutes_sorted_for_Due_and_Scheduled()
    {
        var task = new TaskItem
        {
            Title = "t",
            DueDate = new DateTime(2026, 12, 1, 9, 0, 0),
            ScheduledDate = new DateTime(2026, 11, 30, 17, 0, 0),
            Reminders = [new Reminder(60, ReminderAnchor.Due), new Reminder(1440, ReminderAnchor.Scheduled), new Reminder(0, ReminderAnchor.Due)],
        };

        var response = task.ToResponse();

        Assert.Equal(
            [
                new DateTime(2026, 11, 29, 17, 0, 0), // scheduled, a day before
                new DateTime(2026, 12, 1, 8, 0, 0),   // due, an hour before
                new DateTime(2026, 12, 1, 9, 0, 0),   // due
            ],
            response.ReminderTimes);
        Assert.Equal(3, response.Reminders.Count);
        Assert.Equal(ReminderAnchor.Due, response.Reminders[0].Of);
    }

    [Fact]
    public void A_reminder_whose_date_the_task_does_not_have_has_no_time()
    {
        var task = new TaskItem
        {
            Title = "t",
            DueDate = new DateTime(2026, 12, 1, 9, 0, 0),
            Reminders = [new Reminder(60, ReminderAnchor.Scheduled), new Reminder(60, ReminderAnchor.Due)],
        };

        // Still stored and returned, but it has no time: only the due reminder fires.
        Assert.Equal(2, task.ToResponse().Reminders.Count);
        Assert.Equal([new DateTime(2026, 12, 1, 8, 0, 0)], task.ToResponse().ReminderTimes);
    }

    [Fact]
    public void A_reminder_that_would_fall_before_year_one_has_no_time_and_does_not_throw()
    {
        var task = new TaskItem { Title = "t", DueDate = new DateTime(1, 1, 1, 0, 30, 0), Reminders = [new Reminder(60, ReminderAnchor.Due)] };

        Assert.Empty(task.ToResponse().ReminderTimes);
    }

    // ---- what a recurrence does to them ------------------------------------------------

    [Fact]
    public async Task A_recurring_task_s_reminders_follow_it_when_it_is_completed()
    {
        var clock = new FixedClock(Now);
        var repo = new FakeTaskRepository();
        var task = repo.Seed("daily");
        task.DueDate = new DateTime(2026, 11, 24, 9, 0, 0);
        task.Recurrence = "FREQ=DAILY";
        task.Reminders = [new Reminder(60, ReminderAnchor.Due)];

        var before = task.ToResponse().ReminderTimes;
        var result = await new TaskWorkflow(repo, new TaskService(clock), clock).CompleteAsync(task.Id);

        Assert.True(result.Succeeded);
        Assert.Equal([new DateTime(2026, 11, 24, 8, 0, 0)], before);
        Assert.Equal(new DateTime(2026, 11, 25, 9, 0, 0), task.DueDate);
        Assert.Equal([new DateTime(2026, 11, 25, 8, 0, 0)], task.ToResponse().ReminderTimes);
        Assert.Equal(new Reminder(60, ReminderAnchor.Due), Assert.Single(task.Reminders));
    }

    // ---- workflow: the list is replaced as a whole ------------------------------------

    [Fact]
    public async Task Updating_a_task_replaces_its_reminders_and_leaving_them_out_clears_them()
    {
        var clock = new FixedClock(Now);
        var repo = new FakeTaskRepository();
        var task = repo.Seed("task");
        task.Reminders = [new Reminder(5, ReminderAnchor.Due)];
        var workflow = new TaskWorkflow(repo, new TaskService(clock), clock);

        Assert.True((await workflow.UpdateAsync(task.Id, new UpdateTaskRequest { Title = "task", Status = StatusType.ToDo, Reminders = [R(15, ReminderAnchor.Scheduled)] })).Succeeded);
        Assert.Equal([new Reminder(15, ReminderAnchor.Scheduled)], task.Reminders);

        Assert.True((await workflow.UpdateAsync(task.Id, new UpdateTaskRequest { Title = "task", Status = StatusType.ToDo })).Succeeded);
        Assert.Empty(task.Reminders);
    }

    // ---- PATCH: absent keeps, null clears, a value replaces ----------------------------

    [Fact]
    public void A_patch_keeps_clears_or_replaces_reminders()
    {
        var task = new TaskItem { Title = "t", Reminders = [new Reminder(60, ReminderAnchor.Due)] };

        var kept = task.ToUpdateRequest();
        JsonSerializer.Deserialize<TaskPatchRequest>("""{ "title": "x" }""", Json)!.ApplyTo(kept);
        Assert.Equal(new Reminder(60, ReminderAnchor.Due), Assert.Single(kept.Reminders!.ToReminders()));

        var cleared = task.ToUpdateRequest();
        JsonSerializer.Deserialize<TaskPatchRequest>("""{ "reminders": null }""", Json)!.ApplyTo(cleared);
        Assert.Null(cleared.Reminders);

        var replaced = task.ToUpdateRequest();
        JsonSerializer.Deserialize<TaskPatchRequest>("""{ "reminders": [ { "minutesBefore": 30 } ] }""", Json)!.ApplyTo(replaced);
        Assert.Equal([new Reminder(30, ReminderAnchor.Due)], replaced.Reminders!.ToReminders());
    }
}
