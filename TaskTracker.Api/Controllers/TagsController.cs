using System.ComponentModel;
using Microsoft.AspNetCore.Mvc;
using TaskTracker.Api.Dtos;
using TaskTracker.Api.Model;
using TaskTracker.Api.Repositories;

namespace TaskTracker.Api.Controllers;

// [Route("api/[controller]")] maps this class to /api/tags (class name minus "Controller").
[ApiController]
[Route("api/[controller]")]
public class TagsController(ITaskRepository tasks) : ControllerBase
{
    // GET /api/tags?status=ToDo&status=InProgress&groupId=2
    [HttpGet]
    [EndpointSummary("List tags in use")]
    [EndpointDescription("Returns every tag that at least one task has, with how many tasks have it: most used first, then alphabetical. Tags are returned in lower case because they are matched ignoring case (Home and home are one tag). By default every task counts, Done and Cancelled included; narrow it with status and/or groupId, which work exactly as they do on the task list. A tag nobody has is not listed.")]
    [ProducesResponseType<List<TagResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<List<TagResponse>>> GetAll(
        [FromQuery, Description("Only count tasks with one of these statuses. Add the parameter once per status to allow several, e.g. status=ToDo&status=InProgress.")]
        StatusType[]? status,
        [FromQuery, Description("Only count tasks in this group, in any group nested inside it, or subtasks of those tasks. Add the parameter once per group to require several: groupId=1&groupId=2 counts tasks that match both.")]
        int[]? groupId,
        CancellationToken ct)
    {
        var counts = await tasks.ListTagCountsAsync(status, groupId, ct);

        return counts.Select(c => new TagResponse(c.Tag, c.Count)).ToList();
    }
}
