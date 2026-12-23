using Microsoft.Data.SqlClient;

namespace TaskTracker.Api.Data;

/// <summary>Recognises the SQL Server errors that two racing requests can cause.</summary>
public static class DbErrors
{
    // 2601 / 2627: a duplicate key in a unique index / unique constraint (IX_Groups_OwnerId_ParentId_Name).
    // 547: a FOREIGN KEY (or CHECK) constraint, e.g. adding a subtask to a task that was just
    //      deleted, or deleting a task that just got a subtask.
    // 1205: chosen as a deadlock victim, which those same two writes can also end in.
    private static readonly int[] ConflictNumbers = [2601, 2627, 547, DeadlockVictim];

    /// <summary>
    /// Whether a failed save was refused by a database constraint (or lost a deadlock) because
    /// related data changed under it. Looks through the wrappers EF adds (DbUpdateException, and
    /// the InvalidOperationException its execution strategy uses for transient errors).
    /// </summary>
    public static bool IsConstraintConflict(Exception exception) => HasError(exception, ConflictNumbers);

    /// <summary>Whether the save was chosen as a deadlock victim: SQL Server rolled it back, so nothing was saved.</summary>
    public static bool IsDeadlock(Exception exception) => HasError(exception, [DeadlockVictim]);

    private const int DeadlockVictim = 1205;

    private static bool HasError(Exception exception, int[] numbers)
    {
        for (var e = exception; e is not null; e = e.InnerException)
        {
            if (e is SqlException sql)
                return sql.Errors.Cast<SqlError>().Any(error => numbers.Contains(error.Number));
        }

        return false;
    }
}
