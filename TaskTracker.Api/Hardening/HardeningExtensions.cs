using TaskTracker.Api.Service;

namespace TaskTracker.Api.Hardening;

/// <summary>
/// Everything that makes the API safe to expose beyond a local single-user setup. Every feature is opt-in
/// through configuration (see README, "Deployment / security"); with no settings the API behaves as before.
/// Program.cs only calls <see cref="AddApiHardening"/> and <see cref="UseApiHardening"/>.
/// </summary>
public static class HardeningExtensions
{
    public static IServiceCollection AddApiHardening(this IServiceCollection services)
    {
        services.AddApiKeyAuth();
        services.AddApiCors();
        services.AddApiRateLimiting();
        services.AddApiTimeZone();
        services.AddAccounts();

        services.AddOptions<RecurrenceOptions>()
            .BindConfiguration(RecurrenceOptions.Section)
            .Validate(o => o.MaxOccurrencesScanned >= 1 && o.ScanTimeBudgetMs >= 0,
                "Recurrence:MaxOccurrencesScanned must be at least 1 and Recurrence:ScanTimeBudgetMs must not be negative.")
            .ValidateOnStart();
        return services;
    }

    /// <summary>Call before <c>UseAuthorization()</c>.</summary>
    public static WebApplication UseApiHardening(this WebApplication app)
    {
        var log = app.Services.GetRequiredService<ILoggerFactory>().CreateLogger("TaskTracker.Hardening");

        var keys = app.Services.GetRequiredService<ApiKeyStore>();
        if (keys.Enabled)
            log.LogInformation("API-key authentication is on ({Count} key(s)); send the key in the {Header} header.", keys.Count, ApiKeyDefaults.HeaderName);
        var accounts = AccountDefaults.IsEnabled(app.Configuration);
        if (accounts)
            log.LogInformation("Sign-in accounts are on; browsers sign in at {Prefix}/login.", AccountDefaults.Prefix);
        if (!keys.Enabled && !accounts)
            log.LogWarning("No API key is configured ({Key}): the API is open to anyone who can reach it.", ApiKeyDefaults.ConfigKey);

        app.LogCors(log);
        app.LogAllowedHosts(log);
        app.LogRateLimiting(log);
        app.LogTimeZone(log);

        // CORS first: a browser's preflight request carries no API key and must be answered before authentication.
        app.UseCors();
        // Before authentication, so guessing API keys is throttled too.
        app.UseRateLimiter();
        app.UseAuthentication();
        return app;
    }
}
