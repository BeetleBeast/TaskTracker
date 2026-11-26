using System.Net;
using System.Net.Http.Json;
using Microsoft.Extensions.Options;
using TaskTracker.Api.Model;
using TaskTracker.Api.Service;

namespace TaskTracker.Tests;

public class RecurrenceLimitTests
{
    // 2026-11-24 is a Tuesday.
    private static readonly DateTime Nine = new(2026, 11, 24, 9, 0, 0);

    private sealed class FixedClock(DateTime localNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(DateTime.SpecifyKind(localNow, DateTimeKind.Utc));
        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
    }

    private static TaskService Service(int? maxOccurrences = null, int? budgetMs = null)
    {
        var options = new RecurrenceOptions();
        if (maxOccurrences is { } max) options.MaxOccurrencesScanned = max;
        if (budgetMs is { } budget) options.ScanTimeBudgetMs = budget;
        return new TaskService(new FixedClock(Nine), Options.Create(options));
    }

    private static TaskItem EveryMinute(TimeSpan leftAlone) => new()
    {
        Id = 1,
        Title = "test",
        DueDate = Nine - leftAlone,
        Recurrence = "FREQ=MINUTELY",
    };

    // Just under two years, the documented catch-up limit (about 998,000 of the 1,000,000 occurrences allowed).
    private static readonly TimeSpan JustUnderTwoYears = TimeSpan.FromMinutes(998_000);

    [Fact]
    public void By_default_an_every_minute_task_left_for_just_under_two_years_can_still_be_completed()
    {
        var task = EveryMinute(JustUnderTwoYears);

        Service().Complete(task);

        Assert.Equal(Nine.AddMinutes(1), task.DueDate);
        Assert.Equal(StatusType.ToDo, task.Status);
    }

    [Fact]
    public void A_task_left_longer_than_the_default_cap_is_refused_and_left_untouched()
    {
        var task = EveryMinute(TimeSpan.FromMinutes(1_100_000));
        var due = task.DueDate;

        var ex = Assert.Throws<InvalidOperationException>(() => Service().Complete(task));

        Assert.Contains("1000000", ex.Message);
        Assert.Equal(due, task.DueDate);
        Assert.Equal(0, task.CompletionCount);
    }

    [Fact]
    public void The_cap_is_configurable()
    {
        // A week is 10,080 occurrences.
        var week = EveryMinute(TimeSpan.FromDays(7));

        var ex = Assert.Throws<InvalidOperationException>(() => Service(maxOccurrences: 5_000).Complete(week));
        Assert.Contains("5000", ex.Message);
        Assert.Equal(0, week.CompletionCount);

        var hour = EveryMinute(TimeSpan.FromHours(1));
        Service(maxOccurrences: 5_000).Complete(hour);
        Assert.Equal(Nine.AddMinutes(1), hour.DueDate);
    }

    [Fact]
    public void A_scan_that_runs_over_its_time_budget_is_refused_and_left_untouched()
    {
        var task = EveryMinute(JustUnderTwoYears);
        var due = task.DueDate;

        var ex = Assert.Throws<InvalidOperationException>(() => Service(budgetMs: 1).Complete(task));

        Assert.Contains("took longer than 1 ms", ex.Message);
        Assert.Equal(due, task.DueDate);
        Assert.Equal(0, task.CompletionCount);
    }

    [Fact]
    public void A_zero_budget_turns_the_time_limit_off()
    {
        var task = EveryMinute(TimeSpan.FromDays(30));

        Service(budgetMs: 0).Complete(task);

        Assert.Equal(Nine.AddMinutes(1), task.DueDate);
    }

    [Fact]
    public void A_cancelled_request_stops_the_scan()
    {
        var task = EveryMinute(JustUnderTwoYears);
        using var cancelled = new CancellationTokenSource();
        cancelled.Cancel();

        Assert.ThrowsAny<OperationCanceledException>(() => Service().Complete(task, cancelled.Token));
        Assert.Equal(0, task.CompletionCount);
    }

    [Fact]
    public void NextOccurrence_honours_cancellation_too()
    {
        var task = EveryMinute(JustUnderTwoYears);
        using var cancelled = new CancellationTokenSource();
        cancelled.Cancel();

        Assert.ThrowsAny<OperationCanceledException>(() => Service().NextOccurrence(task, cancelled.Token));
    }

    [Fact]
    public void Common_rules_are_nowhere_near_the_limits()
    {
        var task = new TaskItem { Id = 1, Title = "weekly", DueDate = Nine.AddYears(-5), Recurrence = "FREQ=WEEKLY;BYDAY=MO" };

        // About 260 occurrences to skip, far below the default limits.
        Service().Complete(task);

        Assert.Equal(new DateTime(2026, 11, 30, 9, 0, 0), task.DueDate);
    }
}

public class RecurrenceLimitApiTests : IClassFixture<RecurrenceLimitApiTests.Factory>
{
    private static readonly DateTime Now = new(2026, 11, 24, 9, 0, 0);

    public sealed class Factory() : HardenedApiFactory(new()
    {
        ["Recurrence:MaxOccurrencesScanned"] = "1000",
    }, new TestClock(Now));

    private readonly Factory _api;

    public RecurrenceLimitApiTests(Factory api) => _api = api;

    private async Task<int> CreateEveryMinute(DateTime due)
    {
        var response = await _api.CreateClient().PostAsJsonAsync("/api/tasks", new
        {
            title = "scan",
            dueDate = due.ToString("s"),
            recurrence = "FREQ=MINUTELY",
        });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<System.Text.Json.JsonElement>()).GetProperty("id").GetInt32();
    }

    [Fact]
    public async Task The_configured_cap_applies_to_the_complete_endpoint()
    {
        var http = _api.CreateClient();
        var tooOld = await CreateEveryMinute(Now.AddDays(-2));   // 2,880 occurrences to catch up
        var recent = await CreateEveryMinute(Now.AddMinutes(-30));

        var refused = await http.PostAsync($"/api/tasks/{tooOld}/complete", null);
        Assert.Equal(HttpStatusCode.Conflict, refused.StatusCode);
        Assert.Contains("scanned more than 1000", await refused.Content.ReadAsStringAsync());

        Assert.Equal(HttpStatusCode.OK, (await http.PostAsync($"/api/tasks/{recent}/complete", null)).StatusCode);
    }
}
