using Microsoft.AspNetCore.Mvc;
using TaskTracker.Api.Dtos;
using TaskTracker.Api.Model;

namespace TaskTracker.Api.Controllers;

// One-word status moves for the common cases: start, cancel, reopen. They are thin: each is a
// one-field update of status, checked and applied exactly like a PATCH of { "status": ... }, plus
// an explicit list of statuses it may start from, so a click in a UI can't do something odd
// (e.g. "start" quietly reviving a Cancelled task). Complete lives in TasksController.cs because
// it has real logic of its own (recurrence, subtasks).
public partial class TasksController
{
    // POST /api/tasks/5/start
    [HttpPost("{id:int}/start")]
    [EndpointSummary("Start a task")]
    [EndpointDescription("Moves a Backlog or ToDo task to InProgress. A task that is already InProgress is returned unchanged. Returns 409 for a Cancelled task (reopen it first) or a Done one (Done is final). Nothing but the status, and updatedAt, changes.")]
    [ProducesResponseType<TaskResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public Task<ActionResult<TaskResponse>> Start(int id, CancellationToken ct) =>
        MoveAsync(id, StatusType.InProgress, [StatusType.Backlog, StatusType.ToDo], "started",
            "Only a Backlog or ToDo task can be started. Reopen a Cancelled task first.", ct);

    // POST /api/tasks/5/cancel
    [HttpPost("{id:int}/cancel")]
    [EndpointSummary("Cancel a task")]
    [EndpointDescription("Drops a Backlog, ToDo or InProgress task: it becomes Cancelled. A task that is already Cancelled is returned unchanged. Returns 409 for a Done task (Done is final). Its subtasks are left as they are. Nothing but the status, and updatedAt, changes.")]
    [ProducesResponseType<TaskResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public Task<ActionResult<TaskResponse>> Cancel(int id, CancellationToken ct) =>
        MoveAsync(id, StatusType.Cancelled, [StatusType.Backlog, StatusType.ToDo, StatusType.InProgress], "cancelled",
            "Only a Backlog, ToDo or InProgress task can be cancelled.", ct);

    // POST /api/tasks/5/reopen
    [HttpPost("{id:int}/reopen")]
    [EndpointSummary("Reopen a task")]
    [EndpointDescription("Puts a Cancelled or Backlog task back to ToDo. A task that is already ToDo is returned unchanged. Returns 409 for an InProgress task (it isn't closed), for a Done task (Done is final: create a follow-up task with linkedTaskId instead), and for a subtask whose parent is Done (a Done task can't take on open work). Nothing but the status, and updatedAt, changes.")]
    [ProducesResponseType<TaskResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public Task<ActionResult<TaskResponse>> Reopen(int id, CancellationToken ct) =>
        MoveAsync(id, StatusType.ToDo, [StatusType.Cancelled, StatusType.Backlog], "reopened",
            "Only a Cancelled or Backlog task can be reopened.", ct);

    // Sets the status of task `id` to `to` when it is currently one of `from`, as an update of that
    // one field. Already at `to` is a no-op (so retrying is safe); any other status is a 409, as is
    // a merged result that fails validation, since the request itself has nothing to correct.
    private async Task<ActionResult<TaskResponse>> MoveAsync(
        int id, StatusType to, StatusType[] from, string done, string allowed, CancellationToken ct)
    {
        var task = await tasks.GetForUpdateAsync(id, withGroups: true, ct: ct);
        if (task is null) return NotFound();

        if (task.Status == StatusType.Done)
            return DoneIsFinal();

        if (task.Status == to)
            return task.ToResponse();

        if (!from.Contains(task.Status))
            return Problem(
                title: $"Task cannot be {done}",
                detail: $"Task {id} is {task.Status}. {allowed}",
                statusCode: StatusCodes.Status409Conflict);

        var merged = task.ToUpdateRequest();
        merged.Status = to;

        if (!await MergedUpdateIsValidAsync(id, merged, ct))
            return Problem(
                title: $"Task cannot be {done}",
                detail: string.Join(" ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage)),
                statusCode: StatusCodes.Status409Conflict);

        merged.ApplyTo(task, Now);
        await tasks.SaveChangesAsync(ct);

        return task.ToResponse();
    }
}
