using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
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

    private readonly string _connectionString =
        TestSqlServer.ConnectionString($"TaskTracker_ApiTests_{Guid.NewGuid():N}");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:TaskTracker", _connectionString);
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<TimeProvider>();
            services.AddSingleton<TimeProvider>(Clock);
            services.ConfigureDbContext<TaskDbContext>(options => options.AddInterceptors(SaveGate));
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
