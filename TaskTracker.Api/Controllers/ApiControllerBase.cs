using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TaskTracker.Api.Data;
using TaskTracker.Api.Http;

namespace TaskTracker.Api.Controllers;

/// <summary>
/// What the task and group controllers share: ETags, If-Match and turning the failures of a
/// racing save into a clear answer instead of a 500.
/// </summary>
/// <remarks>
/// <para>If-Match is optional. Without it a write goes ahead on whatever version it reads, as before.</para>
/// <para>With it, a version that is already stale when the request arrives is a 412, and so is one that
/// goes stale between reading the row and saving it (the save checks the row version it read).</para>
/// <para>Without it, losing such a race is a 409: the client asked for no precondition, so 412 would be
/// wrong, and nothing was saved, so a retry is safe.</para>
/// </remarks>
public abstract class ApiControllerBase : ControllerBase
{
    protected const string IfMatchHeader = "If-Match";

    protected const string IfMatchDescription =
        "Optional. The ETag you last read (the version field in double quotes), e.g. \"00000000000007D1\". " +
        "If it has changed since, nothing is saved and you get 412. Leave it out to write whatever the current version is.";

    /// <summary>Sets the ETag response header to this row version.</summary>
    protected void SetETag(byte[] rowVersion) => Response.Headers.ETag = ETags.Header(rowVersion);

    /// <summary>A 412 if the If-Match header does not allow writing over this version, otherwise null.</summary>
    protected ActionResult? CheckIfMatch(string? ifMatch, byte[] rowVersion, string what) =>
        ETags.IfMatchAllows(ifMatch, rowVersion) ? null : PreconditionFailed(what);

    /// <summary>
    /// Saves, turning what a racing request can make the save fail with into a clear answer.
    /// Returns null when the save worked; otherwise nothing was saved.
    /// <list type="bullet">
    /// <item>The row changed (or went) since it was read: 412 with If-Match, 409 without, unless
    /// <paramref name="onConcurrency"/> returns something else.</item>
    /// <item>A unique index or foreign key refused the write, or it lost a deadlock against the other
    /// request: whatever <paramref name="recheck"/> returns. It runs the endpoint's own pre-checks again,
    /// which now see the other request's change, so the client gets exactly what it would have got a
    /// moment later (e.g. the 409 for a taken group name). If they still pass, a generic 409.</item>
    /// </list>
    /// </summary>
    protected async Task<ActionResult?> SaveAsync(
        Func<Task> save,
        string? ifMatch,
        string what,
        Func<Task<ActionResult?>>? recheck = null,
        Func<Task<ActionResult?>>? onConcurrency = null)
    {
        try
        {
            await save();
            return null;
        }
        catch (DbUpdateConcurrencyException)
        {
            if (onConcurrency is not null && await onConcurrency() is { } answer)
                return answer;

            return string.IsNullOrWhiteSpace(ifMatch) ? ChangedMeanwhile(what) : PreconditionFailed(what);
        }
        catch (Exception ex) when (DbErrors.IsConstraintConflict(ex))
        {
            if (recheck is not null && await recheck() is { } answer)
                return answer;

            return Problem(
                title: "Conflicting change",
                detail: "Another request changed related data at the same time, so nothing was saved. Retry the request.",
                statusCode: StatusCodes.Status409Conflict);
        }
    }

    private ObjectResult PreconditionFailed(string what) => Problem(
        title: $"{what} has changed",
        detail: $"The If-Match header does not match the {what.ToLowerInvariant()}'s current version, so nothing was saved. Fetch it again, reapply your change and send the new ETag.",
        statusCode: StatusCodes.Status412PreconditionFailed);

    private ObjectResult ChangedMeanwhile(string what) => Problem(
        title: $"{what} was changed by another request",
        detail: $"Another request changed or deleted the {what.ToLowerInvariant()} while this one was being handled, so nothing was saved. Fetch it again and retry.",
        statusCode: StatusCodes.Status409Conflict);
}
