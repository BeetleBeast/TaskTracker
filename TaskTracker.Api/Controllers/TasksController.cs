using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using TaskTracker.Api.Dtos;
using TaskTracker.Api.Infrastructure;
using TaskTracker.Api.Model;
using TaskTracker.Api.Repositories;
using TaskTracker.Api.Service;

namespace TaskTracker.Api.Controllers;

// [ApiController] turns on API behaviour (automatic validation, clear error responses).
// [Route("api/[controller]")] maps this class to /api/tasks (class name minus "Controller").
// Reads go straight to the repository; every change goes through TaskWorkflow, which holds the
// rules, and this class only turns its result into an HTTP response. Every change goes in through SharedAccess, which
// decides whether the caller may make it and whose rows it is made on.
[ApiController]
[Route("api/[controller]")]
public partial class TasksController(ITaskRepository tasks, TaskWorkflow workflow, SharedAccess access, TimeProvider time) : ApiControllerBase
{
    // GET /api/tasks?status=ToDo&status=InProgress&tag=home&tag=urgent&parentId=3&topLevel=true
    //                &groupId=2&groupId=5&linkedTaskId=1&dueFrom=2026-11-01&dueTo=2026-11-30&search=plants&limit=50&offset=0
    //                &scheduledFrom=2026-11-01&scheduledTo=2026-11-07&minPriority=5&maxPriority=9&overdue=true&searchIn=Title
    //                &sort=priority&order=desc&status=Waiting&followUpTo=2026-11-30&remindFrom=2026-11-30T08:00:00&remindTo=2026-11-30T09:00:00
    //                &assignee=Sam
    // All filters are optional and combine with AND. Soonest due first, tasks without a due date last, unless sorted.
    [HttpGet]
    [EndpointSummary("List tasks")]
    [ProducesResponseType<TaskListResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [EndpointDescription("Returns one page of tasks, soonest due first, with undated tasks last, plus the total number of matching tasks so a client can work out how many pages exist. Every filter is optional; filters you fill in are combined (a task must match all of them). Leave a field empty to ignore it. Date filters (dueFrom/dueTo, scheduledFrom/scheduledTo, followUpFrom/followUpTo) are whole days, both ends included. overdue=true returns open tasks (Backlog, ToDo, InProgress, Waiting or InReview) whose due time has already passed. remindFrom and remindTo return the tasks with a reminder in that range of wall-clock times, both ends inclusive (a reminder's time is its date minus its minutesBefore; Done and Cancelled tasks never match): a notifier polls them to find what to remind now. assignee matches who the task is for, ignoring case. search looks in the title and the description unless searchIn=Title. sort and order change the ordering (the default is dueDate ascending, undated last); an unknown sort or order is a 400.")]
    public async Task<ActionResult<TaskListResponse>> GetAll(
        [FromQuery, Description("Only tasks with one of these statuses. Add the parameter once per status to allow several, e.g. status=ToDo&status=InProgress, or status=Waiting for what is blocked on someone else.")]
        StatusType[]? status,
        [FromQuery, Description("Only tasks that have this tag. Ignores upper/lower case, e.g. home. Add the parameter once per tag to require several: tag=home&tag=urgent returns tasks that have both.")]
        string[]? tag,
        [FromQuery, Description("Only tasks in this group or in any group nested inside it, e.g. groupId=1 also returns tasks that are only in a subgroup of group 1, and subtasks (at any depth) of tasks in group 1 or its subgroups, which count as being in the parent's groups. Add the parameter once per group to require several: groupId=1&groupId=2 returns tasks that match both.")]
        int[]? groupId,
        [FromQuery, Description("Only the direct subtasks of the task with this id.")]
        int? parentId,
        [FromQuery, Description("Only tasks that link back to the task with this id, e.g. the follow-ups of a task.")]
        int? linkedTaskId,
        [FromQuery, Description("Only tasks aimed at the milestone with this id (release, event day, deadline), whatever their status.")]
        int? milestoneId,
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
        [FromQuery, Description("Only tasks to chase up (followUpDate) on or after this date, written yyyy-MM-dd. Only Waiting tasks have a follow-up date, so the others are excluded.")]
        DateOnly? followUpFrom,
        [FromQuery, Description("Only tasks to chase up (followUpDate) on or before this date, written yyyy-MM-dd, e.g. today's date for the waits that are due a nudge. The whole day counts, whatever the time. Only Waiting tasks have a follow-up date, so the others are excluded.")]
        DateOnly? followUpTo,
        [FromQuery, Range(1, 10), Description("Only tasks with this priority or higher (1 to 10). Tasks with no priority are excluded.")]
        int? minPriority,
        [FromQuery, Range(1, 10), Description("Only tasks with this priority or lower (1 to 10). Tasks with no priority are excluded.")]
        int? maxPriority,
        [FromQuery, Description("true = only overdue tasks: due before right now (the time of day counts) and still open (not Done or Cancelled). false or empty = no restriction.")]
        bool? overdue,
        [FromQuery, Description("true = only tasks with at least one open blocker (a task in their blockedBy list that is neither Done nor Cancelled), whatever the task's own status; add status=... to narrow it. false = only tasks without one. Empty = no restriction.")]
        bool? blocked,
        [FromQuery, Description("Only tasks with a reminder at or after this wall-clock time (no timezone offset, e.g. 2026-11-30T08:00:00): a reminder's time is its date minus its minutesBefore. Together with remindTo this is the range a notifier polls. Done and Cancelled tasks are never reminded.")]
        DateTime? remindFrom,
        [FromQuery, Description("Only tasks with a reminder at or before this wall-clock time (no timezone offset). Inclusive, like remindFrom; either end may be left out. Done and Cancelled tasks are never reminded.")]
        DateTime? remindTo,
        [FromQuery, Description("Only tasks whose assignee is this text, ignoring case, e.g. Sam (an exact match, not a search). Blank or empty is no restriction, like every other filter.")]
        string? assignee,
        [FromQuery, Description("Only tasks whose title or description contains this text, e.g. plants. Use searchIn to look in the title only.")]
        string? search,
        [FromQuery, Description("Where search looks: TitleAndDescription (default) or Title. Has no effect without search.")]
        SearchScope searchIn = SearchScope.TitleAndDescription,
        [FromQuery, Description("What to sort by: DueDate (default), ScheduledDate, Priority, CreatedAt, UpdatedAt, Title or Rank (not case sensitive). Tasks without a due date, scheduled date or priority always come last. Rank is the manual order among siblings (see POST /api/tasks/{id}/move): use it with parentId=<id> for a task's subtasks or topLevel=true for the top-level tasks; without either it sorts by rank across all the lists. Ties are ordered by id.")]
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
        // Reminder times are wall-clock values like the task's dates. The query-string binder turns "Z" or "+01:00"
        // into the server's local time, which would quietly move the window, so a time with an offset is refused.
        foreach (var (name, value) in new[] { (nameof(remindFrom), remindFrom), (nameof(remindTo), remindTo) })
            if (value is { Kind: not DateTimeKind.Unspecified })
                ModelState.AddModelError(name, $"Send {name} as a wall-clock time without an offset or Z, e.g. 2026-11-30T08:00:00, like the task's own dates.");
        if (!ModelState.IsValid)
            return ValidationProblem(ModelState);

        var filter = new TaskFilter(status, tag, groupId, parentId, linkedTaskId, topLevel == true, dueFrom, dueTo, search, limit, offset,
            ScheduledFrom: scheduledFrom, ScheduledTo: scheduledTo, MinPriority: minPriority, MaxPriority: maxPriority,
            OverdueAt: overdue == true ? Now : null, SearchIn: searchIn,
            Sort: sort, Order: order, FollowUpFrom: followUpFrom, FollowUpTo: followUpTo, MilestoneId: milestoneId, Blocked: blocked,
            RemindFrom: TaskMappings.AsFloating(remindFrom), RemindTo: TaskMappings.AsFloating(remindTo), Assignee: assignee);
        var page = await tasks.ListAsync(filter, ct);

        // What the page's tasks are blocked by and block, for all of them in a fixed number of queries.
        var dependencies = await tasks.GetDependencyViewsAsync(page.Items.Select(t => t.Id).ToList(), ct);

        return new TaskListResponse(page.Items.Select(t => t.ToResponse(dependencies.GetValueOrDefault(t.Id))).ToList(), page.Total);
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
        return task.ToResponse(await DependenciesOf(task.Id, ct));
    }

    // POST /api/tasks
    [HttpPost]
    [EndpointSummary("Create a task")]
    [EndpointDescription("Creates a task and returns it, with its new id, in the response body, its URL in the Location header and its version in the ETag header. Only title is required. status can be any status: ToDo (the default), Backlog, InProgress (a 400 while a task in blockedBy is open, as starting it would be refused), Waiting (with waitingOn and followUpDate), InReview, Cancelled or Done. Done records finished work: completionCount is 1, completedAt is the one you send or stays empty (it is never set to now), the completion log gets an entry only when completedAt is given, and the task is locked like any Done task; a repeating task can't be created as Done (400). createdAt may be sent for older work (not in the future, not after completedAt); left out it is now, or completedAt for a Done task that has one. To make a repeating task, fill in recurrence together with dueDate or scheduledDate. To make a subtask, set parentId. To follow up on an earlier task (e.g. one marked Done that led to more work), set linkedTaskId to its id. To file it under projects or areas, set groupIds to the ids of existing groups. To aim it at a release, event day or deadline, set milestoneId to the id of an existing milestone. To make it wait for other tasks, set blockedBy to their ids: it can't be started or completed while any of them is open. To be reminded before its dates, set reminders (up to 5 of { minutesBefore, of }). To measure it, set progress with progressTarget and progressUnit. To record who it is for or who did it, set assignee. To make a retry safe, send an Idempotency-Key header: a second request with the same key returns the first task (200) and creates nothing.")]
    [ProducesResponseType<TaskResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<TaskResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<TaskResponse>> Create(
        CreateTaskRequest request,
        [FromHeader(Name = IdempotencyKeyHeader), Description(IdempotencyKeyDescription)] string? idempotencyKey,
        CancellationToken ct)
    {
        var target = await access.OfNewTaskAsync(request.ParentId, request.GroupIds, ct);
        var adapted = await access.AdaptAsync(target, taskId: null, request, ct);
        if (adapted.Problem is { } refused) return this.ToActionResult(refused);
        var (refs, filings) = adapted.Value!;
        if (idempotencyKey is null)
        {
            var result = await access.WithFilingsAsync(filings, task => task.Id,
                () => access.RunAsync(target, Need.Edit, refs, () => workflow.CreateAsync(request, ct), ct), ct);
            if (result.Problem is { } problem) return this.ToActionResult(problem);
            return await Created(result.Value!, ct);
        }

        if (!Guid.TryParse(idempotencyKey, out var key))
        {
            ModelState.AddModelError(IdempotencyKeyHeader, "Send Idempotency-Key as a UUID, e.g. 3f2b8c1e-4d5a-4b7c-9e0f-1a2b3c4d5e6f.");
            return ValidationProblem(ModelState);
        }

        var once = await access.WithFilingsAsync(filings, made => made.Task.Id,
            () => access.RunAsync(target, Need.Edit, refs, () => workflow.CreateOnceAsync(request, key, ct), ct), ct);
        if (once.Problem is { } failed) return this.ToActionResult(failed);

        var (task, created) = once.Value;
        if (created) return await Created(task, ct);

        // The key was used before: the task that request made, as reading it would return it.
        SetETag(task.RowVersion);
        return Ok(task.ToResponse(await DependenciesOf(task.Id, ct)));
    }

    private const string IdempotencyKeyHeader = "Idempotency-Key";
    private const string IdempotencyKeyDescription =
        "Optional, a UUID the client makes for this new task. Sending the same key again creates nothing and returns the task the first request made (200), so a client that can't tell whether its request arrived can safely retry.";

    private async Task<ActionResult<TaskResponse>> Created(TaskItem task, CancellationToken ct)
    {
        SetETag(task.RowVersion);
        return CreatedAtAction(nameof(GetById), new { id = task.Id }, task.ToResponse(await DependenciesOf(task.Id, ct)));
    }

    // PUT /api/tasks/5 - replaces every editable field; to complete a task use /complete instead.
    [HttpPut("{id:int}")]
    [EndpointSummary("Update a task")]
    [EndpointDescription("Replaces every editable field with what you send, so include all the fields you want to keep: anything left out is cleared. Status is required. You can't set Done here; use the complete endpoint. Id, completion count and the created/completed times can't be changed. A task that is Done is locked until it is reopened (POST /api/tasks/{id}/reopen): updating it is a 409. (Which groups it is in, its links, its milestone, its blockers, its assignee and its created and completed times are the exception: change those with PUT /api/tasks/{id}/groups, PUT /api/tasks/{id}/links, PUT /api/tasks/{id}/milestone, PUT /api/tasks/{id}/blocked-by, PUT /api/tasks/{id}/assignee and PUT /api/tasks/{id}/history.) Like the other fields, groupIds replaces the task's groups, so leaving it out takes the task out of all of them, and blockedBy does the same with the tasks that block it. Setting the status to InProgress is a 409 while a blocker is open, as the start endpoint is. Send If-Match with the ETag you read to update only if nobody has changed the task since (412 otherwise); without it, an update that races another write to the same task gets 409 and nothing is saved. The new ETag comes back in the response header.")]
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
        var result = await access.ChangeTaskAsync(id, target => access.AdaptAsync(target, id, request, ct),
            () => workflow.UpdateAsync(id, request, ifMatch, ct), ct);
        return await RespondAsync(result, ct);
    }

    // POST /api/tasks/import   { "createMissing": false, "tasks": [ { "title": "...", "subtasks": [ ... ] } ] }
    // Creates a whole tree of tasks, or none of them.
    [HttpPost("import")]
    [EndpointSummary("Import tasks, all or nothing")]
    [EndpointDescription("Creates every task in tasks, with their subtasks at every level, in one save: either all of them are created or none is. Each task takes the fields of a create (title, description, status, priority, tags, links, assignee, reminders, progress, progressTarget, progressUnit, dueDate, scheduledDate, recurrence, repeatFrom, waitingOn and followUpDate for a Waiting task, createdAt, and completedAt for a Done one) and is checked exactly as POST /api/tasks checks it; in place of ids it names its groups (groups: [\"home\", \"coding/TaskTracker\"]) and its milestone (milestone: \"v0.29.1\" or \"TaskTracker/v0.29.1\"), carries notes ([{ body, kind, createdAt }], kept in order), nests its subtasks (kept in order) and may have a key that other tasks of the import list in their blockedBy. A plain group or milestone name must match exactly one, ignoring case (a plain group name also matches the groups this import creates along a path); a path is followed from the top level down; a name that holds a \"/\" can't be named. With createMissing: true, missing groups are created (top-level, or along their path) and missing milestones are created as Planned (without a group, or in the group of their path). Between 1 and 1000 tasks in all. The top-level tasks go last in the top-level list, in order. Returns 201 with { items, keys, tasksCreated, groupsCreated, milestonesCreated }: items are the created tasks, the top-level ones first, then the subtasks of each in turn, depth first; keys gives the id of each key. Any problem with any task is a 400 that lists every problem by its path in the body, e.g. tasks[2].subtasks[0].title, and nothing is saved. There is no If-Match: nothing that exists is changed.")]
    [ProducesResponseType<ImportResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ImportResponse>> Import(ImportRequest request, CancellationToken ct)
    {
        // An import always goes into your own list: it names its groups, and only your own are looked through.
        var result = await access.RunAsync(access.Own(), Need.Edit, [], () => workflow.ImportAsync(request, ct), ct);
        if (result.Problem is { } problem) return this.ToActionResult(problem);

        var outcome = result.Value!;
        var body = new ImportResponse(
            await ToResponsesAsync(outcome.Tasks, ct),
            outcome.Keys.ToDictionary(k => k.Key, k => k.Value.Id),
            outcome.Tasks.Count,
            outcome.GroupsCreated,
            outcome.MilestonesCreated);
        return StatusCode(StatusCodes.Status201Created, body);
    }

    // POST /api/tasks/5/copy   { "title": "...", "parentId": 3, "milestoneId": 4, "anchorDate": "2026-12-01T00:00:00", "groupIds": [1], "includeSubtasks": true }
    // Copies a task and its subtasks (a template) as new tasks, with the dates moved to a new anchor.
    [HttpPost("{id:int}/copy")]
    [EndpointSummary("Copy a task tree (a template)")]
    [EndpointDescription("Copies the task and, by default, its whole tree of subtasks as new tasks, in one save: all of them or none. Any ordinary task tree is a template (an event checklist, a release checklist reused for every release); keep them in a group named e.g. Templates. Every field of the body is optional, and the body can be left out. Without parentId the copy goes last in the top-level list; with it, last under that parent, which must be a valid parent for an open task (a 400 otherwise, e.g. a Done task). title replaces the title of the copy of the task itself; groupIds replaces the groups it is directly in. Dates: the template's anchor is the milestone targetDate of the task, or else its dueDate, or else its scheduledDate. The new anchor is anchorDate, or else the targetDate of milestoneId. Every dueDate and scheduledDate in the copy is moved by the difference, so the gaps between them are kept (2 weeks before the release stays 2 weeks before the release). The UNTIL of a recurrence rule moves by the same amount, in its own format (a date-only UNTIL moves to the day the end of its day lands on); COUNT is left alone. A move that takes a date or an UNTIL out of range is a 400 on AnchorDate. With no new anchor the dates are copied as they are. A new anchor for a template with dates but no anchor, and a milestone without a targetDate used as the anchor, are a 400. Copied per task: title, description, priority, tags, links, assignee, reminders, progressTarget and progressUnit (progress starts again at 0, or stays empty without a target or unit), the groups it is directly in, recurrence and repeatFrom, the order among its siblings, the dates, and its blockedBy (links between copied tasks point at the copies; links to tasks below the root that are not copied, such as a dropped Cancelled step or the subtasks when includeSubtasks is false, are left out, or the copy would be blocked by the template for good; links to other tasks are kept). Status: Backlog stays Backlog, everything else becomes ToDo (Done, InProgress, Waiting and InReview too), with no wait. A Cancelled subtask is a dropped step and is not copied, with its subtasks; the task itself is copied whatever its status. milestoneId, when given, is set on every copy (it must exist: a Reached one is allowed); otherwise each copy keeps the milestone of its template task. Not copied: notes, the completion log, completionCount, createdAt and completedAt (the copies are created now), linkedTaskId. At most 1000 tasks (a 400 otherwise); includeSubtasks: false copies the task alone. Returns 201 with the root's Location and ETag headers and { root, items, tasksCopied }: items are all the copies, the root first, then its subtasks depth first. The template is only read: if it changes while the copy is made, the copy is what was read. There is no If-Match. 404 for an unknown task.")]
    [ProducesResponseType<CopyTaskResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CopyTaskResponse>> Copy(
        int id,
        [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] CopyTaskRequest? request,
        CancellationToken ct)
    {
        var copy = request ?? new CopyTaskRequest();
        if (await access.OfTaskAsync(id, ct) is not { } target) return NotFound();
        // Checked before a place is filled in for the copy: these are the ids the caller sent.
        var refs = SharedAccess.Refs(parent: copy.ParentId, milestone: copy.MilestoneId, groups: copy.GroupIds);
        if (await access.KeepCopyInProjectAsync(target, id, copy, ct) is { } outside) return this.ToActionResult(outside);
        var result = await access.RunAsync(target, Need.Edit, refs, () => workflow.CopyAsync(id, copy, ct), ct);
        if (result.Problem is { } problem) return this.ToActionResult(problem);

        var copies = result.Value!;
        var items = await ToResponsesAsync(copies, ct);
        SetETag(copies[0].RowVersion);
        return CreatedAtAction(nameof(GetById), new { id = copies[0].Id }, new CopyTaskResponse(items[0], items, items.Count));
    }

    // DELETE /api/tasks/5 - refuses while the task still has subtasks or other tasks link to it.
    [HttpDelete("{id:int}")]
    [EndpointSummary("Delete a task")]
    [EndpointDescription("Permanently deletes the task. Refused with 409 while it still has subtasks or while other tasks link to it (linkedTaskId): delete or move them first. Being a blocker does not stop a delete: the tasks it blocked are simply no longer blocked by it, and its own blockedBy list goes with it. Send If-Match with the ETag you read to delete only if nobody has changed the task since (412 otherwise).")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status412PreconditionFailed)]
    public async Task<IActionResult> Delete(
        int id,
        [FromHeader(Name = IfMatchHeader), Description(IfMatchDescription)] string? ifMatch,
        CancellationToken ct)
    {
        if (await access.OfTaskAsync(id, ct) is not { } target) return NotFound();
        var result = await access.RunAsync(target, Need.Manage, () => workflow.DeleteAsync(id, ifMatch, ct), ct);
        return this.ToActionResult(result);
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
        var result = await access.ChangeTaskAsync(id, target => access.AdaptAsync(target, id, request, ct),
            () => workflow.SetGroupsAsync(id, request, ifMatch, ct), ct);
        return await RespondAsync(result, ct);
    }

    // PUT /api/tasks/5/links - replaces the task's links; works on Done tasks too.
    [HttpPut("{id:int}/links")]
    [EndpointSummary("Set a task's links")]
    [EndpointDescription("Replaces the task's links with exactly the list you send; send an empty list to remove them all. Unlike the normal update this also works on a Done task: links are reference material, not part of the finished work, so they stay changeable. Nothing else about the task changes, and its updatedAt time is left as it was, though its version (ETag) does move on. Returns the task. Returns 404 for an unknown task and 400 for an invalid link (at most 20; url required, absolute http/https). Send If-Match with the ETag you read to change the links only if nobody has changed the task since (412 otherwise); without it, racing another write to the same task gets 409 and nothing is saved.")]
    [ProducesResponseType<TaskResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status412PreconditionFailed)]
    public async Task<ActionResult<TaskResponse>> SetLinks(
        int id,
        SetTaskLinksRequest request,
        [FromHeader(Name = IfMatchHeader), Description(IfMatchDescription)] string? ifMatch,
        CancellationToken ct)
    {
        var result = await OnTaskAsync(id, () => workflow.SetLinksAsync(id, request, ifMatch, ct), ct);
        return await RespondAsync(result, ct);
    }

    // PUT /api/tasks/5/milestone - sets the milestone the task is aimed at; works on Done tasks too.
    [HttpPut("{id:int}/milestone")]
    [EndpointSummary("Set a task's milestone")]
    [EndpointDescription("Aims the task at the milestone with the id you send (a release, an event day, a deadline), or takes it off its milestone when you send null: { \"milestoneId\": 3 }. A Reached milestone is allowed, for history and imports. Unlike the normal update this also works on a Done task: which milestone a task counts towards is how you organise it, not part of the finished work, so it stays changeable. Nothing else about the task changes, and its updatedAt time is left as it was, though its version (ETag) does move on. Returns the task. Returns 404 for an unknown task and 400 for a milestone that does not exist. Send If-Match with the ETag you read to change the milestone only if nobody has changed the task since (412 otherwise); without it, racing another write to the same task gets 409 and nothing is saved.")]
    [ProducesResponseType<TaskResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status412PreconditionFailed)]
    public async Task<ActionResult<TaskResponse>> SetMilestone(
        int id,
        SetTaskMilestoneRequest request,
        [FromHeader(Name = IfMatchHeader), Description(IfMatchDescription)] string? ifMatch,
        CancellationToken ct)
    {
        var result = await access.ChangeTaskAsync(id, target => access.AdaptAsync(target, id, request, ct),
            () => workflow.SetMilestoneAsync(id, request, ifMatch, ct), ct);
        return await RespondAsync(result, ct);
    }

    // PUT /api/tasks/5/assignee   { "assignee": "Sam" }   (or null to clear it)
    // Sets who the task is for or who did it; works on Done tasks too, like the milestone.
    [HttpPut("{id:int}/assignee")]
    [EndpointSummary("Set a task's assignee")]
    [EndpointDescription("Sets who the task is for, or who did it, e.g. { \"assignee\": \"Sam\" }; send null (or blank text) to clear it. Free text of up to 100 characters, trimmed; there are no accounts, so it grants nothing. Unlike the normal update this also works on a Done task: who did a task is often only known after it was finished, so it stays changeable. Nothing else about the task changes, and its updatedAt time is left as it was, though its version (ETag) does move on. Returns the task. Returns 404 for an unknown task and 400 for text longer than 100 characters after trimming. Send If-Match with the ETag you read to change it only if nobody has changed the task since (412 otherwise); without it, racing another write to the same task gets 409 and nothing is saved.")]
    [ProducesResponseType<TaskResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status412PreconditionFailed)]
    public async Task<ActionResult<TaskResponse>> SetAssignee(
        int id,
        SetTaskAssigneeRequest request,
        [FromHeader(Name = IfMatchHeader), Description(IfMatchDescription)] string? ifMatch,
        CancellationToken ct)
    {
        var result = await OnTaskAsync(id, () => workflow.SetAssigneeAsync(id, request, ifMatch, ct), ct);
        return await RespondAsync(result, ct);
    }

    // PUT /api/tasks/5/history   { "createdAt": "2025-03-01T09:00:00", "completedAt": null }
    // Corrects when the task was created and last completed; works on Done tasks too.
    [HttpPut("{id:int}/history")]
    [EndpointSummary("Correct a task's created and completed times")]
    [EndpointDescription("Changes when the task was created (createdAt) and when it was last completed (completedAt), e.g. for work recorded after the fact. It works like a merge patch of those two fields: a field left out keeps its value, null clears completedAt (createdAt can't be cleared), a value replaces it. completedAt can only be given a value on a task that has been completed (completionCount above 0, or Done). Both are wall-clock times; neither may be in the future (up to 14 hours past the server's clock is allowed, as they carry no time zone), and createdAt must not be after completedAt. Unlike the normal update this also works on a Done task: it corrects the record, not the finished work. Nothing else about the task changes, and its updatedAt time is left as it was, though its version (ETag) does move on. The completion log is history and is not changed: no entry is added, moved or removed. A new createdAt can't be later than the earliest entry of the completion log either. Returns the task. Returns 404 for an unknown task and 400 for a date that breaks these rules. Send If-Match with the ETag you read to change it only if nobody has changed the task since (412 otherwise); without it, racing another write to the same task gets 409 and nothing is saved.")]
    [ProducesResponseType<TaskResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status412PreconditionFailed)]
    public async Task<ActionResult<TaskResponse>> SetHistory(
        int id,
        HistoryRequest request,
        [FromHeader(Name = IfMatchHeader), Description(IfMatchDescription)] string? ifMatch,
        CancellationToken ct)
    {
        var result = await OnTaskAsync(id, () => workflow.SetHistoryAsync(id, request, ifMatch, ct), ct);
        return await RespondAsync(result, ct);
    }

    // PUT /api/tasks/5/blocked-by - replaces the tasks that block this one; works on Done tasks too.
    [HttpPut("{id:int}/blocked-by")]
    [EndpointSummary("Set what blocks a task")]
    [EndpointDescription("Replaces the list of tasks that block this one with exactly the ids you send; send an empty list to remove them all: { \"blockedBy\": [2, 3] }. While any of them is open (neither Done nor Cancelled) the task can't be started or completed (409), and blocked is true. Any task may be a blocker, a sibling, an unrelated task or a Done one. Unlike the normal update this also works on a Done task: what a task waited on is how you organise it, not part of the finished work, so it stays changeable. Nothing else about the task changes, and its updatedAt time is left as it was, though its version (ETag) does move on. Returns the task. Returns 404 for an unknown task and 400 (on BlockedBy) for more than 20 ids, a task that doesn't exist, the task itself, or a blocker that would make a loop (directly or through a chain of other tasks). Send If-Match with the ETag you read to change the list only if nobody has changed the task since (412 otherwise); without it, racing another write to the same task gets 409 and nothing is saved.")]
    [ProducesResponseType<TaskResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status412PreconditionFailed)]
    public async Task<ActionResult<TaskResponse>> SetBlockedBy(
        int id,
        SetTaskBlockedByRequest request,
        [FromHeader(Name = IfMatchHeader), Description(IfMatchDescription)] string? ifMatch,
        CancellationToken ct)
    {
        var result = await access.ChangeTaskAsync(id, target => access.AdaptAsync(target, id, request, ct),
            () => workflow.SetBlockedByAsync(id, request, ifMatch, ct), ct);
        return await RespondAsync(result, ct);
    }

    // POST /api/tasks/5/move   { "before": 7 } | { "after": 7 } | { "position": "first" | "last" } | {}
    // Places the task among its siblings; works on Done tasks too.
    [HttpPost("{id:int}/move")]
    [EndpointSummary("Move a task among its siblings")]
    [EndpointDescription("Puts the task in a new place in the manual order of its siblings (the tasks with the same parentId; all top-level tasks are one list). Send exactly one of before (the id of the sibling to go directly before), after (the id of the sibling to go directly after) or position (first or last); an empty body, or {}, means last. You never work out ranks: the server does, and renumbers the sibling list when there is no room left between two neighbours. The task it is placed against must be a sibling, not the task itself (400 otherwise). Already in that place: 200 and nothing changes. Unlike the normal update this also works on a Done or Cancelled task: where a task is listed is how you organise it, not part of the finished work. Nothing else about the task changes, and its updatedAt time is left as it was, though its version (ETag) does move on. Returns the task, with its new rank. Returns 404 for an unknown task. Send If-Match with the ETag you read to move only if nobody has changed the task since (412 otherwise); without it, racing another write to the same task gets 409 and nothing is saved. A move that has to renumber the list writes every task in it, so their versions move on too. List a sibling list in order with GET /api/tasks?parentId=...&sort=Rank (or topLevel=true).")]
    [ProducesResponseType<TaskResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status412PreconditionFailed)]
    public async Task<ActionResult<TaskResponse>> Move(
        int id,
        [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] MoveTaskRequest? request,
        [FromHeader(Name = IfMatchHeader), Description(IfMatchDescription)] string? ifMatch,
        CancellationToken ct)
    {
        var refs = new List<Ref>();
        if (request?.Before is { } before) refs.Add(new(nameof(MoveTaskRequest.Before), RefKind.Task, before));
        if (request?.After is { } after) refs.Add(new(nameof(MoveTaskRequest.After), RefKind.Task, after));
        var result = await OnTaskAsync(id, () => workflow.MoveInListAsync(id, request ?? new MoveTaskRequest(), ifMatch, ct), ct, refs);
        return await RespondAsync(result, ct);
    }

    // POST /api/tasks/5/complete   (optional body: { "note": "..." })
    // A normal task becomes Done. A recurring task moves to its next occurrence and goes back
    // to ToDo, and its subtasks are reset so the checklist starts over.
    [HttpPost("{id:int}/complete")]
    [EndpointSummary("Complete a task")]
    [EndpointDescription("Works from any open status (Backlog, ToDo, InProgress, Waiting or InReview); a Waiting task's waitingOn and followUpDate are cleared. A normal task becomes Done. A repeating task moves to its next occurrence (its due and scheduled dates advance) and goes back to ToDo, its progress starts again at 0 when it has a progressTarget, and its subtasks are reset to ToDo, except Cancelled and Backlog ones. If a repeating task has no occurrences left (COUNT used up or UNTIL passed) it becomes Done instead. Every completion adds an entry to the task's completion log (GET /api/tasks/{id}/completions) with the occurrence's dates and the optional note from the body, { \"note\": \"...\" } (up to 4000 characters); the body can also be left out entirely. Returns the updated task. Returns 409 if the task is already Done or Cancelled, if it is blocked (a task in its blockedBy list is open: title \"Task is blocked\", the detail lists them), or if it still has open subtasks: every subtask must be Done or Cancelled first. Two completions of the same task can never both count: if another request changes the task (or a subtask being reset) at the same moment, this one saves nothing and gets 409, or 412 if it sent If-Match. Send If-Match with the ETag you read to complete only the occurrence you saw (412 if the task has changed since). A task that is a milestone's finish task reaches that milestone when it becomes Done (reopening it takes that back); while the milestone has other open tasks that is a 409 titled \"Milestone has open tasks\" naming them, unless the body has moveOpenTasksTo, the id of an open milestone they move to first (each gets a Log note), all in the same save.")]
    [ProducesResponseType<TaskResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status412PreconditionFailed)]
    public async Task<ActionResult<TaskResponse>> Complete(
        int id,
        [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] CompletionRequest? request,
        [FromHeader(Name = IfMatchHeader), Description(IfMatchDescription)] string? ifMatch,
        CancellationToken ct)
    {
        var refs = request?.MoveOpenTasksTo is { } moveTo
            ? new List<Ref> { new(nameof(CompletionRequest.MoveOpenTasksTo), RefKind.Milestone, moveTo) }
            : [];
        if (await access.OfTaskAsync(id, ct) is { } target
            && await access.KeepOpenTasksInProjectAsync(target, request?.MoveOpenTasksTo, id, null, ct) is { } outside)
            return this.ToActionResult(outside);
        var result = await OnTaskAsync(id, () => workflow.CompleteAsync(id, ifMatch, request?.Note, request?.MoveOpenTasksTo, ct), ct, refs);
        return await RespondAsync(result, ct);
    }

    // POST /api/tasks/bulk/complete   { "ids": [4, 5, 6], "note": "..." }
    // Completes every task in the list, or none of them.
    [HttpPost("bulk/complete")]
    [EndpointSummary("Complete several tasks, all or nothing")]
    [EndpointDescription("Completes every task in ids (1 to 100; duplicates are merged), each exactly as POST /api/tasks/{id}/complete would complete it, all in one save: either every task is completed or none is. The optional note (up to 4000 characters) goes on the completion-log entry of every task. A task's open subtasks and open blockers that are in the same list don't stop it: the list is worked through children before parents and blockers before the tasks they block, so a parent can be completed together with its whole checklist, and a blocker together with what it blocks. Only a task that becomes Done counts: a repeating subtask or blocker in the list moves on and is open again, so it still holds back its parent and what it blocks. A repeating task moves to its next occurrence and resets its subtasks after everything in the list has been completed, so a subtask completed in the same call goes back to ToDo (its completion-log entry stays). Returns { \"items\": [...] }: the tasks as they are now, in the order the ids were sent. Returns 400 if ids is missing, empty, longer than 100 or names a task that does not exist (all such ids are listed together, e.g. \"Tasks 9, 12 do not exist.\"), or the note is too long. Returns 409 titled \"Some tasks cannot be completed\" and saves nothing if any task is already Done or Cancelled, is blocked by an open task outside the list, still has open subtasks outside the list, or is in a loop of tasks in the list that wait for each other; the detail and the refused field (keyed by task id) list every such task and why. There is no If-Match: every task is saved against the version it was read with, so if another request changes any of them in the meantime nothing is saved and you get 409 (\"Task was changed by another request\"); fetch them again and retry.")]
    [ProducesResponseType<BulkTasksResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<BulkTasksResponse>> BulkComplete(BulkCompleteRequest request, CancellationToken ct)
    {
        var result = await access.RunPerOwnerAsync(request.Ids!, nameof(BulkCompleteRequest.Ids),
            ids => workflow.CompleteManyAsync(ids, request.Note, ct), ct);
        return await RespondManyAsync(result, ct);
    }

    // POST /api/tasks/5/skip   (optional body: { "note": "..." })
    // A recurring task moves on to its next occurrence without counting this one as done.
    [HttpPost("{id:int}/skip")]
    [EndpointSummary("Skip an occurrence of a repeating task")]
    [EndpointDescription("Moves a repeating task, in any open status, on to its next occurrence exactly as complete does (its dates advance, it goes back to ToDo, its subtasks are reset), but without counting it: completionCount and completedAt stay as they are. The completion log gets an entry marked skipped, with the occurrence's dates and the optional note from the body, { \"note\": \"...\" } (up to 4000 characters); the body can also be left out entirely. Open subtasks and open blockers don't block a skip (skipping isn't doing the work). A skip uses up an occurrence of a COUNT rule as a completion does; if it was the last occurrence (COUNT used up or UNTIL passed) the task becomes Done, as complete would make it, and then open subtasks do block it (409), because a Done task can't have open work. Returns the updated task. Returns 409 for a one-off task (it has no occurrences to skip: complete or cancel it), and for one that is Done or Cancelled. Send If-Match with the ETag you read to skip only the occurrence you saw (412 if the task has changed since); without it, a skip that races another write to the same task gets 409 and nothing is saved.")]
    [ProducesResponseType<TaskResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status412PreconditionFailed)]
    public async Task<ActionResult<TaskResponse>> Skip(
        int id,
        [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] CompletionRequest? request,
        [FromHeader(Name = IfMatchHeader), Description(IfMatchDescription)] string? ifMatch,
        CancellationToken ct)
    {
        var result = await OnTaskAsync(id, () => workflow.SkipAsync(id, ifMatch, request?.Note, ct), ct);
        return await RespondAsync(result, ct);
    }

    // GET /api/tasks/5/completions?limit=100&offset=0
    [HttpGet("{id:int}/completions")]
    [EndpointSummary("List a task's completion log")]
    [EndpointDescription("Returns one page of the task's completion log, newest first, plus the total number of entries. Every complete and skip adds one entry, with when it happened, whether it was a skip, the optional note, and the task's dueDate and scheduledDate at that moment (for a repeating task, the occurrence it was for). Reopening a Done task keeps its entries. A task completed before the log existed may have a completionCount but no entries, so don't work one out from the other. Returns 404 for an unknown task.")]
    [ProducesResponseType<CompletionListResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CompletionListResponse>> GetCompletions(
        int id,
        [FromQuery, Range(1, 500), Description("How many entries to return at most (1 to 500). Default 100.")]
        int limit = 100,
        [FromQuery, Range(0, int.MaxValue), Description("How many entries to skip before returning results. Use with limit to page through a long log. Default 0.")]
        int offset = 0,
        CancellationToken ct = default)
    {
        if (!await tasks.ExistsAsync(id, ct)) return NotFound();

        var page = await tasks.ListCompletionsAsync(id, limit, offset, ct);
        return new CompletionListResponse(page.Items.Select(c => c.ToResponse()).ToList(), page.Total);
    }

    private DateTime Now => time.GetLocalNow().DateTime;

    // A change to one task that any member of its project may make.
    private Task<ServiceResult<TaskItem>> OnTaskAsync(
        int id, Func<Task<ServiceResult<TaskItem>>> work, CancellationToken ct, IReadOnlyList<Ref>? refs = null) =>
        access.OnTaskAsync(id, Need.Edit, refs ?? [], work, ct);

    // The task as a response, with its version in the ETag header, or the problem as an HTTP answer.
    private async Task<ActionResult<TaskResponse>> RespondAsync(ServiceResult<TaskItem> result, CancellationToken ct)
    {
        if (result.Problem is { } problem) return this.ToActionResult(problem);

        var task = result.Value!;
        SetETag(task.RowVersion);
        return task.ToResponse(await DependenciesOf(task.Id, ct));
    }

    // The tasks of a bulk change as responses, in the order the workflow returned them, or the problem as an HTTP answer.
    private async Task<ActionResult<BulkTasksResponse>> RespondManyAsync(ServiceResult<IReadOnlyList<TaskItem>> result, CancellationToken ct)
    {
        if (result.Problem is { } problem) return this.ToActionResult(problem);

        return new BulkTasksResponse(await ToResponsesAsync(result.Value!, ct));
    }

    // Tasks as responses, in the order given. What they are blocked by and block is read for all of them together, so it
    // costs the same for one task or a thousand.
    private async Task<List<TaskResponse>> ToResponsesAsync(IReadOnlyCollection<TaskItem> items, CancellationToken ct)
    {
        var dependencies = await tasks.GetDependencyViewsAsync(items.Select(t => t.Id).ToList(), ct);
        return items.Select(t => t.ToResponse(dependencies.GetValueOrDefault(t.Id))).ToList();
    }

    // What one task is blocked by and blocks, read after any change, so blocked reflects the blockers as they are now.
    private async Task<TaskDependencyView> DependenciesOf(int id, CancellationToken ct) =>
        (await tasks.GetDependencyViewsAsync([id], ct)).GetValueOrDefault(id) ?? TaskDependencyView.None;
}
