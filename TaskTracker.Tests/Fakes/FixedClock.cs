namespace TaskTracker.Tests.Fakes;

/// <summary>A clock stopped at one wall-clock time, in a UTC "local" zone so no offset applies.</summary>
public sealed class FixedClock(DateTime localNow) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => new(DateTime.SpecifyKind(localNow, DateTimeKind.Utc));

    public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
}
