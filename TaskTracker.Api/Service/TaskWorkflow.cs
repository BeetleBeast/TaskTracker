using System.ComponentModel.DataAnnotations;
using TaskTracker.Api.Dtos;
using TaskTracker.Api.Http;
using TaskTracker.Api.Model;
using TaskTracker.Api.Repositories;

namespace TaskTracker.Api.Service;

/// <summary>
/// The rules for changing tasks: which parents, links and groups a task may point at, when it
/// may be edited, deleted, completed or skipped, and what completing it does to its subtasks. Each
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
            return DoneIsLocked();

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
            return DoneIsLocked();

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
    /// ("started"); <paramref name="allowed"/> says which statuses may make the move. A Done task
    /// is locked unless <paramref name="from"/> lists Done (only reopen does); moving it leaves its
    /// CompletedAt, CompletionCount and completion log as they are. Leaving Waiting clears the wait
    /// (WaitingOn and FollowUpDate).
    /// </summary>
    public Task<ServiceResult<TaskItem>> MoveAsync(
        int id, StatusType to, StatusType[] from, string done, string allowed, string? ifMatch = null, CancellationToken ct = default) =>
        MoveCoreAsync(id, new StatusMove(to, from, done, allowed), wait: null, ifMatch, ct);

    /// <summary>One of the moves in <see cref="StatusMoves"/>, as <see cref="MoveAsync(int, StatusType, StatusType[], string, string, string?, CancellationToken)"/>.</summary>
    public Task<ServiceResult<TaskItem>> MoveAsync(int id, StatusMove move, string? ifMatch = null, CancellationToken ct = default) =>
        MoveCoreAsync(id, move, wait: null, ifMatch, ct);

    /// <summary>
    /// Sets the task to Waiting (from the statuses <see cref="StatusMoves.Wait"/> lists), with the
    /// wait fields from <paramref name="request"/> laid over the current ones (left out keeps, null
    /// clears). On a task that is already Waiting it changes just those fields; when they come out
    /// the same as they are (no body, {}, or the same values again) it is the usual no-op "already
    /// there", so a retry is harmless. A WaitingOn longer than the limit (after trimming) is a
    /// validation problem.
    /// </summary>
    public Task<ServiceResult<TaskItem>> WaitAsync(
        int id, WaitRequest? request, string? ifMatch = null, CancellationToken ct = default) =>
        MoveCoreAsync(id, StatusMoves.Wait, request ?? new WaitRequest(), ifMatch, ct);

    private async Task<ServiceResult<TaskItem>> MoveCoreAsync(
        int id, StatusMove move, WaitRequest? wait, string? ifMatch, CancellationToken ct)
    {
        var task = await tasks.GetForUpdateAsync(id, withGroups: true, ct: ct);
        if (task is null) return ServiceProblem.NotFound();

        if (!ETags.IfMatchAllows(ifMatch, task.RowVersion))
            return ServiceProblem.PreconditionFailed(What);

        // A Done task is locked: only a move that lists Done (reopen) may start from it.
        if (task.Status == StatusType.Done && !move.From.Contains(StatusType.Done))
            return DoneIsLocked();

        // A move from a status it isn't allowed from is a conflict, whatever the body says.
        if (task.Status != move.To && !move.From.Contains(task.Status))
            return ServiceProblem.Conflict($"Task cannot be {move.Done}", $"Task {id} is {task.Status}. {move.Allowed}");

        // Unlike the other moves, wait has a body that can be wrong: that is the caller's to fix (400).
        if (wait?.WaitingOn is { } waitingOn && waitingOn.Trim().Length > TaskItem.MaxWaitingOnLength)
            return ServiceProblem.Validation(nameof(WaitRequest.WaitingOn),
                $"The WaitingOn field can be at most {TaskItem.MaxWaitingOnLength} characters (after trimming spaces).");

        var merged = task.ToMoveRequest(move.To);
        wait?.ApplyTo(merged);

        // Already there, and (for wait) with the same wait: nothing to do.
        if (task.Status == move.To && merged.WaitingOn == task.WaitingOn && merged.FollowUpDate == task.FollowUpDate)
            return task;

        async Task<ServiceProblem?> CheckAsync() =>
            await CheckMergedUpdateAsync(id, merged, ct) is { } invalid
                ? ServiceProblem.Conflict($"Task cannot be {move.Done}", string.Join(" ", invalid.Errors.Values.SelectMany(m => m)))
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

    /// <summary>Sets the milestone the task is aimed at. Works on Done tasks too, and leaves UpdatedAt alone.</summary>
    public async Task<ServiceResult<TaskItem>> SetMilestoneAsync(
        int id, SetTaskMilestoneRequest request, string? ifMatch = null, CancellationToken ct = default)
    {
        var task = await tasks.GetForUpdateAsync(id, withGroups: true, ct: ct);
        if (task is null) return ServiceProblem.NotFound();

        if (!ETags.IfMatchAllows(ifMatch, task.RowVersion))
            return ServiceProblem.PreconditionFailed(What);

        if (await CheckMilestoneAsync(request.MilestoneId, ct) is { } problem)
            return problem;

        task.MilestoneId = request.MilestoneId;
        tasks.MarkChanged(task);

        // A milestone deleted since the check above: the same validation problem it gives now.
        if (await SaveGuard.SaveAsync(() => tasks.SaveChangesAsync(ct), ifMatch, What,
                recheck: () => CheckMilestoneAsync(request.MilestoneId, ct)) is { } failed)
            return failed;

        return task;
    }

    /// <summary>
    /// A normal task becomes Done. A recurring task moves to its next occurrence and goes back
    /// to ToDo, and its subtasks are reset so the checklist starts over. Either way one entry,
    /// with the optional <paramref name="note"/>, goes into the completion log.
    /// </summary>
    public Task<ServiceResult<TaskItem>> CompleteAsync(
        int id, string? ifMatch = null, string? note = null, CancellationToken ct = default) =>
        FinishOccurrenceAsync(id, skip: false, ifMatch, note, ct);

    /// <summary>
    /// Skips the current occurrence of a recurring task: it moves on exactly as <see cref="CompleteAsync"/>
    /// does, but CompletionCount and CompletedAt stay, and the log entry is marked Skipped. Open subtasks
    /// don't block a skip (that occurrence isn't being done, and they are reset for the next one), unless
    /// it is the last occurrence: then the task becomes Done, as with complete, and a Done task can't
    /// have open work. A one-off task has no occurrence to skip (409).
    /// </summary>
    public Task<ServiceResult<TaskItem>> SkipAsync(
        int id, string? ifMatch = null, string? note = null, CancellationToken ct = default) =>
        FinishOccurrenceAsync(id, skip: true, ifMatch, note, ct);

    private async Task<ServiceResult<TaskItem>> FinishOccurrenceAsync(
        int id, bool skip, string? ifMatch, string? note, CancellationToken ct)
    {
        var cannot = skip ? "Task cannot be skipped" : "Task cannot be completed";

        var task = await tasks.GetForUpdateAsync(id, withGroups: true, ct: ct);
        if (task is null) return ServiceProblem.NotFound();

        if (!ETags.IfMatchAllows(ifMatch, task.RowVersion))
            return ServiceProblem.PreconditionFailed(What);

        if (CleanNote(note, out var cleanNote) is { } invalidNote)
            return invalidNote;

        if (skip && string.IsNullOrWhiteSpace(task.Recurrence))
            return ServiceProblem.Conflict(cannot,
                $"Task {id} does not repeat, so there is no occurrence to skip. Complete or cancel it instead.");

        // A parent can't be finished while its checklist isn't. Cancelled subtasks were dropped on
        // purpose, so they don't block; open ones (Backlog, ToDo, InProgress, Waiting, InReview) do.
        // (Done and Cancelled tasks are refused by the service below.)
        IReadOnlyCollection<int> open = [];
        if (StatusMoves.IsOpen(task.Status))
        {
            open = await tasks.GetOpenSubtaskIdsAsync(id, ct);

            if (open.Count > 0 && !skip)
                return ServiceProblem.Conflict(
                    "Task has open subtasks",
                    $"Complete or cancel its subtasks first: {string.Join(", ", open)}.");
        }

        // The occurrence this entry is for: the dates before they move on.
        var (dueDate, scheduledDate) = (task.DueDate, task.ScheduledDate);

        bool finished;
        try
        {
            // A skip only finishes the task when the series has run out, and a Done task can't have
            // open work, so with open subtasks the service refuses that case (on the same clock
            // reading it uses for the move) before changing anything.
            finished = skip ? service.Skip(task, ct, mayFinish: open.Count == 0) : service.Complete(task, ct);
        }
        catch (LastOccurrenceException)
        {
            return ServiceProblem.Conflict(
                "Task has open subtasks",
                $"This is the last occurrence, so skipping it makes the task Done. Complete or cancel its subtasks first: {string.Join(", ", open)}.");
        }
        catch (InvalidOperationException ex)
        {
            // Already Done/Cancelled, or the stored recurrence can't be used. Nothing was changed.
            return ServiceProblem.Conflict(cannot, ex.Message);
        }

        if (!finished)
            await ResetSubtasksAsync(task.Id, Now, ct);

        // Same clock reading as the task's own updatedAt (and completedAt, for a completion).
        tasks.AddCompletion(new TaskCompletion
        {
            TaskId = task.Id,
            CompletedAt = task.History.UpdatedAt,
            Skipped = skip,
            Note = cleanNote,
            DueDate = dueDate,
            ScheduledDate = scheduledDate,
        });

        // One save, so the task, its subtasks and the log entry change together or not at all. It
        // checks the version read above, so of two requests completing the same occurrence only the
        // first counts: the other changes nothing (no second CompletionCount, no second date jump, no
        // second log entry). The task deleted meanwhile (the log entry's foreign key refuses it): 404.
        if (await SaveGuard.SaveAsync(() => tasks.SaveChangesAsync(ct), ifMatch, What,
                recheck: async () => await tasks.ExistsAsync(id, ct) ? null : ServiceProblem.NotFound()) is { } failed)
            return failed;

        return task;
    }

    // Trims the note and turns blank into null. Returns the problem when it is too long (after trimming).
    private static ServiceProblem? CleanNote(string? note, out string? cleaned)
    {
        cleaned = string.IsNullOrWhiteSpace(note) ? null : note.Trim();

        return cleaned is { Length: > TaskCompletion.MaxNoteLength }
            ? ServiceProblem.Validation(nameof(CompletionRequest.Note),
                $"The Note field can be at most {TaskCompletion.MaxNoteLength} characters (after trimming spaces).")
            : null;
    }

    private static ServiceProblem DoneIsLocked() => ServiceProblem.Conflict(
        "Task is Done",
        "A Done task is locked: it can't be edited, started, set to Waiting, sent for review or cancelled. Reopen it first (POST /api/tasks/{id}/reopen), " +
        "or follow up on it with a new task whose linkedTaskId is this task's id.");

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

    // Checks just the milestone of a request (SetMilestone). Returns null when it is empty or exists.
    private async Task<ServiceProblem?> CheckMilestoneAsync(int? milestoneId, CancellationToken ct)
    {
        var errors = new ValidationErrors();
        await CheckMilestoneExistsAsync(milestoneId, errors, ct);
        return errors.IsEmpty ? null : errors.ToProblem();
    }

    // Adds an error on MilestoneId when it names a milestone that doesn't exist. A Reached one is fine.
    private async Task CheckMilestoneExistsAsync(int? milestoneId, ValidationErrors errors, CancellationToken ct)
    {
        if (milestoneId is { } id && !await tasks.MilestoneExistsAsync(id, ct))
            errors.Add(nameof(TaskInput.MilestoneId), $"Milestone {id} does not exist.");
    }

    // Checks the ParentId, LinkedTaskId, MilestoneId and GroupIds of a create/update, collecting every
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

        await CheckMilestoneExistsAsync(input.MilestoneId, errors, ct);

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

            // A Done task can't take on new open work until it is reopened. (A Cancelled subtask is fine.)
            if (depth == 0 && row.Status == StatusType.Done && status != StatusType.Cancelled)
                return $"Task {parentId} is Done, so it can't take new subtasks.";

            current = row.ParentId;
        }

        return null;
    }

    // Puts Done, InProgress, Waiting and InReview subtasks (at any depth) back to ToDo, dropping the
    // wait of a Waiting one: it was about the occurrence that is over. Backlog and Cancelled ones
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

                if (child.Status is StatusType.Done or StatusType.InProgress or StatusType.Waiting or StatusType.InReview)
                {
                    child.Status = StatusType.ToDo;
                    child.ClearWait();
                    child.History.UpdatedAt = now;
                }
            }
        }
    }
}
