using Microsoft.Data.SqlClient;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Storage;

namespace TaskTracker.Tests;

/// <summary>
/// The SQL Server instance the tests run against. Defaults to the local default instance (".");
/// set the TASKTRACKER_SQL_SERVER environment variable to use another one (e.g. ".\SQLEXPRESS" or "(localdb)\MSSQLLocalDB").
/// </summary>
internal static partial class TestSqlServer
{
    public static string Name =>
        Environment.GetEnvironmentVariable("TASKTRACKER_SQL_SERVER") is { Length: > 0 } server ? server : ".";

    public static string ConnectionString(string database) =>
        $"Server={Name};Database={database};Trusted_Connection=True;TrustServerCertificate=True";

    /// <summary>
    /// Creates the database the context points at and builds its tables from TaskTracker.Api/Data/schema.sql,
    /// the same script a real install uses, so the tests also prove the script matches the model.
    /// The script's own CREATE DATABASE and USE lines are skipped: the database here is the throwaway one.
    /// </summary>
    public static async Task CreateDatabaseAsync(DbContext db, string script = "schema.sql")
    {
        await CreateEmptyAsync(db);
        await RunScriptAsync(db, script);
    }

    // Test classes create their databases at the same time, and SQL Server can pick one as a deadlock victim
    // halfway (the database exists, its ALTER DATABASE failed), so it is dropped and made again.
    private static async Task CreateEmptyAsync(DbContext db)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                await db.GetService<IRelationalDatabaseCreator>().CreateAsync();
                return;
            }
            catch (Exception error) when (attempt < 5 && error.GetBaseException() is SqlException { Number: 1205 })
            {
                await db.Database.EnsureDeletedAsync();
            }
        }
    }

    /// <summary>Runs a script from the test output against the context's database, from its USE line on.</summary>
    public static async Task RunScriptAsync(DbContext db, string fileName)
    {
        var script = await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, fileName));

        var use = UseLine().Match(script);
        if (!use.Success) throw new InvalidOperationException($"{fileName} has no 'USE [TaskTracker];' line to start from.");

        // One connection for the whole script, so a SET in one batch still holds in the next, as under sqlcmd.
        await db.Database.OpenConnectionAsync();
        try
        {
            foreach (var batch in GoLine().Split(script[(use.Index + use.Length)..]))
            {
                if (batch.Trim().Length > 0)
                    await db.Database.ExecuteSqlRawAsync(batch);
            }
        }
        finally
        {
            await db.Database.CloseConnectionAsync();
        }
    }

    /// <summary>Every upgrade script, oldest version first, as the Docker database runs them at each start.</summary>
    public static async Task RunUpgradeScriptsAsync(DbContext db)
    {
        var scripts = Directory.GetFiles(AppContext.BaseDirectory, "upgrade-to-v*.sql")
            .Select(Path.GetFileName)
            .OrderBy(name => Version.Parse(Path.GetFileNameWithoutExtension(name!)["upgrade-to-v".Length..]));
        foreach (var script in scripts)
            await RunScriptAsync(db, script!);
    }

    [GeneratedRegex(@"^USE \[TaskTracker\];[ \t]*\r?$", RegexOptions.Multiline)]
    private static partial Regex UseLine();

    [GeneratedRegex(@"^GO[ \t]*\r?$", RegexOptions.Multiline)]
    private static partial Regex GoLine();
}
