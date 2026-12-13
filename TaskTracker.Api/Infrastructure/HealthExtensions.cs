using System.Text.Json;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace TaskTracker.Api.Infrastructure;

/// <summary>
/// <c>/health/live</c>: the process is up and answering (no dependencies are checked).
/// <c>/health</c>: also whether the database can be reached and has the tables and columns the code expects.
/// </summary>
public static class HealthExtensions
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public static IServiceCollection AddApiHealthChecks(this IServiceCollection services)
    {
        services.AddHealthChecks()
            .AddDbContextCheck<Data.TaskDbContext>("database")
            .AddCheck<SchemaHealthCheck>("schema");
        services.AddHostedService<SchemaStartupCheck>();
        return services;
    }

    public static IEndpointRouteBuilder MapApiHealthChecks(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapHealthChecks("/health/live", new HealthCheckOptions
        {
            Predicate = _ => false, // run no checks: reaching this code is the answer
            ResponseWriter = WriteJson,
        }).AllowAnonymous();

        endpoints.MapHealthChecks("/health", new HealthCheckOptions { ResponseWriter = WriteJson }).AllowAnonymous();
        return endpoints;
    }

    // Status and timing only. A check's description and exception (connection string, server name,
    // error text) are deliberately left out: this endpoint is meant to be reachable without logging in.
    private static Task WriteJson(HttpContext context, HealthReport report)
    {
        context.Response.ContentType = "application/json";
        return JsonSerializer.SerializeAsync(context.Response.Body, new
        {
            status = report.Status.ToString(),
            totalDurationMs = (long)report.TotalDuration.TotalMilliseconds,
            checks = report.Entries.Select(e => new
            {
                name = e.Key,
                status = e.Value.Status.ToString(),
                durationMs = (long)e.Value.Duration.TotalMilliseconds,
            }),
        }, Json, context.RequestAborted);
    }
}
