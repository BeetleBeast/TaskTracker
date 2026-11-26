using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using TaskTracker.Api.Dtos;
using TaskTracker.Api.Formatters;
using TaskTracker.Api.Model;

namespace TaskTracker.Api.Controllers;

// Partial updates: PATCH /api/tasks/{id}, a JSON merge patch. It has no rules of its own: it
// builds the full update the patch amounts to (the task's current state with the patch laid
// over it) and runs that through the same checks and the same ApplyTo as PUT, so a partial
// update can never reach a state a PUT couldn't. The status actions (TasksController.Status.cs)
// go through the same path.
public partial class TasksController
{
    private const string MergePatchJson = MergePatchInputFormatter.MediaType;

    // PATCH /api/tasks/5   { "status": "InProgress" }   or   { "priority": null }
    [HttpPatch("{id:int}")]
    [Consumes(MergePatchJson, "application/json")]
    [EndpointSummary("Change some fields of a task")]
    [EndpointDescription("A JSON merge patch (RFC 7396): send only the fields you want to change. A field you leave out keeps its value, a field you send as null is cleared, and tags and groupIds are replaced as whole lists. title and status can't be cleared. Send it as application/merge-patch+json or application/json. The task as it ends up must pass the same checks as a full update (PUT): you can't set Done here (use the complete endpoint), scheduledDate must not be after dueDate, a recurring task needs a date, and parentId, linkedTaskId and groupIds must point at things that exist. Problems are reported by field (400), naming the field even when the problem comes from a value you didn't send, e.g. a new dueDate that falls before the existing scheduledDate. A Done task can't be changed (409). Every successful patch refreshes updatedAt. Send If-Match with the ETag you read to patch only if nobody has changed the task since (412 otherwise); without it, a patch that races another write to the same task gets 409 and nothing is saved. The new ETag comes back in the response header.")]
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
        var task = await tasks.GetForUpdateAsync(id, withGroups: true, ct: ct);
        if (task is null) return NotFound();

        if (CheckIfMatch(ifMatch, task.RowVersion, "Task") is { } stale)
            return stale;

        if (task.Status == StatusType.Done)
            return DoneIsFinal();

        var merged = task.ToUpdateRequest();
        patch.ApplyTo(merged);

        if (!await MergedUpdateIsValidAsync(id, merged, ct))
            return ValidationProblem(ModelState);

        merged.ApplyTo(task, Now);
        tasks.MarkChanged(task);

        // A parent, linked task or group deleted since the check above: the same 400 it gives now.
        if (await SaveAsync(() => tasks.SaveChangesAsync(ct), ifMatch, "Task",
                recheck: async () => await MergedUpdateIsValidAsync(id, merged, ct) ? null : ValidationProblem(ModelState)) is { } failed)
            return failed;

        SetETag(task.RowVersion);
        return task.ToResponse();
    }

    // Runs the checks a PUT body gets on a request built by the server: the attributes and
    // IValidatableObject rules MVC would apply, then the reference checks PUT makes. Adds each
    // problem to ModelState under its field. Returns true when the update can be applied.
    private async Task<bool> MergedUpdateIsValidAsync(int id, UpdateTaskRequest merged, CancellationToken ct)
    {
        var results = new List<ValidationResult>();
        if (!Validator.TryValidateObject(merged, new ValidationContext(merged), results, validateAllProperties: true))
        {
            foreach (var result in results)
                foreach (var member in result.MemberNames.DefaultIfEmpty(string.Empty))
                    ModelState.AddModelError(member, result.ErrorMessage ?? "Invalid value.");

            return false;
        }

        return await ReferencesAreValidAsync(id, merged, merged.Status, ct);
    }

    private ObjectResult DoneIsFinal() => Problem(
        title: "Task is Done",
        detail: "A Done task can't be edited or reopened. To follow up on it, create a new task with linkedTaskId set to this task's id.",
        statusCode: StatusCodes.Status409Conflict);
}
