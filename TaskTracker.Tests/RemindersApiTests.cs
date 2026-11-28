using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using TaskTracker.Api.Dtos;
using TaskTracker.Api.Model;

namespace TaskTracker.Tests;

/// <summary>Reminders end to end: real HTTP requests into the real app and a real SQL Server.</summary>
public class RemindersApiTests : IClassFixture<ApiFixture>
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    // Far from the dates of the other tests, so their reminders don't turn up in this file's windows. The filter tests
    // check which of their own tasks are in a range, so they don't depend on that anyway.
    private static readonly DateTime Due = new(2150, 6, 1, 9, 0, 0);

    private readonly ApiFixture _api;
    private readonly HttpClient _http;

    public RemindersApiTests(ApiFixture api)
    {
        _api = api;
        _http = api.CreateClient();
        api.Clock.Now = new DateTime(2026, 11, 24, 9, 0, 0);
    }

    private async Task<TaskResponse> Create(object body)
    {
        var response = await _http.PostAsJsonAsync("/api/tasks", body, Json);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<TaskResponse>(Json))!;
    }

    private async Task<TaskResponse> Get(int id) => (await _http.GetFromJsonAsync<TaskResponse>($"/api/tasks/{id}", Json))!;

    private async Task<List<TaskResponse>> List(string query) =>
        (await _http.GetFromJsonAsync<TaskListResponse>($"/api/tasks?{query}", Json))!.Items.ToList();

    private Task<HttpResponseMessage> Put(int id, object body) => _http.PutAsJsonAsync($"/api/tasks/{id}", body, Json);

    private Task<HttpResponseMessage> Patch(int id, string json) =>
        _http.SendAsync(new HttpRequestMessage(HttpMethod.Patch, $"/api/tasks/{id}")
        {
            Content = new StringContent(json, System.Text.Encoding.UTF8, "application/merge-patch+json"),
        });

    private static string Stamp(DateTime value) => value.ToString("yyyy-MM-ddTHH:mm:ss");

    private static string Window(DateTime from, DateTime to) => $"remindFrom={Stamp(from)}&remindTo={Stamp(to)}&limit=500";

    private static readonly object[] TwoReminders = [new { minutesBefore = 60 }, new { minutesBefore = 0, of = "Scheduled" }];

    // ---- create, replace, patch -----------------------------------------------------------

    [Fact]
    public async Task Created_reminders_come_back_sorted_with_their_times()
    {
        var task = await Create(new
        {
            title = "Pay the bill",
            dueDate = Due,
            scheduledDate = Due.AddDays(-1),
            reminders = new object[]
            {
                new { minutesBefore = 1440, of = "Scheduled" },
                new { minutesBefore = 60 },
                new { minutesBefore = 60 },
                new { minutesBefore = 0, of = "Due" },
            },
        });

        Assert.Equal(
            new[] { (0, ReminderAnchor.Due), (60, ReminderAnchor.Due), (1440, ReminderAnchor.Scheduled) },
            task.Reminders.Select(r => (r.MinutesBefore!.Value, r.Of!.Value)).ToArray());
        Assert.Equal(
            new[] { Due.AddDays(-1).AddMinutes(-1440), Due.AddMinutes(-60), Due },
            task.ReminderTimes.ToArray());
        Assert.Equal(task.ReminderTimes.ToArray(), (await Get(task.Id)).ReminderTimes.ToArray());
    }

    [Fact]
    public async Task A_reminder_whose_date_the_task_does_not_have_is_kept_but_has_no_time()
    {
        var task = await Create(new { title = "undated", reminders = TwoReminders });

        Assert.Equal(2, task.Reminders.Count);
        Assert.Empty(task.ReminderTimes);
    }

    [Fact]
    public async Task Put_replaces_the_reminders_and_leaving_them_out_clears_them()
    {
        var task = await Create(new { title = "t", dueDate = Due, reminders = TwoReminders });

        var replaced = await Put(task.Id, new { title = "t", status = "ToDo", dueDate = Due, reminders = new[] { new { minutesBefore = 15 } } });
        Assert.Equal(HttpStatusCode.OK, replaced.StatusCode);
        var after = (await replaced.Content.ReadFromJsonAsync<TaskResponse>(Json))!;
        Assert.Equal(15, Assert.Single(after.Reminders).MinutesBefore);
        Assert.Equal(Due.AddMinutes(-15), Assert.Single(after.ReminderTimes));

        var cleared = await Put(task.Id, new { title = "t", status = "ToDo", dueDate = Due });
        Assert.Equal(HttpStatusCode.OK, cleared.StatusCode);
        Assert.Empty((await cleared.Content.ReadFromJsonAsync<TaskResponse>(Json))!.Reminders);
    }

    [Fact]
    public async Task A_patch_keeps_clears_or_replaces_the_reminders()
    {
        var task = await Create(new { title = "t", dueDate = Due, reminders = TwoReminders });

        var renamed = await Patch(task.Id, """{ "title": "renamed" }""");
        Assert.Equal(HttpStatusCode.OK, renamed.StatusCode);
        Assert.Equal(2, (await Get(task.Id)).Reminders.Count);

        var replaced = await Patch(task.Id, """{ "reminders": [ { "minutesBefore": 5 } ] }""");
        Assert.Equal(HttpStatusCode.OK, replaced.StatusCode);
        Assert.Equal(5, Assert.Single((await Get(task.Id)).Reminders).MinutesBefore);

        var cleared = await Patch(task.Id, """{ "reminders": null }""");
        Assert.Equal(HttpStatusCode.OK, cleared.StatusCode);
        Assert.Empty((await Get(task.Id)).Reminders);
    }

    [Fact]
    public async Task Invalid_reminders_are_a_400_on_Reminders()
    {
        var response = await _http.PostAsJsonAsync("/api/tasks", new { title = "t", reminders = new[] { new { minutesBefore = 525601 } } }, Json);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var errors = (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errors");
        Assert.Contains(errors.EnumerateObject(), p => string.Equals(p.Name, "reminders", StringComparison.OrdinalIgnoreCase));
    }

    // ---- the filter ---------------------------------------------------------------------------

    [Fact]
    public async Task The_remind_window_is_inclusive_and_never_matches_done_or_cancelled_tasks()
    {
        var dueAt = Due.AddDays(3);
        var inside = await Create(new { title = "due, an hour before", dueDate = dueAt, reminders = new[] { new { minutesBefore = 60 } } });
        var onTheEnd = await Create(new { title = "scheduled, at the end", scheduledDate = dueAt, reminders = new[] { new { minutesBefore = 0, of = "Scheduled" } } });
        var done = await Create(new { title = "done", status = "Done", dueDate = dueAt, reminders = new[] { new { minutesBefore = 60 } } });
        var cancelled = await Create(new { title = "cancelled", status = "Cancelled", dueDate = dueAt, reminders = new[] { new { minutesBefore = 60 } } });
        var justBefore = await Create(new { title = "a minute too early", dueDate = dueAt, reminders = new[] { new { minutesBefore = 61 } } });
        var justAfter = await Create(new { title = "a minute late", dueDate = dueAt.AddMinutes(1), reminders = new[] { new { minutesBefore = 0 } } });
        var undated = await Create(new { title = "no date", reminders = new[] { new { minutesBefore = 60 } } });

        var found = (await List(Window(dueAt.AddMinutes(-60), dueAt))).Select(t => t.Id).ToHashSet();

        Assert.Contains(inside.Id, found);
        Assert.Contains(onTheEnd.Id, found);
        Assert.DoesNotContain(done.Id, found);
        Assert.DoesNotContain(cancelled.Id, found);
        Assert.DoesNotContain(justBefore.Id, found);
        Assert.DoesNotContain(justAfter.Id, found);
        Assert.DoesNotContain(undated.Id, found);
    }

    [Fact]
    public async Task Either_end_of_the_remind_window_may_be_left_out()
    {
        var dueAt = Due.AddDays(10);
        var task = await Create(new { title = "open-ended", dueDate = dueAt, reminders = new[] { new { minutesBefore = 0 } } });

        var fromOnly = (await List($"remindFrom={Stamp(dueAt)}&limit=500")).Select(t => t.Id).ToHashSet();
        var toOnly = (await List($"remindTo={Stamp(dueAt)}&limit=500")).Select(t => t.Id).ToHashSet();

        Assert.Contains(task.Id, fromOnly);
        Assert.Contains(task.Id, toOnly);
    }

    [Fact]
    public async Task A_recurring_tasks_reminders_follow_it_when_it_is_completed()
    {
        var dueAt = Due.AddDays(20);
        var task = await Create(new { title = "daily", dueDate = dueAt, recurrence = "FREQ=DAILY", reminders = new[] { new { minutesBefore = 60 } } });
        Assert.Equal(dueAt.AddMinutes(-60), Assert.Single(task.ReminderTimes));

        var completed = await _http.PostAsync($"/api/tasks/{task.Id}/complete", null);
        Assert.Equal(HttpStatusCode.OK, completed.StatusCode);
        var next = (await completed.Content.ReadFromJsonAsync<TaskResponse>(Json))!;

        Assert.Equal(dueAt.AddDays(1).AddMinutes(-60), Assert.Single(next.ReminderTimes));
        Assert.DoesNotContain(task.Id, (await List(Window(dueAt.AddMinutes(-60), dueAt.AddMinutes(-60)))).Select(t => t.Id));
        Assert.Contains(task.Id, (await List(Window(next.ReminderTimes[0], next.ReminderTimes[0]))).Select(t => t.Id));
    }

    // ---- a Done task ------------------------------------------------------------------------

    [Fact]
    public async Task A_done_task_s_reminders_are_locked_like_the_rest_of_it()
    {
        var task = await Create(new { title = "finished", status = "Done", dueDate = Due, reminders = TwoReminders });

        var put = await Put(task.Id, new { title = "finished", status = "ToDo", dueDate = Due });
        var patch = await Patch(task.Id, """{ "reminders": [] }""");

        Assert.Equal(HttpStatusCode.Conflict, put.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, patch.StatusCode);
        Assert.Equal(2, (await Get(task.Id)).Reminders.Count);
    }

    // ---- queries -------------------------------------------------------------------------------

    [Fact]
    public async Task Listing_by_reminder_window_does_not_query_once_per_task()
    {
        async Task<int> CommandsForList(string query)
        {
            var before = _api.Commands.Count;
            await List(query);
            return _api.Commands.Count - before;
        }

        var windowAt = Due.AddDays(40);
        var query = Window(windowAt.AddMinutes(-60), windowAt);
        await Create(new { title = "one", dueDate = windowAt, reminders = new[] { new { minutesBefore = 60 } } });
        var withFew = await CommandsForList(query);

        for (var i = 0; i < 25; i++)
            await Create(new { title = $"many {i}", dueDate = windowAt, reminders = TwoReminders.Take(1) });
        var withMany = await CommandsForList(query);

        Assert.True(withFew >= 2, "The command counter is not seeing the app's queries.");
        Assert.Equal(withFew, withMany);
        Assert.True(withMany <= 6, $"The reminder list sent {withMany} SQL commands.");
    }
}
