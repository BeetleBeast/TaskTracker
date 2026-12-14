using System.ComponentModel;
using Microsoft.AspNetCore.Mvc;
using TaskTracker.Api.Dtos;
using TaskTracker.Api.Formatters;

namespace TaskTracker.Api.Controllers;

// Partial updates: PATCH /api/tasks/{id}, a JSON merge patch. TaskWorkflow.PatchAsync has no rules
// of its own: it builds the full update the patch amounts to (the task's current state with the
// patch laid over it) and runs that through the same checks and the same ApplyTo as PUT, so a
// partial update can never reach a state a PUT couldn't. The status actions
// (TasksController.Status.cs) go through the same path.
public partial class TasksController
{
    private const string MergePatchJson = MergePatchInputFormatter.MediaType;

    // PATCH /api/tasks/5   { "status": "InProgress" }   or   { "priority": null }
    [HttpPatch("{id:int}")]
    [Consumes(MergePatchJson, "application/json")]
    [EndpointSummary("Change some fields of a task")]
    [EndpointDescription("A JSON merge patch (RFC 7396): send only the fields you want to change. A field you leave out keeps its value, a field you send as null is cleared, and tags, links, reminders, groupIds and blockedBy are replaced as whole lists. title and status can't be cleared. Send it as application/merge-patch+json or application/json. The task as it ends up must pass the same checks as a full update (PUT): you can't set Done here (use the complete endpoint), a recurring task needs a date, and parentId, linkedTaskId, groupIds and blockedBy must point at things that exist (blockedBy also can't name the task itself or make a loop). Setting the status to InProgress is a 409 while a blocker is open. Problems are reported by field (400), naming the field even when the problem comes from a value you didn't send, e.g. a recurring task left without a date. A Done task can't be changed (409). Every successful patch refreshes updatedAt. Send If-Match with the ETag you read to patch only if nobody has changed the task since (412 otherwise); without it, a patch that races another write to the same task gets 409 and nothing is saved. The new ETag comes back in the response header.")]
    [ProducesResponseType<TaskResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status412PreconditionFailed)]
    [ProducesResponseType(StatusCodes.Status415UnsupportedMediaType)]
    public async Task<ActionResult<TaskResponse>> Patch(
        int id,
        TaskPatchRequest patch,
        [FromHeader(Name = IfMatchHeader), Description(IfMatchDescription)] string? ifMatch,
        CancellationToken ct)
    {
        var result = await access.ChangeTaskAsync(id, target => access.AdaptAsync(target, id, patch, ct),
            () => workflow.PatchAsync(id, patch, ifMatch, ct), ct);
        return await RespondAsync(result, ct);
    }
}
