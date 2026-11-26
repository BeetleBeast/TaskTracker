using System.ComponentModel;
using Microsoft.AspNetCore.Mvc;
using TaskTracker.Api.Dtos;
using TaskTracker.Api.Repositories;

namespace TaskTracker.Api.Controllers;

// [Route("api/[controller]")] maps this class to /api/groups (class name minus "Controller").
[ApiController]
[Route("api/[controller]")]
public class GroupsController(IGroupRepository groups) : ControllerBase
{
    // Guards the parent-loop check against bad data; real trees are nowhere near this deep.
    private const int MaxNesting = 1000;

    // GET /api/groups?archived=false
    [HttpGet]
    [EndpointSummary("List groups")]
    [EndpointDescription("Returns every group, ordered by name, each with taskCount (the tasks directly in it). The list is flat: use parentId to build the tree. Archived groups are included unless you filter: archived=false hides them, archived=true returns only them.")]
    [ProducesResponseType<List<GroupResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<List<GroupResponse>>> GetAll(
        [FromQuery, Description("false = only groups that are not archived. true = only archived groups. Empty = both.")]
        bool? archived,
        CancellationToken ct)
    {
        var rows = await groups.ListAsync(archived, ct);

        return rows.Select(r => r.Group.ToResponse(r.TaskCount)).ToList();
    }

    // GET /api/groups/5
    [HttpGet("{id:int}")]
    [EndpointSummary("Get one group")]
    [EndpointDescription("Returns the group with this id.")]
    [ProducesResponseType<GroupResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<GroupResponse>> GetById(int id, CancellationToken ct)
    {
        var group = await groups.GetAsync(id, ct);
        return group is null ? NotFound() : group.ToResponse(await groups.CountTasksAsync(id, ct));
    }

    // POST /api/groups
    [HttpPost]
    [EndpointSummary("Create a group")]
    [EndpointDescription("Creates a group and returns it, with its new id, in the response body and its URL in the Location header. Only name is required. Set parentId to nest it inside another group. The name must be unique among the groups under the same parent, ignoring upper/lower case (409 otherwise); the same name can be used under different parents.")]
    [ProducesResponseType<GroupResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<GroupResponse>> Create(GroupRequest request, CancellationToken ct)
    {
        if (await CheckRequestAsync(null, request, ct) is { } problem)
            return problem;

        var group = request.ToEntity();
        groups.Add(group);
        await groups.SaveChangesAsync(ct);

        return CreatedAtAction(nameof(GetById), new { id = group.Id }, group.ToResponse(0));
    }

    // PUT /api/groups/5 - replaces every editable field.
    [HttpPut("{id:int}")]
    [EndpointSummary("Update a group")]
    [EndpointDescription("Replaces every editable field with what you send, so include all the fields you want to keep: anything left out is cleared (archived goes back to false). Id can't be changed. The new parent must exist, can't be the group itself and can't be one of its own subgroups. The name must stay unique among the groups under the same parent (409 otherwise).")]
    [ProducesResponseType<GroupResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<GroupResponse>> Update(int id, GroupRequest request, CancellationToken ct)
    {
        var group = await groups.GetForUpdateAsync(id, ct);
        if (group is null) return NotFound();

        if (await CheckRequestAsync(id, request, ct) is { } problem)
            return problem;

        request.ApplyTo(group);
        await groups.SaveChangesAsync(ct);

        return group.ToResponse(await groups.CountTasksAsync(id, ct));
    }

    // DELETE /api/groups/5 - refuses while the group still has subgroups or tasks.
    [HttpDelete("{id:int}")]
    [EndpointSummary("Delete a group")]
    [EndpointDescription("Permanently deletes the group. Refused with 409 while it still has subgroups or tasks directly in it: move or delete those first. To hide a group you are done with but want to keep, update it with archived=true instead.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var group = await groups.GetForUpdateAsync(id, ct);
        if (group is null) return NotFound();

        if (await groups.HasSubgroupsAsync(id, ct))
            return Problem(
                title: "Group has subgroups",
                detail: "Delete or move its subgroups first, or archive the group instead.",
                statusCode: StatusCodes.Status409Conflict);

        if (await groups.HasTasksAsync(id, ct))
            return Problem(
                title: "Group has tasks",
                detail: "Take its tasks out of the group first, or archive the group instead.",
                statusCode: StatusCodes.Status409Conflict);

        groups.Remove(group);
        await groups.SaveChangesAsync(ct);

        return NoContent();
    }

    // Checks a create (groupId null) or update. A bad parent is a 400 on ParentId; a name that a
    // sibling already uses is a 409. Returns null when the request is fine.
    private async Task<ActionResult?> CheckRequestAsync(int? groupId, GroupRequest request, CancellationToken ct)
    {
        if (request.ParentId is { } parentId && await CheckParentAsync(groupId, parentId, ct) is { } parentProblem)
        {
            ModelState.AddModelError(nameof(GroupRequest.ParentId), parentProblem);
            return ValidationProblem(ModelState);
        }

        var taken = await groups.NameTakenAsync(request.ParentId, request.Name.Trim(), groupId, ct);

        return taken
            ? Problem(
                title: "Group name already used",
                detail: $"A group called \"{request.Name.Trim()}\" already exists under the same parent.",
                statusCode: StatusCodes.Status409Conflict)
            : null;
    }

    // Returns a message if `parentId` can't be the parent of `groupId` (null groupId = new group).
    private async Task<string?> CheckParentAsync(int? groupId, int parentId, CancellationToken ct)
    {
        // Walk up from the proposed parent. Meeting the group itself on the way means a loop.
        int? current = parentId;
        for (var depth = 0; current is { } id; depth++)
        {
            if (id == groupId)
                return id == parentId
                    ? "A group cannot be its own parent."
                    : "That group is one of this group's own subgroups, which would create a loop.";

            if (depth > MaxNesting)
                return "Groups are nested too deeply.";

            var row = await groups.GetParentLinkAsync(id, ct);

            if (row is null)
                return depth == 0 ? $"Group {parentId} does not exist." : null;

            current = row.ParentId;
        }

        return null;
    }
}
