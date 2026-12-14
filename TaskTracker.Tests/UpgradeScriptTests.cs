using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using TaskTracker.Api.Data;
using TaskTracker.Api.Infrastructure;

namespace TaskTracker.Tests;

/// <summary>The Docker database runs every upgrade script at each start, over whatever is in it by then.</summary>
public class UpgradeScriptTests
{
    private static async Task WithDatabase(Func<TaskDbContext, Task> test, string script = "schema.sql")
    {
        var connectionString = TestSqlServer.ConnectionString($"TaskTracker_UpgradeTests_{Guid.NewGuid():N}");
        var options = new DbContextOptionsBuilder<TaskDbContext>().UseSqlServer(connectionString).Options;
        await using var db = new TaskDbContext(options);
        try
        {
            await TestSqlServer.CreateDatabaseAsync(db, script);
            await test(db);
        }
        finally
        {
            await db.Database.EnsureDeletedAsync();
        }
    }

    [Fact]
    public Task Upgrade_scripts_run_again_over_two_active_milestones() => WithDatabase(async db =>
    {
        await db.Database.ExecuteSqlRawAsync("INSERT INTO Milestones (Name, Status) VALUES (N'a', N'Active'), (N'b', N'Active')");

        await TestSqlServer.RunUpgradeScriptsAsync(db);
        await TestSqlServer.RunUpgradeScriptsAsync(db);
    });

    [Fact]
    public Task A_0_5_0_database_upgrades_to_the_current_model() => WithDatabase(async db =>
    {
        await db.Database.ExecuteSqlRawAsync(
            "INSERT INTO CalendarFeeds (Id, TokenHash, CreatedAt) VALUES (1, HASHBYTES('SHA2_256', 'secret'), '2026-12-01')");

        await TestSqlServer.RunUpgradeScriptsAsync(db);
        await TestSqlServer.RunUpgradeScriptsAsync(db);

        await db.Database.OpenConnectionAsync();
        Assert.Null(await DatabaseSchema.FindProblemAsync(db.Model, db.Database.GetDbConnection(), default));
        var kept = await db.Database.SqlQueryRaw<int>(
            "SELECT COUNT(*) AS Value FROM CalendarFeeds WHERE TokenHash = HASHBYTES('SHA2_256', 'secret') AND OwnerId IS NULL").SingleAsync();
        Assert.Equal(1, kept);
    }, "schema-v0.5.0.sql");

    [Fact]
    public async Task Upgraded_and_new_databases_have_the_same_unique_indexes()
    {
        var upgraded = new List<string>();
        var created = new List<string>();

        await WithDatabase(async db =>
        {
            await TestSqlServer.RunUpgradeScriptsAsync(db);
            upgraded = await UniqueIndexesAsync(db);
        }, "schema-v0.5.0.sql");
        await WithDatabase(async db => created = await UniqueIndexesAsync(db));

        Assert.Equal(created, upgraded);
        Assert.Contains("Groups.IX_Groups_OwnerId_ParentId_Name(OwnerId,ParentId,Name)", created);
    }

    [Fact]
    public Task Names_are_unique_per_owner() => WithDatabase(async db =>
    {
        await db.Database.ExecuteSqlRawAsync(
            "INSERT INTO AspNetUsers (Id, EmailConfirmed, PhoneNumberConfirmed, TwoFactorEnabled, LockoutEnabled, AccessFailedCount) "
            + "VALUES (N'a', 0, 0, 0, 0, 0), (N'b', 0, 0, 0, 0, 0)");
        const string insert = "INSERT INTO Groups (Name, Archived, Links, OwnerId) VALUES (N'Home', 0, N'[]', ";

        await db.Database.ExecuteSqlRawAsync(insert + "N'a')");
        await db.Database.ExecuteSqlRawAsync(insert + "N'b')");
        var error = await Assert.ThrowsAsync<SqlException>(() => db.Database.ExecuteSqlRawAsync(insert + "N'a')"));

        Assert.Equal(2601, error.Number);
    });

    private static Task<List<string>> UniqueIndexesAsync(TaskDbContext db) => db.Database.SqlQueryRaw<string>("""
        SELECT t.name + '.' + i.name + '(' +
               STRING_AGG(c.name, ',') WITHIN GROUP (ORDER BY ic.key_ordinal) + ')' + ISNULL(i.filter_definition, '') AS Value
        FROM sys.indexes i
        JOIN sys.tables t ON t.object_id = i.object_id
        JOIN sys.index_columns ic ON ic.object_id = i.object_id AND ic.index_id = i.index_id
        JOIN sys.columns c ON c.object_id = ic.object_id AND c.column_id = ic.column_id
        WHERE i.is_unique = 1
        GROUP BY t.name, i.name, i.filter_definition
        ORDER BY 1
        """).ToListAsync();
}
