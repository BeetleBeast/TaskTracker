using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TaskTracker.Api.Data;
using TaskTracker.Api.Dtos;
using TaskTracker.Api.Model;

namespace TaskTracker.Tests;

/// <summary>
/// POST /api/tasks/{id}/copy: copying a task tree (a template) with its dates moved to a new anchor. Real HTTP
/// requests into the real app and a real SQL Server.
/// </summary>
public class CopyApiTests : IClassFixture<ApiFixture>
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    private static readonly DateTime T0 = new(2026, 11, 24, 9, 0, 0);

    private readonly ApiFixture _api;
    private readonly HttpClient _http;

    public CopyApiTests(ApiFixture api)
    {
        _api = api;
        _http = api.CreateClient();
        _api.Clock.Now = T0;
    }

    // ---- helpers -------------------------------------------------------------------

    private static string Unique(string prefix = "x") => $"{prefix}-{Guid.NewGuid():N}"[..Math.Min(prefix.Length + 13, 40)];

    private async Task<TaskResponse> Create(object body)
    {
        var response = await _http.PostAsJsonAsync("/api/tasks", body, Json);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<TaskResponse>(Json))!;
    }

    private Task<TaskResponse> Create(string title, int? parentId = null, string? status = null, DateTime? due = null, DateTime? scheduled = null, int? milestoneId = null,
        int[]? groupIds = null, int[]? blockedBy = null) =>
        Create(new { title, parentId, status, dueDate = due, scheduledDate = scheduled, milestoneId, groupIds, blockedBy });

    private async Task<TaskResponse> Get(int id) => (await _http.GetFromJsonAsync<TaskResponse>($"/api/tasks/{id}", Json))!;

    private async Task<MilestoneResponse> CreateMilestone(DateTime? targetDate, string? name = null)
    {
        var response = await _http.PostAsJsonAsync("/api/milestones", new { name = name ?? Unique("ms"), targetDate }, Json);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<MilestoneResponse>(Json))!;
    }

    private async Task<GroupResponse> CreateGroup(string name)
    {
        var response = await _http.PostAsJsonAsync("/api/groups", new { name }, Json);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<GroupResponse>(Json))!;
    }

    private async Task Post(string url, object? body = null)
    {
        var response = await _http.PostAsJsonAsync(url, body ?? new { }, Json);
        Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
    }

    private Task<HttpResponseMessage> CopyRaw(int id, object? body) =>
        body is null
            ? _http.PostAsync($"/api/tasks/{id}/copy", null)
            : _http.PostAsJsonAsync($"/api/tasks/{id}/copy", body, Json);

    private async Task<CopyTaskResponse> Copy(int id, object? body = null)
    {
        var response = await CopyRaw(id, body);
        var text = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == HttpStatusCode.Created, text);
        return JsonSerializer.Deserialize<CopyTaskResponse>(text, Json)!;
    }

    private static async Task<Dictionary<string, string[]>> Errors(HttpResponseMessage response)
    {
        var text = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == HttpStatusCode.BadRequest, text);
        using var document = JsonDocument.Parse(text);
        return document.RootElement.GetProperty("errors").EnumerateObject()
            .ToDictionary(p => p.Name, p => p.Value.EnumerateArray().Select(e => e.GetString()!).ToArray());
    }

    private async Task<string> ErrorOn(int id, object? body, string field)
    {
        var errors = await Errors(await CopyRaw(id, body));
        Assert.True(errors.TryGetValue(field, out var messages), $"No error on {field}: {string.Join("; ", errors.Select(e => $"{e.Key}: {string.Join(" | ", e.Value)}"))}");
        return string.Join(" ", messages!);
    }

    // The subtasks of a task in their manual order.
    private async Task<List<TaskResponse>> Children(int parentId) =>
        (await _http.GetFromJsonAsync<TaskListResponse>($"/api/tasks?parentId={parentId}&sort=Rank&limit=500", Json))!.Items.ToList();

    private async Task<List<TaskResponse>> TopLevel() =>
        (await _http.GetFromJsonAsync<TaskListResponse>("/api/tasks?topLevel=true&sort=Rank&limit=500", Json))!.Items.ToList();

    private async Task<int> TotalTasks() => (await _http.GetFromJsonAsync<TaskListResponse>("/api/tasks?limit=1", Json))!.Total;

    private async Task<int> SubtaskCount(int parentId) =>
        (await _http.GetFromJsonAsync<TaskListResponse>($"/api/tasks?parentId={parentId}&limit=1", Json))!.Total;

    private static TaskResponse Titled(CopyTaskResponse copy, string title) => copy.Items.Single(t => t.Title == title);

    private async Task<int> NotesOf(int id) => (await _http.GetFromJsonAsync<JsonElement>($"/api/tasks/{id}/notes", Json)).GetProperty("total").GetInt32();

    private async Task<int> CompletionsOf(int id) => (await _http.GetFromJsonAsync<CompletionListResponse>($"/api/tasks/{id}/completions", Json))!.Total;

    // ---- the tree ---------------------------------------------------------------------

    [Fact]
    public async Task A_copy_is_the_whole_tree_in_the_same_order_with_the_same_fields()
    {
        var group = await CreateGroup(Unique("g"));
        var other = await CreateGroup(Unique("g"));
        var root = await Create(new
        {
            title = "Event checklist",
            description = "  what to do  ",
            priority = 7,
            tags = new[] { "event", "Big" },
            links = new[] { new { url = "https://example.com/plan", label = "Plan", thumbnailUrl = "https://example.com/p.png" } },
            groupIds = new[] { group.Id, other.Id },
        });
        var a = await Create(new { title = "A", parentId = root.Id, priority = 3, tags = new[] { "a" }, groupIds = new[] { other.Id } });
        var b = await Create("B", root.Id);
        var c = await Create("C", root.Id);
        var a1 = await Create("A1", a.Id);
        await Post($"/api/tasks/{c.Id}/move", new { position = "first" });
        await Post($"/api/tasks/{c.Id}/notes", new { body = "a note on the template" });
        var before = await Get(root.Id);

        var response = await CopyRaw(root.Id, new { });
        var copy = JsonSerializer.Deserialize<CopyTaskResponse>(await response.Content.ReadAsStringAsync(), Json)!;

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal(5, copy.TasksCopied);
        // The root first, then depth first, the siblings in their order (C was moved first).
        Assert.Equal(["Event checklist", "C", "A", "A1", "B"], copy.Items.Select(t => t.Title));
        Assert.Equal(copy.Root.Id, copy.Items[0].Id);
        Assert.Equal(5, copy.Items.Select(t => t.Id).Distinct().Count());
        Assert.DoesNotContain(copy.Items, t => new[] { root.Id, a.Id, b.Id, c.Id, a1.Id }.Contains(t.Id));

        // Where the new root is: Location and ETag are its own.
        Assert.EndsWith($"/api/tasks/{copy.Root.Id}", response.Headers.Location!.ToString(), StringComparison.OrdinalIgnoreCase);
        Assert.Equal($"\"{copy.Root.Version}\"", response.Headers.ETag!.Tag);

        // The fields, per task.
        var newRoot = copy.Root;
        Assert.Null(newRoot.ParentId);
        Assert.Equal(("what to do", 7, StatusType.ToDo), (newRoot.Description, newRoot.Priority, newRoot.Status));
        Assert.Equal(["event", "Big"], newRoot.Tags);
        var link = Assert.Single(newRoot.Links);
        Assert.Equal(("https://example.com/plan", "Plan", "https://example.com/p.png"), (link.Url, link.Label, link.ThumbnailUrl));
        Assert.Equal(new[] { group.Id, other.Id }.Order(), newRoot.GroupIds);
        var (newC, newA, newA1, newB) = (Titled(copy, "C"), Titled(copy, "A"), Titled(copy, "A1"), Titled(copy, "B"));
        Assert.All(new[] { newC, newA, newB }, t => Assert.Equal(newRoot.Id, t.ParentId));
        Assert.Equal(newA.Id, newA1.ParentId);
        Assert.Equal(3, newA.Priority);
        Assert.Equal(["a"], newA.Tags);
        Assert.Equal([other.Id], newA.GroupIds);

        // The order among siblings is kept.
        Assert.Equal(["C", "A", "B"], (await Children(newRoot.Id)).Select(t => t.Title));

        // New tasks: created now, never completed, no notes, nothing linked, and the template is as it was.
        Assert.All(copy.Items, t =>
        {
            Assert.Equal(T0, t.CreatedAt);
            Assert.Equal((0, (DateTime?)null, (int?)null), (t.CompletionCount, t.CompletedAt, t.LinkedTaskId));
        });
        Assert.Equal(0, await NotesOf(Titled(copy, "C").Id));
        Assert.Equal(1, await NotesOf(c.Id));
        Assert.Equal(before.Version, (await Get(root.Id)).Version);
        Assert.Equal(["C", "A", "B"], (await Children(root.Id)).Select(t => t.Title));
    }

    [Fact]
    public async Task Without_a_body_the_copy_is_the_task_as_it_is_and_goes_last_in_the_top_level_list()
    {
        var root = await Create("Checklist");
        await Create("Step", root.Id);
        var later = await Create("Created after the template");

        var response = await CopyRaw(root.Id, null);
        var copy = JsonSerializer.Deserialize<CopyTaskResponse>(await response.Content.ReadAsStringAsync(), Json)!;

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal(2, copy.TasksCopied);
        Assert.Equal("Checklist", copy.Root.Title);
        var top = await TopLevel();
        Assert.Equal(copy.Root.Id, top[^1].Id);
        Assert.True(copy.Root.Rank > later.Rank);
    }

    [Fact]
    public async Task The_title_replaces_only_the_roots_and_a_blank_or_long_one_is_a_400()
    {
        var root = await Create("Release checklist");
        await Create("Tag it", root.Id);

        var copy = await Copy(root.Id, new { title = "  Release v0.3  " });

        Assert.Equal(["Release v0.3", "Tag it"], copy.Items.Select(t => t.Title));

        Assert.Contains("blank", await ErrorOn(root.Id, new { title = "   " }, "Title"));
        await ErrorOn(root.Id, new { title = new string('x', 201) }, "Title");
    }

    [Fact]
    public async Task An_unknown_task_is_a_404()
    {
        Assert.Equal(HttpStatusCode.NotFound, (await CopyRaw(999999, new { })).StatusCode);
    }

    // ---- dates ------------------------------------------------------------------------

    [Fact]
    public async Task The_dates_move_from_the_templates_milestone_to_the_new_milestone_and_keep_their_gaps()
    {
        var release = await CreateMilestone(new DateTime(2026, 12, 1));
        var next = await CreateMilestone(new DateTime(2027, 3, 10, 0, 0, 0));
        var root = await Create("Release", milestoneId: release.Id, due: new DateTime(2026, 12, 1, 12, 0, 0));
        // Two weeks before the release, and a plan one day earlier still; one task with only a scheduled date.
        await Create("Freeze", root.Id, due: new DateTime(2026, 11, 17, 17, 0, 0), scheduled: new DateTime(2026, 11, 16, 9, 0, 0));
        await Create("Notes", root.Id, scheduled: new DateTime(2026, 11, 24, 9, 30, 0));
        await Create("Undated", root.Id);

        var copy = await Copy(root.Id, new { milestoneId = next.Id });

        // 2026-12-01 -> 2027-03-10 is 99 days, whatever the root's own due date: the anchor is the milestone's target.
        var shift = TimeSpan.FromDays(99);
        Assert.Equal(new DateTime(2026, 12, 1, 12, 0, 0) + shift, copy.Root.DueDate);
        var freeze = Titled(copy, "Freeze");
        Assert.Equal((new DateTime(2026, 11, 17, 17, 0, 0) + shift, new DateTime(2026, 11, 16, 9, 0, 0) + shift), (freeze.DueDate, freeze.ScheduledDate));
        var notes = Titled(copy, "Notes");
        Assert.Equal((null, new DateTime(2026, 11, 24, 9, 30, 0) + shift), (notes.DueDate, notes.ScheduledDate));
        Assert.Equal((null, null), (Titled(copy, "Undated").DueDate, Titled(copy, "Undated").ScheduledDate));
        // The gaps are the same as in the template.
        Assert.Equal(new DateTime(2026, 12, 1, 12, 0, 0) - new DateTime(2026, 11, 17, 17, 0, 0), copy.Root.DueDate - freeze.DueDate);
        // Every copy is aimed at the new milestone.
        Assert.All(copy.Items, t => Assert.Equal(next.Id, t.MilestoneId));
    }

    [Fact]
    public async Task The_anchor_date_moves_the_dates_and_wins_over_the_milestones_target()
    {
        var next = await CreateMilestone(new DateTime(2027, 6, 1));
        var root = await Create("Trip", due: new DateTime(2026, 12, 20));
        await Create("Book flights", root.Id, due: new DateTime(2026, 12, 6), scheduled: new DateTime(2026, 12, 1));

        var copy = await Copy(root.Id, new { anchorDate = new DateTime(2027, 1, 10), milestoneId = next.Id });

        // The root's own due date is the template's anchor (it has no milestone): 2026-12-20 -> 2027-01-10 is 21 days.
        Assert.Equal(new DateTime(2027, 1, 10), copy.Root.DueDate);
        var flights = Titled(copy, "Book flights");
        Assert.Equal((new DateTime(2026, 12, 27), new DateTime(2026, 12, 22)), (flights.DueDate, flights.ScheduledDate));
        Assert.Equal(next.Id, flights.MilestoneId);
    }

    [Fact]
    public async Task The_anchor_is_the_scheduled_date_when_the_root_has_no_due_date()
    {
        var root = await Create("Weekly review", scheduled: new DateTime(2026, 11, 30, 8, 0, 0));
        await Create("Inbox zero", root.Id, due: new DateTime(2026, 12, 2), scheduled: new DateTime(2026, 12, 1));

        var copy = await Copy(root.Id, new { anchorDate = new DateTime(2026, 12, 7, 8, 0, 0) });

        Assert.Equal(new DateTime(2026, 12, 7, 8, 0, 0), copy.Root.ScheduledDate);
        Assert.Equal((new DateTime(2026, 12, 9), new DateTime(2026, 12, 8)), (Titled(copy, "Inbox zero").DueDate, Titled(copy, "Inbox zero").ScheduledDate));
    }

    [Fact]
    public async Task Without_a_new_anchor_the_dates_are_copied_as_they_are_and_the_milestone_is_kept()
    {
        var release = await CreateMilestone(new DateTime(2026, 12, 1));
        var root = await Create("Release", milestoneId: release.Id, due: new DateTime(2026, 12, 1));
        await Create("Freeze", root.Id, due: new DateTime(2026, 11, 17, 17, 0, 0), scheduled: new DateTime(2026, 11, 16), milestoneId: release.Id);
        await Create("Loose", root.Id, due: new DateTime(2026, 11, 20));

        var copy = await Copy(root.Id, new { });

        Assert.Equal(new DateTime(2026, 12, 1), copy.Root.DueDate);
        var freeze = Titled(copy, "Freeze");
        Assert.Equal((new DateTime(2026, 11, 17, 17, 0, 0), new DateTime(2026, 11, 16)), (freeze.DueDate, freeze.ScheduledDate));
        // Each copy keeps the milestone of its template task, which here is none for one of them.
        Assert.Equal((release.Id, release.Id, (int?)null), (copy.Root.MilestoneId, freeze.MilestoneId, Titled(copy, "Loose").MilestoneId));
    }

    [Fact]
    public async Task A_follow_up_date_is_not_carried_because_a_copy_is_never_Waiting()
    {
        var root = await Create("Chase", due: new DateTime(2026, 12, 1));
        await Post($"/api/tasks/{root.Id}/wait", new { waitingOn = "Sam", followUpDate = new DateTime(2026, 11, 28) });

        var copy = await Copy(root.Id, new { anchorDate = new DateTime(2027, 1, 1) });

        Assert.Equal((StatusType.ToDo, (string?)null, (DateTime?)null), (copy.Root.Status, copy.Root.WaitingOn, copy.Root.FollowUpDate));
        Assert.Equal(new DateTime(2027, 1, 1), copy.Root.DueDate);
    }

    [Fact]
    public async Task A_template_with_dates_but_no_anchor_cannot_be_moved()
    {
        // The root has no dates and no milestone, only a subtask has one: nothing to measure the move from.
        var root = await Create("Checklist");
        await Create("Step", root.Id, due: new DateTime(2026, 12, 1));
        var total = await TotalTasks();

        Assert.Contains("no anchor", await ErrorOn(root.Id, new { anchorDate = new DateTime(2027, 1, 1) }, "AnchorDate"));

        var milestone = await CreateMilestone(new DateTime(2027, 1, 1));
        Assert.Contains("no anchor", await ErrorOn(root.Id, new { milestoneId = milestone.Id }, "MilestoneId"));

        // A milestone of the root without a target date is not an anchor either.
        var undated = await CreateMilestone(null);
        var other = await Create("Other", milestoneId: undated.Id);
        await Create("Step", other.Id, due: new DateTime(2026, 12, 1));
        Assert.Contains("no anchor", await ErrorOn(other.Id, new { anchorDate = new DateTime(2027, 1, 1) }, "AnchorDate"));

        // Nothing was created by any of these (the two tasks made since are the only new ones).
        Assert.Equal(total + 2, await TotalTasks());

    }

    [Fact]
    public async Task A_milestone_without_a_target_date_is_no_anchor_unless_anchorDate_is_given()
    {
        var undated = await CreateMilestone(null);
        var root = await Create("Checklist", due: new DateTime(2026, 12, 1));
        await Create("Step", root.Id, due: new DateTime(2026, 11, 20));

        Assert.Contains("targetDate", await ErrorOn(root.Id, new { milestoneId = undated.Id }, "MilestoneId"));

        // With anchorDate the milestone is only where the tasks are aimed.
        var copy = await Copy(root.Id, new { milestoneId = undated.Id, anchorDate = new DateTime(2027, 1, 1) });
        Assert.All(copy.Items, t => Assert.Equal(undated.Id, t.MilestoneId));
        Assert.Equal(new DateTime(2027, 1, 1), copy.Root.DueDate);
    }

    [Fact]
    public async Task A_template_without_dates_has_nothing_to_move_so_it_needs_no_anchor()
    {
        var milestone = await CreateMilestone(new DateTime(2027, 5, 1));
        var root = await Create("Packing list");
        await Create("Passport", root.Id);

        var copy = await Copy(root.Id, new { milestoneId = milestone.Id, anchorDate = new DateTime(2027, 4, 1) });

        Assert.All(copy.Items, t => Assert.Equal((milestone.Id, (DateTime?)null, (DateTime?)null), (t.MilestoneId, t.DueDate, t.ScheduledDate)));
    }

    [Fact]
    public async Task A_move_past_the_dates_the_api_can_store_is_a_400()
    {
        var root = await Create("Far", due: new DateTime(2026, 12, 1));
        await Create("Later", root.Id, due: new DateTime(9998, 1, 1));

        // The root lands on 9999-12-31, but its subtask would land thousands of years after that.
        Assert.Contains("out of range", await ErrorOn(root.Id, new { anchorDate = new DateTime(9999, 12, 31) }, "AnchorDate"));
    }

    [Fact]
    public async Task A_move_out_of_range_is_reported_once_and_readably_however_many_dates_are_out()
    {
        var root = await Create("Far", due: new DateTime(2026, 12, 1));
        for (var i = 0; i < 12; i++)
            await Create($"Later {i}", root.Id, due: new DateTime(9990 + i / 2, 1, 1), scheduled: new DateTime(9990, 1, 1));

        var errors = await Errors(await CopyRaw(root.Id, new { anchorDate = new DateTime(9999, 12, 31) }));

        var message = Assert.Single(Assert.Single(errors).Value);
        Assert.Equal(nameof(CopyTaskRequest.AnchorDate), Assert.Single(errors.Keys));
        Assert.StartsWith("Moving the dates by 2", message);
        Assert.Contains("days would take some of them", message);
        Assert.DoesNotContain(":", message[..message.IndexOf("days", StringComparison.Ordinal)]); // a number of days, not a raw TimeSpan like 2927000.12:00:00
    }

    [Fact]
    public async Task An_anchorDate_with_a_Z_offset_is_the_same_wall_clock_time_as_it_is_on_create()
    {
        var root = await Create("Trip", due: new DateTime(2026, 12, 20, 9, 0, 0));
        var created = await Create(new { title = "Made with Z", dueDate = "2027-01-10T08:30:00Z" });

        var copy = await Copy(root.Id, new { anchorDate = "2027-01-10T08:30:00Z" });

        Assert.Equal(created.DueDate, copy.Root.DueDate);
        Assert.Equal(new DateTime(2027, 1, 10, 8, 30, 0), copy.Root.DueDate);
    }

    // ---- the UNTIL of a recurrence rule moves with the dates ------------------------------------------

    private async Task<string?> CopiedRule(string rule, DateTime due, DateTime anchor)
    {
        var template = await Create(new { title = Unique("series"), dueDate = due, recurrence = rule });
        return (await Copy(template.Id, new { anchorDate = anchor })).Root.Recurrence;
    }

    [Theory]
    // Date only: the end of the day moves by the delta (31 days here).
    [InlineData("FREQ=DAILY;UNTIL=20261231", "2026-12-01T09:00:00", "2027-01-01T09:00:00", "FREQ=DAILY;UNTIL=20270131")]
    // Date and time, floating, and in UTC with its Z.
    [InlineData("FREQ=WEEKLY;UNTIL=20261231T180000", "2026-12-01T09:00:00", "2027-01-01T09:00:00", "FREQ=WEEKLY;UNTIL=20270131T180000")]
    [InlineData("FREQ=WEEKLY;UNTIL=20261231T180000Z", "2026-12-01T09:00:00", "2027-01-01T09:00:00", "FREQ=WEEKLY;UNTIL=20270131T180000Z")]
    // Backwards (5 days), with a prefix and a part after the UNTIL, which are kept as they are.
    [InlineData("RRULE:FREQ=DAILY;UNTIL=20261231;INTERVAL=2", "2026-12-01T09:00:00", "2026-11-26T09:00:00", "RRULE:FREQ=DAILY;UNTIL=20261226;INTERVAL=2")]
    [InlineData("FREQ=DAILY;UNTIL=20261231T180000", "2026-12-01T09:00:00", "2026-11-26T09:00:00", "FREQ=DAILY;UNTIL=20261226T180000")]
    // A delta that is not whole days (30 days 15 hours): a date-only UNTIL is the day the end of its day lands on, so a
    // series of one day (UNTIL on the due day) still holds the moved due date.
    [InlineData("FREQ=DAILY;UNTIL=20261201", "2026-12-01T18:00:00", "2027-01-01T09:00:00", "FREQ=DAILY;UNTIL=20270101")]
    // ... backwards by 30 days 7 hours.
    [InlineData("FREQ=DAILY;UNTIL=20261201", "2026-12-01T09:00:00", "2026-11-01T02:00:00", "FREQ=DAILY;UNTIL=20261101")]
    public async Task The_UNTIL_of_the_rule_moves_by_the_same_amount_in_its_own_format(string rule, string due, string anchor, string expected)
    {
        Assert.Equal(expected, await CopiedRule(rule, DateTime.Parse(due), DateTime.Parse(anchor)));
    }

    [Fact]
    public async Task A_copy_is_not_exhausted_at_once_because_its_UNTIL_moved_with_its_dates()
    {
        var template = await Create(new { title = "Weekly report", dueDate = new DateTime(2026, 12, 1, 9, 0, 0), recurrence = "FREQ=WEEKLY;UNTIL=20261231" });
        var anchor = new DateTime(2027, 6, 1, 9, 0, 0);

        var copy = await Copy(template.Id, new { anchorDate = anchor });
        Assert.Equal(anchor, copy.Root.DueDate);
        await Post($"/api/tasks/{copy.Root.Id}/complete");

        // Before, the UNTIL (2026) was before the due date (2027), so the first completion finished the task.
        var after = await Get(copy.Root.Id);
        Assert.Equal((StatusType.ToDo, anchor.AddDays(7)), (after.Status, after.DueDate));
    }

    [Fact]
    public async Task COUNT_is_a_number_of_occurrences_and_is_left_alone_and_so_is_a_rule_when_the_dates_stay()
    {
        Assert.Equal("FREQ=DAILY;COUNT=5", await CopiedRule("FREQ=DAILY;COUNT=5", new DateTime(2026, 12, 1, 9, 0, 0), new DateTime(2027, 3, 1, 9, 0, 0)));

        var template = await Create(new { title = Unique("fixed"), dueDate = new DateTime(2026, 12, 1, 9, 0, 0), recurrence = "FREQ=DAILY;UNTIL=20261231" });
        // No new anchor: nothing moves, the UNTIL included.
        Assert.Equal("FREQ=DAILY;UNTIL=20261231", (await Copy(template.Id, new { })).Root.Recurrence);
    }

    [Fact]
    public async Task An_UNTIL_that_would_move_out_of_range_is_a_400_on_AnchorDate()
    {
        var template = await Create(new { title = Unique("far"), dueDate = new DateTime(2026, 12, 1), recurrence = "FREQ=YEARLY;UNTIL=99990101" });
        var total = await TotalTasks();

        // The due date lands on 9999-12-31 exactly, but the UNTIL would land thousands of years later.
        var message = await ErrorOn(template.Id, new { anchorDate = new DateTime(9999, 12, 31) }, "AnchorDate");

        Assert.Contains("UNTIL", message);
        Assert.Equal(total, await TotalTasks());
    }

    // ---- statuses ---------------------------------------------------------------------

    [Fact]
    public async Task Every_status_but_Backlog_becomes_ToDo_and_a_wait_is_dropped()
    {
        var root = await Create("Template");
        foreach (var (title, status) in new[] { ("done", "Done"), ("progress", "InProgress"), ("review", "InReview"), ("backlog", "Backlog"), ("todo", "ToDo") })
            await Create(title, root.Id, status);
        var waiting = await Create(new { title = "waiting", parentId = root.Id, status = "Waiting", waitingOn = "a client", followUpDate = new DateTime(2026, 12, 1) });

        var copy = await Copy(root.Id);

        Assert.Equal(StatusType.ToDo, copy.Root.Status);
        Assert.Equal(
            [("done", StatusType.ToDo), ("progress", StatusType.ToDo), ("review", StatusType.ToDo), ("backlog", StatusType.Backlog), ("todo", StatusType.ToDo), ("waiting", StatusType.ToDo)],
            copy.Items.Skip(1).Select(t => (t.Title, t.Status)));
        var copied = Titled(copy, "waiting");
        Assert.Equal(((string?)null, (DateTime?)null), (copied.WaitingOn, copied.FollowUpDate));
        // The template keeps its wait.
        Assert.Equal("a client", (await Get(waiting.Id)).WaitingOn);
    }

    [Fact]
    public async Task A_Done_template_copies_as_new_work_without_its_completion_history()
    {
        var root = await Create(new { title = "Shipped", status = "Done", completedAt = new DateTime(2026, 11, 1), createdAt = new DateTime(2026, 10, 1) });

        var copy = await Copy(root.Id);

        Assert.Equal((StatusType.ToDo, 0, (DateTime?)null, T0), (copy.Root.Status, copy.Root.CompletionCount, copy.Root.CompletedAt, copy.Root.CreatedAt));
        Assert.Equal(0, await CompletionsOf(copy.Root.Id));
        Assert.Equal(1, await CompletionsOf(root.Id));
    }

    [Fact]
    public async Task A_Cancelled_subtask_is_a_dropped_step_and_is_skipped_with_everything_under_it()
    {
        var root = await Create("Template");
        var keep = await Create("keep", root.Id);
        var dropped = await Create("dropped", root.Id);
        await Create("under dropped", dropped.Id);
        await Create("under keep", keep.Id);
        var deep = await Create("deep", keep.Id);
        var gone = await Create("gone too", deep.Id);
        await Post($"/api/tasks/{dropped.Id}/cancel");
        await Post($"/api/tasks/{gone.Id}/cancel");

        var copy = await Copy(root.Id);

        Assert.Equal(["Template", "keep", "under keep", "deep"], copy.Items.Select(t => t.Title));
        Assert.Equal(4, copy.TasksCopied);
    }

    [Fact]
    public async Task A_Cancelled_task_asked_for_itself_is_copied_as_ToDo()
    {
        var root = await Create("Dropped template");
        await Create("a step", root.Id);
        await Post($"/api/tasks/{root.Id}/cancel");

        var copy = await Copy(root.Id);

        Assert.Equal([("Dropped template", StatusType.ToDo), ("a step", StatusType.ToDo)], copy.Items.Select(t => (t.Title, t.Status)));
    }

    [Fact]
    public async Task A_recurring_task_is_copied_as_open_work_with_its_rule_and_moved_dates()
    {
        var chores = await Create(new { title = "Chores", dueDate = new DateTime(2026, 11, 30, 18, 0, 0), recurrence = "FREQ=WEEKLY;BYDAY=MO", repeatFrom = "Completion" });
        await Post($"/api/tasks/{chores.Id}/complete");
        await Post($"/api/tasks/{chores.Id}/start");
        var template = await Get(chores.Id);
        Assert.Equal((StatusType.InProgress, 1), (template.Status, template.CompletionCount));

        var anchor = template.DueDate!.Value.AddDays(14);
        var copy = await Copy(chores.Id, new { anchorDate = anchor });

        var task = copy.Root;
        Assert.Equal((StatusType.ToDo, 0, anchor), (task.Status, task.CompletionCount, task.DueDate));
        Assert.Equal(("FREQ=WEEKLY;BYDAY=MO", RepeatFrom.Completion), (task.Recurrence, task.RepeatFrom));

        // It is a working recurring task: completing it moves it on to its next occurrence instead of finishing it.
        await Post($"/api/tasks/{task.Id}/complete");
        var done = await Get(task.Id);
        Assert.Equal((StatusType.ToDo, 1), (done.Status, done.CompletionCount));
        Assert.NotEqual(anchor, done.DueDate);
    }

    // ---- where the copy goes ---------------------------------------------------------------

    [Fact]
    public async Task With_a_parent_the_copy_goes_last_under_it()
    {
        var template = await Create("Template");
        await Create("Step", template.Id);
        var parent = await Create("Project");
        await Create("First", parent.Id);
        var second = await Create("Second", parent.Id);
        var topBefore = (await TopLevel()).Count;

        var copy = await Copy(template.Id, new { parentId = parent.Id });

        Assert.Equal(parent.Id, copy.Root.ParentId);
        Assert.Equal(["First", "Second", "Template"], (await Children(parent.Id)).Select(t => t.Title));
        Assert.True(copy.Root.Rank > second.Rank);
        Assert.Equal(topBefore, (await TopLevel()).Count);
    }

    [Fact]
    public async Task A_parent_that_cannot_take_open_work_or_does_not_exist_is_a_400()
    {
        var template = await Create("Template");
        var done = await Create("Finished", status: "Done");
        var underDone = await Create("Under done", done.Id, status: "Done");

        Assert.Contains("Done", await ErrorOn(template.Id, new { parentId = done.Id }, "ParentId"));
        Assert.Contains("Done", await ErrorOn(template.Id, new { parentId = underDone.Id }, "ParentId"));
        Assert.Contains("does not exist", await ErrorOn(template.Id, new { parentId = 999999 }, "ParentId"));
    }

    [Fact]
    public async Task A_copy_can_go_under_the_templates_own_subtask()
    {
        var template = await Create("Template");
        var step = await Create("Step", template.Id);

        var copy = await Copy(template.Id, new { parentId = step.Id });

        Assert.Equal(step.Id, copy.Root.ParentId);
        Assert.Equal(["Template"], (await Children(step.Id)).Select(t => t.Title));
        Assert.Single(await Children(template.Id));
    }

    [Fact]
    public async Task A_copy_can_go_under_the_template_root_itself_and_is_not_copied_into_itself()
    {
        var template = await Create("Template");
        await Create("Step", template.Id);

        var copy = await Copy(template.Id, new { parentId = template.Id });

        // The tree was read before the copy was made: two tasks, not a copy that contains itself.
        Assert.Equal(2, copy.TasksCopied);
        Assert.Equal(template.Id, copy.Root.ParentId);
        Assert.Equal(["Step", "Template"], (await Children(template.Id)).Select(t => t.Title));
        Assert.Equal(["Step"], (await Children(copy.Root.Id)).Select(t => t.Title));
    }

    [Theory]
    [InlineData("text/plain")]
    [InlineData("application/x-www-form-urlencoded")]
    public async Task A_body_that_is_not_JSON_is_a_415(string contentType)
    {
        var template = await Create("Template");
        var total = await TotalTasks();

        var response = await _http.PostAsync($"/api/tasks/{template.Id}/copy", new StringContent("title=x", Encoding.UTF8, contentType));

        Assert.Equal(HttpStatusCode.UnsupportedMediaType, response.StatusCode);
        Assert.Equal(total, await TotalTasks());
    }

    [Fact]
    public async Task An_application_json_request_with_an_empty_body_uses_the_defaults()
    {
        var template = await Create("Template");
        await Create("Step", template.Id);

        var response = await _http.PostAsync($"/api/tasks/{template.Id}/copy", new StringContent("", Encoding.UTF8, "application/json"));
        var text = await response.Content.ReadAsStringAsync();

        Assert.True(response.StatusCode == HttpStatusCode.Created, text);
        var copy = JsonSerializer.Deserialize<CopyTaskResponse>(text, Json)!;
        Assert.Equal(["Template", "Step"], copy.Items.Select(t => t.Title));
        Assert.Null(copy.Root.ParentId);
    }

    [Fact]
    public async Task Without_subtasks_only_the_task_itself_is_copied()
    {
        var template = await Create("Template");
        await Create("Step", template.Id);

        var copy = await Copy(template.Id, new { includeSubtasks = false });

        Assert.Equal(1, copy.TasksCopied);
        Assert.Equal(["Template"], copy.Items.Select(t => t.Title));
        Assert.Empty(await Children(copy.Root.Id));
    }

    // ---- stored data that no longer passes the checks of a create ----------------------------------

    [Fact]
    public async Task A_problem_in_stored_data_is_named_by_the_task_in_the_template_the_root_too()
    {
        var root = await Create("Template");
        var step = await Create("Step", root.Id);
        var fine = await Create("Fine", root.Id);
        using (var scope = _api.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<TaskDbContext>();
            await db.Database.ExecuteSqlInterpolatedAsync($"UPDATE dbo.Tasks SET Recurrence = 'FREQ=SECONDLY' WHERE Id IN ({root.Id}, {step.Id})");
        }
        var total = await TotalTasks();

        var errors = await Errors(await CopyRaw(root.Id, new { title = "Fine title" }));

        Assert.Equal([$"tasks[{root.Id}].recurrence", $"tasks[{step.Id}].recurrence"], errors.Keys.Order());
        Assert.DoesNotContain(errors.Keys, k => k.StartsWith($"tasks[{fine.Id}]"));
        Assert.DoesNotContain("Recurrence", errors.Keys);
        Assert.Equal(total, await TotalTasks());
    }

    // ---- milestone and groups -------------------------------------------------------------------

    [Fact]
    public async Task A_milestone_that_does_not_exist_is_a_400_and_a_reached_one_is_allowed()
    {
        var template = await Create("Template");

        Assert.Contains("does not exist", await ErrorOn(template.Id, new { milestoneId = 999999 }, "MilestoneId"));

        var reached = await CreateMilestone(null);
        await Post($"/api/milestones/{reached.Id}/reach");
        var copy = await Copy(template.Id, new { milestoneId = reached.Id });
        Assert.Equal(reached.Id, copy.Root.MilestoneId);
    }

    [Fact]
    public async Task The_groups_of_the_root_can_be_replaced_and_the_subtasks_keep_their_own()
    {
        var home = await CreateGroup(Unique("home"));
        var work = await CreateGroup(Unique("work"));
        var templates = await CreateGroup(Unique("Templates"));
        var template = await Create("Template", groupIds: [templates.Id, home.Id]);
        await Create("Step", template.Id, groupIds: [work.Id]);

        var copy = await Copy(template.Id, new { groupIds = new[] { work.Id } });

        Assert.Equal([work.Id], copy.Root.GroupIds);
        Assert.Equal([work.Id], Titled(copy, "Step").GroupIds);

        var none = await Copy(template.Id, new { groupIds = Array.Empty<int>() });
        Assert.Empty(none.Root.GroupIds);

        var kept = await Copy(template.Id, new { });
        Assert.Equal(new[] { templates.Id, home.Id }.Order(), kept.Root.GroupIds);

        Assert.Contains("does not exist", await ErrorOn(template.Id, new { groupIds = new[] { 999999 } }, "GroupIds"));
    }

    // ---- dependencies ------------------------------------------------------------------------------

    [Fact]
    public async Task Blockers_inside_the_tree_point_at_the_copies_and_the_others_stay()
    {
        var outside = await Create("Outside blocker");
        var template = await Create("Template");
        var design = await Create("Design", template.Id);
        var dropped = await Create("Dropped", template.Id);
        var build = await Create("Build", template.Id, blockedBy: [design.Id, outside.Id]);
        await Create("Ship", build.Id, blockedBy: [build.Id]);
        await Create("Review", template.Id, blockedBy: [dropped.Id]);
        await Post($"/api/tasks/{dropped.Id}/cancel");

        var copy = await Copy(template.Id);

        var (newDesign, newBuild, newShip, newReview) = (Titled(copy, "Design"), Titled(copy, "Build"), Titled(copy, "Ship"), Titled(copy, "Review"));
        Assert.Equal(new[] { newDesign.Id, outside.Id }.Order(), newBuild.BlockedBy);
        Assert.Equal([newBuild.Id], newShip.BlockedBy);
        Assert.True(newBuild.Blocked);
        Assert.Equal([newBuild.Id], newDesign.Blocking);

        // The outside task now blocks the copy as well as the template task; the template's own links are untouched.
        Assert.Equal(new[] { build.Id, newBuild.Id }.Order(), (await Get(outside.Id)).Blocking);
        Assert.Equal([build.Id], (await Get(design.Id)).Blocking);

        // A link to a dropped (Cancelled) step is left out: the copy is not blocked by a task of the template.
        Assert.Empty(newReview.BlockedBy);
        Assert.False(newReview.Blocked);
        Assert.DoesNotContain(copy.Items, t => t.Title == "Dropped");
    }

    // A template is kept open for reuse, so a copy that kept a blocker pointing at one of the template's own tasks
    // would be blocked for good.

    [Fact]
    public async Task Without_subtasks_a_root_blocked_by_its_own_subtask_is_not_blocked_in_the_copy()
    {
        var release = await Create("Release");
        var qa = await Create("QA", release.Id);
        var put = await _http.PutAsJsonAsync($"/api/tasks/{release.Id}/blocked-by", new { blockedBy = new[] { qa.Id } }, Json);
        Assert.True(put.IsSuccessStatusCode, await put.Content.ReadAsStringAsync());
        Assert.True((await Get(release.Id)).Blocked);

        var alone = await Copy(release.Id, new { includeSubtasks = false });
        Assert.Empty(alone.Root.BlockedBy);
        Assert.False(alone.Root.Blocked);

        // With the subtasks it points at the copy of QA, as before.
        var whole = await Copy(release.Id);
        Assert.Equal([Titled(whole, "QA").Id], whole.Root.BlockedBy);
        Assert.NotEqual(qa.Id, Titled(whole, "QA").Id);
    }

    [Fact]
    public async Task A_blocker_under_a_dropped_Cancelled_step_is_left_out_at_any_depth()
    {
        var plan = await Create("Plan the event");
        var venueA = await Create("Venue A", plan.Id);
        var venueB = await Create("Venue B", plan.Id);
        var callB = await Create("Call B", venueB.Id);
        var deepB = await Create("Quote B", callB.Id);
        var outside = await Create("Budget approved");
        await Create("Book", plan.Id, blockedBy: [venueA.Id, callB.Id, deepB.Id, outside.Id]);
        await Post($"/api/tasks/{venueB.Id}/cancel");

        var copy = await Copy(plan.Id);

        Assert.DoesNotContain(copy.Items, t => t.Title is "Venue B" or "Call B" or "Quote B");
        var book = Titled(copy, "Book");
        Assert.Equal(new[] { Titled(copy, "Venue A").Id, outside.Id }.Order(), book.BlockedBy);
        // The template's own Book is untouched.
        Assert.Equal(4, (await Get((await Children(plan.Id)).Single(t => t.Title == "Book").Id)).BlockedBy.Count);
    }

    [Fact]
    public async Task A_blocker_outside_the_roots_subtree_is_kept_even_a_sibling_of_a_copied_sub_checklist()
    {
        var project = await Create("Project");
        var sibling = await Create("Sibling step", project.Id);
        var template = await Create("Sub-checklist", project.Id, blockedBy: [sibling.Id]);
        var inside = await Create("Inside", template.Id);
        var elsewhere = await Create("Elsewhere");
        await Create("Later", template.Id, blockedBy: [inside.Id, elsewhere.Id, sibling.Id]);

        var copy = await Copy(template.Id);

        Assert.Equal([sibling.Id], copy.Root.BlockedBy);
        Assert.Equal(new[] { Titled(copy, "Inside").Id, elsewhere.Id, sibling.Id }.Order(), Titled(copy, "Later").BlockedBy);
    }

    // ---- limits and cost --------------------------------------------------------------------------------

    // A template of `count` tasks in all: a root with `count - 1` subtasks, made by an import (which allows 1000).
    private async Task<TaskResponse> BigTemplate(int count)
    {
        var body = new
        {
            tasks = new[]
            {
                new
                {
                    title = "Big template",
                    subtasks = Enumerable.Range(0, count - 1).Select(i => new { title = $"step {i}" }).ToArray(),
                },
            },
        };
        var response = await _http.PostAsJsonAsync("/api/tasks/import", body, Json);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<ImportResponse>(Json))!.Items[0];
    }

    [Fact]
    public async Task A_tree_of_1000_tasks_can_be_copied_and_one_of_1001_is_a_400_that_creates_nothing()
    {
        var template = await BigTemplate(1000);

        var copy = await Copy(template.Id, new { title = "Copy of 1000" });
        Assert.Equal(1000, copy.TasksCopied);
        Assert.Equal(999, await SubtaskCount(copy.Root.Id));

        await Create("One too many", template.Id);
        var before = await TotalTasks();

        var message = await ErrorOn(template.Id, new { }, "IncludeSubtasks");
        Assert.Contains("1000", message);

        Assert.Equal(before, await TotalTasks());
        // Copying the task alone is always fine.
        Assert.Equal(1, (await Copy(template.Id, new { includeSubtasks = false })).TasksCopied);
    }

    [Fact]
    public async Task Copying_a_big_tree_does_not_query_once_per_task()
    {
        var group = await CreateGroup(Unique("cost"));
        var milestone = await CreateMilestone(new DateTime(2027, 1, 1));

        // The same shape, a root and two levels below it, with groups, blockers and dates on every task.
        async Task<int> CommandsFor(int count)
        {
            var response = await _http.PostAsJsonAsync("/api/tasks/import", new
            {
                createMissing = false,
                tasks = new[]
                {
                    new
                    {
                        title = $"template {count}",
                        milestone = milestone.Name,
                        dueDate = new DateTime(2026, 12, 20),
                        subtasks = Enumerable.Range(0, count).Select(i => new
                        {
                            title = $"step {i}",
                            key = $"k{i}",
                            blockedBy = i > 0 ? new[] { $"k{i - 1}" } : [],
                            groups = new[] { group.Name },
                            dueDate = new DateTime(2026, 12, 1),
                            subtasks = new[] { new { title = "sub", dueDate = new DateTime(2026, 11, 30) } },
                        }).ToArray(),
                    },
                },
            }, Json);
            Assert.Equal(HttpStatusCode.Created, response.StatusCode);
            var root = (await response.Content.ReadFromJsonAsync<ImportResponse>(Json))!.Items[0];

            var before = _api.Commands.Count;
            var copy = await Copy(root.Id, new { anchorDate = new DateTime(2027, 2, 1) });
            Assert.Equal(1 + count * 2, copy.TasksCopied);
            return _api.Commands.Count - before;
        }

        var withFew = await CommandsFor(2);
        var withMany = await CommandsFor(150);

        Assert.True(withFew >= 8, $"The command counter is not seeing the app's queries ({withFew}).");
        // The reads are a fixed number (one per level, the groups, the blockers, the milestone, the last rank, and two for
        // the response); only the save grows, in batches of up to 42 statements: 301 tasks with their memberships and
        // blockers (about 600 rows) are a dozen or so more commands, never one per task (that would be 300 more).
        Assert.True(withMany <= withFew + 20, $"5 tasks took {withFew} SQL commands, 301 took {withMany}.");
        Assert.True(withMany < 40, $"Copying 301 tasks sent {withMany} SQL commands.");
    }
}
