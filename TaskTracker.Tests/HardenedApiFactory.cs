using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using TaskTracker.Api.Data;

namespace TaskTracker.Tests;

/// <summary>
/// Starts the real app with the given configuration overrides, against its own throwaway database. Unlike
/// <see cref="ApiFixture"/> it keeps the app's own TimeProvider, unless a clock is given.
/// </summary>
public class HardenedApiFactory(
    Dictionary<string, string?>? settings = null,
    TimeProvider? clock = null,
    string environment = "Development") : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly string _connectionString =
        TestSqlServer.ConnectionString($"TaskTracker_ApiTests_{Guid.NewGuid():N}");

    /// <summary>Every log entry the app wrote, as "Level: message".</summary>
    public List<string> Logs { get; } = [];

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment(environment);
        builder.UseSetting("ConnectionStrings:TaskTracker", _connectionString);
        foreach (var (key, value) in settings ?? [])
            builder.UseSetting(key, value);

        builder.ConfigureLogging(logging => logging.AddProvider(new ListLoggerProvider(Logs)));
        builder.ConfigureTestServices(services =>
        {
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
