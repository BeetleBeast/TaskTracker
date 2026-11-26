using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using TaskTracker.Api.Dtos;
using TaskTracker.Api.Model;
using TaskTracker.Api.Repositories;
using TaskTracker.Api.Service;

namespace TaskTracker.Api.Controllers;

// [ApiController] turns on API behaviour (automatic validation, clear error responses).
// [Route("api/[controller]")] maps this class to /api/tasks (class name minus "Controller").
[ApiController]
[Route("api/[controller]")]
public partial class TasksController(ITaskRepository tasks, TaskService service, TimeProvider time) : ApiControllerBase
{
    // Guards the parent-loop check against bad data; real trees are nowhere near this deep.
    private const int MaxNesting = 1000;

    private DateTime Now => time.GetLocalNow().DateTime;

    // GET /api/tasks?status=ToDo&status=InProgress&tag=home&tag=urgent&parentId=3&topLevel=true
    //                &groupId=2&groupId=5&linkedTaskId=1&dueFrom=2026-11-01&dueTo=2026-11-30&search=plants&limit=50&offset=0
    //                &scheduledFrom=2026-11-01&scheduledTo=2026-11-07&minPriority=5&maxPriority=9&overdue=true&searchIn=Title
    //                &sort=priority&order=desc
    // All filters are optional and combine with AND. Soonest due first, tasks without a due date last, unless sorted.
    [HttpGet]
    [EndpointSummary("List tasks")]
    [ProducesResponseType<TaskListResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [EndpointDescription("Returns one page of tasks, soonest due first, with undated tasks last, plus the total number of matching tasks so a client can work out how many pages exist. Every filter is optional; filters you fill in are combined (a task must match all of them). Leave a field empty to ignore it. Date filters (dueFrom/dueTo, scheduledFrom/scheduledTo) are whole days, both ends included. overdue=true returns open tasks (not Done or Cancelled) whose due time has already passed. search looks in the title and the description unless searchIn=Title. sort and order change the ordering (the default is dueDate ascending, undated last); an unknown sort or order is a 400.")]
    public async Task<ActionResult<TaskListResponse>> GetAll(
        [FromQuery, Description("Only tasks with one of these statuses. Add the parameter once per status to allow several, e.g. status=ToDo&status=InProgress.")]
        StatusType[]? status,
        [FromQuery, Description("Only tasks that have this tag. Ignores upper/lower case, e.g. home. Add the parameter once per tag to require several: tag=home&tag=urgent returns tasks that have both.")]
        string[]? tag,
        [FromQuery, Description("Only tasks in this group or in any group nested inside it, e.g. groupId=1 also returns tasks that are only in a subgroup of group 1. Add the parameter once per group to require several: groupId=1&groupId=2 returns tasks that match both.")]
        int[]? groupId,
        [FromQuery, Description("Only the direct subtasks of the task with this id.")]
        int? parentId,
        [FromQuery, Description("Only tasks that link back to the task with this id, e.g. the follow-ups of a task.")]
        int? linkedTaskId,
        [FromQuery, Description("true = only top-level tasks (tasks that are not subtasks). false or empty = no restriction.")]
        bool? topLevel,
        [FromQuery, Description("Only tasks due on or after this date, written yyyy-MM-dd, e.g. 2026-11-01. Tasks with no due date are excluded.")]
        DateOnly? dueFrom,
        [FromQuery, Description("Only tasks due on or before this date, written yyyy-MM-dd, e.g. 2026-11-30. The whole day counts, whatever the time. Tasks with no due date are excluded.")]
        DateOnly? dueTo,
        [FromQuery, Description("Only tasks planned (scheduledDate) on or after this date, written yyyy-MM-dd. Tasks with no scheduled date are excluded.")]
        DateOnly? scheduledFrom,
        [FromQuery, Description("Only tasks planned (scheduledDate) on or before this date, written yyyy-MM-dd. The whole day counts, whatever the time. Tasks with no scheduled date are excluded.")]
        DateOnly? scheduledTo,
        [FromQuery, Range(1, 10), Description("Only tasks with this priority or higher (1 to 10). Tasks with no priority are excluded.")]
        int? minPriority,
        [FromQuery, Range(1, 10), Description("Only tasks with this priority or lower (1 to 10). Tasks with no priority are excluded.")]
        int? maxPriority,
        [FromQuery, Description("true = only overdue tasks: due before right now (the time of day counts) and not Done or Cancelled. false or empty = no restriction.")]
        bool? overdue,
        [FromQuery, Description("Only tasks whose title or description contains this text, e.g. plants. Use searchIn to look in the title only.")]
        string? search,
        [FromQuery, Description("Where search looks: TitleAndDescription (default) or Title. Has no effect without search.")]
        SearchScope searchIn = SearchScope.TitleAndDescription,
        [FromQuery, Description("What to sort by: DueDate (default), ScheduledDate, Priority, CreatedAt, UpdatedAt or Title (not case sensitive). Tasks without a due date, scheduled date or priority always come last. Ties are ordered by id.")]
        TaskSort sort = TaskSort.DueDate,
        [FromQuery, Description("Asc (default) or Desc. With sort left out, order applies to the due date.")]
        SortOrder order = SortOrder.Asc,
        [FromQuery, Range(1, 500), Description("How many tasks to return at most (1 to 500). Default 100.")]
        int limit = 100,
        [FromQuery, Range(0, int.MaxValue), Description("How many tasks to skip before returning results. Use with limit to page through a long list. Default 0.")]
        int offset = 0,
        CancellationToken ct = default)
    {
        // Binding rejects names that aren't in the enum, but it accepts any number (sort=99).
        // (The parameters are not nullable on purpose: a nullable enum parameter loses its
        // list of values in the OpenAPI document.)
        if (!Enum.IsDefined(sort))
            ModelState.AddModelError(nameof(sort), $"'{sort:D}' is not a valid sort. Use one of: {string.Join(", ", Enum.GetNames<TaskSort>())}.");
        if (!Enum.IsDefined(order))
            ModelState.AddModelError(nameof(order), $"'{order:D}' is not a valid order. Use one of: {string.Join(", ", Enum.GetNames<SortOrder>())}.");
        if (!ModelState.IsValid)
            return ValidationProblem(ModelState);

        var filter = new TaskFilter(status, tag, groupId, parentId, linkedTaskId, topLevel == true, dueFrom, dueTo, search, limit, offset,
            ScheduledFrom: scheduledFrom, ScheduledTo: scheduledTo, MinPriority: minPriority, MaxPriority: maxPriority,
            OverdueAt: overdue == true ? Now : null, SearchIn: searchIn,
            Sort: sort, Order: order);
        var page = await tasks.ListAsync(filter, ct);

        return new TaskListResponse(page.Items.Select(t => t.ToResponse()).ToList(), page.Total);
    }

    // GET /api/tasks/5
    [HttpGet("{id:int}")]
    [EndpointSummary("Get one task")]
    [EndpointDescription("Returns the task with this id. The ETag response header carries its current version (the version field, in double quotes): send it back as If-Match on a later change to make sure nobody changed the task in between.")]
    [ProducesResponseType<TaskResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TaskResponse>> GetById(int id, CancellationToken ct)
    {
        var task = await tasks.GetAsync(id, ct);
        if (task is null) return NotFound();

        SetETag(task.RowVersion);
        return task.ToResponse();
    }

    // POST /api/tasks
    [HttpPost]
    [EndpointSummary("Create a task")]
    [EndpointDescription("Creates a task and returns it, with its new id, in the response body, its URL in the Location header and its version in the ETag header. Only title is required. status can be ToDo (the default) or Backlog. To make a repeating task, fill in recurrence together with dueDate or scheduledDate. To make a subtask, set parentId. To follow up on an earlier task (e.g. one marked Done that didn't actually solve the problem), set linkedTaskId to its id. To file it under projects or areas, set groupIds to the ids of existing groups.")]
    [ProducesResponseType<TaskResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<TaskResponse>> Create(CreateTaskRequest request, CancellationToken ct)
    {
        if (!await ReferencesAreValidAsync(null, request, request.Status, ct))
            return ValidationProblem(ModelState);

        var task = request.ToEntity(Now);
        tasks.Add(task);

        // A parent, linked task or group deleted since the check above: the same 400 it gives now.
        if (await SaveAsync(() => tasks.SaveChangesAsync(ct), null, "Task",
                recheck: async () => await ReferencesAreValidAsync(null, request, request.Status, ct) ? null : ValidationProblem(ModelState)) is { } failed)
            return failed;

        SetETag(task.RowVersion);
        return CreatedAtAction(nameof(GetById), new { id = task.Id }, task.ToResponse());
    }

    // PUT /api/tasks/5 - replaces every editable field; to complete a task use /complete instead.
    [HttpPut("{id:int}")]
    [EndpointSummary("Update a task")]
    [EndpointDescription("Replaces every editable field with what you send, so include all the fields you want to keep: anything left out is cleared. Status is required. You can't set Done here; use the complete endpoint. Id, completion count and the created/completed times can't be changed. A task that is already Done is final: it can't be edited or reopened (409). Create a new task with linkedTaskId pointing at it instead. (Which groups it is in is the exception: change that with PUT /api/tasks/{id}/groups.) Like the other fields, groupIds replaces the task's groups, so leaving it out takes the task out of all of them. Send If-Match with the ETag you read to update only if nobody has changed the task since (412 otherwise); without it, an update that races another write to the same task gets 409 and nothing is saved. The new ETag comes back in the response header.")]
    [ProducesResponseType<TaskResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status412PreconditionFailed)]
    public async Task<ActionResult<TaskResponse>> Update(
        int id,
        UpdateTaskRequest request,
        [FromHeader(Name = IfMatchHeader), Description(IfMatchDescription)] string? ifMatch,
        CancellationToken ct)
    {
        var task = await tasks.GetForUpdateAsync(id, withGroups: true, ct: ct);
        if (task is null) return NotFound();

        if (CheckIfMatch(ifMatch, task.RowVersion, "Task") is { } stale)
            return stale;

        if (task.Status == StatusType.Done)
            return Problem(
                title: "Task is Done",
                detail: "A Done task can't be edited or reopened. To follow up on it, create a new task with linkedTaskId set to this task's id.",
                statusCode: StatusCodes.Status409Conflict);

        if (!await ReferencesAreValidAsync(id, request, request.Status, ct))
            return ValidationProblem(ModelState);

        request.ApplyTo(task, Now);
        tasks.MarkChanged(task);
        if (await SaveAsync(() => tasks.SaveChangesAsync(ct), ifMatch, "Task",
                recheck: async () => await ReferencesAreValidAsync(id, request, request.Status, ct) ? null : ValidationProblem(ModelState)) is { } failed)
            return failed;

        SetETag(task.RowVersion);
        return task.ToResponse();
    }

    // DELETE /api/tasks/5 - refuses while the task still has subtasks or other tasks link to it.
    [HttpDelete("{id:int}")]
    [EndpointSummary("Delete a task")]
    [EndpointDescription("Permanently deletes the task. Refused with 409 while it still has subtasks or while other tasks link to it: delete or move them first. Send If-Match with the ETag you read to delete only if nobody has changed the task since (412 otherwise).")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status412PreconditionFailed)]
    public async Task<IActionResult> Delete(
        int id,
        [FromHeader(Name = IfMatchHeader), Description(IfMatchDescription)] string? ifMatch,
        CancellationToken ct)
    {
        var task = await tasks.GetForUpdateAsync(id, ct: ct);
        if (task is null) return NotFound();

        if (CheckIfMatch(ifMatch, task.RowVersion, "Task") is { } stale)
            return stale;

        if (await DeleteBlockerAsync(id, ct) is { } blocked)
            return blocked;

        tasks.Remove(task);

        // A subtask or link added since the check above: the same 409 the check gives now.
        // Deleted by another request in the meantime: without If-Match that is simply a 404.
        if (await SaveAsync(() => tasks.SaveChangesAsync(ct), ifMatch, "Task",
                recheck: () => DeleteBlockerAsync(id, ct),
                onConcurrency: async () => ifMatch is null && !await tasks.ExistsAsync(id, ct) ? NotFound() : null) is { } failed)
            return failed;

        return NoContent();
    }

    // The 409 for a task that can't be deleted yet, or null when it can.
    private async Task<ActionResult?> DeleteBlockerAsync(int id, CancellationToken ct)
    {
        if (await tasks.HasSubtasksAsync(id, ct))
            return Problem(
                title: "Task has subtasks",
                detail: "Delete or move its subtasks first.",
                statusCode: StatusCodes.Status409Conflict);

        if (await tasks.HasLinkedTasksAsync(id, ct))
            return Problem(
                title: "Task is linked from other tasks",
                detail: "Other tasks link back to it. Delete those tasks, or remove their link, first.",
                statusCode: StatusCodes.Status409Conflict);

        return null;
    }

    // PUT /api/tasks/5/groups - replaces which groups the task is in; works on Done tasks too.
    [HttpPut("{id:int}/groups")]
    [EndpointSummary("Set a task's groups")]
    [EndpointDescription("Replaces the groups the task is directly in with exactly the ids you send; send an empty list to take it out of all groups. Unlike the normal update this also works on a Done task: which groups a task is filed under is how you organise it, not part of the finished work, so it stays changeable. Nothing else about the task changes, and its updatedAt time is left as it was, though its version (ETag) does move on. Returns the task. Returns 404 for an unknown task and 400 for a group that does not exist. Send If-Match with the ETag you read to change the groups only if nobody has changed the task since (412 otherwise); without it, racing another write to the same task gets 409 and nothing is saved.")]
    [ProducesResponseType<TaskResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status412PreconditionFailed)]
    public async Task<ActionResult<TaskResponse>> SetGroups(
        int id,
        SetTaskGroupsRequest request,
        [FromHeader(Name = IfMatchHeader), Description(IfMatchDescription)] string? ifMatch,
        CancellationToken ct)
    {
        var task = await tasks.GetForUpdateAsync(id, withGroups: true, ct: ct);
        if (task is null) return NotFound();

        if (CheckIfMatch(ifMatch, task.RowVersion, "Task") is { } stale)
            return stale;

        if (!await GroupsExistAsync(request.GroupIds, ct))
            return ValidationProblem(ModelState);

        task.SetGroups(request.GroupIds);
        tasks.MarkChanged(task);

        // A group deleted since the check above: the same 400 it gives now.
        if (await SaveAsync(() => tasks.SaveChangesAsync(ct), ifMatch, "Task",
                recheck: async () => await GroupsExistAsync(request.GroupIds, ct) ? null : ValidationProblem(ModelState)) is { } failed)
            return failed;

        SetETag(task.RowVersion);
        return task.ToResponse();
    }

    // POST /api/tasks/5/complete
    // A normal task becomes Done. A recurring task moves to its next occurrence and goes back
    // to ToDo, and its subtasks are reset so the checklist starts over.
    [HttpPost("{id:int}/complete")]
    [EndpointSummary("Complete a task")]
    [EndpointDescription("A normal task becomes Done. A repeating task moves to its next occurrence (its due and scheduled dates advance) and goes back to ToDo, and its subtasks are reset to ToDo, except Cancelled and Backlog ones. If a repeating task has no occurrences left (COUNT used up or UNTIL passed) it becomes Done instead. Returns the updated task. Returns 409 if the task is already Done or Cancelled, or if it still has open subtasks: every subtask must be Done or Cancelled first. Two completions of the same task can never both count: if another request changes the task (or a subtask being reset) at the same moment, this one saves nothing and gets 409, or 412 if it sent If-Match. Send If-Match with the ETag you read to complete only the occurrence you saw (412 if the task has changed since).")]
    [ProducesResponseType<TaskResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status412PreconditionFailed)]
    public async Task<ActionResult<TaskResponse>> Complete(
        int id,
        [FromHeader(Name = IfMatchHeader), Description(IfMatchDescription)] string? ifMatch,
        CancellationToken ct)
    {
        var task = await tasks.GetForUpdateAsync(id, withGroups: true, ct: ct);
        if (task is null) return NotFound();

        if (CheckIfMatch(ifMatch, task.RowVersion, "Task") is { } stale)
            return stale;

        // A parent can't be finished while its checklist isn't. Cancelled subtasks were dropped on
        // purpose, so they don't block; Backlog, ToDo and InProgress ones do.
        if (task.Status is not (StatusType.Done or StatusType.Cancelled))
        {
            var open = await tasks.GetOpenSubtaskIdsAsync(id, ct);

            if (open.Count > 0)
                return Problem(
                    title: "Task has open subtasks",
                    detail: $"Complete or cancel its subtasks first: {string.Join(", ", open)}.",
                    statusCode: StatusCodes.Status409Conflict);
        }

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

        // One save, so the task and its subtasks change together or not at all. It checks the
        // version read above, so of two requests completing the same occurrence only the first
        // counts: the other changes nothing (no second CompletionCount, no second date jump).
        if (await SaveAsync(() => tasks.SaveChangesAsync(ct), ifMatch, "Task") is { } failed)
            return failed;

        SetETag(task.RowVersion);
        return task.ToResponse();
    }

    // Checks the ParentId, LinkedTaskId and GroupIds of a create/update, adding a model error for
    // each problem. `taskId` is null for a new task. Returns true when all are fine.
    private async Task<bool> ReferencesAreValidAsync(int? taskId, TaskInput input, StatusType status, CancellationToken ct)
    {
        if (input.ParentId is { } parentId && await CheckParentAsync(taskId, parentId, status, ct) is { } parentProblem)
            ModelState.AddModelError(nameof(TaskInput.ParentId), parentProblem);

        if (input.LinkedTaskId is { } linkedId)
        {
            if (linkedId == taskId)
                ModelState.AddModelError(nameof(TaskInput.LinkedTaskId), "A task cannot be linked to itself.");
            else if (!await tasks.ExistsAsync(linkedId, ct))
                ModelState.AddModelError(nameof(TaskInput.LinkedTaskId), $"Task {linkedId} does not exist.");
        }

        await GroupsExistAsync(input.GroupIds, ct);

        return ModelState.IsValid;
    }

    // Adds a model error on GroupIds naming the groups that don't exist. Returns true when all do.
    private async Task<bool> GroupsExistAsync(IReadOnlyCollection<int>? groupIds, CancellationToken ct)
    {
        var wanted = (groupIds ?? []).Distinct().ToList();
        if (wanted.Count == 0) return true;

        var found = await tasks.GetExistingGroupIdsAsync(wanted, ct);

        var missing = wanted.Except(found).Order().ToList();
        if (missing.Count == 0) return true;

        ModelState.AddModelError(nameof(TaskInput.GroupIds),
            missing.Count == 1 ? $"Group {missing[0]} does not exist." : $"Groups {string.Join(", ", missing)} do not exist.");
        return false;
    }

    // Returns a message if `parentId` can't be the parent of `taskId` (null taskId = new task).
    private async Task<string?> CheckParentAsync(int? taskId, int parentId, StatusType status, CancellationToken ct)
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

            var row = await tasks.GetParentLinkAsync(id, ct);

            if (row is null)
                return depth == 0 ? $"Task {parentId} does not exist." : null;

            // A Done task is final, so it can't take on new open work. (A Cancelled subtask is fine.)
            if (depth == 0 && row.Status == StatusType.Done && status != StatusType.Cancelled)
                return $"Task {parentId} is Done, so it can't take new subtasks.";

            current = row.ParentId;
        }

        return null;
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
            var children = await tasks.GetChildrenForUpdateAsync(parents, ct);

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
