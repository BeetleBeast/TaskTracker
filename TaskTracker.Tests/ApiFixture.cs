using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using TaskTracker.Api.Data;

namespace TaskTracker.Tests;

/// <summary>A clock tests can set, so "today" is predictable.</summary>
public sealed class TestClock(DateTime localNow) : TimeProvider
{
    public DateTime Now { get; set; } = localNow;

    public override DateTimeOffset GetUtcNow() => new(DateTime.SpecifyKind(Now, DateTimeKind.Utc));
    public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
}

/// <summary>Counts the SQL commands the app sends, so a test can prove a request does not query once per row (N+1).</summary>
public sealed class CommandCounter : DbCommandInterceptor
{
    private int _count;

    public int Count => Volatile.Read(ref _count);

    public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
        DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result, CancellationToken cancellationToken = default)
    {
        Interlocked.Increment(ref _count);
        return base.ReaderExecutingAsync(command, eventData, result, cancellationToken);
    }

    public override ValueTask<InterceptionResult<object>> ScalarExecutingAsync(
        DbCommand command, CommandEventData eventData, InterceptionResult<object> result, CancellationToken cancellationToken = default)
    {
        Interlocked.Increment(ref _count);
        return base.ScalarExecutingAsync(command, eventData, result, cancellationToken);
    }
}

/// <summary>
/// Starts the real app in memory against its own throwaway SQL Server database
/// (created on first use, dropped afterwards), with a controllable clock.
/// </summary>
public sealed class ApiFixture : WebApplicationFactory<Program>, IAsyncLifetime
{
    // 2026-11-24 is a Tuesday.
    public TestClock Clock { get; } = new(new DateTime(2026, 11, 24, 9, 0, 0));

    /// <summary>Lets a test line requests up at SaveChanges so they race (see <see cref="SaveGate"/>).</summary>
    public SaveGate SaveGate { get; } = new();

    public CommandCounter Commands { get; } = new();

    private readonly string _connectionString =
        TestSqlServer.ConnectionString($"TaskTracker_ApiTests_{Guid.NewGuid():N}");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:TaskTracker", _connectionString);
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<TimeProvider>();
            services.AddSingleton<TimeProvider>(Clock);

            // Adds to the app's own DbContext setup (the SQL Server connection stays).
            services.ConfigureDbContext<TaskDbContext>(options => options.AddInterceptors(SaveGate, Commands));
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
}
