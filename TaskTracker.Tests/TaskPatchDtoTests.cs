using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using System.Text.Json.Serialization;
using TaskTracker.Api.Dtos;
using TaskTracker.Api.Model;

namespace TaskTracker.Tests;

/// <summary>The merge patch DTO on its own: telling "left out" from null, and laying a patch over a task.</summary>
public class TaskPatchDtoTests
{
    private static readonly DateTime Now = new(2026, 11, 24, 9, 0, 0);

    // The settings MVC reads request bodies with.
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(allowIntegerValues: false) },
    };

    private static TaskPatchRequest Parse(string json) => JsonSerializer.Deserialize<TaskPatchRequest>(json, Json)!;

    // A task with every editable field filled in.
    private static TaskItem FullTask()
    {
        var task = new TaskItem
        {
            Id = 7,
            Title = "Water the plants",
            Description = "The ones on the balcony",
            Status = StatusType.InProgress,
            Priority = 4,
            Tags = ["home", "garden"],
            ParentId = 3,
            LinkedTaskId = 2,
            DueDate = new DateTime(2026, 12, 1, 17, 0, 0),
            ScheduledDate = new DateTime(2026, 11, 30, 9, 0, 0),
            Recurrence = "FREQ=WEEKLY;BYDAY=TU",
            RepeatFrom = RepeatFrom.Completion,
            CompletionCount = 2,
            History = new HistoryModel { CreatedAt = Now.AddDays(-10), UpdatedAt = Now.AddDays(-1), CompletedAt = Now.AddDays(-7) },
        };
        task.SetGroups([5, 1]);
        return task;
    }

    private static string Wire(TaskResponse response) => JsonSerializer.Serialize(response, Json);

    // ---- absent vs null ------------------------------------------------------------

    [Fact]
    public void Fields_left_out_are_not_set()
    {
        var patch = Parse("{}");

        foreach (var property in typeof(TaskPatchRequest).GetProperties())
            Assert.False(patch.IsSet(property.Name), property.Name);
    }

    [Fact]
    public void A_field_sent_as_null_is_set_to_null()
    {
        var patch = Parse("""{ "priority": null, "tags": null, "dueDate": null }""");

        Assert.True(patch.IsSet(nameof(TaskPatchRequest.Priority)));
        Assert.True(patch.IsSet(nameof(TaskPatchRequest.Tags)));
        Assert.True(patch.IsSet(nameof(TaskPatchRequest.DueDate)));
        Assert.Null(patch.Priority);
        Assert.Null(patch.Tags);
        Assert.False(patch.IsSet(nameof(TaskPatchRequest.Description)));
    }

    [Fact]
    public void Field_names_ignore_case_like_the_rest_of_the_api()
    {
        var patch = Parse("""{ "Status": "InProgress", "PRIORITY": 3 }""");

        Assert.True(patch.IsSet(nameof(TaskPatchRequest.Status)));
        Assert.Equal(StatusType.InProgress, patch.Status);
        Assert.Equal(3, patch.Priority);
    }

    // ---- laying a patch over the current state --------------------------------------

    [Fact]
    public void The_current_state_as_an_update_changes_nothing_but_updatedAt()
    {
        var task = FullTask();
        var before = task.ToResponse();

        task.ToUpdateRequest().ApplyTo(task, Now);

        Assert.Equal(Wire(before with { UpdatedAt = Now }), Wire(task.ToResponse()));
    }

    [Fact]
    public void Every_field_a_put_can_set_can_also_be_patched()
    {
        // Guards against adding a field to TaskInput/UpdateTaskRequest and forgetting the patch.
        var patchable = typeof(TaskPatchRequest).GetProperties().Select(p => p.Name).ToHashSet();

        foreach (var property in typeof(UpdateTaskRequest).GetProperties().Where(p => p.CanWrite))
            Assert.Contains(property.Name, patchable);
    }

    [Fact]
    public void An_empty_patch_keeps_everything()
    {
        var task = FullTask();
        var merged = task.ToUpdateRequest();

        Parse("{}").ApplyTo(merged);

        merged.ApplyTo(task, Now);
        Assert.Equal(Wire(FullTask().ToResponse() with { UpdatedAt = Now }), Wire(task.ToResponse()));
    }

    [Fact]
    public void A_patch_replaces_what_it_sends_clears_its_nulls_and_keeps_the_rest()
    {
        var merged = FullTask().ToUpdateRequest();

        Parse("""
            { "title": "Water all the plants", "status": "ToDo", "priority": null, "tags": ["indoor"],
              "groupIds": null, "parentId": null, "recurrence": null, "repeatFrom": null }
            """).ApplyTo(merged);

        Assert.Equal("Water all the plants", merged.Title);
        Assert.Equal(StatusType.ToDo, merged.Status);
        Assert.Null(merged.Priority);
        Assert.Equal(["indoor"], merged.Tags!);
        Assert.Null(merged.GroupIds);
        Assert.Null(merged.ParentId);
        Assert.Null(merged.Recurrence);
        Assert.Equal(RepeatFrom.Schedule, merged.RepeatFrom); // null = back to the default

        // Left out, so kept.
        Assert.Equal("The ones on the balcony", merged.Description);
        Assert.Equal(2, merged.LinkedTaskId);
        Assert.Equal(new DateTime(2026, 12, 1, 17, 0, 0), merged.DueDate);
        Assert.Equal(new DateTime(2026, 11, 30, 9, 0, 0), merged.ScheduledDate);
    }

    [Fact]
    public void Title_and_status_cannot_be_cleared()
    {
        var patch = Parse("""{ "title": null, "status": null }""");
        var results = patch.Validate(new ValidationContext(patch)).ToList();

        Assert.Contains(results, r => r.MemberNames.Contains(nameof(TaskPatchRequest.Title)));
        Assert.Contains(results, r => r.MemberNames.Contains(nameof(TaskPatchRequest.Status)));
    }
}
