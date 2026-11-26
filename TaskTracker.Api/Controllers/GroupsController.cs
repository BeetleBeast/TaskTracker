using System.ComponentModel;
using Microsoft.AspNetCore.Mvc;
using TaskTracker.Api.Dtos;
using TaskTracker.Api.Repositories;
using TaskTracker.Api.Service;

namespace TaskTracker.Api.Controllers;

// [Route("api/[controller]")] maps this class to /api/groups (class name minus "Controller").
// Reads go straight to the repository; every change goes through GroupWorkflow, which holds the
// rules, and this class only turns its result into an HTTP response.
[ApiController]
[Route("api/[controller]")]
public class GroupsController(IGroupRepository groups, GroupWorkflow workflow) : ControllerBase
{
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
        var result = await workflow.CreateAsync(request, ct);
        if (result.Problem is { } problem) return this.ToActionResult(problem);

        var (group, taskCount) = result.Value!;
        return CreatedAtAction(nameof(GetById), new { id = group.Id }, group.ToResponse(taskCount));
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
        var result = await workflow.UpdateAsync(id, request, ct);
        return this.ToActionResult(result, r => r.Group.ToResponse(r.TaskCount));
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
        var result = await workflow.DeleteAsync(id, ct);
        return this.ToActionResult(result);
    }
}
