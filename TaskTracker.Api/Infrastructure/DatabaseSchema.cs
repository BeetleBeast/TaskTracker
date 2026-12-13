using System.Data.Common;
using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using TaskTracker.Api.Data;

namespace TaskTracker.Api.Infrastructure;

/// <summary>
/// Is the database as new as the code? Every table and column the model maps must be there; a database
/// that is a version behind would otherwise fail requests while looking healthy. Indexes and constraints
/// are not compared.
/// </summary>
public static partial class DatabaseSchema
{
    /// <summary>Null when nothing is missing, otherwise what is missing and which upgrade script adds it.</summary>
    public static async Task<string?> FindProblemAsync(IModel model, DbConnection connection, CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.CommandText =
            "SELECT t.name, c.name FROM sys.tables t JOIN sys.columns c ON c.object_id = t.object_id WHERE t.schema_id = SCHEMA_ID(N'dbo')";

        var tables = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var columns = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        await using (var reader = await command.ExecuteReaderAsync(cancellationToken))
        {
            while (await reader.ReadAsync(cancellationToken))
            {
                tables.Add(reader.GetString(0));
                columns.Add($"{reader.GetString(0)}.{reader.GetString(1)}");
            }
        }

        var scripts = UpgradeScripts();
        var missing = new List<string>();
        var needed = new List<(Version Version, string Name)>();

        foreach (var table in model.GetRelationalModel().Tables.OrderBy(t => t.Name))
        {
            if (!tables.Contains(table.Name))
            {
                missing.Add(table.Name);
                Need($"OBJECT_ID(N'dbo.{table.Name}', N'U')");
                continue;
            }

            foreach (var column in table.Columns.Where(c => !columns.Contains($"{table.Name}.{c.Name}")))
            {
                missing.Add($"{table.Name}.{column.Name}");
                Need($"COL_LENGTH(N'dbo.{table.Name}', N'{column.Name}')");
            }
        }

        if (missing.Count == 0) return null;

        var fix = needed.Count == 0
            ? "No upgrade script adds this: compare the database with TaskTracker.Api/Data/schema.sql."
            : $"Run {needed.MinBy(s => s.Version).Name} and every later one (TaskTracker.Api/Data).";
        return $"The database is behind the code: missing {string.Join(", ", missing)}. {fix}";

        // Each script guards what it adds with such a test, so the text of the test finds the script.
        void Need(string guard)
        {
            var found = scripts.Where(s => s.Sql.Contains(guard, StringComparison.OrdinalIgnoreCase)).ToList();
            if (found.Count > 0)
            {
                var oldest = found.MinBy(s => s.Version);
                needed.Add((oldest.Version, oldest.Name));
            }
        }
    }

    // Embedded by the project file, so the published app knows them too.
    private static List<(Version Version, string Name, string Sql)> UpgradeScripts()
    {
        var assembly = typeof(DatabaseSchema).Assembly;
        return assembly.GetManifestResourceNames()
            .Select(resource => (resource, match: ScriptName().Match(resource)))
            .Where(s => s.match.Success)
            .Select(s =>
            {
                using var reader = new StreamReader(assembly.GetManifestResourceStream(s.resource)!);
                return (Version.Parse(s.match.Groups[1].Value), s.match.Value, reader.ReadToEnd());
            })
            .ToList();
    }

    [GeneratedRegex(@"upgrade-to-v(\d+\.\d+\.\d+)\.sql$")]
    private static partial Regex ScriptName();
}

/// <summary>The "schema" check of <c>/health</c>.</summary>
public sealed class SchemaHealthCheck(TaskDbContext db) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        await db.Database.OpenConnectionAsync(cancellationToken);
        var problem = await DatabaseSchema.FindProblemAsync(db.Model, db.Database.GetDbConnection(), cancellationToken);
        return problem is null ? HealthCheckResult.Healthy() : HealthCheckResult.Unhealthy(problem);
    }
}

/// <summary>Says at start what <see cref="SchemaHealthCheck"/> would say, so it is in the log without anyone asking.</summary>
public sealed class SchemaStartupCheck(IServiceScopeFactory scopes, ILogger<SchemaStartupCheck> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<TaskDbContext>();

            // Not pooled: a failed attempt (database still starting) must not make the app's own requests fail too.
            var options = new SqlConnectionStringBuilder(db.Database.GetConnectionString()) { Pooling = false };
            await using var connection = new SqlConnection(options.ConnectionString);
            await connection.OpenAsync(stoppingToken);

            if (await DatabaseSchema.FindProblemAsync(db.Model, connection, stoppingToken) is { } problem)
                logger.LogError("{Problem}", problem);
        }
        catch (Exception error)
        {
            logger.LogDebug(error, "Could not check the database schema at start; /health reports it.");
        }
    }
}
