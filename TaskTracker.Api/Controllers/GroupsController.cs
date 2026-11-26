using System.ComponentModel;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TaskTracker.Api.Data;
using TaskTracker.Api.Dtos;
using TaskTracker.Api.Model;
using TaskTracker.Api.Service;

namespace TaskTracker.Api.Controllers;

// [Route("api/[controller]")] maps this class to /api/groups (class name minus "Controller").
[ApiController]
[Route("api/[controller]")]
public class GroupsController(TaskDbContext db) : ApiControllerBase
{
    // Guards the parent-loop check against bad data; real trees are nowhere near this deep.
    private const int MaxNesting = 1000;

    // GET /api/groups?archived=false
    [HttpGet]
    [EndpointSummary("List groups")]
    [EndpointDescription("Returns every group, ordered by name, each with taskCount (the tasks directly in it) and totalTaskCount (the tasks in it or in any group nested inside it, each task counted once). The list is flat: use parentId to build the tree. Archived groups are included unless you filter: archived=false hides them, archived=true returns only them.")]
    [ProducesResponseType<List<GroupResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<List<GroupResponse>>> GetAll(
        [FromQuery, Description("false = only groups that are not archived. true = only archived groups. Empty = both.")]
        bool? archived,
        CancellationToken ct)
    {
        IQueryable<Group> query = db.Groups.AsNoTracking();

        if (archived is { } wanted)
            query = query.Where(g => g.Archived == wanted);

        var groups = await query
            .OrderBy(g => g.Name)
            .ThenBy(g => g.Id)
            .ToListAsync(ct);

        // Counts for every listed group at once: two queries in all, not one per group.
        var counts = await GroupTaskCounts.ForAsync(db, groups.Select(g => g.Id).ToList(), ct);

        return groups.Select(g => g.ToResponse(counts[g.Id])).ToList();
    }

    // GET /api/groups/5
    [HttpGet("{id:int}")]
    [EndpointSummary("Get one group")]
    [EndpointDescription("Returns the group with this id. The ETag response header carries its current version (the version field, in double quotes): send it back as If-Match on a later change to make sure nobody changed the group in between.")]
    [ProducesResponseType<GroupResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<GroupResponse>> GetById(int id, CancellationToken ct)
    {
        var group = await db.Groups.AsNoTracking().FirstOrDefaultAsync(g => g.Id == id, ct);
        if (group is null) return NotFound();

        SetETag(group.RowVersion);
        return group.ToResponse(await CountTasksAsync(id, ct));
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
        if (await CheckRequestAsync(null, request, ct) is { } problem)
            return problem;

        var group = request.ToEntity();
        db.Groups.Add(group);

        // A sibling with the same name created, or the parent deleted, since the check above
        // (IX_Groups_ParentId_Name or the parent foreign key refuses it): the same 409 or 400 it gives now.
        if (await SaveAsync(() => db.SaveChangesAsync(ct), null, "Group",
                recheck: () => CheckRequestAsync(null, request, ct)) is { } failed)
            return failed;

        SetETag(group.RowVersion);
        return CreatedAtAction(nameof(GetById), new { id = group.Id }, group.ToResponse(new GroupTaskCount(0, 0)));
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
        var group = await db.Groups.FirstOrDefaultAsync(g => g.Id == id, ct);
        if (group is null) return NotFound();

        if (CheckIfMatch(ifMatch, group.RowVersion, "Group") is { } stale)
            return stale;

        if (await CheckRequestAsync(id, request, ct) is { } problem)
            return problem;

        request.ApplyTo(group);

        // Always write the row, even when nothing changed, so the save checks the version read above.
        db.Entry(group).Property(g => g.Name).IsModified = true;
        if (await SaveAsync(() => db.SaveChangesAsync(ct), ifMatch, "Group",
                recheck: () => CheckRequestAsync(id, request, ct)) is { } failed)
            return failed;

        SetETag(group.RowVersion);
        return group.ToResponse(await CountTasksAsync(id, ct));
    }

    // DELETE /api/groups/5 - refuses while the group still has subgroups or tasks.
    [HttpDelete("{id:int}")]
    [EndpointSummary("Delete a group")]
    [EndpointDescription("Permanently deletes the group. Refused with 409 while it still has subgroups or tasks directly in it: move or delete those first. To hide a group you are done with but want to keep, update it with archived=true instead. Send If-Match with the ETag you read to delete only if nobody has changed the group since (412 otherwise).")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status412PreconditionFailed)]
    public async Task<IActionResult> Delete(
        int id,
        [FromHeader(Name = IfMatchHeader), Description(IfMatchDescription)] string? ifMatch,
        CancellationToken ct)
    {
        var group = await db.Groups.FirstOrDefaultAsync(g => g.Id == id, ct);
        if (group is null) return NotFound();

        if (CheckIfMatch(ifMatch, group.RowVersion, "Group") is { } stale)
            return stale;

        if (await DeleteBlockerAsync(id, ct) is { } blocked)
            return blocked;

        db.Groups.Remove(group);

        // A subgroup or task added since the check above: the same 409 the check gives now.
        // Deleted by another request in the meantime: without If-Match that is simply a 404.
        if (await SaveAsync(() => db.SaveChangesAsync(ct), ifMatch, "Group",
                recheck: () => DeleteBlockerAsync(id, ct),
                onConcurrency: async () => ifMatch is null && !await db.Groups.AnyAsync(g => g.Id == id, ct) ? NotFound() : null) is { } failed)
            return failed;

        return NoContent();
    }

    // The 409 for a group that can't be deleted yet, or null when it can.
    private async Task<ActionResult?> DeleteBlockerAsync(int id, CancellationToken ct)
    {
        if (await db.Groups.AnyAsync(g => g.ParentId == id, ct))
            return Problem(
                title: "Group has subgroups",
                detail: "Delete or move its subgroups first, or archive the group instead.",
                statusCode: StatusCodes.Status409Conflict);

        if (await db.TaskGroups.AnyAsync(m => m.GroupId == id, ct))
            return Problem(
                title: "Group has tasks",
                detail: "Take its tasks out of the group first, or archive the group instead.",
                statusCode: StatusCodes.Status409Conflict);

        return null;
    }

    private async Task<GroupTaskCount> CountTasksAsync(int groupId, CancellationToken ct) =>
        (await GroupTaskCounts.ForAsync(db, [groupId], ct))[groupId];

    // Checks a create (groupId null) or update. A bad parent is a 400 on ParentId; a name that a
    // sibling already uses is a 409. Returns null when the request is fine.
    private async Task<ActionResult?> CheckRequestAsync(int? groupId, GroupRequest request, CancellationToken ct)
    {
        if (request.ParentId is { } parentId && await CheckParentAsync(groupId, parentId, ct) is { } parentProblem)
        {
            ModelState.AddModelError(nameof(GroupRequest.ParentId), parentProblem);
            return ValidationProblem(ModelState);
        }

        // SQL Server compares text ignoring case by default (and the unique index agrees), but
        // lower-casing both sides keeps this check from depending on the database collation.
        var name = request.Name.Trim().ToLower();
        var taken = await db.Groups.AnyAsync(
            g => g.ParentId == request.ParentId && g.Id != groupId && g.Name.ToLower() == name, ct);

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

            var row = await db.Groups.AsNoTracking()
                .Where(g => g.Id == id)
                .Select(g => new { g.ParentId })
                .FirstOrDefaultAsync(ct);

            if (row is null)
                return depth == 0 ? $"Group {parentId} does not exist." : null;

            current = row.ParentId;
        }

        return null;
    }
}
