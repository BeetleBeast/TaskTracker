using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using TaskTracker.Api.Data;

namespace TaskTracker.Tests;

/// <summary>A database that is a version behind the code: /health must say so, and the log must say what to run.</summary>
public class SchemaHealthTests : IClassFixture<ApiFixture>
{
    private readonly ApiFixture _api;

    public SchemaHealthTests(ApiFixture api) => _api = api;

    private sealed class LogCapture : ILoggerProvider, ILogger
    {
        public ConcurrentQueue<string> Errors { get; } = new();

        public ILogger CreateLogger(string categoryName) => this;
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            if (logLevel >= LogLevel.Error) Errors.Enqueue(formatter(state, exception));
        }

        public void Dispose() { }
    }

    // A database of its own, built from schema.sql and then broken by `damage`, and the app running against it.
    private async Task WithDatabase(string damage, Func<HttpClient, LogCapture, Task> test)
    {
        var connectionString = TestSqlServer.ConnectionString($"TaskTracker_SchemaTests_{Guid.NewGuid():N}");
        var options = new DbContextOptionsBuilder<TaskDbContext>().UseSqlServer(connectionString).Options;
        await using var db = new TaskDbContext(options);
        try
        {
            await TestSqlServer.CreateDatabaseAsync(db);
            await db.Database.ExecuteSqlRawAsync(damage);

            var log = new LogCapture();
            await using var app = _api.WithWebHostBuilder(builder =>
            {
                builder.UseSetting("ConnectionStrings:TaskTracker", connectionString);
                builder.ConfigureLogging(logging => logging.AddProvider(log));
            });

            await test(app.CreateClient(), log);
        }
        finally
        {
            await db.Database.EnsureDeletedAsync();
        }
    }

    private static async Task<string> LoggedAtStart(LogCapture log, string expected)
    {
        for (var tries = 0; tries < 100; tries++)
        {
            if (log.Errors.FirstOrDefault(e => e.Contains(expected)) is { } found) return found;
            await Task.Delay(100);
        }

        Assert.Fail($"Nothing about '{expected}' was logged. Errors: {string.Join(" | ", log.Errors)}");
        return "";
    }

    private static async Task AssertSchemaUnhealthy(HttpClient http, params string[] mustNotShow)
    {
        var response = await http.GetAsync("/health");

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        var checks = JsonSerializer.Deserialize<JsonElement>(body).GetProperty("checks").EnumerateArray()
            .ToDictionary(c => c.GetProperty("name").GetString()!, c => c.GetProperty("status").GetString());
        Assert.Equal("Healthy", checks["database"]);
        Assert.Equal("Unhealthy", checks["schema"]);
        foreach (var text in mustNotShow) Assert.DoesNotContain(text, body); // the endpoint needs no sign-in
    }

    [Fact]
    public Task A_missing_column_makes_health_unhealthy_and_names_its_upgrade_script() =>
        WithDatabase("ALTER TABLE [Tasks] DROP COLUMN [Location]", async (http, log) =>
        {
            var message = await LoggedAtStart(log, "Tasks.Location");
            Assert.Contains("upgrade-to-v0.3.0.sql", message);

            await AssertSchemaUnhealthy(http, "Location", "upgrade-to");
        });

    [Fact]
    public Task A_missing_table_is_named_with_the_script_that_creates_it() =>
        WithDatabase("DROP TABLE [TaskNotes]", async (http, log) =>
        {
            var message = await LoggedAtStart(log, "TaskNotes");
            Assert.Contains("upgrade-to-v0.1.0.sql", message);

            await AssertSchemaUnhealthy(http, "TaskNotes");
        });

    [Fact]
    public Task With_several_versions_behind_the_oldest_script_is_named() =>
        WithDatabase(
            "DROP INDEX [IX_Tasks_ClientKey] ON [Tasks]; ALTER TABLE [Tasks] DROP COLUMN [ClientKey]; ALTER TABLE [Tasks] DROP COLUMN [Location]",
            async (_, log) =>
            {
                var message = await LoggedAtStart(log, "Tasks.ClientKey");
                Assert.Contains("Run upgrade-to-v0.3.0.sql and every later one", message);
            });

    [Fact]
    public Task A_missing_device_token_table_names_the_V0_6_0_script() =>
        WithDatabase("DROP TABLE [DeviceTokens]", async (http, log) =>
        {
            var message = await LoggedAtStart(log, "DeviceTokens");
            Assert.Contains("upgrade-to-v0.6.0.sql", message);

            await AssertSchemaUnhealthy(http, "DeviceTokens");
        });

    [Fact]
    public Task A_missing_request_date_names_the_V0_8_0_script() =>
        WithDatabase("ALTER TABLE [AspNetUsers] DROP COLUMN [RequestedAt]", async (http, log) =>
        {
            var message = await LoggedAtStart(log, "RequestedAt");
            Assert.Contains("upgrade-to-v0.8.0.sql", message);

            await AssertSchemaUnhealthy(http, "RequestedAt");
        });

    [Theory]
    [InlineData("DROP TABLE [TaskFilings]", "TaskFilings")]
    [InlineData("DROP TABLE [GroupMembers]", "GroupMembers")]
    [InlineData("DROP INDEX [IX_AspNetUsers_Handle] ON [AspNetUsers]; ALTER TABLE [AspNetUsers] DROP COLUMN [Handle]", "AspNetUsers.Handle")]
    public Task A_missing_sharing_table_or_column_names_the_V0_7_0_script(string broken, string missing) =>
        WithDatabase(broken, async (http, log) =>
        {
            var message = await LoggedAtStart(log, missing);
            Assert.Contains("upgrade-to-v0.7.0.sql", message);

            await AssertSchemaUnhealthy(http, missing);
        });

    [Fact]
    public async Task A_database_built_from_schema_sql_passes_the_schema_check()
    {
        var response = await _api.CreateClient().GetAsync("/health");

        var report = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains(report.GetProperty("checks").EnumerateArray(),
            c => c.GetProperty("name").GetString() == "schema" && c.GetProperty("status").GetString() == "Healthy");
    }
}
