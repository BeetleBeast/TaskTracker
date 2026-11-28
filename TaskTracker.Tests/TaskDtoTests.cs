using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using System.Text.Json.Serialization;
using TaskTracker.Api.Dtos;
using TaskTracker.Api.Model;
using TaskTracker.Api.Repositories;
using TaskTracker.Api.Service;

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
    [InlineData(StatusType.Backlog)]
    [InlineData(StatusType.ToDo)]
    [InlineData(StatusType.InProgress)]
    [InlineData(StatusType.Waiting)]
    [InlineData(StatusType.InReview)]
    [InlineData(StatusType.Done)]
    [InlineData(StatusType.Cancelled)]
    public void A_new_task_may_start_in_any_status(StatusType status) =>
        Assert.Empty(Validate(Create(r => r.Status = status)));

    [Fact]
    public void A_repeating_task_cannot_be_created_as_Done() =>
        AssertInvalid(Create(r => { r.Status = StatusType.Done; r.DueDate = Now; r.Recurrence = "FREQ=WEEKLY"; }), "Status");

    [Theory]
    [InlineData(StatusType.ToDo)]
    [InlineData(StatusType.Cancelled)]
    public void CompletedAt_is_only_for_a_task_created_as_Done(StatusType status) =>
        AssertInvalid(Create(r => { r.Status = status; r.CompletedAt = Now.AddDays(-1); }), "CompletedAt");

    [Fact]
    public void A_wait_is_only_for_a_task_created_as_Waiting()
    {
        AssertInvalid(Create(r => r.WaitingOn = "Sam"), "WaitingOn");
        Assert.Empty(Validate(Create(r => { r.Status = StatusType.Waiting; r.WaitingOn = "Sam"; r.FollowUpDate = Now; })));
    }

    [Fact]
    public void ToEntity_of_a_Done_task_counts_one_completion_with_its_own_dates()
    {
        var completedAt = new DateTime(2025, 3, 1, 12, 0, 0, DateTimeKind.Utc);
        var withDate = Create(r => { r.Status = StatusType.Done; r.CompletedAt = completedAt; }).ToEntity(Now);
        var withoutDate = Create(r => r.Status = StatusType.Done).ToEntity(Now);

        Assert.Equal(1, withDate.CompletionCount);
        Assert.Equal(new DateTime(2025, 3, 1, 12, 0, 0), withDate.History.CompletedAt);
        Assert.Equal(DateTimeKind.Unspecified, withDate.History.CompletedAt!.Value.Kind);
        Assert.Equal(withDate.History.CompletedAt, withDate.History.CreatedAt); // not created after it was completed
        Assert.Equal(Now, withDate.History.UpdatedAt);

        Assert.Equal(1, withoutDate.CompletionCount);
        Assert.Null(withoutDate.History.CompletedAt); // never "now": the date isn't known
        Assert.Equal(Now, withoutDate.History.CreatedAt);
    }

    [Fact]
    public void ToEntity_keeps_a_createdAt_sent_with_the_request()
    {
        var task = Create(r => r.CreatedAt = new DateTime(2024, 1, 2, 3, 4, 5)).ToEntity(Now);

        Assert.Equal(new DateTime(2024, 1, 2, 3, 4, 5), task.History.CreatedAt);
        Assert.Equal(Now, task.History.UpdatedAt);
        Assert.Equal(0, task.CompletionCount);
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

    // ---- groups --------------------------------------------------------------------

    [Fact]
    public void More_than_20_distinct_groups_is_rejected_but_duplicates_do_not_count()
    {
        AssertInvalid(Create(r => r.GroupIds = Enumerable.Range(1, 21).ToList()), nameof(TaskInput.GroupIds));
        Assert.Empty(Validate(Create(r => r.GroupIds = Enumerable.Range(1, 20).Concat(Enumerable.Range(1, 20)).ToList())));
    }

    [Fact]
    public void Create_request_without_groupIds_deserializes_and_validates()
    {
        var request = JsonSerializer.Deserialize<CreateTaskRequest>("""{ "title": "Minimal" }""", Json)!;

        Assert.Null(request.GroupIds);
        Assert.Empty(Validate(request));
        Assert.Empty(request.ToEntity(Now).Memberships);
    }

    [Fact]
    public void ToEntity_turns_groupIds_into_sorted_memberships_without_duplicates()
    {
        var task = Create(r => r.GroupIds = [9, 3, 9, 5]).ToEntity(Now);

        Assert.Equal([3, 5, 9], task.Memberships.Select(m => m.GroupId));
        Assert.Equal([3, 5, 9], task.ToResponse().GroupIds);
    }

    [Fact]
    public void ApplyTo_replaces_memberships_keeping_the_ones_that_stay_and_clears_when_left_out()
    {
        var kept = new TaskGroup { TaskId = 42, GroupId = 2 };
        var task = new TaskItem
        {
            Id = 42,
            Title = "Old",
            Memberships = [new TaskGroup { TaskId = 42, GroupId = 1 }, kept],
        };

        Update(r => r.GroupIds = [2, 7]).ApplyTo(task, Now);

        Assert.Equal([2, 7], task.Memberships.Select(m => m.GroupId).Order());
        Assert.Same(kept, task.Memberships.Single(m => m.GroupId == 2));

        Update().ApplyTo(task, Now);

        Assert.Empty(task.Memberships);
    }

    [Fact]
    public void SetGroups_does_not_touch_the_task_otherwise()
    {
        var task = new TaskItem { Id = 1, Title = "T", Status = StatusType.Done, History = new HistoryModel { CreatedAt = Now, UpdatedAt = Now } };

        task.SetGroups([4, 4, 2]);

        Assert.Equal([2, 4], task.Memberships.Select(m => m.GroupId));
        Assert.Equal(StatusType.Done, task.Status);
        Assert.Equal(Now, task.History.UpdatedAt);
    }

    [Fact]
    public void Response_serializes_group_ids_as_a_list()
    {
        var task = new TaskItem { Id = 1, Title = "T", Memberships = [new TaskGroup { GroupId = 8 }, new TaskGroup { GroupId = 3 }] };

        Assert.Contains("\"groupIds\":[3,8]", JsonSerializer.Serialize(task.ToResponse(), Json));
    }

    [Fact]
    public void Set_groups_request_needs_a_list_and_allows_at_most_20_groups()
    {
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<SetTaskGroupsRequest>("{}", Json));

        var empty = JsonSerializer.Deserialize<SetTaskGroupsRequest>("""{ "groupIds": [] }""", Json)!;
        Assert.Empty(Validate(empty));

        AssertInvalid(new SetTaskGroupsRequest { GroupIds = Enumerable.Range(1, 21).ToList() }, nameof(SetTaskGroupsRequest.GroupIds));
    }

    [Fact]
    public void A_minimal_group_request_is_valid() =>
        Assert.Empty(Validate(new GroupRequest { Name = "coding" }));

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Blank_group_name_is_rejected(string name) =>
        AssertInvalid(new GroupRequest { Name = name }, nameof(GroupRequest.Name));

    [Fact]
    public void Group_name_and_description_have_length_limits()
    {
        AssertInvalid(new GroupRequest { Name = new string('x', 101) }, nameof(GroupRequest.Name));
        Assert.Empty(Validate(new GroupRequest { Name = new string('x', 100), Description = new string('y', 500) }));
        AssertInvalid(new GroupRequest { Name = "x", Description = new string('y', 501) }, nameof(GroupRequest.Description));
    }

    [Theory]
    [InlineData("#3366cc", true)]
    [InlineData("#3366CC", true)]
    [InlineData("3366cc", false)]
    [InlineData("#36c", false)]
    [InlineData("#33666cc", false)]
    [InlineData("#gggggg", false)]
    [InlineData("blue", false)]
    public void Group_colour_must_be_rrggbb(string color, bool valid) =>
        Assert.Equal(valid, Validate(new GroupRequest { Name = "x", Color = color }).Count == 0);

    [Fact]
    public void Group_mapping_trims_lower_cases_the_colour_and_turns_blanks_into_null()
    {
        var group = new GroupRequest { Name = "  coding ", Description = "  ", Color = " #3366CC ", Archived = true, ParentId = 4 }.ToEntity();

        Assert.Equal("coding", group.Name);
        Assert.Null(group.Description);
        Assert.Equal("#3366cc", group.Color);
        Assert.True(group.Archived);
        Assert.Equal(4, group.ParentId);

        var response = group.ToResponse(new GroupTaskCount(3, 7));
        Assert.Equal(3, response.TaskCount);
        Assert.Equal(7, response.TotalTaskCount);
        var json = JsonSerializer.Serialize(response, Json);
        Assert.Contains("\"taskCount\":3", json);
        Assert.Contains("\"totalTaskCount\":7", json);
    }

    [Fact]
    public void Group_ApplyTo_replaces_every_editable_field_and_leaves_the_id()
    {
        var group = new Group { Id = 8, Name = "old", Description = "d", Color = "#000000", Archived = true, ParentId = 1 };

        new GroupRequest { Name = "new" }.ApplyTo(group);

        Assert.Equal(8, group.Id);
        Assert.Equal("new", group.Name);
        Assert.Null(group.Description);
        Assert.Null(group.Color);
        Assert.False(group.Archived);
        Assert.Null(group.ParentId);
    }
}
