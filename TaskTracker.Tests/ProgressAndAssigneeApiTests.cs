using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using TaskTracker.Api.Dtos;
using TaskTracker.Api.Model;

namespace TaskTracker.Tests;

/// <summary>Progress and the assignee end to end, and the new fields through PATCH, import and copy: real HTTP into the real app and SQL Server.</summary>
public class ProgressAndAssigneeApiTests : IClassFixture<ApiFixture>
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    private static readonly DateTime Start = new(2026, 11, 24, 9, 0, 0);

    private readonly ApiFixture _api;
    private readonly HttpClient _http;

    public ProgressAndAssigneeApiTests(ApiFixture api)
    {
        _api = api;
        _http = api.CreateClient();
        api.Clock.Now = Start;
    }

    private async Task<TaskResponse> Create(object body)
    {
        var response = await _http.PostAsJsonAsync("/api/tasks", body, Json);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<TaskResponse>(Json))!;
    }

    private async Task<TaskResponse> Get(int id) => (await _http.GetFromJsonAsync<TaskResponse>($"/api/tasks/{id}", Json))!;

    private Task<HttpResponseMessage> Patch(int id, string json) =>
        _http.SendAsync(new HttpRequestMessage(HttpMethod.Patch, $"/api/tasks/{id}")
        {
            Content = new StringContent(json, System.Text.Encoding.UTF8, "application/merge-patch+json"),
        });

    private Task<HttpResponseMessage> SetAssignee(int id, object body, string? ifMatch = null)
    {
        var request = new HttpRequestMessage(HttpMethod.Put, $"/api/tasks/{id}/assignee") { Content = JsonContent.Create(body, options: Json) };
        if (ifMatch is not null) request.Headers.TryAddWithoutValidation("If-Match", ifMatch);
        return _http.SendAsync(request);
    }

    private async Task<HashSet<int>> ListIds(string query) =>
        (await _http.GetFromJsonAsync<TaskListResponse>($"/api/tasks?{query}&limit=500", Json))!.Items.Select(t => t.Id).ToHashSet();

    // Unique per test, so the assignee filter only ever finds this test's tasks.
    private static string NewName() => "Who" + Guid.NewGuid().ToString("N")[..10];

    private static string? Etag(HttpResponseMessage response) => response.Headers.ETag?.Tag;

    // ---- progress --------------------------------------------------------------------------

    [Fact]
    public async Task Progress_round_trips_with_its_target_unit_and_percent()
    {
        var created = await Create(new { title = "book", progress = 120, progressTarget = 300, progressUnit = "  words " });

        Assert.Equal(120m, created.Progress);
        Assert.Equal(300m, created.ProgressTarget);
        Assert.Equal("words", created.ProgressUnit);
        Assert.Equal(40.0m, created.ProgressPercent);

        var read = await Get(created.Id);
        Assert.Equal(40.0m, read.ProgressPercent);
    }

    [Fact]
    public async Task A_target_that_rounds_to_zero_is_a_400_not_a_database_error()
    {
        var response = await _http.PostAsJsonAsync("/api/tasks", new { title = "tiny", progressTarget = 0.00004m }, Json);

        var body = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == System.Net.HttpStatusCode.BadRequest, body);
        Assert.Contains("ProgressTarget", body);
    }

    [Fact]
    public async Task Completing_a_one_off_task_leaves_its_progress_alone()
    {
        var task = await Create(new { title = "chapter", progress = 2500, progressTarget = 3000, progressUnit = "words" });

        var done = await (await _http.PostAsync($"/api/tasks/{task.Id}/complete", null)).Content.ReadFromJsonAsync<TaskResponse>(Json);

        Assert.Equal(StatusType.Done, done!.Status);
        Assert.Equal(2500m, done.Progress);
    }

    [Fact]
    public async Task A_reminder_window_with_an_offset_is_a_400()
    {
        foreach (var query in new[] { "remindFrom=2026-11-30T08:00:00Z", "remindTo=2026-11-30T08:00:00%2B01:00" })
        {
            var response = await _http.GetAsync($"/api/tasks?{query}");
            Assert.Equal(System.Net.HttpStatusCode.BadRequest, response.StatusCode);
        }

        Assert.Equal(System.Net.HttpStatusCode.OK, (await _http.GetAsync("/api/tasks?remindFrom=2026-11-30T08:00:00")).StatusCode);
    }

    [Fact]
    public async Task Progress_can_go_over_its_target_and_a_plain_counter_has_no_percent()
    {
        var over = await Create(new { title = "over", progress = 450, progressTarget = 300 });
        var counter = await Create(new { title = "counter", progress = 7, progressUnit = "runs" });

        Assert.Equal(150.0m, over.ProgressPercent);
        Assert.Null(counter.ProgressTarget);
        Assert.Null(counter.ProgressPercent);
    }

    [Fact]
    public async Task Progress_percent_is_rounded_to_one_decimal_place()
    {
        var thirds = await Create(new { title = "thirds", progress = 1, progressTarget = 3 });

        Assert.Equal(33.3m, thirds.ProgressPercent);
    }

    [Fact]
    public async Task A_bad_progress_is_a_400_on_the_field()
    {
        var response = await _http.PostAsJsonAsync("/api/tasks", new { title = "t", progress = -1, progressTarget = 0, progressUnit = "pages" }, Json);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var errors = (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errors");
        Assert.Contains(errors.EnumerateObject(), p => string.Equals(p.Name, "progress", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(errors.EnumerateObject(), p => string.Equals(p.Name, "progressTarget", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task A_unit_without_a_progress_or_a_target_is_a_400_on_ProgressUnit()
    {
        var response = await _http.PostAsJsonAsync("/api/tasks", new { title = "t", progressUnit = "pages" }, Json);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var errors = (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errors");
        Assert.Contains(errors.EnumerateObject(), p => string.Equals(p.Name, "progressUnit", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task Progress_is_editable_on_an_open_task_with_put_and_patch()
    {
        var task = await Create(new { title = "t", progress = 10, progressTarget = 100, progressUnit = "km" });

        var put = await _http.PutAsJsonAsync($"/api/tasks/{task.Id}", new { title = "t", status = "ToDo", progress = 60, progressTarget = 100, progressUnit = "km" }, Json);
        Assert.Equal(HttpStatusCode.OK, put.StatusCode);
        Assert.Equal(60.0m, (await Get(task.Id)).ProgressPercent);

        var patched = await Patch(task.Id, """{ "progressTarget": null, "progressUnit": null }""");
        Assert.Equal(HttpStatusCode.OK, patched.StatusCode);
        var after = await Get(task.Id);
        Assert.Equal(60m, after.Progress);
        Assert.Null(after.ProgressTarget);
        Assert.Null(after.ProgressUnit);
        Assert.Null(after.ProgressPercent);
    }

    [Fact]
    public async Task A_patch_that_removes_the_last_measure_of_a_unit_is_a_400_on_ProgressUnit()
    {
        var task = await Create(new { title = "t", progress = 10, progressUnit = "km" });

        var response = await Patch(task.Id, """{ "progress": null }""");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var errors = (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errors");
        Assert.Contains(errors.EnumerateObject(), p => string.Equals(p.Name, "progressUnit", StringComparison.OrdinalIgnoreCase));
        Assert.Equal(10m, (await Get(task.Id)).Progress);
    }

    [Fact]
    public async Task Progress_of_a_done_task_is_locked()
    {
        var task = await Create(new { title = "done", status = "Done", progress = 300, progressTarget = 300 });

        var response = await Patch(task.Id, """{ "progress": 10 }""");

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal(300m, (await Get(task.Id)).Progress);
    }

    [Fact]
    public async Task Completing_a_recurring_task_starts_its_progress_over_and_keeps_the_target_and_unit()
    {
        var task = await Create(new { title = "pages", dueDate = Start.AddDays(2), recurrence = "FREQ=DAILY", progress = 120, progressTarget = 300, progressUnit = "pages" });

        var completed = await _http.PostAsync($"/api/tasks/{task.Id}/complete", null);
        Assert.Equal(HttpStatusCode.OK, completed.StatusCode);
        var next = (await completed.Content.ReadFromJsonAsync<TaskResponse>(Json))!;

        Assert.Equal(0m, next.Progress);
        Assert.Equal(300m, next.ProgressTarget);
        Assert.Equal("pages", next.ProgressUnit);
        Assert.Equal(0.0m, next.ProgressPercent);
    }

    [Fact]
    public async Task Skipping_a_recurring_task_starts_its_progress_over_too()
    {
        var task = await Create(new { title = "skip", dueDate = Start.AddDays(3), recurrence = "FREQ=DAILY", progress = 40, progressTarget = 300 });

        var skipped = await _http.PostAsync($"/api/tasks/{task.Id}/skip", null);

        Assert.Equal(0m, (await skipped.Content.ReadFromJsonAsync<TaskResponse>(Json))!.Progress);
    }

    [Fact]
    public async Task Bulk_complete_starts_a_recurring_tasks_progress_over_as_complete_does()
    {
        var task = await Create(new { title = "bulk", dueDate = Start.AddDays(4), recurrence = "FREQ=DAILY", progress = 90, progressTarget = 100 });

        var response = await _http.PostAsJsonAsync("/api/tasks/bulk/complete", new { ids = new[] { task.Id } }, Json);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var item = (await response.Content.ReadFromJsonAsync<BulkTasksResponse>(Json))!.Items.Single();
        Assert.Equal(0m, item.Progress);
        Assert.Equal(100m, item.ProgressTarget);
    }

    [Fact]
    public async Task A_copy_starts_its_progress_at_zero_and_keeps_the_target_unit_and_assignee()
    {
        var template = await Create(new { title = "template", dueDate = Start.AddDays(5), progress = 80, progressTarget = 100, progressUnit = "pages", assignee = "Sam" });

        var copy = await (await _http.PostAsJsonAsync($"/api/tasks/{template.Id}/copy", new { }, Json)).Content.ReadFromJsonAsync<CopyTaskResponse>(Json);

        Assert.Equal(0m, copy!.Root.Progress);
        Assert.Equal(100m, copy.Root.ProgressTarget);
        Assert.Equal("pages", copy.Root.ProgressUnit);
        Assert.Equal("Sam", copy.Root.Assignee);
        Assert.Equal(0.0m, copy.Root.ProgressPercent);
    }

    [Fact]
    public async Task A_copy_of_a_plain_counter_has_no_progress_and_one_with_only_a_unit_starts_at_zero()
    {
        var counter = await Create(new { title = "plain", progress = 5 });
        var unitOnly = await Create(new { title = "runs", progress = 5, progressUnit = "runs" });

        var copyOfCounter = await (await _http.PostAsJsonAsync($"/api/tasks/{counter.Id}/copy", new { }, Json)).Content.ReadFromJsonAsync<CopyTaskResponse>(Json);
        var copyOfUnit = await (await _http.PostAsJsonAsync($"/api/tasks/{unitOnly.Id}/copy", new { }, Json)).Content.ReadFromJsonAsync<CopyTaskResponse>(Json);

        Assert.Null(copyOfCounter!.Root.Progress);
        Assert.Equal(0m, copyOfUnit!.Root.Progress);
        Assert.Equal("runs", copyOfUnit.Root.ProgressUnit);
    }

    [Fact]
    public async Task An_import_carries_the_progress_fields_and_the_assignee()
    {
        var response = await _http.PostAsJsonAsync("/api/tasks/import", new
        {
            tasks = new object[]
            {
                new
                {
                    title = "imported",
                    dueDate = Start.AddDays(6),
                    progress = 15,
                    progressTarget = 60,
                    progressUnit = "pages",
                    assignee = "  Ana ",
                    reminders = new[] { new { minutesBefore = 30 } },
                },
            },
        }, Json);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var item = (await response.Content.ReadFromJsonAsync<ImportResponse>(Json))!.Items.Single();
        Assert.Equal(15m, item.Progress);
        Assert.Equal(60m, item.ProgressTarget);
        Assert.Equal("pages", item.ProgressUnit);
        Assert.Equal(25.0m, item.ProgressPercent);
        Assert.Equal("Ana", item.Assignee);
        Assert.Equal(Start.AddDays(6).AddMinutes(-30), Assert.Single(item.ReminderTimes));
    }

    [Fact]
    public async Task An_import_checks_the_new_fields_like_a_create_does()
    {
        var response = await _http.PostAsJsonAsync("/api/tasks/import", new
        {
            tasks = new object[] { new { title = "bad", progressUnit = "pages" } },
        }, Json);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var errors = (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errors");
        Assert.Contains(errors.EnumerateObject(), p => p.Name.EndsWith("progressUnit", StringComparison.OrdinalIgnoreCase));
    }

    // ---- the assignee ----------------------------------------------------------------------

    [Fact]
    public async Task The_assignee_is_trimmed_on_create_and_blank_is_none()
    {
        var named = await Create(new { title = "t", assignee = "  Sam  " });
        var blank = await Create(new { title = "t", assignee = "   " });

        Assert.Equal("Sam", named.Assignee);
        Assert.Null(blank.Assignee);
    }

    [Fact]
    public async Task An_assignee_longer_than_one_hundred_characters_after_trimming_is_a_400()
    {
        var response = await _http.PostAsJsonAsync("/api/tasks", new { title = "t", assignee = new string('a', 101) }, Json);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task The_assignee_of_a_done_task_can_be_set_without_touching_updated_at_and_the_version_moves()
    {
        _api.Clock.Now = Start;
        var done = await Create(new { title = "finished", status = "Done" });
        var before = await Get(done.Id);
        _api.Clock.Now = Start.AddHours(3);

        var response = await SetAssignee(done.Id, new { assignee = "Sam" });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var after = (await response.Content.ReadFromJsonAsync<TaskResponse>(Json))!;
        Assert.Equal("Sam", after.Assignee);
        Assert.Equal(StatusType.Done, after.Status);
        Assert.Equal(before.UpdatedAt, after.UpdatedAt);
        Assert.NotEqual(before.Version, after.Version);
        Assert.NotEqual("\"" + before.Version + "\"", Etag(response));
    }

    [Fact]
    public async Task Setting_the_assignee_with_a_stale_if_match_is_a_412_and_changes_nothing()
    {
        var task = await Create(new { title = "t", assignee = "Sam" });
        var stale = "\"" + task.Version + "\"";
        await SetAssignee(task.Id, new { assignee = "Ana" });

        var response = await SetAssignee(task.Id, new { assignee = "Kim" }, stale);

        Assert.Equal(HttpStatusCode.PreconditionFailed, response.StatusCode);
        Assert.Equal("Ana", (await Get(task.Id)).Assignee);
    }

    [Fact]
    public async Task Setting_the_assignee_with_the_current_if_match_works_and_null_clears_it()
    {
        var task = await Create(new { title = "t", assignee = "Sam" });
        var current = await _http.GetAsync($"/api/tasks/{task.Id}");

        var response = await SetAssignee(task.Id, new { assignee = (string?)null }, Etag(current));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Null((await Get(task.Id)).Assignee);
    }

    [Fact]
    public async Task Setting_the_assignee_of_a_missing_task_is_a_404()
    {
        Assert.Equal(HttpStatusCode.NotFound, (await SetAssignee(987654, new { assignee = "Sam" })).StatusCode);
    }

    [Fact]
    public async Task The_assignee_filter_is_an_exact_match_ignoring_case()
    {
        var name = NewName();
        var mine = await Create(new { title = "mine", assignee = name });
        var other = await Create(new { title = "other", assignee = name + " Jr" });
        var nobody = await Create(new { title = "nobody" });

        var found = await ListIds($"assignee={name.ToUpperInvariant()}");

        Assert.Contains(mine.Id, found);
        Assert.DoesNotContain(other.Id, found);
        Assert.DoesNotContain(nobody.Id, found);
    }

    [Fact]
    public async Task An_empty_assignee_filter_is_no_restriction_like_the_other_filters()
    {
        var mine = await Create(new { title = "t", assignee = NewName() });

        var found = await ListIds("assignee=");

        Assert.Contains(mine.Id, found);
    }

    [Fact]
    public async Task A_patch_keeps_clears_or_sets_each_new_field()
    {
        var task = await Create(new { title = "t", progress = 10, progressTarget = 100, progressUnit = "km", assignee = "Sam" });

        // Absent: every field keeps its value.
        var kept = await Patch(task.Id, """{ "priority": 2 }""");
        Assert.Equal(HttpStatusCode.OK, kept.StatusCode);
        var afterKept = (await kept.Content.ReadFromJsonAsync<TaskResponse>(Json))!;
        Assert.Equal(10m, afterKept.Progress);
        Assert.Equal(100m, afterKept.ProgressTarget);
        Assert.Equal("km", afterKept.ProgressUnit);
        Assert.Equal("Sam", afterKept.Assignee);

        // A value: each field is replaced.
        var set = await Patch(task.Id, """{ "progress": 20, "progressTarget": 50, "progressUnit": "mi", "assignee": "Ana" }""");
        Assert.Equal(HttpStatusCode.OK, set.StatusCode);
        var afterSet = (await set.Content.ReadFromJsonAsync<TaskResponse>(Json))!;
        Assert.Equal(20m, afterSet.Progress);
        Assert.Equal(50m, afterSet.ProgressTarget);
        Assert.Equal("mi", afterSet.ProgressUnit);
        Assert.Equal("Ana", afterSet.Assignee);

        // Null: cleared (the unit goes with its target, so the result stays valid).
        var cleared = await Patch(task.Id, """{ "progressTarget": null, "progressUnit": null, "assignee": null }""");
        Assert.Equal(HttpStatusCode.OK, cleared.StatusCode);
        var afterCleared = (await cleared.Content.ReadFromJsonAsync<TaskResponse>(Json))!;
        Assert.Equal(20m, afterCleared.Progress);
        Assert.Null(afterCleared.ProgressTarget);
        Assert.Null(afterCleared.ProgressUnit);
        Assert.Null(afterCleared.Assignee);
    }

    [Fact]
    public async Task A_put_with_the_new_fields_clears_them_when_they_are_left_out()
    {
        var task = await Create(new { title = "t", progress = 1, progressTarget = 2, progressUnit = "x", assignee = "Sam" });

        var response = await _http.PutAsJsonAsync($"/api/tasks/{task.Id}", new { title = "t", status = "ToDo" }, Json);

        var after = (await response.Content.ReadFromJsonAsync<TaskResponse>(Json))!;
        Assert.Null(after.Progress);
        Assert.Null(after.ProgressTarget);
        Assert.Null(after.ProgressUnit);
        Assert.Null(after.Assignee);
    }
}
