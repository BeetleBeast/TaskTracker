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

    // An account, a group, a task, a membership and a filing, as raw SQL: ids are 1, 1 and 1.
    private const string SharedRows = """
        INSERT INTO AspNetUsers (Id, EmailConfirmed, PhoneNumberConfirmed, TwoFactorEnabled, LockoutEnabled, AccessFailedCount)
            VALUES (N'a', 0, 0, 0, 0, 0);
        INSERT INTO Groups (Name, Archived, Links) VALUES (N'Home', 0, N'[]');
        INSERT INTO Tasks (Title, Status, History_CreatedAt, History_UpdatedAt, Rank, Links, Reminders, Tags, RepeatFrom, CompletionCount)
            VALUES (N't', N'ToDo', '2026-12-01', '2026-12-01', 1, N'[]', N'[]', N'[]', N'Schedule', 0);
        INSERT INTO GroupMembers (GroupId, UserId, CoOwner) VALUES (1, N'a', 0);
        INSERT INTO TaskFilings (TaskId, GroupId) VALUES (1, 1);
        """;

    private static Task<int> CountSharedAsync(TaskDbContext db) => db.Database.SqlQueryRaw<int>(
        "SELECT (SELECT COUNT(*) FROM GroupMembers) * 10 + (SELECT COUNT(*) FROM TaskFilings) AS Value").SingleAsync();

    [Fact]
    public Task Running_every_upgrade_twice_keeps_members_filings_and_usernames() => WithDatabase(async db =>
    {
        await TestSqlServer.RunUpgradeScriptsAsync(db);
        await db.Database.ExecuteSqlRawAsync(SharedRows);
        await db.Database.ExecuteSqlRawAsync("UPDATE AspNetUsers SET Handle = N'beetle'");

        await TestSqlServer.RunUpgradeScriptsAsync(db);

        Assert.Equal(11, await CountSharedAsync(db));
        Assert.Equal("beetle", await db.Database.SqlQueryRaw<string>("SELECT Handle AS Value FROM AspNetUsers").SingleAsync());
    }, "schema-v0.5.0.sql");

    [Theory]
    [InlineData("DELETE FROM Tasks", 10)]
    [InlineData("DELETE FROM Groups", 0)]
    public Task Deleting_a_task_or_a_group_removes_its_filings_and_members(string delete, int left) => WithDatabase(async db =>
    {
        await db.Database.ExecuteSqlRawAsync(SharedRows);

        await db.Database.ExecuteSqlRawAsync(delete);

        Assert.Equal(left, await CountSharedAsync(db));
    });

    [Fact]
    public Task A_username_is_unique_ignoring_case_and_optional() => WithDatabase(async db =>
    {
        const string insert = "INSERT INTO AspNetUsers (Id, Handle, EmailConfirmed, PhoneNumberConfirmed, TwoFactorEnabled, LockoutEnabled, AccessFailedCount) VALUES ";
        await db.Database.ExecuteSqlRawAsync(insert + "(N'a', NULL, 0, 0, 0, 0, 0), (N'b', NULL, 0, 0, 0, 0, 0), (N'c', N'Beetle', 0, 0, 0, 0, 0)");

        var error = await Assert.ThrowsAsync<SqlException>(
            () => db.Database.ExecuteSqlRawAsync(insert + "(N'd', N'beetle', 0, 0, 0, 0, 0)"));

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
