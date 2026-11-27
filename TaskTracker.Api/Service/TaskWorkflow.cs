using System.ComponentModel.DataAnnotations;
using TaskTracker.Api.Dtos;
using TaskTracker.Api.Http;
using TaskTracker.Api.Model;
using TaskTracker.Api.Repositories;

namespace TaskTracker.Api.Service;

/// <summary>
/// The rules for changing tasks: which parents, links and groups a task may point at, when it
/// may be edited, deleted or completed, and what completing it does to its subtasks. Each
/// operation either saves its changes and returns the task, or saves nothing and returns the
/// <see cref="ServiceProblem"/> that stopped it.
/// </summary>
public class TaskWorkflow(ITaskRepository tasks, TaskService service, TimeProvider time)
{
    // Guards the parent-loop check against bad data; real trees are nowhere near this deep.
    public const int MaxNesting = 1000;

    private const string What = "Task";

    private DateTime Now => time.GetLocalNow().DateTime;

    public async Task<ServiceResult<TaskItem>> CreateAsync(CreateTaskRequest request, CancellationToken ct = default)
    {
        if (await CheckReferencesAsync(null, request, request.Status, ct) is { } problem)
            return problem;

        var task = request.ToEntity(Now);
        tasks.Add(task);

        // A parent, linked task or group deleted since the check above: the same validation problem it gives now.
        if (await SaveGuard.SaveAsync(() => tasks.SaveChangesAsync(ct), null, What,
                recheck: () => CheckReferencesAsync(null, request, request.Status, ct)) is { } failed)
            return failed;

        return task;
    }

    /// <summary>
    /// Replaces every editable field. With <paramref name="ifMatch"/>, only if the task still has that
    /// version (see <see cref="SaveGuard"/>).
    /// </summary>
    public async Task<ServiceResult<TaskItem>> UpdateAsync(
        int id, UpdateTaskRequest request, string? ifMatch = null, CancellationToken ct = default)
    {
        var task = await tasks.GetForUpdateAsync(id, withGroups: true, ct: ct);
        if (task is null) return ServiceProblem.NotFound();

        if (!ETags.IfMatchAllows(ifMatch, task.RowVersion))
            return ServiceProblem.PreconditionFailed(What);

        if (task.Status == StatusType.Done)
            return DoneIsFinal();

        if (await CheckReferencesAsync(id, request, request.Status, ct) is { } problem)
            return problem;

        request.ApplyTo(task, Now);
        tasks.MarkChanged(task);

        if (await SaveGuard.SaveAsync(() => tasks.SaveChangesAsync(ct), ifMatch, What,
                recheck: () => CheckReferencesAsync(id, request, request.Status, ct)) is { } failed)
            return failed;

        return task;
    }

    /// <summary>
    /// A partial update (a JSON merge patch): the task's current state with the patch laid over it
    /// goes through the same checks and the same ApplyTo as <see cref="UpdateAsync"/>, so a partial
    /// update can never reach a state a full one couldn't.
    /// </summary>
    public async Task<ServiceResult<TaskItem>> PatchAsync(
        int id, TaskPatchRequest patch, string? ifMatch = null, CancellationToken ct = default)
    {
        var task = await tasks.GetForUpdateAsync(id, withGroups: true, ct: ct);
        if (task is null) return ServiceProblem.NotFound();

        if (!ETags.IfMatchAllows(ifMatch, task.RowVersion))
            return ServiceProblem.PreconditionFailed(What);

        if (task.Status == StatusType.Done)
            return DoneIsFinal();

        var merged = task.ToUpdateRequest();
        patch.ApplyTo(merged);

        if (await CheckMergedUpdateAsync(id, merged, ct) is { } problem)
            return problem;

        merged.ApplyTo(task, Now);
        tasks.MarkChanged(task);

        if (await SaveGuard.SaveAsync(() => tasks.SaveChangesAsync(ct), ifMatch, What,
                recheck: () => CheckMergedUpdateAsync(id, merged, ct)) is { } failed)
            return failed;

        return task;
    }

    /// <summary>
    /// Sets the status of the task to <paramref name="to"/> when it is currently one of
    /// <paramref name="from"/>, as an update of that one field (checked and applied like a patch of
    /// the status). Already at <paramref name="to"/> is a no-op, so retrying is safe; any other status
    /// is a conflict, as is a merged result that fails validation, since the request itself has
    /// nothing to correct. <paramref name="done"/> is the past participle for the message
    /// ("started"); <paramref name="allowed"/> says which statuses may make the move.
    /// </summary>
    public async Task<ServiceResult<TaskItem>> MoveAsync(
        int id, StatusType to, StatusType[] from, string done, string allowed, string? ifMatch = null, CancellationToken ct = default)
    {
        var task = await tasks.GetForUpdateAsync(id, withGroups: true, ct: ct);
        if (task is null) return ServiceProblem.NotFound();

        if (!ETags.IfMatchAllows(ifMatch, task.RowVersion))
            return ServiceProblem.PreconditionFailed(What);

        if (task.Status == StatusType.Done)
            return DoneIsFinal();

        if (task.Status == to)
            return task;

        if (!from.Contains(task.Status))
            return ServiceProblem.Conflict($"Task cannot be {done}", $"Task {id} is {task.Status}. {allowed}");

        var merged = task.ToUpdateRequest();
        merged.Status = to;

        async Task<ServiceProblem?> CheckAsync() =>
            await CheckMergedUpdateAsync(id, merged, ct) is { } invalid
                ? ServiceProblem.Conflict($"Task cannot be {done}", string.Join(" ", invalid.Errors.Values.SelectMany(m => m)))
                : null;

        if (await CheckAsync() is { } cannotMove)
            return cannotMove;

        merged.ApplyTo(task, Now);
        tasks.MarkChanged(task);

        // A parent or group deleted since the check above: the same conflict the check gives now.
        if (await SaveGuard.SaveAsync(() => tasks.SaveChangesAsync(ct), ifMatch, What, recheck: CheckAsync) is { } failed)
            return failed;

        return task;
    }

    /// <summary>Deletes the task. Refused while it still has subtasks or other tasks link to it.</summary>
    public async Task<ServiceResult> DeleteAsync(int id, string? ifMatch = null, CancellationToken ct = default)
    {
        var task = await tasks.GetForUpdateAsync(id, ct: ct);
        if (task is null) return ServiceProblem.NotFound();

        if (!ETags.IfMatchAllows(ifMatch, task.RowVersion))
            return ServiceProblem.PreconditionFailed(What);

        if (await DeleteBlockerAsync(id, ct) is { } blocked)
            return blocked;

        tasks.Remove(task);

        // A subtask or link added since the check above: the same conflict the check gives now.
        // Deleted by another request in the meantime: without If-Match that is simply a 404.
        if (await SaveGuard.SaveAsync(() => tasks.SaveChangesAsync(ct), ifMatch, What,
                recheck: () => DeleteBlockerAsync(id, ct),
                onConcurrency: async () => ifMatch is null && !await tasks.ExistsAsync(id, ct) ? ServiceProblem.NotFound() : null) is { } failed)
            return failed;

        return ServiceResult.Success();
    }

    // The conflict for a task that can't be deleted yet, or null when it can.
    private async Task<ServiceProblem?> DeleteBlockerAsync(int id, CancellationToken ct)
    {
        if (await tasks.HasSubtasksAsync(id, ct))
            return ServiceProblem.Conflict("Task has subtasks", "Delete or move its subtasks first.");

        if (await tasks.HasLinkedTasksAsync(id, ct))
            return ServiceProblem.Conflict(
                "Task is linked from other tasks",
                "Other tasks link back to it. Delete those tasks, or remove their link, first.");

        return null;
    }

    /// <summary>Replaces which groups the task is in. Works on Done tasks too, and leaves UpdatedAt alone.</summary>
    public async Task<ServiceResult<TaskItem>> SetGroupsAsync(
        int id, SetTaskGroupsRequest request, string? ifMatch = null, CancellationToken ct = default)
    {
        var task = await tasks.GetForUpdateAsync(id, withGroups: true, ct: ct);
        if (task is null) return ServiceProblem.NotFound();

        if (!ETags.IfMatchAllows(ifMatch, task.RowVersion))
            return ServiceProblem.PreconditionFailed(What);

        if (await CheckGroupsAsync(request.GroupIds, ct) is { } problem)
            return problem;

        task.SetGroups(request.GroupIds);
        tasks.MarkChanged(task);

        // A group deleted since the check above: the same validation problem it gives now.
        if (await SaveGuard.SaveAsync(() => tasks.SaveChangesAsync(ct), ifMatch, What,
                recheck: () => CheckGroupsAsync(request.GroupIds, ct)) is { } failed)
            return failed;

        return task;
    }

    /// <summary>Replaces the task's links. Works on Done tasks too, and leaves UpdatedAt alone.</summary>
    public async Task<ServiceResult<TaskItem>> SetLinksAsync(
        int id, SetTaskLinksRequest request, string? ifMatch = null, CancellationToken ct = default)
    {
        var task = await tasks.GetForUpdateAsync(id, withGroups: true, ct: ct);
        if (task is null) return ServiceProblem.NotFound();

        if (!ETags.IfMatchAllows(ifMatch, task.RowVersion))
            return ServiceProblem.PreconditionFailed(What);

        task.Links = request.Links.ToLinks();
        tasks.MarkChanged(task);

        if (await SaveGuard.SaveAsync(() => tasks.SaveChangesAsync(ct), ifMatch, What) is { } failed)
            return failed;

        return task;
    }

    /// <summary>
    /// A normal task becomes Done. A recurring task moves to its next occurrence and goes back
    /// to ToDo, and its subtasks are reset so the checklist starts over.
    /// </summary>
    public async Task<ServiceResult<TaskItem>> CompleteAsync(int id, string? ifMatch = null, CancellationToken ct = default)
    {
        var task = await tasks.GetForUpdateAsync(id, withGroups: true, ct: ct);
        if (task is null) return ServiceProblem.NotFound();

        if (!ETags.IfMatchAllows(ifMatch, task.RowVersion))
            return ServiceProblem.PreconditionFailed(What);

        // A parent can't be finished while its checklist isn't. Cancelled subtasks were dropped on
        // purpose, so they don't block; Backlog, ToDo and InProgress ones do.
        if (task.Status is not (StatusType.Done or StatusType.Cancelled))
        {
            var open = await tasks.GetOpenSubtaskIdsAsync(id, ct);

            if (open.Count > 0)
                return ServiceProblem.Conflict(
                    "Task has open subtasks",
                    $"Complete or cancel its subtasks first: {string.Join(", ", open)}.");
        }

        bool finished;
        try
        {
            finished = service.Complete(task, ct);
        }
        catch (InvalidOperationException ex)
        {
            // Already Done/Cancelled, or the stored recurrence can't be used. Nothing was changed.
            return ServiceProblem.Conflict("Task cannot be completed", ex.Message);
        }

        if (!finished)
            await ResetSubtasksAsync(task.Id, Now, ct);

        // One save, so the task and its subtasks change together or not at all. It checks the
        // version read above, so of two requests completing the same occurrence only the first
        // counts: the other changes nothing (no second CompletionCount, no second date jump).
        if (await SaveGuard.SaveAsync(() => tasks.SaveChangesAsync(ct), ifMatch, What) is { } failed)
            return failed;

        return task;
    }

    private static ServiceProblem DoneIsFinal() => ServiceProblem.Conflict(
        "Task is Done",
        "A Done task can't be edited or reopened. To follow up on it, create a new task with linkedTaskId set to this task's id.");

    // Runs the checks a PUT body gets on a request built by the server: the attributes and
    // IValidatableObject rules MVC would apply, then the reference checks PUT makes. Returns null
    // when the update can be applied.
    private async Task<ServiceProblem?> CheckMergedUpdateAsync(int id, UpdateTaskRequest merged, CancellationToken ct)
    {
        var results = new List<ValidationResult>();
        if (!Validator.TryValidateObject(merged, new ValidationContext(merged), results, validateAllProperties: true))
        {
            var errors = new ValidationErrors();
            foreach (var result in results)
                foreach (var member in result.MemberNames.DefaultIfEmpty(string.Empty))
                    errors.Add(member, result.ErrorMessage ?? "Invalid value.");

            return errors.ToProblem();
        }

        return await CheckReferencesAsync(id, merged, merged.Status, ct);
    }

    // Checks just the groups of a request (SetGroups). Returns null when all exist.
    private async Task<ServiceProblem?> CheckGroupsAsync(IReadOnlyCollection<int>? groupIds, CancellationToken ct)
    {
        var errors = new ValidationErrors();
        await CheckGroupsExistAsync(groupIds, errors, ct);
        return errors.IsEmpty ? null : errors.ToProblem();
    }

    // Checks the ParentId, LinkedTaskId and GroupIds of a create/update, collecting every
    // problem. `taskId` is null for a new task. Returns null when all are fine.
    private async Task<ServiceProblem?> CheckReferencesAsync(int? taskId, TaskInput input, StatusType status, CancellationToken ct)
    {
        var errors = new ValidationErrors();

        if (input.ParentId is { } parentId && await CheckParentAsync(taskId, parentId, status, ct) is { } parentProblem)
            errors.Add(nameof(TaskInput.ParentId), parentProblem);

        if (input.LinkedTaskId is { } linkedId)
        {
            if (linkedId == taskId)
                errors.Add(nameof(TaskInput.LinkedTaskId), "A task cannot be linked to itself.");
            else if (!await tasks.ExistsAsync(linkedId, ct))
                errors.Add(nameof(TaskInput.LinkedTaskId), $"Task {linkedId} does not exist.");
        }

        await CheckGroupsExistAsync(input.GroupIds, errors, ct);

        return errors.IsEmpty ? null : errors.ToProblem();
    }

    // Adds an error on GroupIds naming the groups that don't exist.
    private async Task CheckGroupsExistAsync(IReadOnlyCollection<int>? groupIds, ValidationErrors errors, CancellationToken ct)
    {
        var wanted = (groupIds ?? []).Distinct().ToList();
        if (wanted.Count == 0) return;

        var found = await tasks.GetExistingGroupIdsAsync(wanted, ct);

        var missing = wanted.Except(found).Order().ToList();
        if (missing.Count == 0) return;

        errors.Add(nameof(TaskInput.GroupIds),
            missing.Count == 1 ? $"Group {missing[0]} does not exist." : $"Groups {string.Join(", ", missing)} do not exist.");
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
