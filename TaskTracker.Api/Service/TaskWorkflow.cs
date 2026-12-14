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
public partial class TaskWorkflow(ITaskRepository tasks, TaskService service, TimeProvider time, ITaskNames? names = null)
{
    // How messages name other tasks: all of them, unless this is a write into another account's project.
    private readonly ITaskNames shown = names ?? new TaskNames();

    // Guards the parent-loop check against bad data; real trees are nowhere near this deep.
    public const int MaxNesting = 1000;

    private const string What = "Task";

    /// <summary>
    /// How far past the server's clock a "not in the future" date may be. The dates are wall-clock values with no
    /// zone (a user's "just now" can be up to 14 hours ahead of the server's, UTC+14 being the largest offset in
    /// use), so the server can't tell a date in the future from one in a zone east of its own: it refuses only
    /// what is later than this.
    /// </summary>
    public static readonly TimeSpan FutureTolerance = TimeSpan.FromHours(14);

    private DateTime Now => time.GetLocalNow().DateTime;

    /// <summary>
    /// Creates a task, in any status (see <see cref="CreateTaskRequest"/>). The body's own rules have been
    /// checked by MVC; this checks the rest (<see cref="CheckCreateAsync"/>) and stages the task exactly as
    /// an import stages each of its tasks (<see cref="StageNew"/>), last among its siblings.
    /// </summary>
    public async Task<ServiceResult<TaskItem>> CreateAsync(CreateTaskRequest request, CancellationToken ct = default)
    {
        if (await CheckCreateAsync(request, ct) is { } problem)
            return problem;

        var task = StageNewAt(request, -1, await tasks.NextRankAsync(request.ParentId, ct), Now);

        // A parent, linked task or group deleted since the check above: the same validation problem it gives now.
        if (await SaveGuard.SaveAsync(() => tasks.SaveChangesAsync(ct), null, What,
                recheck: () => CheckCreateAsync(request, ct)) is { } failed)
            return failed;

        return task;
    }

    /// <summary>
    /// Creates a task once per <paramref name="clientKey"/> (the Idempotency-Key header): a key already used returns the
    /// task it made, whatever the request says now, and creates nothing. Two racing requests with one key: the unique
    /// index lets one save, and the other returns its task. <c>Created</c> says which happened.
    /// </summary>
    public async Task<ServiceResult<(TaskItem Task, bool Created)>> CreateOnceAsync(
        CreateTaskRequest request, Guid clientKey, CancellationToken ct = default)
    {
        if (await tasks.GetByClientKeyAsync(clientKey, ct) is { } existing)
            return (existing, false);

        if (await CheckCreateAsync(request, ct) is { } problem)
            return problem;

        var task = StageNewAt(request, -1, await tasks.NextRankAsync(request.ParentId, ct), Now);
        task.ClientKey = clientKey;

        // A refused save is rechecked: another request with the same key that saved first wins, and its task is the answer.
        TaskItem? winner = null;
        var failed = await SaveGuard.SaveAsync(() => tasks.SaveChangesAsync(ct), null, What,
            recheck: async () =>
            {
                winner = await tasks.GetByClientKeyAsync(clientKey, ct);
                return winner is null ? await CheckCreateAsync(request, ct) : ServiceProblem.ChangedMeanwhile(What);
            });
        if (winner is not null)
            return (winner, false);
        if (failed is not null)
            return failed;

        return (task, true);
    }

    // What a create is checked for beyond the body's own rules: its dates against the clock, what its ids
    // point at, and that a task starting InProgress isn't blocked (as starting it would be).
    private async Task<ServiceProblem?> CheckCreateAsync(CreateTaskRequest request, CancellationToken ct)
    {
        var errors = new ValidationErrors();

        CheckNewTaskDates(request, Now, errors.Add);

        await AddReferenceErrorsAsync(null, request, request.Status, errors, ct);

        if (request.Status == StatusType.InProgress && request.BlockedBy is { Count: > 0 } blockedBy
            && await tasks.GetOpenTaskIdsAsync(blockedBy.Distinct().ToList(), ct) is { Count: > 0 } open)
            errors.Add(nameof(CreateTaskRequest.Status), StartsBlocked(open.Select(id => id.ToString())));

        return errors.IsEmpty ? null : errors.ToProblem();
    }

    /// <summary>
    /// Builds the new task for a create (single or imported) and stages it, with the id <paramref name="tempId"/>
    /// (negative: the save gives it its real one, see <see cref="ITaskRepository"/>) that other rows staged with
    /// it may point at. A task created as Done with a known completedAt also gets its completion-log entry,
    /// the only record of when it was done. Without a date there is nothing to log (an entry's time can't be
    /// empty), so its log starts empty, as for tasks completed before the log existed. The caller sets Rank
    /// (<see cref="StageNewAt"/> does).
    /// </summary>
    private TaskItem StageNew(CreateTaskRequest request, int tempId, DateTime now)
    {
        var task = request.ToEntity(now);
        task.Id = tempId;
        tasks.Add(task);

        if (task.Status == StatusType.Done && task.History.CompletedAt is { } completedAt)
            tasks.AddCompletion(new TaskCompletion
            {
                TaskId = tempId,
                CompletedAt = completedAt,
                Skipped = false,
                DueDate = task.DueDate,
                ScheduledDate = task.ScheduledDate,
            });

        return task;
    }

    /// <summary>
    /// <see cref="StageNew"/> for a task that goes at <paramref name="rank"/> among its siblings. What a create, an import
    /// and a copy all stage their tasks with: the callers work out the rank (last in a list, or a place in a new one).
    /// </summary>
    private TaskItem StageNewAt(CreateTaskRequest request, int tempId, long rank, DateTime now)
    {
        var task = StageNew(request, tempId, now);
        task.Rank = rank;
        return task;
    }

    /// <summary>
    /// The rules for when a task was created and completed, shared by create, import and
    /// PUT /api/tasks/{id}/history: neither in the future (more than <see cref="FutureTolerance"/> past the server's
    /// clock, see there), and not completed before it was created.
    /// A null value is not checked. Problems go to <paramref name="add"/> on CreatedAt or CompletedAt.
    /// </summary>
    private static void CheckHistoryDates(DateTime? createdAt, DateTime? completedAt, DateTime now, Action<string, string> add)
    {
        var latest = now + FutureTolerance;

        if (createdAt > latest)
            add(nameof(CreateTaskRequest.CreatedAt), "CreatedAt can't be in the future.");

        if (completedAt > latest)
            add(nameof(CreateTaskRequest.CompletedAt), "CompletedAt can't be in the future.");

        if (createdAt > completedAt)
            add(nameof(CreateTaskRequest.CreatedAt), "CreatedAt must be on or before CompletedAt: a task can't be completed before it was created.");
    }

    // The dates of a create as CheckHistoryDates sees them. CompletedAt only counts on a Done task (the body's
    // own rules refuse it on any other).
    private static void CheckNewTaskDates(CreateTaskRequest request, DateTime now, Action<string, string> add) =>
        CheckHistoryDates(request.CreatedAt, request.Status == StatusType.Done ? request.CompletedAt : null, now, add);

    // Why a new task can't start as InProgress: starting it would be refused while these (ids, or an import's paths) are open.
    private static string StartsBlocked(IEnumerable<string> openBlockers) =>
        $"It is blocked by open tasks: {string.Join(", ", openBlockers)}, so it can't start as InProgress. " +
        "Create it as ToDo, or finish or cancel its blockers first.";

    // Whether a task with this status can't sit under a Done task (its parent, or any task above that): a Done
    // task can't have open work. A Done or Cancelled one can.
    private static bool CannotBeUnderDone(StatusType status) => StatusMoves.IsOpen(status);

    /// <summary>
    /// Replaces every editable field. With <paramref name="ifMatch"/>, only if the task still has that
    /// version (see <see cref="SaveGuard"/>).
    /// </summary>
    public async Task<ServiceResult<TaskItem>> UpdateAsync(
        int id, UpdateTaskRequest request, string? ifMatch = null, CancellationToken ct = default)
    {
        var task = await tasks.GetForUpdateAsync(id, withGroups: true, withBlockers: true, ct: ct);
        if (task is null) return ServiceProblem.NotFound();

        if (!ETags.IfMatchAllows(ifMatch, task.RowVersion))
            return ServiceProblem.PreconditionFailed(What);

        if (task.Status == StatusType.Done)
            return DoneIsLocked();

        if (StatusEditRefused(task, request.Status) is { } refused)
            return refused;

        var kept = CurrentBlockers(task);
        if (await CheckReferencesAsync(id, request, request.Status, ct, kept) is { } problem)
            return problem;

        if (await CheckNotBlockedAsync(task, request.Status, request.BlockedBy, ct) is { } blocked)
            return blocked;

        var oldParentId = task.ParentId;
        request.ApplyTo(task, Now);
        await PlaceLastIfReparentedAsync(task, oldParentId, ct);
        tasks.MarkChanged(task);

        if (await SaveGuard.SaveAsync(() => tasks.SaveChangesAsync(ct), ifMatch, What,
                recheck: () => CheckReferencesAsync(id, request, request.Status, ct, kept)) is { } failed)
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
        var task = await tasks.GetForUpdateAsync(id, withGroups: true, withBlockers: true, ct: ct);
        if (task is null) return ServiceProblem.NotFound();

        if (!ETags.IfMatchAllows(ifMatch, task.RowVersion))
            return ServiceProblem.PreconditionFailed(What);

        if (task.Status == StatusType.Done)
            return DoneIsLocked();

        var merged = task.ToUpdateRequest();
        patch.ApplyTo(merged);

        if (StatusEditRefused(task, merged.Status) is { } refused)
            return refused;

        var kept = CurrentBlockers(task);
        if (await CheckMergedUpdateAsync(id, merged, ct, kept) is { } problem)
            return problem;

        if (await CheckNotBlockedAsync(task, merged.Status, merged.BlockedBy, ct) is { } blocked)
            return blocked;

        // Groups it is in already: nothing to write on the task. So a member who only files a shared task leaves
        // its version, its updated time and the others' copies as they were.
        if (patch.SetsOnly(nameof(TaskPatchRequest.GroupIds)) && IsInExactly(task, merged.GroupIds ?? []))
            return task;

        var oldParentId = task.ParentId;
        merged.ApplyTo(task, Now);
        await PlaceLastIfReparentedAsync(task, oldParentId, ct);
        tasks.MarkChanged(task);

        if (await SaveGuard.SaveAsync(() => tasks.SaveChangesAsync(ct), ifMatch, What,
                recheck: () => CheckMergedUpdateAsync(id, merged, ct, kept)) is { } failed)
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
        var task = await tasks.GetForUpdateAsync(id, withGroups: true, withBlockers: true, ct: ct);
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

        var kept = CurrentBlockers(task);
        async Task<ServiceProblem?> CheckAsync() =>
            await CheckMergedUpdateAsync(id, merged, ct, kept) is { } invalid
                ? ServiceProblem.Conflict($"Task cannot be {move.Done}", string.Join(" ", invalid.Errors.Values.SelectMany(m => m)))
                : null;

        if (await CheckAsync() is { } cannotMove)
            return cannotMove;

        // Starting is doing the work, so an open blocker stops it. (The other moves are not blocked.)
        if (await CheckNotBlockedAsync(task, move.To, merged.BlockedBy, ct) is { } blocked)
            return blocked;

        var wasDone = task.Status == StatusType.Done;
        merged.ApplyTo(task, Now);
        tasks.MarkChanged(task);

        // Reopening a finish task takes back the milestone it reached. Tasks moved off it then stay where they went.
        if (wasDone && task.Status != StatusType.Done
            && await tasks.GetMilestoneFinishedByForUpdateAsync(task.Id, ct) is { Status: MilestoneStatus.Reached } reached)
        {
            reached.Status = MilestoneStatus.Planned;
            reached.ReachedAt = null;
        }

        // A parent or group deleted since the check above: the same conflict the check gives now.
        if (await SaveGuard.SaveAsync(() => tasks.SaveChangesAsync(ct), ifMatch, What, recheck: CheckAsync) is { } failed)
            return failed;

        return task;
    }

    /// <summary>
    /// Deletes the task. Refused while it still has subtasks or other tasks link to it. Its blocked-by
    /// rows go in both directions, in the same save: being a blocker never stops a delete, and the
    /// tasks it blocked are simply no longer blocked by it.
    /// </summary>
    public async Task<ServiceResult> DeleteAsync(int id, string? ifMatch = null, CancellationToken ct = default)
    {
        var task = await tasks.GetForUpdateAsync(id, ct: ct);
        if (task is null) return ServiceProblem.NotFound();

        if (!ETags.IfMatchAllows(ifMatch, task.RowVersion))
            return ServiceProblem.PreconditionFailed(What);

        if (await DeleteBlockerAsync(id, ct) is { } blocked)
            return blocked;

        await tasks.RemoveDependenciesOfAsync(id, ct);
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

        if (IsInExactly(task, request.GroupIds))
            return task;

        task.SetGroups(request.GroupIds);
        tasks.MarkChanged(task);

        // A group deleted since the check above: the same validation problem it gives now.
        if (await SaveGuard.SaveAsync(() => tasks.SaveChangesAsync(ct), ifMatch, What,
                recheck: () => CheckGroupsAsync(request.GroupIds, ct)) is { } failed)
            return failed;

        return task;
    }

    private static bool IsInExactly(TaskItem task, IEnumerable<int> groupIds) =>
        task.Memberships.Select(m => m.GroupId).ToHashSet().SetEquals(groupIds);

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
    /// Sets who the task is for or who did it. Works on Done tasks too, and leaves UpdatedAt alone, exactly like
    /// <see cref="SetMilestoneAsync"/>: it records who the task is for, not the finished work. Its length is checked
    /// by the request's own validation (400 before this runs).
    /// </summary>
    public async Task<ServiceResult<TaskItem>> SetAssigneeAsync(
        int id, SetTaskAssigneeRequest request, string? ifMatch = null, CancellationToken ct = default)
    {
        var task = await tasks.GetForUpdateAsync(id, withGroups: true, ct: ct);
        if (task is null) return ServiceProblem.NotFound();

        if (!ETags.IfMatchAllows(ifMatch, task.RowVersion))
            return ServiceProblem.PreconditionFailed(What);

        task.Assignee = TaskMappings.CleanText(request.Assignee);
        tasks.MarkChanged(task);

        if (await SaveGuard.SaveAsync(() => tasks.SaveChangesAsync(ct), ifMatch, What) is { } failed)
            return failed;

        return task;
    }

    /// <summary>
    /// Corrects when the task was created and when it was last completed (a merge patch of the two, see
    /// <see cref="HistoryRequest"/>). Works on Done tasks too, and leaves UpdatedAt alone, like
    /// <see cref="SetMilestoneAsync"/>: it organises the record, not the finished work. CompletedAt can only be
    /// set on a task that has been completed. The completion log is left as it is: it records each
    /// completion as it happened, and is not rewritten to match. A new CreatedAt may not be later than the log's
    /// earliest entry, though (one extra query, MIN of the entries' times).
    /// </summary>
    public async Task<ServiceResult<TaskItem>> SetHistoryAsync(
        int id, HistoryRequest request, string? ifMatch = null, CancellationToken ct = default)
    {
        var task = await tasks.GetForUpdateAsync(id, withGroups: true, ct: ct);
        if (task is null) return ServiceProblem.NotFound();

        if (!ETags.IfMatchAllows(ifMatch, task.RowVersion))
            return ServiceProblem.PreconditionFailed(What);

        var errors = new ValidationErrors();
        var createdAt = task.History.CreatedAt;
        var completedAt = task.History.CompletedAt;

        if (request.IsSet(nameof(HistoryRequest.CreatedAt)))
        {
            if (TaskMappings.AsFloating(request.CreatedAt) is { } newCreatedAt)
                createdAt = newCreatedAt;
            else
                errors.Add(nameof(HistoryRequest.CreatedAt), "CreatedAt can't be cleared: every task was created at some point. Leave it out to keep it.");
        }

        if (request.IsSet(nameof(HistoryRequest.CompletedAt)))
        {
            completedAt = TaskMappings.AsFloating(request.CompletedAt);
            if (completedAt is not null && task.CompletionCount == 0 && task.Status != StatusType.Done)
                errors.Add(nameof(HistoryRequest.CompletedAt),
                    $"Task {id} has never been completed, so it can't have a completedAt. Complete it instead.");
        }

        if (errors.IsEmpty)
            CheckHistoryDates(createdAt, completedAt, Now, errors.Add);

        // A new createdAt can't come after what the completion log already says happened: no entry is older than the task.
        // (Only a createdAt being set is checked, so correcting completedAt is never refused over an old createdAt.)
        if (errors.IsEmpty && request.IsSet(nameof(HistoryRequest.CreatedAt))
            && await tasks.GetEarliestCompletionAsync(id, ct) is { } firstEntry && createdAt > firstEntry)
            errors.Add(nameof(HistoryRequest.CreatedAt),
                $"CreatedAt must be on or before the first entry of the task's completion log ({firstEntry:yyyy-MM-ddTHH:mm:ss}): a task can't be completed before it was created.");

        if (!errors.IsEmpty)
            return errors.ToProblem();

        task.History.CreatedAt = createdAt;
        task.History.CompletedAt = completedAt;
        tasks.MarkChanged(task);

        if (await SaveGuard.SaveAsync(() => tasks.SaveChangesAsync(ct), ifMatch, What) is { } failed)
            return failed;

        return task;
    }

    /// <summary>
    /// A task with a new parent goes last among its new siblings, whatever place it had before: an
    /// order only means something within one list.
    /// </summary>
    private async Task PlaceLastIfReparentedAsync(TaskItem task, int? oldParentId, CancellationToken ct)
    {
        if (task.ParentId != oldParentId)
            task.Rank = await tasks.NextRankAsync(task.ParentId, ct);
    }

    /// <summary>
    /// Puts the task before or after one of its siblings (the tasks with the same parent), or first or
    /// last among them; no place at all means last. Works on Done and Cancelled tasks too, and leaves
    /// UpdatedAt alone, like <see cref="SetMilestoneAsync"/>: where a task is listed is how you organise it, not
    /// part of the finished work. Already in that place: nothing is saved. Normally it writes only
    /// the moved task (see <see cref="Ranks"/>); when its neighbours have no gap left, it renumbers the whole
    /// sibling list in the same save, which writes every task in it (so all their versions move on).
    /// </summary>
    public async Task<ServiceResult<TaskItem>> MoveInListAsync(
        int id, MoveTaskRequest request, string? ifMatch = null, CancellationToken ct = default)
    {
        var task = await tasks.GetForUpdateAsync(id, withGroups: true, ct: ct);
        if (task is null) return ServiceProblem.NotFound();

        if (!ETags.IfMatchAllows(ifMatch, task.RowVersion))
            return ServiceProblem.PreconditionFailed(What);

        // The siblings in order, and where the task is in them now. `others` is the list without it:
        // the place to move to is an index in that list.
        var siblings = await tasks.GetSiblingRanksAsync(task.ParentId, ct);
        var currentIndex = siblings.FindIndex(s => s.Id == id);
        var others = siblings.Where(s => s.Id != id).ToList();

        int index;
        if (request.Before is { } before)
        {
            var found = await FindSiblingAsync(id, before, nameof(MoveTaskRequest.Before), others, ct);
            if (found.Problem is { } problem) return problem;
            index = found.Value;
        }
        else if (request.After is { } after)
        {
            var found = await FindSiblingAsync(id, after, nameof(MoveTaskRequest.After), others, ct);
            if (found.Problem is { } problem) return problem;
            index = found.Value + 1;
        }
        else
        {
            index = request.Position == MovePosition.First ? 0 : others.Count;
        }

        // Already there: nothing to save, so retrying a move is harmless.
        if (index == currentIndex)
            return task;

        var lower = index > 0 ? others[index - 1].Rank : (long?)null;
        var upper = index < others.Count ? others[index].Rank : (long?)null;

        if (Ranks.Between(lower, upper) is { } rank)
        {
            task.Rank = rank;
            tasks.MarkChanged(task);
        }
        else if (await RenumberAsync(task, others, index, ifMatch, ct) is { } changed)
        {
            return changed;
        }

        if (await SaveGuard.SaveAsync(() => tasks.SaveChangesAsync(ct), ifMatch, What) is { } failed)
            return failed;

        return task;
    }

    /// <summary>
    /// Replaces the tasks that block this one. Works on Done tasks too, and leaves UpdatedAt alone. Every
    /// id must be an existing task other than this one, and the dependencies must not form a loop.
    /// </summary>
    public async Task<ServiceResult<TaskItem>> SetBlockedByAsync(
        int id, SetTaskBlockedByRequest request, string? ifMatch = null, CancellationToken ct = default)
    {
        var task = await tasks.GetForUpdateAsync(id, withGroups: true, withBlockers: true, ct: ct);
        if (task is null) return ServiceProblem.NotFound();

        if (!ETags.IfMatchAllows(ifMatch, task.RowVersion))
            return ServiceProblem.PreconditionFailed(What);

        var kept = CurrentBlockers(task);
        if (await CheckBlockedByAsync(id, request.BlockedBy, ct, kept) is { } problem)
            return problem;

        task.SetBlockedBy(request.BlockedBy);
        tasks.MarkChanged(task);

        // A blocker deleted since the check above: the same validation problem it gives now.
        if (await SaveGuard.SaveAsync(() => tasks.SaveChangesAsync(ct), ifMatch, What,
                recheck: () => CheckBlockedByAsync(id, request.BlockedBy, ct, kept)) is { } failed)
            return failed;

        return task;
    }

    // The place of the sibling `referenceId` in `others` (the siblings without the moved task), or the
    // problem when it is the task itself or not one of its siblings.
    private async Task<ServiceResult<int>> FindSiblingAsync(int id, int referenceId, string field, List<TaskRank> others, CancellationToken ct)
    {
        if (referenceId == id)
            return ServiceProblem.Validation(field, "A task cannot be moved relative to itself.");

        var place = others.FindIndex(s => s.Id == referenceId);
        if (place >= 0) return place;

        return ServiceProblem.Validation(field, await tasks.ExistsAsync(referenceId, ct)
            ? $"Task {referenceId} is not a sibling of task {id}: it has another parent. Only tasks with the same parent can be ordered against each other."
            : $"Task {referenceId} does not exist.");
    }

    // Gives every sibling a fresh rank with full gaps, with `task` at `index` among `others` (the
    // siblings as first read, in that order). Every row is marked changed, even one whose rank stays,
    // so the save checks the version of each: a request that changes any of them from now on makes this
    // one fail (409, or 412 with If-Match) instead of leaving a task out of the new numbering. A sibling
    // whose rank changed between the first read and this one (another move that already saved) is the
    // same conflict, returned here: renumbering from the old order would quietly undo that move.
    private async Task<ServiceProblem?> RenumberAsync(TaskItem task, List<TaskRank> others, int index, string? ifMatch, CancellationToken ct)
    {
        var all = (await tasks.GetSiblingsForUpdateAsync(task.ParentId, ct)).ToDictionary(t => t.Id);

        if (others.Any(o => all.TryGetValue(o.Id, out var now) && now.Rank != o.Rank))
            return string.IsNullOrWhiteSpace(ifMatch) ? ServiceProblem.ChangedMeanwhile(What) : ServiceProblem.PreconditionFailed(What);

        var order = others.Select(o => o.Id).ToList();
        order.Insert(index, task.Id);

        // A sibling added since the list was read goes last, which is where a new task goes anyway.
        var added = all.Values.Where(t => !order.Contains(t.Id)).OrderBy(t => t.Rank).ThenBy(t => t.Id).Select(t => t.Id);

        var place = 0;
        foreach (var siblingId in order.Concat(added))
        {
            if (!all.TryGetValue(siblingId, out var sibling)) continue; // gone since it was read

            sibling.Rank = Ranks.At(place++);
            tasks.MarkChanged(sibling);
        }

        return null;
    }

    /// <summary>
    /// A normal task becomes Done. A recurring task moves to its next occurrence and goes back
    /// to ToDo, and its subtasks are reset so the checklist starts over. Either way one entry,
    /// with the optional <paramref name="note"/>, goes into the completion log.
    /// </summary>
    /// <para>
    /// A task that finishes a milestone reaches it when it becomes Done. While the milestone has other open tasks that is
    /// refused (409), unless <paramref name="moveOpenTasksTo"/> names the milestone they move to first, in the same save.
    /// </para>
    public Task<ServiceResult<TaskItem>> CompleteAsync(
        int id, string? ifMatch = null, string? note = null, int? moveOpenTasksTo = null, CancellationToken ct = default) =>
        FinishOccurrenceAsync(id, skip: false, ifMatch, note, moveOpenTasksTo, ct);

    /// <summary>
    /// Skips the current occurrence of a recurring task: it moves on exactly as <see cref="CompleteAsync"/>
    /// does, but CompletionCount and CompletedAt stay, and the log entry is marked Skipped. Open subtasks
    /// don't block a skip (that occurrence isn't being done, and they are reset for the next one), unless
    /// it is the last occurrence: then the task becomes Done, as with complete, and a Done task can't
    /// have open work. A one-off task has no occurrence to skip (409).
    /// </summary>
    public Task<ServiceResult<TaskItem>> SkipAsync(
        int id, string? ifMatch = null, string? note = null, CancellationToken ct = default) =>
        FinishOccurrenceAsync(id, skip: true, ifMatch, note, null, ct);

    private async Task<ServiceResult<TaskItem>> FinishOccurrenceAsync(
        int id, bool skip, string? ifMatch, string? note, int? moveOpenTasksTo, CancellationToken ct)
    {
        var task = await tasks.GetForUpdateAsync(id, withGroups: true, ct: ct);
        if (task is null) return ServiceProblem.NotFound();

        if (!ETags.IfMatchAllows(ifMatch, task.RowVersion))
            return ServiceProblem.PreconditionFailed(What);

        if (CleanNote(note, out var cleanNote) is { } invalidNote)
            return invalidNote;

        var open = new StoredOpenWork(tasks);
        if (!skip && moveOpenTasksTo is { } moveTo && await open.FinishHoldAsync(task, ct) is { OpenSiblings.Count: > 0 } hold)
        {
            if (await CheckMoveTargetAsync(hold.MilestoneId, moveTo, ct) is { } badTarget)
                return badTarget;

            // A member may not move the owner's private tasks about.
            if (hold.OpenSiblings.Any(sibling => !shown.SeesTask(sibling)))
                return MilestoneNotReady(task.Id, hold);

            // Moved like Reach moves them: a Log note each, their version moves on and their updatedAt stays.
            foreach (var sibling in await tasks.GetOpenMilestoneTasksForUpdateAsync(hold.MilestoneId, task.Id, ct))
            {
                sibling.MilestoneId = moveTo;
                tasks.AddNote(new TaskNote
                {
                    TaskId = sibling.Id,
                    Body = shown.SeesMilestone(hold.MilestoneId)
                        ? MovedNote.For(hold.MilestoneName)
                        : MovedNote.Unnamed,
                    Kind = NoteKind.Log,
                    CreatedAt = Now,
                });
            }
            open = new StoredOpenWork(tasks, siblingsMoved: true);
        }

        var outcome = await FinishInMemoryAsync(task, skip, cleanNote, open, ct);
        if (outcome.Refusal is { } refusal)
            return refusal.Problem;

        if (!outcome.BecameDone)
            await ResetSubtasksAsync([task.Id], Now, ct);

        // One save, so the task, its subtasks and the log entry change together or not at all. It
        // checks the version read above, so of two requests completing the same occurrence only the
        // first counts: the other changes nothing (no second CompletionCount, no second date jump, no
        // second log entry). The task deleted meanwhile (the log entry's foreign key refuses it): 404.
        if (await SaveGuard.SaveAsync(() => tasks.SaveChangesAsync(ct), ifMatch, What,
                recheck: async () => await tasks.ExistsAsync(id, ct) ? null : ServiceProblem.NotFound()) is { } failed)
            return failed;

        return task;
    }

    // Complete or skip of one tracked task, in memory: the checks, the move to the next occurrence (or to
    // Done) and the staged log entry. Nothing is saved, and the subtasks of a task that moved on are left
    // for the caller to reset, so a batch can do this for many tasks and save them together. What other
    // tasks are doing comes from `open`, so a batch can count what it has completed itself. Returns the
    // refusal (the task is untouched), or whether the task became Done (otherwise it moved on).
    private async Task<FinishOutcome> FinishInMemoryAsync(
        TaskItem task, bool skip, string? cleanNote, IOpenWork open, CancellationToken ct)
    {
        var cannot = skip ? "Task cannot be skipped" : "Task cannot be completed";

        if (skip && string.IsNullOrWhiteSpace(task.Recurrence))
            return Refused(ServiceProblem.Conflict(cannot,
                $"Task {task.Id} does not repeat, so there is no occurrence to skip. Complete or cancel it instead."));

        // A parent can't be finished while its checklist isn't. Cancelled subtasks were dropped on
        // purpose, so they don't block; open ones (Backlog, ToDo, InProgress, Waiting, InReview) do.
        // (Done and Cancelled tasks are refused by the service below.)
        IReadOnlyCollection<int> openSubtasks = [];
        FinishHold? hold = null;
        if (StatusMoves.IsOpen(task.Status))
        {
            // Completing is doing the work, so an open blocker stops it. Skipping isn't: it is
            // deciding not to do this occurrence.
            if (!skip && await open.OpenBlockersAsync(task, ct) is { Count: > 0 } openBlockers)
                return Refused(Blocked(openBlockers), $"Task {task.Id} is blocked by open tasks: {shown.List(openBlockers)}.");

            openSubtasks = await open.OpenSubtasksAsync(task, ct);

            if (openSubtasks.Count > 0 && !skip)
                return Refused(
                    ServiceProblem.Conflict("Task has open subtasks", $"Complete or cancel its subtasks first: {shown.List(openSubtasks)}."),
                    $"Task {task.Id} has open subtasks: {shown.List(openSubtasks)}.");

            // A milestone's finish task is its last task: it waits for the milestone's other open tasks.
            if (!skip)
            {
                hold = await open.FinishHoldAsync(task, ct);
                if (hold is { OpenSiblings.Count: > 0 })
                    return Refused(MilestoneNotReady(task.Id, hold),
                        $"Task {task.Id} finishes {(shown.SeesMilestone(hold.MilestoneId) ? $"milestone '{hold.MilestoneName}'" : "a private milestone")}, which still has open tasks: {shown.List(hold.OpenSiblings)}.");
            }
        }

        // The occurrence this entry is for: the dates before they move on.
        var (dueDate, scheduledDate) = (task.DueDate, task.ScheduledDate);

        bool finished;
        try
        {
            // A skip only finishes the task when the series has run out, and a Done task can't have
            // open work, so with open subtasks the service refuses that case (on the same clock
            // reading it uses for the move) before changing anything.
            finished = skip ? service.Skip(task, ct, mayFinish: openSubtasks.Count == 0) : service.Complete(task, ct);
        }
        catch (LastOccurrenceException)
        {
            return Refused(ServiceProblem.Conflict(
                "Task has open subtasks",
                $"This is the last occurrence, so skipping it makes the task Done. Complete or cancel its subtasks first: {shown.List(openSubtasks)}."));
        }
        catch (InvalidOperationException ex)
        {
            // Already Done/Cancelled, or the stored recurrence can't be used. Nothing was changed.
            return Refused(ServiceProblem.Conflict(cannot, ex.Message));
        }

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

        // The finish task is done, so is the milestone: reached at the moment the task was completed.
        if (finished && hold is not null && await tasks.GetMilestoneFinishedByForUpdateAsync(task.Id, ct) is { } milestone
            && milestone.Status != MilestoneStatus.Reached)
        {
            milestone.Status = MilestoneStatus.Reached;
            milestone.ReachedAt = task.History.CompletedAt;
        }

        return new FinishOutcome(null, finished);
    }

    private ServiceProblem MilestoneNotReady(int taskId, FinishHold hold) => ServiceProblem.Conflict(
        "Milestone has open tasks",
        $"Task {taskId} finishes {(shown.SeesMilestone(hold.MilestoneId) ? $"milestone '{hold.MilestoneName}' ({hold.MilestoneId})" : "a private milestone")}, which still has open tasks: {shown.List(hold.OpenSiblings)}. " +
        "Send moveOpenTasksTo (the id of the milestone they move to), finish or cancel them, or take them off the milestone first.");

    // Checks where the open tasks of milestone `from` are asked to go when its finish task is completed. Null when fine.
    private async Task<ServiceProblem?> CheckMoveTargetAsync(int from, int target, CancellationToken ct)
    {
        const string field = nameof(CompletionRequest.MoveOpenTasksTo);

        if (target == from)
            return ServiceProblem.Validation(field, "The open tasks can't be moved to the milestone they are on.");

        var milestone = await tasks.GetMilestoneAsync(target, ct);
        if (milestone is null)
            return ServiceProblem.Validation(field, $"Milestone {target} does not exist.");

        if (milestone.Status == MilestoneStatus.Reached)
            return ServiceProblem.Validation(field, $"Milestone {target} is already Reached, so it can't take open tasks.");

        return null;
    }

    // Why a task was not completed or skipped: the conflict a single request answers with, and a sentence
    // that stands on its own for the list a batch answers with (the conflict's detail when none is given).
    private sealed record Refusal(ServiceProblem Problem, string Why);

    private readonly record struct FinishOutcome(Refusal? Refusal, bool BecameDone);

    private static FinishOutcome Refused(ServiceProblem problem, string? why = null) =>
        new(new Refusal(problem, why ?? problem.Detail!), false);

    // What finishing a task has to know about other tasks: which of its blockers and which of its
    // subtasks are open. A single request asks the repository; a batch answers from what it read up
    // front, leaving out what it has completed itself (see TaskWorkflow.Bulk.cs).
    private interface IOpenWork
    {
        Task<IReadOnlyCollection<int>> OpenBlockersAsync(TaskItem task, CancellationToken ct);

        Task<IReadOnlyCollection<int>> OpenSubtasksAsync(TaskItem task, CancellationToken ct);

        /// <summary>The milestone (not yet Reached) this task finishes, with its other open tasks, or null.</summary>
        Task<FinishHold?> FinishHoldAsync(TaskItem task, CancellationToken ct);
    }

    // `siblingsMoved`: the milestone's other open tasks were moved off it in this request (not yet saved).
    private sealed class StoredOpenWork(ITaskRepository tasks, bool siblingsMoved = false) : IOpenWork
    {
        public async Task<FinishHold?> FinishHoldAsync(TaskItem task, CancellationToken ct) =>
            await tasks.GetMilestoneFinishedByForUpdateAsync(task.Id, ct) is { } m && m.Status != MilestoneStatus.Reached
                ? new FinishHold(m.Id, m.Name, siblingsMoved ? [] : (await tasks.GetOpenMilestoneTasksForUpdateAsync(m.Id, task.Id, ct)).Select(t => t.Id).ToList())
                : null;

        public async Task<IReadOnlyCollection<int>> OpenBlockersAsync(TaskItem task, CancellationToken ct) =>
            await tasks.GetOpenBlockerIdsAsync(task.Id, ct);

        public async Task<IReadOnlyCollection<int>> OpenSubtasksAsync(TaskItem task, CancellationToken ct) =>
            await tasks.GetOpenSubtaskIdsAsync(task.Id, ct);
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

    // A PUT or PATCH follows the same status table as the move endpoints (see StatusMoves.RefusedEdit),
    // with the same 409 the endpoint would give. Done is left to the request's own validation.
    private static ServiceProblem? StatusEditRefused(TaskItem task, StatusType to) =>
        to != StatusType.Done && StatusMoves.RefusedEdit(task.Status, to) is { } move
            ? ServiceProblem.Conflict($"Task cannot be {move.Done}", $"Task {task.Id} is {task.Status}. {move.Allowed}")
            : null;

    private static ServiceProblem DoneIsLocked() => ServiceProblem.Conflict(
        "Task is Done",
        "A Done task is locked: it can't be edited, started, set to Waiting, sent for review or cancelled. Reopen it first (POST /api/tasks/{id}/reopen), " +
        "or follow up on it with a new task whose linkedTaskId is this task's id.");

    // Runs the checks a PUT body gets on a request built by the server: the attributes and
    // IValidatableObject rules MVC would apply, then the reference checks PUT makes. Returns null
    // when the update can be applied.
    private async Task<ServiceProblem?> CheckMergedUpdateAsync(int id, UpdateTaskRequest merged, CancellationToken ct,
        IReadOnlySet<int>? keptBlockers = null)
    {
        var errors = new ValidationErrors();
        if (!ValidateBody(merged, errors.Add))
            return errors.ToProblem();

        return await CheckReferencesAsync(id, merged, merged.Status, ct, keptBlockers);
    }

    // The checks MVC runs on a request body (the attributes, then IValidatableObject), for a body the server
    // built itself: a merged update, or a task of an import. Each problem goes to `add` by member name (empty
    // when the rule names none). Returns whether the body is valid.
    private static bool ValidateBody(object body, Action<string, string> add)
    {
        var results = new List<ValidationResult>();
        if (Validator.TryValidateObject(body, new ValidationContext(body), results, validateAllProperties: true))
            return true;

        foreach (var result in results)
            foreach (var member in result.MemberNames.DefaultIfEmpty(string.Empty))
                add(member, result.ErrorMessage ?? "Invalid value.");

        return false;
    }

    // The ids of the blockers a tracked task has now (its Dependencies must be loaded), taken before a
    // request is applied, so the checks and their rechecks after a failed save see the same set.
    private static HashSet<int> CurrentBlockers(TaskItem task) => task.Dependencies.Select(d => d.BlockedById).ToHashSet();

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
    private async Task<ServiceProblem?> CheckReferencesAsync(int? taskId, TaskInput input, StatusType status, CancellationToken ct,
        IReadOnlySet<int>? keptBlockers = null)
    {
        var errors = new ValidationErrors();
        await AddReferenceErrorsAsync(taskId, input, status, errors, ct, keptBlockers);
        return errors.IsEmpty ? null : errors.ToProblem();
    }

    // CheckReferencesAsync, adding to `errors`, so a create reports them together with its other problems.
    private async Task AddReferenceErrorsAsync(int? taskId, TaskInput input, StatusType status, ValidationErrors errors, CancellationToken ct,
        IReadOnlySet<int>? keptBlockers = null)
    {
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

        await CheckBlockersAsync(taskId, input.BlockedBy, errors, ct, keptBlockers);
    }

    // Checks just the blocked-by list of a request (SetBlockedBy). Returns null when it is fine.
    private async Task<ServiceProblem?> CheckBlockedByAsync(int taskId, IReadOnlyCollection<int>? blockedBy, CancellationToken ct,
        IReadOnlySet<int>? kept = null)
    {
        var errors = new ValidationErrors();
        await CheckBlockersAsync(taskId, blockedBy, errors, ct, kept);
        return errors.IsEmpty ? null : errors.ToProblem();
    }

    // Adds errors on BlockedBy: a task that blocks itself, ids that aren't tasks, and blockers that would
    // close a loop. `taskId` is null for a new task, which can neither block itself nor be blocked by a
    // task that depends on it, since nothing can depend on a task that doesn't exist yet.
    // Blockers the task already has (`kept`) are not checked again: the foreign key keeps them existing,
    // and they were checked when they were added. So a status move or an edit that leaves the list alone
    // never fails on it, and doesn't pay for the loop walk, even if two racing requests once made a loop.
    private async Task CheckBlockersAsync(int? taskId, IReadOnlyCollection<int>? blockedBy, ValidationErrors errors, CancellationToken ct,
        IReadOnlySet<int>? kept = null)
    {
        var wanted = (blockedBy ?? []).Distinct().Where(b => kept is null || !kept.Contains(b)).ToList();
        if (wanted.Count == 0) return;

        if (taskId is { } self && wanted.Remove(self))
            errors.Add(nameof(TaskInput.BlockedBy), "A task cannot be blocked by itself.");

        if (wanted.Count == 0) return;

        var found = await tasks.GetExistingTaskIdsAsync(wanted, ct);

        var missing = wanted.Except(found).Order().ToList();
        if (missing.Count > 0)
            errors.Add(nameof(TaskInput.BlockedBy), DoNotExist("Task", missing));

        // A blocker that this task already blocks, directly or through other tasks, would make a loop:
        // each would wait for the other for ever.
        if (taskId is { } id && found.Count > 0)
        {
            var blockedByThis = await tasks.GetTasksBlockedByAsync(id, ct);
            foreach (var looping in found.Where(blockedByThis.Contains).Order())
                errors.Add(nameof(TaskInput.BlockedBy),
                    $"Task {looping} is blocked by this task (directly or through other tasks), so it can't also block it: that would be a loop.");
        }
    }

    // A task about to be moved to InProgress (it isn't InProgress yet) can't have an open blocker in the
    // blocked-by list it will end up with. Returns the conflict, or null when it may go ahead.
    private async Task<ServiceProblem?> CheckNotBlockedAsync(
        TaskItem task, StatusType to, IReadOnlyCollection<int>? blockedBy, CancellationToken ct)
    {
        if (to != StatusType.InProgress || task.Status == StatusType.InProgress)
            return null;

        var ids = (blockedBy ?? []).Distinct().ToList();
        if (ids.Count == 0)
            return null;

        return await tasks.GetOpenTaskIdsAsync(ids, ct) is { Count: > 0 } open ? Blocked(open) : null;
    }

    private ServiceProblem Blocked(IReadOnlyCollection<int> openBlockers) => ServiceProblem.Conflict(
        "Task is blocked",
        $"It is blocked by open tasks: {shown.List(openBlockers)}. Finish or cancel them first, or take them off its blockedBy list.");

    // Adds an error on GroupIds naming the groups that don't exist.
    private async Task CheckGroupsExistAsync(IReadOnlyCollection<int>? groupIds, ValidationErrors errors, CancellationToken ct)
    {
        var wanted = (groupIds ?? []).Distinct().ToList();
        if (wanted.Count == 0) return;

        var found = await tasks.GetExistingGroupIdsAsync(wanted, ct);

        var missing = wanted.Except(found).Order().ToList();
        if (missing.Count == 0) return;

        errors.Add(nameof(TaskInput.GroupIds), DoNotExist("Group", missing));
    }

    // "Task 9 does not exist." or "Tasks 9, 12 do not exist."
    private static string DoNotExist(string noun, IReadOnlyList<int> missing) =>
        missing.Count == 1 ? $"{noun} {missing[0]} does not exist." : $"{noun}s {string.Join(", ", missing)} do not exist.";

    // "Task 9", or for one the caller can't see, no number at all.
    private string Named(int taskId) => shown.SeesTask(taskId) ? $"Task {taskId}" : "A private task";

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

            // A Done task can't take on new open work until it is reopened, and that goes for the whole
            // chain above: a Done grandparent can't have open work under a Cancelled parent either.
            // (A Cancelled or Done subtask is fine: it isn't open work.)
            if (row.Status == StatusType.Done && CannotBeUnderDone(status))
                return depth == 0
                    ? $"{Named(parentId)} is Done, so it can't take new open subtasks."
                    : $"{Named(id)}, above this task, is Done, so it can't take on open work. Reopen it first.";

            current = row.ParentId;
        }

        return null;
    }

    // Puts Done, InProgress, Waiting and InReview subtasks (at any depth) of each root back to ToDo, dropping the
    // wait of a Waiting one: it was about the occurrence that is over. Backlog and Cancelled ones
    // stay as they are: a cancelled step shouldn't come back every week. The roots themselves are left
    // alone, and the subtasks of all of them are read a level at a time together, not root by root.
    private async Task ResetSubtasksAsync(IReadOnlyCollection<int> rootIds, DateTime now, CancellationToken ct)
    {
        var seen = rootIds.ToHashSet();
        var level = rootIds.ToList();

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
