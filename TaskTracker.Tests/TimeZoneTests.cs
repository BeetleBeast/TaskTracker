using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using TaskTracker.Api.Hardening;
using TaskTracker.Api.Model;
using TaskTracker.Api.Service;

namespace TaskTracker.Tests;

public class ZonedTimeProviderTests
{
    private sealed class UtcClock(DateTimeOffset utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utcNow;
    }

    // 2026-11-24 23:30 UTC: still Tuesday in UTC, already Wednesday 12:30 in Auckland (UTC+13 in November).
    private static readonly DateTimeOffset Instant = new(2026, 11, 24, 23, 30, 0, TimeSpan.Zero);

    private static ZonedTimeProvider In(string zoneId) =>
        new(new UtcClock(Instant), TimeZoneInfo.FindSystemTimeZoneById(zoneId));

    [Fact]
    public void Local_now_is_read_in_the_configured_zone_not_the_servers()
    {
        var auckland = In("Pacific/Auckland").GetLocalNow();
        var utc = In("UTC").GetLocalNow();

        Assert.Equal(new DateTime(2026, 11, 25, 12, 30, 0), auckland.DateTime);
        Assert.Equal(TimeSpan.FromHours(13), auckland.Offset);
        Assert.Equal(new DateTime(2026, 11, 24, 23, 30, 0), utc.DateTime);
        Assert.Equal(Instant, auckland.ToUniversalTime()); // same instant, different wall clock
    }

    [Fact]
    public void The_zone_follows_daylight_saving()
    {
        var summer = new ZonedTimeProvider(new UtcClock(new(2026, 7, 1, 12, 0, 0, TimeSpan.Zero)), TimeZoneInfo.FindSystemTimeZoneById("Europe/Brussels"));
        var winter = new ZonedTimeProvider(new UtcClock(new(2026, 12, 1, 12, 0, 0, TimeSpan.Zero)), TimeZoneInfo.FindSystemTimeZoneById("Europe/Brussels"));

        Assert.Equal(TimeSpan.FromHours(2), summer.GetLocalNow().Offset);
        Assert.Equal(TimeSpan.FromHours(1), winter.GetLocalNow().Offset);
    }

    [Fact]
    public void The_zone_decides_what_today_is_for_recurrence()
    {
        // Daily task due Tuesday 09:00, completed at the instant above.
        TaskItem Daily() => new() { Id = 1, Title = "daily", DueDate = new DateTime(2026, 11, 24, 9, 0, 0), Recurrence = "FREQ=DAILY" };

        var inUtc = Daily();
        new TaskService(In("UTC"), Options.Create(new RecurrenceOptions())).Complete(inUtc);
        Assert.Equal(new DateTime(2026, 11, 25, 9, 0, 0), inUtc.DueDate); // still Tuesday: next is Wednesday

        var inAuckland = Daily();
        new TaskService(In("Pacific/Auckland"), Options.Create(new RecurrenceOptions())).Complete(inAuckland);
        Assert.Equal(new DateTime(2026, 11, 26, 9, 0, 0), inAuckland.DueDate); // already Wednesday: next is Thursday
    }
}

public class TimeZoneConfigurationTests
{
    private static async Task<TimeProvider> Resolve(Dictionary<string, string?>? settings)
    {
        var api = new HardenedApiFactory(settings);
        await api.InitializeAsync();
        try { return api.Services.GetRequiredService<TimeProvider>(); }
        finally { await api.DisposeAsync(); }
    }

    [Fact]
    public async Task Without_a_zone_the_server_clock_is_used_as_before()
    {
        var time = await Resolve(null);

        Assert.Same(TimeProvider.System, time);
    }

    [Theory]
    [InlineData("Pacific/Auckland")]
    [InlineData("New Zealand Standard Time")] // the Windows id for the same zone
    public async Task An_iana_or_windows_zone_id_can_be_configured(string zoneId)
    {
        var time = await Resolve(new() { ["Time:ZoneId"] = zoneId });

        Assert.IsType<ZonedTimeProvider>(time);
        Assert.Equal(TimeZoneInfo.FindSystemTimeZoneById("Pacific/Auckland").GetUtcOffset(DateTimeOffset.UtcNow), time.GetLocalNow().Offset);
    }

    [Fact]
    public void An_unknown_zone_stops_startup_with_a_clear_message()
    {
        using var api = new HardenedApiFactory(new() { ["Time:ZoneId"] = "Mars/Olympus_Mons" });

        var ex = Assert.ThrowsAny<Exception>(() => api.Services);

        Assert.Contains("Time:ZoneId 'Mars/Olympus_Mons' is not a known time zone", ex.ToString());
    }
}
