using TaskTracker.Api.Dtos;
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

    private DateTime Now => time.GetLocalNow().DateTime;

    public async Task<ServiceResult<TaskItem>> CreateAsync(CreateTaskRequest request, CancellationToken ct = default)
    {
        if (await CheckReferencesAsync(null, request, request.Status, ct) is { } problem)
            return problem;

        var task = request.ToEntity(Now);
        tasks.Add(task);
        await tasks.SaveChangesAsync(ct);

        return task;
    }

    public async Task<ServiceResult<TaskItem>> UpdateAsync(int id, UpdateTaskRequest request, CancellationToken ct = default)
    {
        var task = await tasks.GetForUpdateAsync(id, withGroups: true, ct: ct);
        if (task is null) return ServiceProblem.NotFound();

        if (task.Status == StatusType.Done)
            return ServiceProblem.Conflict(
                "Task is Done",
                "A Done task can't be edited or reopened. To follow up on it, create a new task with linkedTaskId set to this task's id.");

        if (await CheckReferencesAsync(id, request, request.Status, ct) is { } problem)
            return problem;

        request.ApplyTo(task, Now);
        await tasks.SaveChangesAsync(ct);

        return task;
    }

    /// <summary>Deletes the task. Refused while it still has subtasks or other tasks link to it.</summary>
    public async Task<ServiceResult> DeleteAsync(int id, CancellationToken ct = default)
    {
        var task = await tasks.GetForUpdateAsync(id, ct: ct);
        if (task is null) return ServiceProblem.NotFound();

        if (await tasks.HasSubtasksAsync(id, ct))
            return ServiceProblem.Conflict("Task has subtasks", "Delete or move its subtasks first.");

        if (await tasks.HasLinkedTasksAsync(id, ct))
            return ServiceProblem.Conflict(
                "Task is linked from other tasks",
                "Other tasks link back to it. Delete those tasks, or remove their link, first.");

        tasks.Remove(task);
        await tasks.SaveChangesAsync(ct);

        return ServiceResult.Success();
    }

    /// <summary>Replaces which groups the task is in. Works on Done tasks too, and leaves UpdatedAt alone.</summary>
    public async Task<ServiceResult<TaskItem>> SetGroupsAsync(int id, SetTaskGroupsRequest request, CancellationToken ct = default)
    {
        var task = await tasks.GetForUpdateAsync(id, withGroups: true, ct: ct);
        if (task is null) return ServiceProblem.NotFound();

        var errors = new ValidationErrors();
        await CheckGroupsExistAsync(request.GroupIds, errors, ct);
        if (!errors.IsEmpty) return errors.ToProblem();

        task.SetGroups(request.GroupIds);
        await tasks.SaveChangesAsync(ct);

        return task;
    }

    /// <summary>
    /// A normal task becomes Done. A recurring task moves to its next occurrence and goes back
    /// to ToDo, and its subtasks are reset so the checklist starts over.
    /// </summary>
    public async Task<ServiceResult<TaskItem>> CompleteAsync(int id, CancellationToken ct = default)
    {
        var task = await tasks.GetForUpdateAsync(id, withGroups: true, ct: ct);
        if (task is null) return ServiceProblem.NotFound();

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
            finished = service.Complete(task);
        }
        catch (InvalidOperationException ex)
        {
            // Already Done/Cancelled, or the stored recurrence can't be used. Nothing was changed.
            return ServiceProblem.Conflict("Task cannot be completed", ex.Message);
        }

        if (!finished)
            await ResetSubtasksAsync(task.Id, Now, ct);

        // One save, so the task and its subtasks change together or not at all.
        await tasks.SaveChangesAsync(ct);

        return task;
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
