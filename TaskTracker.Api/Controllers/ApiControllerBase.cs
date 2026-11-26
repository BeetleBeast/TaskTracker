using Microsoft.AspNetCore.Mvc;
using TaskTracker.Api.Http;

namespace TaskTracker.Api.Controllers;

/// <summary>
/// What the task and group controllers share: the ETag header and the If-Match header's wording.
/// </summary>
/// <remarks>
/// <para>If-Match is optional. Without it a write goes ahead on whatever version it reads, as before.</para>
/// <para>Checking it, and turning the failures of a racing save into a clear answer instead of a 500, is
/// the workflows' job (see <see cref="Service.SaveGuard"/>): the controllers pass the header through and
/// <see cref="ServiceResultExtensions"/> maps the outcome (a stale version is a 412; a lost race
/// without If-Match is a 409).</para>
/// </remarks>
public abstract class ApiControllerBase : ControllerBase
{
    protected const string IfMatchHeader = "If-Match";

    protected const string IfMatchDescription =
        "Optional. The ETag you last read (the version field in double quotes), e.g. \"00000000000007D1\". " +
        "If it has changed since, nothing is saved and you get 412. Leave it out to write whatever the current version is.";

    /// <summary>Sets the ETag response header to this row version.</summary>
    protected void SetETag(byte[] rowVersion) => Response.Headers.ETag = ETags.Header(rowVersion);
}
