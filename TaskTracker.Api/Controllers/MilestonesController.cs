using System.ComponentModel;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using TaskTracker.Api.Dtos;
using TaskTracker.Api.Infrastructure;
using TaskTracker.Api.Model;
using TaskTracker.Api.Repositories;
using TaskTracker.Api.Service;

namespace TaskTracker.Api.Controllers;

// [Route("api/[controller]")] maps this class to /api/milestones (class name minus "Controller").
// Reads go straight to the repository; every change goes through MilestoneWorkflow, which holds the
// rules, and this class only turns its result into an HTTP response.
[ApiController]
[Route("api/[controller]")]
public class MilestonesController(IMilestoneRepository milestones, MilestoneWorkflow workflow, TimeProvider time, SharedAccess access) : ApiControllerBase
{
    // GET /api/milestones?groupId=2&status=Planned&status=Active
    [HttpGet]
    [EndpointSummary("List milestones")]
    [EndpointDescription("Returns the milestones, sorted by target date (milestones without a date last), then id. Filters are optional and combine: groupId keeps the milestones of that group (the project), and status (repeatable) keeps those with one of the given statuses. The list is not paged.")]
    [ProducesResponseType<List<MilestoneResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<List<MilestoneResponse>>> GetAll(
        [FromQuery, Description("Only the milestones of this group (project).")]
        int? groupId,
        [FromQuery, Description("Only milestones with one of these statuses (Planned, Active, Reached). Add the parameter once per status to allow several, e.g. status=Planned&status=Active.")]
        MilestoneStatus[]? status,
        CancellationToken ct)
    {
        var rows = await milestones.ListAsync(groupId, status, ct);
        var stats = await StatsAsync(rows, ct);

        return rows.Select(m => m.ToResponse(stats[m.Id])).ToList();
    }

    // GET /api/milestones/5
    [HttpGet("{id:int}")]
    [EndpointSummary("Get one milestone")]
    [EndpointDescription("Returns the milestone with this id. The ETag response header carries its current version (the version field, in double quotes): send it back as If-Match on a later change to make sure nobody changed the milestone in between.")]
    [ProducesResponseType<MilestoneResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<MilestoneResponse>> GetById(int id, CancellationToken ct)
    {
        var milestone = await milestones.GetAsync(id, ct);
        if (milestone is null) return NotFound();

        SetETag(milestone.RowVersion);
        return milestone.ToResponse((await StatsAsync([milestone], ct))[milestone.Id]);
    }

    // POST /api/milestones
    [HttpPost]
    [EndpointSummary("Create a milestone")]
    [EndpointDescription("Creates a milestone and returns it, with its new id, in the response body, its URL in the Location header and its version in the ETag header. Only name is required. status can be Planned (the default) or Active (both mean open); Reached is only set by the reach endpoint, or by completing the finish task. Set groupId to file it under a project (an existing group; 400 otherwise). The name must be unique among the milestones of the same group, ignoring upper/lower case (409 otherwise). progressOverride (0 to 100) sets progress by hand. finishTaskId can't be set yet: a new milestone has no tasks.")]
    [ProducesResponseType<MilestoneResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<MilestoneResponse>> Create(MilestoneRequest request, CancellationToken ct)
    {
        var target = await access.OfPlaceAsync(request.GroupId, ct);
        var result = await access.RunAsync(target, Need.Manage, Refs(request), () => workflow.CreateAsync(request, ct), ct);
        return await RespondAsync(result, ct, created: true);
    }

    // PUT /api/milestones/5 - replaces every editable field.
    [HttpPut("{id:int}")]
    [EndpointSummary("Update a milestone")]
    [EndpointDescription("Replaces every editable field with what you send, so include all the fields you want to keep: anything left out is cleared (status goes back to Planned). Id can't be changed. status can be Planned or Active; Reached is only set by POST /api/milestones/{id}/reach (the exception: a milestone that is already Reached can be sent as Reached to keep it so while you edit it). Sending Planned or Active for a Reached milestone takes it back and clears reachedAt. The name must stay unique among the milestones of the same group (409 otherwise). progressOverride (0 to 100, or null) sets progress by hand; finishTaskId names the task whose completion reaches the milestone (it must point at this milestone, not be Cancelled and not repeat; 400 otherwise). Send If-Match with the ETag you read to update only if nobody has changed the milestone since (412 otherwise); without it, an update that races another write to the same milestone gets 409 and nothing is saved. The new ETag comes back in the response header.")]
    [ProducesResponseType<MilestoneResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status412PreconditionFailed)]
    public async Task<ActionResult<MilestoneResponse>> Update(
        int id,
        MilestoneRequest request,
        [FromHeader(Name = IfMatchHeader), Description(IfMatchDescription)] string? ifMatch,
        CancellationToken ct)
    {
        if (await access.OfMilestoneAsync(id, ct) is not { } target) return NotFound();
        var refs = Refs(request);
        if (await access.AdaptMilestoneAsync(target, id, request, ct) is { } refused) return this.ToActionResult(refused);
        var result = await access.RunAsync(target, Need.Manage, refs, () => workflow.UpdateAsync(id, request, ifMatch, ct), ct);
        return await RespondAsync(result, ct);
    }

    // POST /api/milestones/5/reach   (optional body: { "moveOpenTasksTo": 6 })
    [HttpPost("{id:int}/reach")]
    [EndpointSummary("Reach a milestone")]
    [EndpointDescription("Marks the milestone Reached and sets reachedAt to the server's time, saving everything together or nothing. The tasks that point at it and are still open (neither Done nor Cancelled) move to the milestone in the optional body, { \"moveOpenTasksTo\": 6 }, or when it is left out to the next milestone: the same group, not Reached, the earliest targetDate (none last), then the lowest id. Each moved task gets a Log note, \"Moved from milestone 'v0.29.1' when it was reached.\", and its version (ETag) moves on while its updatedAt stays as it was. Done and Cancelled tasks stay on the milestone as the history of what it delivered. With no open tasks it is simply reached. A milestone with an open finish task is reached by completing that task instead (409 here). Returns 409 when there are open tasks and no next milestone (pass moveOpenTasksTo, or create a milestone first), and 400 when moveOpenTasksTo is the milestone itself, does not exist or is already Reached. A milestone that is already Reached is returned as it is (200), with nothing changed. Send If-Match with the ETag you read to reach it only if nobody has changed the milestone since (412 otherwise). Returns the milestone.")]
    [ProducesResponseType<MilestoneResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status412PreconditionFailed)]
    public async Task<ActionResult<MilestoneResponse>> Reach(
        int id,
        [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] ReachMilestoneRequest? request,
        [FromHeader(Name = IfMatchHeader), Description(IfMatchDescription)] string? ifMatch,
        CancellationToken ct)
    {
        if (await access.OfMilestoneAsync(id, ct) is not { } target) return NotFound();
        List<Ref> refs = request?.MoveOpenTasksTo is { } moveTo
            ? [new(nameof(ReachMilestoneRequest.MoveOpenTasksTo), RefKind.Milestone, moveTo)]
            : [];
        if (await access.KeepOpenTasksInProjectAsync(target, request?.MoveOpenTasksTo, null, id, ct) is { } outside)
            return this.ToActionResult(outside);
        var result = await access.RunAsync(target, Need.Manage, refs,
            () => workflow.ReachAsync(id, request?.MoveOpenTasksTo, ifMatch, ct), ct);
        return await RespondAsync(result, ct);
    }

    // DELETE /api/milestones/5 - refuses while any task points at the milestone.
    [HttpDelete("{id:int}")]
    [EndpointSummary("Delete a milestone")]
    [EndpointDescription("Permanently deletes the milestone. Refused with 409 while any task (open, Done or Cancelled) still points at it: move those tasks to another milestone, or take them off it, first. Send If-Match with the ETag you read to delete only if nobody has changed the milestone since (412 otherwise).")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status412PreconditionFailed)]
    public async Task<IActionResult> Delete(
        int id,
        [FromHeader(Name = IfMatchHeader), Description(IfMatchDescription)] string? ifMatch,
        CancellationToken ct)
    {
        if (await access.OfMilestoneAsync(id, ct) is not { } target) return NotFound();
        var result = await access.RunAsync(target, Need.Manage, () => workflow.DeleteAsync(id, ifMatch, ct), ct);
        return this.ToActionResult(result);
    }

    // The milestone as a response, with its version in the ETag header (and, for a create, its
    // Location), or the problem as an HTTP answer.
    private static List<Ref> Refs(MilestoneRequest request)
    {
        var refs = new List<Ref>();
        if (request.GroupId is { } group) refs.Add(new(nameof(MilestoneRequest.GroupId), RefKind.Group, group));
        if (request.FinishTaskId is { } finish) refs.Add(new(nameof(MilestoneRequest.FinishTaskId), RefKind.Task, finish));
        return refs;
    }

    private async Task<ActionResult<MilestoneResponse>> RespondAsync(ServiceResult<Milestone> result, CancellationToken ct, bool created = false)
    {
        if (result.Problem is { } problem) return this.ToActionResult(problem);

        var milestone = result.Value!;
        SetETag(milestone.RowVersion);
        var response = milestone.ToResponse((await StatsAsync([milestone], ct))[milestone.Id]);

        return created
            ? CreatedAtAction(nameof(GetById), new { id = milestone.Id }, response)
            : response;
    }

    // The numbers of each milestone, counted from its tasks in one query.
    private async Task<Dictionary<int, MilestoneStats>> StatsAsync(IReadOnlyCollection<Milestone> rows, CancellationToken ct)
    {
        var tasks = rows.Count == 0 ? [] : await milestones.GetTaskRowsAsync(rows.Select(m => m.Id).ToList(), ct);
        var byMilestone = tasks.ToLookup(t => t.MilestoneId);
        var now = time.GetLocalNow().DateTime;
        return rows.ToDictionary(m => m.Id, m => MilestoneStats.From(m, byMilestone[m.Id], now));
    }
}
