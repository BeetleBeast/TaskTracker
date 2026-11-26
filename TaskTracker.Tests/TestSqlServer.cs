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
    public static async Task CreateDatabaseAsync(DbContext db)
    {
        await db.GetService<IRelationalDatabaseCreator>().CreateAsync();

        var script = await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, "schema.sql"));

        var use = UseLine().Match(script);
        if (!use.Success) throw new InvalidOperationException("schema.sql has no 'USE [TaskTracker];' line to start from.");

        foreach (var batch in GoLine().Split(script[(use.Index + use.Length)..]))
        {
            if (batch.Trim().Length > 0)
                await db.Database.ExecuteSqlRawAsync(batch);
        }
    }

    [GeneratedRegex(@"^USE \[TaskTracker\];[ \t]*\r?$", RegexOptions.Multiline)]
    private static partial Regex UseLine();

    [GeneratedRegex(@"^GO[ \t]*\r?$", RegexOptions.Multiline)]
    private static partial Regex GoLine();
}
