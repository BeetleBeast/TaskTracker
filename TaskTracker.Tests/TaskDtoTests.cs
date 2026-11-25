using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using System.Text.Json.Serialization;
using TaskTracker.Api.Dtos;
using TaskTracker.Api.Model;

namespace TaskTracker.Tests;

public class TaskDtoTests
{
    private static readonly DateTime Now = new(2026, 11, 24, 9, 0, 0);

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(allowIntegerValues: false) },
    };

    // Runs the same checks MVC runs on a request body: attributes first, then IValidatableObject.
    private static List<ValidationResult> Validate(object model)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(model, new ValidationContext(model), results, validateAllProperties: true);
        return results;
    }

    private static CreateTaskRequest Create(Action<CreateTaskRequest>? tweak = null)
    {
        var request = new CreateTaskRequest { Title = "Water the plants" };
        tweak?.Invoke(request);
        return request;
    }

    private static UpdateTaskRequest Update(Action<UpdateTaskRequest>? tweak = null)
    {
        var request = new UpdateTaskRequest { Title = "Water the plants", Status = StatusType.ToDo };
        tweak?.Invoke(request);
        return request;
    }

    private static void AssertInvalid(object model, string member) =>
        Assert.Contains(Validate(model), r => r.MemberNames.Contains(member));

    // ---- validation ----------------------------------------------------------------

    [Fact]
    public void A_minimal_create_request_is_valid() => Assert.Empty(Validate(Create()));

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Blank_title_is_rejected(string title) =>
        AssertInvalid(Create(r => r.Title = title), nameof(TaskInput.Title));

    [Fact]
    public void Title_over_200_characters_is_rejected() =>
        AssertInvalid(Create(r => r.Title = new string('x', 201)), nameof(TaskInput.Title));

    [Theory]
    [InlineData(0)]
    [InlineData(11)]
    public void Priority_outside_1_to_10_is_rejected(int priority) =>
        AssertInvalid(Create(r => r.Priority = priority), nameof(TaskInput.Priority));

    [Fact]
    public void Scheduled_after_due_is_rejected() =>
        AssertInvalid(
            Create(r => { r.DueDate = new DateTime(2026, 11, 25); r.ScheduledDate = new DateTime(2026, 11, 26); }),
            nameof(TaskInput.ScheduledDate));

    [Fact]
    public void Scheduled_equal_to_or_before_due_is_fine()
    {
        Assert.Empty(Validate(Create(r => { r.DueDate = new DateTime(2026, 11, 25); r.ScheduledDate = new DateTime(2026, 11, 25); })));
        Assert.Empty(Validate(Create(r => { r.DueDate = new DateTime(2026, 11, 25); r.ScheduledDate = new DateTime(2026, 11, 20); })));
    }

    [Fact]
    public void Recurrence_without_any_date_is_rejected() =>
        AssertInvalid(Create(r => r.Recurrence = "FREQ=WEEKLY;BYDAY=MO"), nameof(TaskInput.Recurrence));

    [Fact]
    public void Recurrence_with_a_scheduled_date_only_is_fine() =>
        Assert.Empty(Validate(Create(r => { r.Recurrence = "FREQ=WEEKLY;BYDAY=MO"; r.ScheduledDate = new DateTime(2026, 11, 30); })));

    [Theory]
    [InlineData("not a rule")]
    [InlineData("BYDAY=MO")]
    [InlineData("FREQ=SECONDLY")]
    [InlineData("FREQ=WEEKLY;COUNT=0")]
    public void Unusable_recurrence_rule_is_rejected(string rule) =>
        AssertInvalid(Create(r => { r.Recurrence = rule; r.DueDate = new DateTime(2026, 11, 30); }), nameof(TaskInput.Recurrence));

    [Theory]
    [InlineData("FREQ=MINUTELY")]
    [InlineData("FREQ=MINUTELY;INTERVAL=30")]
    [InlineData("FREQ=HOURLY;INTERVAL=4")]
    public void Sub_daily_recurrence_down_to_every_minute_is_fine(string rule) =>
        Assert.Empty(Validate(Create(r => { r.Recurrence = rule; r.DueDate = new DateTime(2026, 11, 30, 9, 0, 0); })));

    [Fact]
    public void Blank_recurrence_counts_as_none() =>
        Assert.Empty(Validate(Create(r => r.Recurrence = "  ")));

    [Fact]
    public void Blank_tag_is_rejected() =>
        AssertInvalid(Create(r => r.Tags = ["home", " "]), nameof(TaskInput.Tags));

    [Fact]
    public void More_than_20_tags_is_rejected() =>
        AssertInvalid(Create(r => r.Tags = Enumerable.Range(0, 21).Select(i => $"t{i}").ToList()), nameof(TaskInput.Tags));

    [Theory]
    [InlineData(StatusType.Backlog, true)]
    [InlineData(StatusType.ToDo, true)]
    [InlineData(StatusType.InProgress, false)]
    [InlineData(StatusType.Done, false)]
    [InlineData(StatusType.Cancelled, false)]
    public void A_new_task_may_only_start_as_Backlog_or_ToDo(StatusType status, bool allowed)
    {
        var results = Validate(Create(r => r.Status = status));
        Assert.Equal(allowed, results.Count == 0);
    }

    [Theory]
    [InlineData(StatusType.Backlog, true)]
    [InlineData(StatusType.ToDo, true)]
    [InlineData(StatusType.InProgress, true)]
    [InlineData(StatusType.Cancelled, true)]
    [InlineData(StatusType.Done, false)]
    public void An_update_cannot_set_Done(StatusType status, bool allowed)
    {
        var results = Validate(Update(r => r.Status = status));
        Assert.Equal(allowed, results.Count == 0);
    }

    // ---- JSON binding --------------------------------------------------------------

    [Fact]
    public void Create_request_without_tags_deserializes_and_validates()
    {
        var request = JsonSerializer.Deserialize<CreateTaskRequest>("""{ "title": "Minimal" }""", Json)!;

        Assert.Null(request.Tags);
        Assert.Empty(Validate(request));
    }

    [Fact]
    public void Enums_are_read_by_name()
    {
        var request = JsonSerializer.Deserialize<UpdateTaskRequest>(
            """{ "title": "x", "status": "InProgress", "repeatFrom": "Completion" }""", Json)!;

        Assert.Equal(StatusType.InProgress, request.Status);
        Assert.Equal(RepeatFrom.Completion, request.RepeatFrom);
    }

    [Fact]
    public void Enums_as_numbers_are_rejected() =>
        Assert.Throws<JsonException>(() =>
            JsonSerializer.Deserialize<UpdateTaskRequest>("""{ "title": "x", "status": 2 }""", Json));

    [Fact]
    public void Update_without_status_is_rejected_instead_of_silently_resetting_it() =>
        Assert.Throws<JsonException>(() =>
            JsonSerializer.Deserialize<UpdateTaskRequest>("""{ "title": "x" }""", Json));

    [Fact]
    public void Fields_the_server_owns_are_ignored_if_a_client_sends_them()
    {
        var request = JsonSerializer.Deserialize<CreateTaskRequest>(
            """{ "title": "x", "id": 99, "completionCount": 7, "history": { "createdAt": "2000-01-01T00:00:00" } }""", Json)!;
        var task = request.ToEntity(Now);

        Assert.Equal(0, task.Id);
        Assert.Equal(0, task.CompletionCount);
        Assert.Equal(Now, task.History.CreatedAt);
    }

    // ---- mapping -------------------------------------------------------------------

    [Fact]
    public void ToEntity_copies_every_field_and_sets_server_values()
    {
        var request = new CreateTaskRequest
        {
            Title = "  Water the plants  ",
            Description = "  Balcony first ",
            Status = StatusType.Backlog,
            Priority = 4,
            Tags = [" home ", "Weekly", "HOME"],
            ParentId = 12,
            DueDate = new DateTime(2026, 11, 27, 17, 0, 0, DateTimeKind.Utc),
            ScheduledDate = new DateTime(2026, 11, 25, 0, 0, 0, DateTimeKind.Local),
            Recurrence = " FREQ=WEEKLY;BYDAY=FR ",
            RepeatFrom = RepeatFrom.Completion,
        };

        var task = request.ToEntity(Now);

        Assert.Equal(0, task.Id);
        Assert.Equal("Water the plants", task.Title);
        Assert.Equal("Balcony first", task.Description);
        Assert.Equal(StatusType.Backlog, task.Status);
        Assert.Equal(4, task.Priority);
        Assert.Equal(["home", "Weekly"], task.Tags);
        Assert.Equal(12, task.ParentId);
        Assert.Equal(new DateTime(2026, 11, 27, 17, 0, 0), task.DueDate);
        Assert.Equal(DateTimeKind.Unspecified, task.DueDate!.Value.Kind);
        Assert.Equal(DateTimeKind.Unspecified, task.ScheduledDate!.Value.Kind);
        Assert.Equal("FREQ=WEEKLY;BYDAY=FR", task.Recurrence);
        Assert.Equal(RepeatFrom.Completion, task.RepeatFrom);
        Assert.Equal(0, task.CompletionCount);
        Assert.Equal(Now, task.History.CreatedAt);
        Assert.Equal(Now, task.History.UpdatedAt);
        Assert.Null(task.History.CompletedAt);
    }

    [Fact]
    public void ToEntity_turns_blank_optional_text_into_null_and_missing_tags_into_empty()
    {
        var task = Create(r => { r.Description = "   "; r.Recurrence = ""; r.Tags = null; }).ToEntity(Now);

        Assert.Null(task.Description);
        Assert.Null(task.Recurrence);
        Assert.Empty(task.Tags);
        Assert.Equal(StatusType.ToDo, task.Status);
    }

    [Fact]
    public void ApplyTo_replaces_editable_fields_and_leaves_server_owned_ones_alone()
    {
        var created = new DateTime(2026, 11, 1, 8, 0, 0);
        var completed = new DateTime(2026, 11, 20, 8, 0, 0);
        var task = new TaskItem
        {
            Id = 42,
            Title = "Old",
            Description = "old description",
            Status = StatusType.ToDo,
            Priority = 9,
            Tags = ["old"],
            CompletionCount = 5,
            History = new HistoryModel { CreatedAt = created, UpdatedAt = created, CompletedAt = completed },
        };

        new UpdateTaskRequest { Title = "New", Status = StatusType.InProgress }.ApplyTo(task, Now);

        // replaced (a PUT clears what it leaves out)
        Assert.Equal("New", task.Title);
        Assert.Equal(StatusType.InProgress, task.Status);
        Assert.Null(task.Description);
        Assert.Null(task.Priority);
        Assert.Empty(task.Tags);
        // untouched
        Assert.Equal(42, task.Id);
        Assert.Equal(5, task.CompletionCount);
        Assert.Equal(created, task.History.CreatedAt);
        Assert.Equal(completed, task.History.CompletedAt);
        // refreshed
        Assert.Equal(Now, task.History.UpdatedAt);
    }

    [Fact]
    public void ToResponse_flattens_the_entity()
    {
        var task = new TaskItem
        {
            Id = 7,
            Title = "T",
            Status = StatusType.Done,
            Tags = ["a"],
            CompletionCount = 3,
            Recurrence = "FREQ=DAILY",
            RepeatFrom = RepeatFrom.Completion,
            History = new HistoryModel { CreatedAt = Now.AddDays(-2), UpdatedAt = Now.AddDays(-1), CompletedAt = Now },
        };

        var response = task.ToResponse();

        Assert.Equal(7, response.Id);
        Assert.Equal("T", response.Title);
        Assert.Equal(StatusType.Done, response.Status);
        Assert.Equal(["a"], response.Tags);
        Assert.Equal(3, response.CompletionCount);
        Assert.Equal("FREQ=DAILY", response.Recurrence);
        Assert.Equal(RepeatFrom.Completion, response.RepeatFrom);
        Assert.Equal(Now.AddDays(-2), response.CreatedAt);
        Assert.Equal(Now.AddDays(-1), response.UpdatedAt);
        Assert.Equal(Now, response.CompletedAt);
    }

    [Fact]
    public void Response_serializes_enums_as_names_and_exposes_no_nested_history()
    {
        var json = JsonSerializer.Serialize(new TaskItem { Id = 1, Title = "T", Status = StatusType.InProgress }.ToResponse(), Json);

        Assert.Contains("\"status\":\"InProgress\"", json);
        Assert.Contains("\"repeatFrom\":\"Schedule\"", json);
        Assert.DoesNotContain("history", json, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("\"createdAt\"", json);
    }
}
