namespace TaskTracker.Tests;

/// <summary>
/// The SQL Server instance the tests run against. Defaults to the local default instance (".");
/// set the TASKTRACKER_SQL_SERVER environment variable to use another one (e.g. ".\SQLEXPRESS" or "(localdb)\MSSQLLocalDB").
/// </summary>
internal static class TestSqlServer
{
    public static string Name =>
        Environment.GetEnvironmentVariable("TASKTRACKER_SQL_SERVER") is { Length: > 0 } server ? server : ".";

    public static string ConnectionString(string database) =>
        $"Server={Name};Database={database};Trusted_Connection=True;TrustServerCertificate=True";
}
