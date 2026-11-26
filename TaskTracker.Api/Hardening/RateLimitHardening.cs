using System.Globalization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;

namespace TaskTracker.Api.Hardening;

/// <summary>
/// <c>RateLimiting</c> section. Off unless <see cref="Enabled"/> is true. Clients are told apart by remote IP address
/// (behind a reverse proxy, turn on forwarded headers so that is the caller's address, not the proxy's).
/// </summary>
public sealed class RateLimitOptions
{
    public const string Section = "RateLimiting";

    public bool Enabled { get; set; }

    /// <summary><c>Fixed</c> or <c>Sliding</c> window.</summary>
    public string Mode { get; set; } = "Fixed";

    /// <summary>Requests allowed per client in one window.</summary>
    public int PermitLimit { get; set; } = 600;

    public int WindowSeconds { get; set; } = 60;

    /// <summary>Sliding mode only: how many segments the window is divided into.</summary>
    public int SegmentsPerWindow { get; set; } = 6;

    /// <summary>Requests that wait for the next window instead of failing at once. 0 = reject immediately.</summary>
    public int QueueLimit { get; set; }
}

internal static class RateLimitHardening
{
    public static IServiceCollection AddApiRateLimiting(this IServiceCollection services)
    {
        services.AddOptions<RateLimitOptions>().BindConfiguration(RateLimitOptions.Section);
        services.AddRateLimiter(_ => { });

        // Configured lazily, from the final configuration.
        services.AddOptions<RateLimiterOptions>().Configure<IOptions<RateLimitOptions>>((limiter, settings) =>
        {
            var o = settings.Value;
            if (!o.Enabled) return;

            limiter.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            limiter.OnRejected = async (context, ct) =>
            {
                var response = context.HttpContext.Response;
                if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
                    response.Headers.RetryAfter = ((int)Math.Ceiling(retryAfter.TotalSeconds)).ToString(CultureInfo.InvariantCulture);

                await Results.Problem(
                        title: "Too many requests",
                        detail: "The rate limit was reached. Retry after the time in the Retry-After header.",
                        statusCode: StatusCodes.Status429TooManyRequests)
                    .ExecuteAsync(context.HttpContext);
            };

            var window = TimeSpan.FromSeconds(Math.Max(1, o.WindowSeconds));
            var sliding = o.Mode.Equals("Sliding", StringComparison.OrdinalIgnoreCase);

            limiter.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(http =>
            {
                // Health probes must keep working however busy the API is.
                if (http.Request.Path.StartsWithSegments("/health", StringComparison.OrdinalIgnoreCase))
                    return RateLimitPartition.GetNoLimiter("health");

                var client = http.Connection.RemoteIpAddress?.ToString() ?? "unknown";
                return sliding
                    ? RateLimitPartition.GetSlidingWindowLimiter(client, _ => new SlidingWindowRateLimiterOptions
                    {
                        PermitLimit = o.PermitLimit,
                        Window = window,
                        SegmentsPerWindow = Math.Max(1, o.SegmentsPerWindow),
                        QueueLimit = o.QueueLimit,
                        QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                    })
                    : RateLimitPartition.GetFixedWindowLimiter(client, _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = o.PermitLimit,
                        Window = window,
                        QueueLimit = o.QueueLimit,
                        QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                    });
            });
        });
        return services;
    }

    public static void LogRateLimiting(this WebApplication app, ILogger log)
    {
        var o = app.Services.GetRequiredService<IOptions<RateLimitOptions>>().Value;
        if (o.Enabled)
            log.LogInformation("Rate limiting is on: {Limit} requests per {Seconds}s per client ({Mode} window).", o.PermitLimit, o.WindowSeconds, o.Mode);
    }
}
