using System.ComponentModel;
using Microsoft.AspNetCore.Mvc;
using TaskTracker.Api.Dtos;
using TaskTracker.Api.Infrastructure;
using TaskTracker.Api.Repositories;
using TaskTracker.Api.Service;

namespace TaskTracker.Api.Controllers;

// [Route("api/[controller]")] maps this class to /api/groups (class name minus "Controller").
// Reads go straight to the repository; every change goes through GroupWorkflow, which holds the
// rules, and this class only turns its result into an HTTP response.
[ApiController]
[Route("api/[controller]")]
public class GroupsController(IGroupRepository groups, GroupWorkflow workflow, SharedAccess access) : ApiControllerBase
{
    // GET /api/groups?archived=false
    [HttpGet]
    [EndpointSummary("List groups")]
    [EndpointDescription("Returns every group, ordered by name, each with taskCount (the tasks directly in it) and totalTaskCount (the tasks in it or in any group nested inside it, subtasks of those tasks included, each task counted once) and the ids of its activeMilestoneId (the Active milestone) and lastReachedMilestoneId (the one reached last), either null when there is none. The list is flat: use parentId to build the tree. Archived groups are included unless you filter: archived=false hides them, archived=true returns only them.")]
    [ProducesResponseType<List<GroupResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<List<GroupResponse>>> GetAll(
        [FromQuery, Description("false = only groups that are not archived. true = only archived groups. Empty = both.")]
        bool? archived,
        CancellationToken ct)
    {
        var rows = await groups.ListAsync(archived, ct);

        return rows.Select(r => r.ToResponse()).ToList();
    }

    // GET /api/groups/5
    [HttpGet("{id:int}")]
    [EndpointSummary("Get one group")]
    [EndpointDescription("Returns the group with this id. The ETag response header carries its current version (the version field, in double quotes): send it back as If-Match on a later change to make sure nobody changed the group in between.")]
    [ProducesResponseType<GroupResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<GroupResponse>> GetById(int id, CancellationToken ct)
    {
        var group = await groups.GetAsync(id, ct);
        if (group is null) return NotFound();

        SetETag(group.RowVersion);
        var milestones = await groups.GetMilestonesAsync([id], ct);
        return group.ToResponse(await groups.CountTasksAsync(id, ct), milestones.GetValueOrDefault(id));
    }

    // POST /api/groups
    [HttpPost]
    [EndpointSummary("Create a group")]
    [EndpointDescription("Creates a group and returns it, with its new id, in the response body, its URL in the Location header and its version in the ETag header. Only name is required. Set parentId to nest it inside another group. The name must be unique among the groups under the same parent, ignoring upper/lower case (409 otherwise); the same name can be used under different parents.")]
    [ProducesResponseType<GroupResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<GroupResponse>> Create(GroupRequest request, CancellationToken ct)
    {
        var target = await access.OfPlaceAsync(request.ParentId, ct);
        var result = await access.RunAsync(target, Need.Manage, ParentRef(request), () => workflow.CreateAsync(request, ct), ct);
        if (result.Problem is { } problem) return this.ToActionResult(problem);

        var row = result.Value!;
        SetETag(row.Group.RowVersion);
        return CreatedAtAction(nameof(GetById), new { id = row.Group.Id }, row.ToResponse());
    }

    // PUT /api/groups/5 - replaces every editable field.
    [HttpPut("{id:int}")]
    [EndpointSummary("Update a group")]
    [EndpointDescription("Replaces every editable field with what you send, so include all the fields you want to keep: anything left out is cleared (archived goes back to false). Id can't be changed. The new parent must exist, can't be the group itself and can't be one of its own subgroups. The name must stay unique among the groups under the same parent (409 otherwise). Send If-Match with the ETag you read to update only if nobody has changed the group since (412 otherwise); without it, an update that races another write to the same group gets 409 and nothing is saved. The new ETag comes back in the response header.")]
    [ProducesResponseType<GroupResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status412PreconditionFailed)]
    public async Task<ActionResult<GroupResponse>> Update(
        int id,
        GroupRequest request,
        [FromHeader(Name = IfMatchHeader), Description(IfMatchDescription)] string? ifMatch,
        CancellationToken ct)
    {
        if (await access.OfGroupAsync(id, ct) is not { } target) return NotFound();
        // The ids checked are the ones sent, not what is put back below.
        var refs = ParentRef(request);
        if (await access.AdaptGroupAsync(target, id, request, ct) is { } refused) return this.ToActionResult(refused);
        var result = await access.RunAsync(target, Need.Manage, refs, () => workflow.UpdateAsync(id, request, ifMatch, ct), ct);
        if (result.Problem is { } problem) return this.ToActionResult(problem);

        var row = result.Value!;
        // The work saw the owner's rows alone; the counts are the caller's to see, filings included.
        if (access.Involved)
            row = row with { Counts = await groups.CountTasksAsync(id, ct) };
        SetETag(row.Group.RowVersion);
        return row.ToResponse();
    }

    // DELETE /api/groups/5 - refuses while the group still has subgroups or tasks.
    [HttpDelete("{id:int}")]
    [EndpointSummary("Delete a group")]
    [EndpointDescription("Permanently deletes the group. Refused with 409 while it still has subgroups, milestones or tasks directly in it: move or delete those first. To hide a group you are done with but want to keep, update it with archived=true instead. Send If-Match with the ETag you read to delete only if nobody has changed the group since (412 otherwise).")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status412PreconditionFailed)]
    public async Task<IActionResult> Delete(
        int id,
        [FromHeader(Name = IfMatchHeader), Description(IfMatchDescription)] string? ifMatch,
        CancellationToken ct)
    {
        if (await access.OfGroupAsync(id, ct) is not { } target) return NotFound();
        var need = access.IsProject(id) ? Need.Own : Need.Manage;
        var result = await access.RunAsync(target, need, () => workflow.DeleteAsync(id, ifMatch, ct), ct);
        return this.ToActionResult(result);
    }

    private static List<Ref> ParentRef(GroupRequest request) =>
        request.ParentId is { } parent ? [new(nameof(GroupRequest.ParentId), RefKind.Group, parent)] : [];
}
