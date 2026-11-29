using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using TaskTracker.Api.Data;

namespace TaskTracker.Tests;

/// <summary>
/// Starts the real app with the given configuration overrides, against its own throwaway database. Unlike
/// <see cref="ApiFixture"/> it keeps the app's own TimeProvider, unless a clock is given. With a
/// <paramref name="webRoot"/> the app serves exactly that folder, never the project's own wwwroot.
/// </summary>
public class HardenedApiFactory(
    Dictionary<string, string?>? settings = null,
    TimeProvider? clock = null,
    string environment = "Development",
    string? webRoot = null) : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly string _connectionString =
        TestSqlServer.ConnectionString($"TaskTracker_ApiTests_{Guid.NewGuid():N}");

    /// <summary>Every log entry the app wrote, as "Level: message".</summary>
    public List<string> Logs { get; } = [];

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment(environment);
        builder.UseSetting("ConnectionStrings:TaskTracker", _connectionString);
        if (webRoot is not null)
            builder.UseWebRoot(webRoot);
        foreach (var (key, value) in settings ?? [])
            builder.UseSetting(key, value);

        builder.ConfigureLogging(logging => logging.AddProvider(new ListLoggerProvider(Logs)));
        builder.ConfigureTestServices(services =>
        {
            if (webRoot is not null)
                services.AddTransient<IStartupFilter>(_ => new WebRootFilter(webRoot));
            if (clock is null) return;
            services.RemoveAll<TimeProvider>();
            services.AddSingleton(clock);
        });
    }

    public async Task InitializeAsync()
    {
        using var scope = Services.CreateScope();
        await TestSqlServer.CreateDatabaseAsync(scope.ServiceProvider.GetRequiredService<TaskDbContext>());
    }

    public new async Task DisposeAsync()
    {
        using (var scope = Services.CreateScope())
        {
            await scope.ServiceProvider.GetRequiredService<TaskDbContext>().Database.EnsureDeletedAsync();
        }

        await base.DisposeAsync();
    }

    /// <summary>
    /// Points the web root at the given folder before the pipeline is built. UseWebRoot alone is not enough:
    /// in Development the static-web-assets manifest maps the project's real wwwroot back in.
    /// </summary>
    private sealed class WebRootFilter(string webRoot) : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
        {
            var environment = app.ApplicationServices.GetRequiredService<IWebHostEnvironment>();
            environment.WebRootPath = webRoot;
            environment.WebRootFileProvider = new PhysicalFileProvider(webRoot);
            next(app);
        };
    }

    private sealed class ListLoggerProvider(List<string> sink) : ILoggerProvider
    {
        public ILogger CreateLogger(string categoryName) => new ListLogger(sink);
        public void Dispose() { }

        private sealed class ListLogger(List<string> sink) : ILogger
        {
            public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
            public bool IsEnabled(LogLevel logLevel) => true;

            public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
            {
                lock (sink) sink.Add($"{logLevel}: {formatter(state, exception)}");
            }
        }
    }
}
