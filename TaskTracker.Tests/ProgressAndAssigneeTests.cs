using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using System.Text.Json.Serialization;
using TaskTracker.Api.Dtos;
using TaskTracker.Api.Model;
using TaskTracker.Api.Service;
using TaskTracker.Tests.Fakes;

namespace TaskTracker.Tests;

/// <summary>Progress (with its target and unit) and the assignee: validation, mapping, recurrence and the workflow (no HTTP, no SQL).</summary>
public class ProgressAndAssigneeRuleTests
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

    private static CreateTaskRequest Create(decimal? progress = null, decimal? target = null, string? unit = null) =>
        new() { Title = "t", Progress = progress, ProgressTarget = target, ProgressUnit = unit };

    private static void AssertInvalid(object model, string field) =>
        Assert.Contains(Validate(model), r => r.MemberNames.Contains(field));

    // ---- progress: validation -----------------------------------------------------------

    [Fact]
    public void A_progress_of_zero_or_more_is_allowed_with_or_without_a_target()
    {
        Assert.Empty(Validate(Create(progress: 0)));
        Assert.Empty(Validate(Create(progress: 120m, target: 300m, unit: "words")));
        Assert.Empty(Validate(Create(progress: 5m)));
    }

    [Fact]
    public void A_negative_progress_is_rejected()
    {
        AssertInvalid(Create(progress: -1m), nameof(TaskInput.Progress));
    }

    [Fact]
    public void A_progress_beyond_the_column_is_rejected()
    {
        AssertInvalid(Create(progress: TaskItem.MaxProgressValue + 1), nameof(TaskInput.Progress));
        Assert.Empty(Validate(Create(progress: TaskItem.MaxProgressValue)));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-3)]
    public void A_target_must_be_above_zero(int target) =>
        AssertInvalid(Create(target: target), nameof(TaskInput.ProgressTarget));

    [Fact]
    public void A_unit_needs_a_progress_or_a_target()
    {
        AssertInvalid(Create(unit: "pages"), nameof(TaskInput.ProgressUnit));
        Assert.Empty(Validate(Create(progress: 2m, unit: "pages")));
        Assert.Empty(Validate(Create(target: 10m, unit: "pages")));
    }

    [Fact]
    public void A_blank_unit_counts_as_none()
    {
        Assert.Empty(Validate(Create(unit: "   ")));
    }

    [Fact]
    public void The_unit_is_limited_to_twenty_characters_after_trimming()
    {
        Assert.Empty(Validate(Create(progress: 1m, unit: "  " + new string('u', TaskItem.MaxProgressUnitLength) + "  ")));
        AssertInvalid(Create(progress: 1m, unit: new string('u', TaskItem.MaxProgressUnitLength + 1)), nameof(TaskInput.ProgressUnit));
    }

    // ---- progress: mapping and percent ------------------------------------------------

    [Fact]
    public void Progress_is_stored_to_four_decimal_places_and_the_unit_trimmed()
    {
        var task = Create(progress: 1.23456m, target: 2m, unit: "  EUR ").ToEntity(Now);

        Assert.Equal(1.2346m, task.Progress);
        Assert.Equal(2m, task.ProgressTarget);
        Assert.Equal("EUR", task.ProgressUnit);
    }

    [Fact]
    public void Progress_percent_is_progress_over_target_rounded_to_one_decimal_and_can_go_over_100()
    {
        Assert.Equal(40.0m, TaskMappings.ProgressPercent(120m, 300m));
        Assert.Equal(150.0m, TaskMappings.ProgressPercent(450m, 300m));
        Assert.Equal(33.3m, TaskMappings.ProgressPercent(1m, 3m));
        Assert.Equal(66.7m, TaskMappings.ProgressPercent(2m, 3m));
    }

    [Fact]
    public void Progress_percent_is_null_when_either_value_is_missing()
    {
        Assert.Null(TaskMappings.ProgressPercent(null, 300m));
        Assert.Null(TaskMappings.ProgressPercent(120m, null));
        Assert.Null(TaskMappings.ProgressPercent(null, null));
    }

    [Fact]
    public void The_response_carries_the_progress_and_its_percent()
    {
        var response = new TaskItem { Title = "t", Progress = 120m, ProgressTarget = 300m, ProgressUnit = "pages" }.ToResponse();

        Assert.Equal((120m, 300m, "pages", 40.0m), (response.Progress, response.ProgressTarget, response.ProgressUnit, response.ProgressPercent));
    }

    // ---- progress: recurrence ---------------------------------------------------------

    private static (FakeTaskRepository Repo, TaskWorkflow Workflow, FixedClock Clock) NewWorld()
    {
        var clock = new FixedClock(Now);
        var repo = new FakeTaskRepository();
        return (repo, new TaskWorkflow(repo, new TaskService(clock), clock), clock);
    }

    private static TaskItem Daily(FakeTaskRepository repo, decimal? progress, decimal? target, string? unit = null)
    {
        var task = repo.Seed("daily");
        task.DueDate = new DateTime(2026, 11, 24, 9, 0, 0);
        task.Recurrence = "FREQ=DAILY";
        task.Progress = progress;
        task.ProgressTarget = target;
        task.ProgressUnit = unit;
        return task;
    }

    [Fact]
    public async Task Completing_a_recurring_task_with_a_target_starts_its_progress_over_and_keeps_the_target_and_unit()
    {
        var (repo, workflow, _) = NewWorld();
        var task = Daily(repo, progress: 120m, target: 300m, unit: "pages");

        Assert.True((await workflow.CompleteAsync(task.Id)).Succeeded);

        Assert.Equal(0m, task.Progress);
        Assert.Equal(300m, task.ProgressTarget);
        Assert.Equal("pages", task.ProgressUnit);
        Assert.Equal(new DateTime(2026, 11, 25, 9, 0, 0), task.DueDate);
    }

    [Fact]
    public async Task Skipping_a_recurring_task_with_a_target_starts_its_progress_over_too()
    {
        var (repo, workflow, _) = NewWorld();
        var task = Daily(repo, progress: 40m, target: 300m);

        Assert.True((await workflow.SkipAsync(task.Id)).Succeeded);

        Assert.Equal(0m, task.Progress);
        Assert.Equal(300m, task.ProgressTarget);
    }

    [Fact]
    public async Task A_counter_without_a_target_keeps_counting_across_occurrences()
    {
        var (repo, workflow, _) = NewWorld();
        var task = Daily(repo, progress: 7m, target: null, unit: "runs");

        Assert.True((await workflow.CompleteAsync(task.Id)).Succeeded);

        Assert.Equal(7m, task.Progress);
        Assert.Equal("runs", task.ProgressUnit);
    }

    [Fact]
    public async Task Completing_a_task_for_good_does_not_touch_its_progress()
    {
        var (repo, workflow, _) = NewWorld();
        var task = repo.Seed("once");
        task.Progress = 120m;
        task.ProgressTarget = 300m;

        Assert.True((await workflow.CompleteAsync(task.Id)).Succeeded);

        Assert.Equal(StatusType.Done, task.Status);
        Assert.Equal(120m, task.Progress);
    }

    [Fact]
    public async Task A_done_task_is_locked_so_its_progress_cannot_change()
    {
        var (repo, workflow, _) = NewWorld();
        var task = repo.Seed("done", StatusType.Done);
        task.Progress = 300m;
        task.ProgressTarget = 300m;

        var result = await workflow.UpdateAsync(task.Id, new UpdateTaskRequest { Title = "done", Status = StatusType.ToDo, Progress = 10m, ProgressTarget = 300m });

        Assert.Equal(ProblemKind.Conflict, result.Problem?.Kind);
        Assert.Equal(300m, task.Progress);
    }

    // ---- assignee ------------------------------------------------------------------------

    [Fact]
    public void The_assignee_is_trimmed_and_blank_becomes_null()
    {
        Assert.Equal("Sam", new CreateTaskRequest { Title = "t", Assignee = "  Sam  " }.ToEntity(Now).Assignee);
        Assert.Null(new CreateTaskRequest { Title = "t", Assignee = "   " }.ToEntity(Now).Assignee);
        Assert.Null(new CreateTaskRequest { Title = "t" }.ToEntity(Now).Assignee);
    }

    [Fact]
    public void The_assignee_is_limited_to_one_hundred_characters_after_trimming()
    {
        Assert.Empty(Validate(new CreateTaskRequest { Title = "t", Assignee = "  " + new string('s', TaskItem.MaxAssigneeLength) + "  " }));
        AssertInvalid(new CreateTaskRequest { Title = "t", Assignee = new string('s', TaskItem.MaxAssigneeLength + 1) }, nameof(TaskInput.Assignee));
        AssertInvalid(new SetTaskAssigneeRequest { Assignee = new string('s', TaskItem.MaxAssigneeLength + 1) }, nameof(SetTaskAssigneeRequest.Assignee));
    }

    [Fact]
    public async Task Setting_the_assignee_of_a_done_task_keeps_updated_at()
    {
        var (repo, workflow, _) = NewWorld();
        var task = repo.Seed("done", StatusType.Done);
        var updatedAt = task.History.UpdatedAt;

        var result = await workflow.SetAssigneeAsync(task.Id, new SetTaskAssigneeRequest { Assignee = "  Sam " });

        Assert.True(result.Succeeded);
        Assert.Equal("Sam", task.Assignee);
        Assert.Equal(StatusType.Done, task.Status);
        Assert.Equal(updatedAt, task.History.UpdatedAt);
    }

    [Fact]
    public async Task A_blank_assignee_clears_it()
    {
        var (repo, workflow, _) = NewWorld();
        var task = repo.Seed("task");
        task.Assignee = "Sam";

        Assert.True((await workflow.SetAssigneeAsync(task.Id, new SetTaskAssigneeRequest { Assignee = "  " })).Succeeded);

        Assert.Null(task.Assignee);
    }

    [Fact]
    public async Task Setting_the_assignee_of_a_missing_task_is_not_found()
    {
        var (_, workflow, _) = NewWorld();

        var result = await workflow.SetAssigneeAsync(5, new SetTaskAssigneeRequest { Assignee = "Sam" });

        Assert.Equal(ProblemKind.NotFound, result.Problem?.Kind);
    }

    [Fact]
    public async Task Setting_the_assignee_with_a_stale_if_match_is_refused_and_changes_nothing()
    {
        var (repo, workflow, _) = NewWorld();
        var task = repo.Seed("task");
        task.RowVersion = [0, 0, 0, 0, 0, 0, 0, 1];

        var result = await workflow.SetAssigneeAsync(task.Id, new SetTaskAssigneeRequest { Assignee = "Sam" }, "\"0000000000000002\"");

        Assert.Equal(ProblemKind.PreconditionFailed, result.Problem?.Kind);
        Assert.Null(task.Assignee);
    }

    [Fact]
    public void A_patch_keeps_clears_or_sets_the_new_fields()
    {
        var task = new TaskItem { Title = "t", Progress = 2m, ProgressTarget = 10m, ProgressUnit = "pages", Assignee = "Sam" };

        var kept = task.ToUpdateRequest();
        JsonSerializer.Deserialize<TaskPatchRequest>("""{ "title": "x" }""", Json)!.ApplyTo(kept);
        Assert.Equal((2m, 10m, "pages", "Sam"), (kept.Progress, kept.ProgressTarget, kept.ProgressUnit, kept.Assignee));

        var cleared = task.ToUpdateRequest();
        JsonSerializer.Deserialize<TaskPatchRequest>("""{ "progress": null, "progressTarget": null, "progressUnit": null, "assignee": null }""", Json)!.ApplyTo(cleared);
        Assert.Equal((null, null, null, null), (cleared.Progress, cleared.ProgressTarget, cleared.ProgressUnit, cleared.Assignee));

        var set = task.ToUpdateRequest();
        JsonSerializer.Deserialize<TaskPatchRequest>("""{ "progress": 5, "progressTarget": 8, "progressUnit": "km", "assignee": "Ana" }""", Json)!.ApplyTo(set);
        Assert.Equal((5m, 8m, "km", "Ana"), (set.Progress, set.ProgressTarget, set.ProgressUnit, set.Assignee));
    }
}
