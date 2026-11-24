using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TaskTracker.Api.Data;
using TaskTracker.Api.Dtos;
using TaskTracker.Api.Model;
using TaskTracker.Api.Service;

namespace TaskTracker.Api.Controllers;

// [ApiController] turns on API behaviour (automatic validation, clear error responses).
// [Route("api/[controller]")] maps this class to /api/tasks (class name minus "Controller").
[ApiController]
[Route("api/[controller]")]
public class TasksController(TaskDbContext db, TaskService service, TimeProvider time) : ControllerBase
{
    // Guards the parent-loop check against bad data; real trees are nowhere near this deep.
    private const int MaxNesting = 1000;

    private DateTime Now => time.GetLocalNow().DateTime;

    // GET /api/tasks?status=ToDo&status=InProgress&tag=home&parentId=3&topLevel=true
    //                &dueFrom=2026-11-01&dueTo=2026-11-30&search=plants&limit=50&offset=0
    // All filters are optional and combine with AND. Soonest due first, tasks without a due date last.
    [HttpGet]
    [EndpointSummary("List tasks")]
    [ProducesResponseType<List<TaskResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [EndpointDescription("Returns tasks soonest due first, with undated tasks last. Every filter is optional; filters you fill in are combined (a task must match all of them). Leave a field empty to ignore it.")]
    public async Task<ActionResult<List<TaskResponse>>> GetAll(
        [FromQuery, Description("Only tasks with one of these statuses. Add the parameter once per status to allow several, e.g. status=ToDo&status=InProgress.")]
        StatusType[]? status,
        [FromQuery, Description("Only tasks that have this tag. Ignores upper/lower case, e.g. home.")]
        string? tag,
        [FromQuery, Description("Only the direct subtasks of the task with this id.")]
        int? parentId,
        [FromQuery, Description("true = only top-level tasks (tasks that are not subtasks). false or empty = no restriction.")]
        bool? topLevel,
        [FromQuery, Description("Only tasks due on or after this date, written yyyy-MM-dd, e.g. 2026-11-01. Tasks with no due date are excluded.")]
        DateOnly? dueFrom,
        [FromQuery, Description("Only tasks due on or before this date, written yyyy-MM-dd, e.g. 2026-11-30. The whole day counts, whatever the time. Tasks with no due date are excluded.")]
        DateOnly? dueTo,
        [FromQuery, Description("Only tasks whose title contains this text, e.g. plants.")]
        string? search,
        [FromQuery, Range(1, 500), Description("How many tasks to return at most (1 to 500). Default 100.")]
        int limit = 100,
        [FromQuery, Range(0, int.MaxValue), Description("How many tasks to skip before returning results. Use with limit to page through a long list. Default 0.")]
        int offset = 0,
        CancellationToken ct = default)
    {
        IQueryable<TaskItem> query = db.Tasks.AsNoTracking();

        if (status is { Length: > 0 })
            query = query.Where(t => status.Contains(t.Status));

        if (!string.IsNullOrWhiteSpace(tag))
        {
            var wanted = tag.Trim();
            query = query.Where(t => t.Tags.Contains(wanted));
        }

        if (parentId is { } parent)
            query = query.Where(t => t.ParentId == parent);

        if (topLevel == true)
            query = query.Where(t => t.ParentId == null);

        // Dates are whole days, so dueTo includes everything due that day.
        if (dueFrom is { } from)
        {
            var start = from.ToDateTime(TimeOnly.MinValue);
            query = query.Where(t => t.DueDate >= start);
        }

        if (dueTo is { } to)
        {
            var end = to.AddDays(1).ToDateTime(TimeOnly.MinValue);
            query = query.Where(t => t.DueDate < end);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var text = search.Trim();
            query = query.Where(t => t.Title.Contains(text));
        }

        var tasks = await query
            .OrderBy(t => t.DueDate == null)
            .ThenBy(t => t.DueDate)
            .ThenBy(t => t.Id)
            .Skip(offset)
            .Take(limit)
            .ToListAsync(ct);

        return tasks.Select(t => t.ToResponse()).ToList();
    }

    // GET /api/tasks/5
    [HttpGet("{id:int}")]
    [EndpointSummary("Get one task")]
    [EndpointDescription("Returns the task with this id.")]
    [ProducesResponseType<TaskResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TaskResponse>> GetById(int id, CancellationToken ct)
    {
        var task = await db.Tasks.AsNoTracking().FirstOrDefaultAsync(t => t.Id == id, ct);
        return task is null ? NotFound() : task.ToResponse();
    }

    // POST /api/tasks
    [HttpPost]
    [EndpointSummary("Create a task")]
    [EndpointDescription("Creates a task and returns it, with its new id, in the response body and its URL in the Location header. Only title is required. status can be ToDo (the default) or Backlog. To make a repeating task, fill in recurrence together with dueDate or scheduledDate. To make a subtask, set parentId.")]
    [ProducesResponseType<TaskResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<TaskResponse>> Create(CreateTaskRequest request, CancellationToken ct)
    {
        if (request.ParentId is { } parentId && await CheckParentAsync(null, parentId, ct) is { } problem)
            return ParentProblem(problem);

        var task = request.ToEntity(Now);
        db.Tasks.Add(task);
        await db.SaveChangesAsync(ct);

        return CreatedAtAction(nameof(GetById), new { id = task.Id }, task.ToResponse());
    }

    // PUT /api/tasks/5 - replaces every editable field; to complete a task use /complete instead.
    [HttpPut("{id:int}")]
    [EndpointSummary("Update a task")]
    [EndpointDescription("Replaces every editable field with what you send, so include all the fields you want to keep: anything left out is cleared. Status is required. You can't set Done here; use the complete endpoint. Id, completion count and the created/completed times can't be changed.")]
    [ProducesResponseType<TaskResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TaskResponse>> Update(int id, UpdateTaskRequest request, CancellationToken ct)
    {
        var task = await db.Tasks.FirstOrDefaultAsync(t => t.Id == id, ct);
        if (task is null) return NotFound();

        if (request.ParentId is { } parentId && await CheckParentAsync(id, parentId, ct) is { } problem)
            return ParentProblem(problem);

        request.ApplyTo(task, Now);
        await db.SaveChangesAsync(ct);

        return task.ToResponse();
    }

    // DELETE /api/tasks/5 - refuses while the task still has subtasks.
    [HttpDelete("{id:int}")]
    [EndpointSummary("Delete a task")]
    [EndpointDescription("Permanently deletes the task. Refused with 409 while it still has subtasks: delete or move them first.")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var task = await db.Tasks.FirstOrDefaultAsync(t => t.Id == id, ct);
        if (task is null) return NotFound();

        if (await db.Tasks.AnyAsync(t => t.ParentId == id, ct))
            return Problem(
                title: "Task has subtasks",
                detail: "Delete or move its subtasks first.",
                statusCode: StatusCodes.Status409Conflict);

        db.Tasks.Remove(task);
        await db.SaveChangesAsync(ct);

        return NoContent();
    }

    // POST /api/tasks/5/complete
    // A normal task becomes Done. A recurring task moves to its next occurrence and goes back
    // to ToDo, and its subtasks are reset so the checklist starts over.
    [HttpPost("{id:int}/complete")]
    [EndpointSummary("Complete a task")]
    [EndpointDescription("A normal task becomes Done. A repeating task moves to its next occurrence (its due and scheduled dates advance) and goes back to ToDo, and its subtasks are reset to ToDo, except Cancelled and Backlog ones. If a repeating task has no occurrences left (COUNT used up or UNTIL passed) it becomes Done instead. Returns the updated task. Returns 409 if the task is already Done or Cancelled.")]
    [ProducesResponseType<TaskResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<TaskResponse>> Complete(int id, CancellationToken ct)
    {
        var task = await db.Tasks.FirstOrDefaultAsync(t => t.Id == id, ct);
        if (task is null) return NotFound();

        bool finished;
        try
        {
            finished = service.Complete(task);
        }
        catch (InvalidOperationException ex)
        {
            // Already Done/Cancelled, or the stored recurrence can't be used. Nothing was changed.
            return Problem(
                title: "Task cannot be completed",
                detail: ex.Message,
                statusCode: StatusCodes.Status409Conflict);
        }

        if (!finished)
            await ResetSubtasksAsync(task.Id, Now, ct);

        // One save, so the task and its subtasks change together or not at all.
        await db.SaveChangesAsync(ct);

        return task.ToResponse();
    }

    // Returns a message if `parentId` can't be the parent of `taskId` (null taskId = new task).
    private async Task<string?> CheckParentAsync(int? taskId, int parentId, CancellationToken ct)
    {
        // Walk up from the proposed parent. Meeting the task itself on the way means a loop.
        int? current = parentId;
        for (var depth = 0; current is { } id; depth++)
        {
            if (id == taskId)
                return id == parentId
                    ? "A task cannot be its own parent."
                    : "That task is one of this task's own subtasks, which would create a loop.";

            if (depth > MaxNesting)
                return "Subtasks are nested too deeply.";

            var row = await db.Tasks.AsNoTracking()
                .Where(t => t.Id == id)
                .Select(t => new { t.ParentId })
                .FirstOrDefaultAsync(ct);

            if (row is null)
                return depth == 0 ? $"Task {parentId} does not exist." : null;

            current = row.ParentId;
        }

        return null;
    }

    private ActionResult ParentProblem(string message)
    {
        ModelState.AddModelError(nameof(TaskInput.ParentId), message);
        return ValidationProblem(ModelState);
    }

    // Puts Done and InProgress subtasks (at any depth) back to ToDo. Backlog and Cancelled ones
    // stay as they are: a cancelled step shouldn't come back every week.
    private async Task ResetSubtasksAsync(int rootId, DateTime now, CancellationToken ct)
    {
        var seen = new HashSet<int> { rootId };
        var level = new List<int> { rootId };

        while (level.Count > 0)
        {
            var parents = level;
            var children = await db.Tasks
                .Where(t => t.ParentId != null && parents.Contains(t.ParentId.Value))
                .ToListAsync(ct);

            level = [];
            foreach (var child in children)
            {
                if (!seen.Add(child.Id)) continue;
                level.Add(child.Id);

                if (child.Status is StatusType.Done or StatusType.InProgress)
                {
                    child.Status = StatusType.ToDo;
                    child.History.UpdatedAt = now;
                }
            }
        }
    }
}
