using System.ComponentModel;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using TaskTracker.Api.Dtos;
using TaskTracker.Api.Service;

namespace TaskTracker.Api.Controllers;

// One-word status moves for the common cases: start, wait, review, cancel, reopen. They are thin:
// each is a one-field update of status, checked and applied exactly like a PATCH of { "status": ... },
// plus an explicit list of statuses it may start from (StatusMoves), so a click in a UI can't do
// something odd (e.g. "start" quietly reviving a Cancelled task). Reopen is the only one that may
// move a Done task. Wait also takes the two wait fields, and leaving Waiting by any move clears them. Complete and skip live in TasksController.cs because they have real logic of their own
// (recurrence, subtasks, the completion log).
public partial class TasksController
{
    // POST /api/tasks/5/start
    [HttpPost("{id:int}/start")]
    [EndpointSummary("Start a task")]
    [EndpointDescription("Moves a Backlog, ToDo, Waiting or InReview task to InProgress: from Waiting when the wait is over, from InReview when changes were asked for. A task that is already InProgress is returned unchanged. Returns 409 for a Cancelled task (reopen it first), a Done one (a Done task is locked until reopened), or one that is blocked (a task in its blockedBy list is open: title \"Task is blocked\", the detail lists them). Nothing but the status, and updatedAt, changes, except that a Waiting task's waitingOn and followUpDate are cleared. " + IfMatchMoveDescription)]
    [ProducesResponseType<TaskResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status412PreconditionFailed)]
    public Task<ActionResult<TaskResponse>> Start(
        int id,
        [FromHeader(Name = IfMatchHeader), Description(IfMatchDescription)] string? ifMatch,
        CancellationToken ct) =>
        MoveAsync(id, StatusMoves.Start, ifMatch, ct);

    // POST /api/tasks/5/wait   (optional body: { "waitingOn": "...", "followUpDate": "..." })
    [HttpPost("{id:int}/wait")]
    [EndpointSummary("Set a task to Waiting")]
    [EndpointDescription("Moves a Backlog, ToDo, InProgress or InReview task to Waiting: it is blocked by someone or something outside (a client, a reply, a delivery). The optional body { \"waitingOn\": \"...\", \"followUpDate\": \"...\" } says on whom (up to 200 characters, trimmed; blank counts as none) and when to chase it up (a wall-clock time like dueDate); the body can also be left out entirely. It works like a merge patch of those two fields: left out keeps the current value, null clears it. On a task that is already Waiting the body changes just those fields (updatedAt and the version move on); when nothing would change (no body, {}, or the same values again) the task is returned unchanged, so a retry is harmless. Leaving Waiting by any route (start, review, cancel, complete, skip, PUT or PATCH) clears both fields. Returns 400 for a waitingOn over 200 characters, and 409 for a Cancelled task (reopen it first) or a Done one (a Done task is locked until reopened). Nothing else changes. " + IfMatchMoveDescription)]
    [ProducesResponseType<TaskResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status412PreconditionFailed)]
    public async Task<ActionResult<TaskResponse>> Wait(
        int id,
        [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] WaitRequest? request,
        [FromHeader(Name = IfMatchHeader), Description(IfMatchDescription)] string? ifMatch,
        CancellationToken ct) =>
        await RespondAsync(await OnTaskAsync(id, () => workflow.WaitAsync(id, request, ifMatch, ct), ct), ct);

    // POST /api/tasks/5/review
    [HttpPost("{id:int}/review")]
    [EndpointSummary("Send a task for review")]
    [EndpointDescription("Moves a ToDo, InProgress or Waiting task to InReview: you have done it, and someone else is checking it. A task that is already InReview is returned unchanged. From there, complete it when the review passes, or start it again (InProgress) when changes are asked for. Returns 409 for a Backlog task (start it first), a Cancelled one (reopen it first) or a Done one (a Done task is locked until reopened). Nothing but the status, and updatedAt, changes, except that a Waiting task's waitingOn and followUpDate are cleared. " + IfMatchMoveDescription)]
    [ProducesResponseType<TaskResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status412PreconditionFailed)]
    public Task<ActionResult<TaskResponse>> Review(
        int id,
        [FromHeader(Name = IfMatchHeader), Description(IfMatchDescription)] string? ifMatch,
        CancellationToken ct) =>
        MoveAsync(id, StatusMoves.Review, ifMatch, ct);

    // POST /api/tasks/5/cancel
    [HttpPost("{id:int}/cancel")]
    [EndpointSummary("Cancel a task")]
    [EndpointDescription("Drops an open task (Backlog, ToDo, InProgress, Waiting or InReview): it becomes Cancelled. A task that is already Cancelled is returned unchanged. Returns 409 for a Done task (a Done task is locked until reopened). Its subtasks are left as they are. Nothing but the status, and updatedAt, changes, except that a Waiting task's waitingOn and followUpDate are cleared. " + IfMatchMoveDescription)]
    [ProducesResponseType<TaskResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status412PreconditionFailed)]
    public Task<ActionResult<TaskResponse>> Cancel(
        int id,
        [FromHeader(Name = IfMatchHeader), Description(IfMatchDescription)] string? ifMatch,
        CancellationToken ct) =>
        MoveAsync(id, StatusMoves.Cancel, ifMatch, ct);

    // POST /api/tasks/5/reopen
    [HttpPost("{id:int}/reopen")]
    [EndpointSummary("Reopen a task")]
    [EndpointDescription("Puts a Cancelled, Backlog or Done task back to ToDo. A task that is already ToDo is returned unchanged. Reopening a Done task keeps its history: completedAt (when it was last completed), completionCount and its completion log stay as they are, and its subtasks are left alone. A repeating task that is Done because its series ran out comes back with its last dates and its rule unchanged, so completing it again simply finishes it (change the rule first to make it repeat again). Returns 409 for an InProgress, Waiting or InReview task (it isn't closed), and for a subtask whose parent is Done (a Done task can't take on open work: reopen the parent first). Nothing but the status, and updatedAt, changes. " + IfMatchMoveDescription)]
    [ProducesResponseType<TaskResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status412PreconditionFailed)]
    public Task<ActionResult<TaskResponse>> Reopen(
        int id,
        [FromHeader(Name = IfMatchHeader), Description(IfMatchDescription)] string? ifMatch,
        CancellationToken ct) =>
        MoveAsync(id, StatusMoves.Reopen, ifMatch, ct);

    private const string IfMatchMoveDescription = "Send If-Match with the ETag you read to make the move only if nobody has changed the task since (412 otherwise); without it, a move that races another write to the same task gets 409 and nothing is saved.";

    // The rules: which statuses each move may start from are in StatusMoves, and that a move that
    // would leave the task invalid is a 409 in TaskWorkflow.MoveAsync.
    private async Task<ActionResult<TaskResponse>> MoveAsync(int id, StatusMove move, string? ifMatch, CancellationToken ct) =>
        await RespondAsync(await OnTaskAsync(id, () => workflow.MoveAsync(id, move, ifMatch, ct), ct), ct);
}
