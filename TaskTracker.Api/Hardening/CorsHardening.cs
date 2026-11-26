using Microsoft.AspNetCore.Cors.Infrastructure;
using Microsoft.Extensions.Options;

namespace TaskTracker.Api.Hardening;

internal static class CorsHardening
{
    public const string ConfigKey = "Cors:AllowedOrigins";

    /// <summary>
    /// Cross-origin calls are refused unless their origin is listed in <c>Cors:AllowedOrigins</c> (an array, or one
    /// comma-separated value). A single <c>*</c> allows every origin; avoid it on an exposed API.
    /// </summary>
    public static IServiceCollection AddApiCors(this IServiceCollection services)
    {
        services.AddCors();
        services.AddOptions<CorsOptions>().Configure<IConfiguration>((cors, configuration) =>
        {
            var origins = ConfigList.Read(configuration, ConfigKey);
            if (origins.Length == 0) return; // no policy: browsers keep blocking cross-origin calls

            cors.AddDefaultPolicy(policy =>
            {
                if (origins.Contains("*")) policy.AllowAnyOrigin();
                else policy.WithOrigins(origins);

                policy.AllowAnyHeader().AllowAnyMethod();
            });
        });
        return services;
    }

    public static void LogCors(this WebApplication app, ILogger log)
    {
        var origins = ConfigList.Read(app.Configuration, ConfigKey);
        if (origins.Contains("*"))
            log.LogWarning("{Key} contains '*': any website may call this API from a browser.", ConfigKey);
        else if (origins.Length > 0)
            log.LogInformation("CORS allows {Count} origin(s): {Origins}.", origins.Length, string.Join(", ", origins));
    }

    /// <summary>
    /// AllowedHosts is the one setting that is deliberately not "open" outside Development: appsettings.json ships
    /// "localhost" and only appsettings.Development.json uses "*". Say so when a deployment ends up with "*".
    /// </summary>
    public static void LogAllowedHosts(this WebApplication app, ILogger log)
    {
        if (app.Environment.IsDevelopment()) return;

        var hosts = app.Configuration["AllowedHosts"];
        if (string.IsNullOrWhiteSpace(hosts) || hosts.Split(';', StringSplitOptions.TrimEntries).Contains("*"))
            log.LogWarning("AllowedHosts is '{Hosts}' outside Development: set it to the host name(s) clients use, e.g. AllowedHosts=api.example.com.", hosts);
    }
}
