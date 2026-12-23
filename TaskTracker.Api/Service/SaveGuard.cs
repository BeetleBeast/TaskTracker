using Microsoft.EntityFrameworkCore;
using TaskTracker.Api.Data;

namespace TaskTracker.Api.Service;

/// <summary>
/// Saves, turning what a racing request can make the save fail with into a <see cref="ServiceProblem"/>
/// instead of a 500. If-Match is optional: without it a write goes ahead on whatever version it reads.
/// </summary>
public static class SaveGuard
{
    private const int MaxDeadlockAttempts = 3;

    /// <summary>
    /// Returns null when the save worked; otherwise nothing was saved.
    /// <list type="bullet">
    /// <item>The row changed (or went) since it was read: a precondition failure with If-Match, a conflict
    /// without (the client asked for no precondition, and nothing was saved, so a retry is safe), unless
    /// <paramref name="onConcurrency"/> returns something else.</item>
    /// <item>A unique index or foreign key refused the write, or it lost a deadlock against the other
    /// request: whatever <paramref name="recheck"/> returns. It runs the operation's own pre-checks again,
    /// which now see the other request's change, so the client gets exactly what it would have got a
    /// moment later (e.g. the conflict for a taken group name). If they still pass, a generic conflict.</item>
    /// </list>
    /// </summary>
    public static async Task<ServiceProblem?> SaveAsync(
        Func<Task> save,
        string? ifMatch,
        string what,
        Func<Task<ServiceProblem?>>? recheck = null,
        Func<Task<ServiceProblem?>>? onConcurrency = null)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                await save();
                return null;
            }
            catch (Exception ex) when (DbErrors.IsDeadlock(ex) && attempt < MaxDeadlockAttempts)
            {
                // Lost a deadlock: SQL Server rolled the save back and the other request is still finishing its own,
                // so a recheck now could see neither of its changes. Saving again runs after its locks are gone and
                // fails on its change like any other race (below), or works.
            }
            catch (DbUpdateConcurrencyException)
            {
                if (onConcurrency is not null && await onConcurrency() is { } answer)
                    return answer;

                return string.IsNullOrWhiteSpace(ifMatch) ? ServiceProblem.ChangedMeanwhile(what) : ServiceProblem.PreconditionFailed(what);
            }
            catch (Exception ex) when (DbErrors.IsConstraintConflict(ex))
            {
                if (recheck is not null && await recheck() is { } answer)
                    return answer;

                return ServiceProblem.Conflict(
                    "Conflicting change",
                    Messages.ConflictingChange);
            }
        }
    }
}
