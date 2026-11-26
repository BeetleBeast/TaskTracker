namespace TaskTracker.Api.Hardening;

/// <summary>
/// A clock whose "local" time is a configured time zone instead of the server's. The whole app reads
/// <c>GetLocalNow()</c> for "today" (recurrence, overdue checks, timestamps), so this is the only place the zone matters.
/// </summary>
public sealed class ZonedTimeProvider(TimeProvider inner, TimeZoneInfo zone) : TimeProvider
{
    public override TimeZoneInfo LocalTimeZone => zone;

    public override DateTimeOffset GetUtcNow() => inner.GetUtcNow();

    public override long GetTimestamp() => inner.GetTimestamp();

    public override long TimestampFrequency => inner.TimestampFrequency;
}

internal static class TimeZoneHardening
{
    public const string ConfigKey = "Time:ZoneId";

    /// <summary>
    /// <c>Time:ZoneId</c> takes an IANA id (<c>Europe/Brussels</c>) or a Windows id (<c>Romance Standard Time</c>);
    /// .NET converts between the two when ICU and the OS time zone data are present. Not set: the server's local zone,
    /// which is what the app always used. A zone that cannot be found stops the app at startup rather than silently
    /// falling back, because the wrong "today" corrupts recurrence dates.
    /// </summary>
    public static IServiceCollection AddApiTimeZone(this IServiceCollection services)
    {
        services.AddSingleton<TimeProvider>(sp =>
        {
            var id = sp.GetRequiredService<IConfiguration>()[ConfigKey];
            if (string.IsNullOrWhiteSpace(id)) return TimeProvider.System;

            try
            {
                return new ZonedTimeProvider(TimeProvider.System, TimeZoneInfo.FindSystemTimeZoneById(id.Trim()));
            }
            catch (Exception ex) when (ex is TimeZoneNotFoundException or InvalidTimeZoneException)
            {
                throw new InvalidOperationException(
                    $"{ConfigKey} '{id}' is not a known time zone. Use an IANA id such as Europe/Brussels. " +
                    "In a slim container, install the tzdata package (and ICU) so zones are available.", ex);
            }
        });
        return services;
    }

    public static void LogTimeZone(this WebApplication app, ILogger log)
    {
        // Resolving the clock here makes a bad Time:ZoneId fail at startup.
        var zone = app.Services.GetRequiredService<TimeProvider>().LocalTimeZone;
        var configured = !string.IsNullOrWhiteSpace(app.Configuration[ConfigKey]);
        log.LogInformation("Local time is {Zone} ({Source}); \"today\" for recurrence and due dates follows it.",
            zone.Id, configured ? ConfigKey : "server default, set " + ConfigKey + " to pin it");
    }
}
