using TaskTracker.Api.Dtos;
using TaskTracker.Api.Http;
using TaskTracker.Api.Model;
using TaskTracker.Api.Repositories;

namespace TaskTracker.Api.Service;

/// <summary>
/// The rules for changing milestones: that names are unique within a group, that Reached is only reached by <see cref="ReachAsync"/>, and when a
/// milestone may be deleted. Each operation either saves its changes or saves nothing and returns
/// the <see cref="ServiceProblem"/> that stopped it.
/// </summary>
public class MilestoneWorkflow(IMilestoneRepository milestones, TimeProvider time, ITaskNames? names = null)
{
    // How messages name tasks: all of them, unless this is a write into another account's project.
    private readonly ITaskNames shown = names ?? new TaskNames();

    private const string What = "Milestone";

    private DateTime Now => time.GetLocalNow().DateTime;

    public async Task<ServiceResult<Milestone>> CreateAsync(MilestoneRequest request, CancellationToken ct = default)
    {
        if (await CheckRequestAsync(null, request, null, ct) is { } problem)
            return problem;

        var milestone = request.ToEntity();
        if (milestone.TargetDate is not null) milestone.TargetSetAt = Now;
        milestones.Add(milestone);

        // A sibling with the same name created, or the group deleted, since
        // the check above (a unique index or the group foreign key refuses it): the same conflict or
        // validation problem it gives now.
        if (await SaveGuard.SaveAsync(() => milestones.SaveChangesAsync(ct), null, What,
                recheck: () => CheckRequestAsync(null, request, null, ct)) is { } failed)
            return failed;

        return milestone;
    }

    /// <summary>
    /// Replaces the milestone's fields. With <paramref name="ifMatch"/>, only if the milestone still has
    /// that version (see <see cref="SaveGuard"/>). Taking a Reached milestone back to Planned or Active
    /// clears its ReachedAt.
    /// </summary>
    public async Task<ServiceResult<Milestone>> UpdateAsync(
        int id, MilestoneRequest request, string? ifMatch = null, CancellationToken ct = default)
    {
        var milestone = await milestones.GetForUpdateAsync(id, ct);
        if (milestone is null) return ServiceProblem.NotFound();

        if (!ETags.IfMatchAllows(ifMatch, milestone.RowVersion))
            return ServiceProblem.PreconditionFailed(What);

        var current = milestone.Status;
        if (await CheckRequestAsync(id, request, current, ct) is { } problem)
            return problem;

        var target = milestone.TargetDate;
        request.ApplyTo(milestone);
        if (milestone.TargetDate is null)
            milestone.TargetSetAt = null;
        else if (milestone.TargetDate != target)
            milestone.TargetSetAt = Now;

        // Always write the row, even when nothing changed, so the save checks the version read above.
        milestones.MarkChanged(milestone);
        if (await SaveGuard.SaveAsync(() => milestones.SaveChangesAsync(ct), ifMatch, What,
                recheck: () => CheckRequestAsync(id, request, current, ct)) is { } failed)
            return failed;

        return milestone;
    }

    /// <summary>Deletes the milestone. Refused while any task still points at it.</summary>
    public async Task<ServiceResult> DeleteAsync(int id, string? ifMatch = null, CancellationToken ct = default)
    {
        var milestone = await milestones.GetForUpdateAsync(id, ct);
        if (milestone is null) return ServiceProblem.NotFound();

        if (!ETags.IfMatchAllows(ifMatch, milestone.RowVersion))
            return ServiceProblem.PreconditionFailed(What);

        if (await DeleteBlockerAsync(id, ct) is { } blocked)
            return blocked;

        milestones.Remove(milestone);

        // A task assigned since the check above: the same conflict the check gives now.
        // Deleted by another request in the meantime: without If-Match that is simply a 404.
        if (await SaveGuard.SaveAsync(() => milestones.SaveChangesAsync(ct), ifMatch, What,
                recheck: () => DeleteBlockerAsync(id, ct),
                onConcurrency: async () => ifMatch is null && !await milestones.ExistsAsync(id, ct) ? ServiceProblem.NotFound() : null) is { } failed)
            return failed;

        return ServiceResult.Success();
    }

    /// <summary>
    /// Marks the milestone Reached (ReachedAt is the server's clock). Its open tasks, those that are neither
    /// Done nor Cancelled, move to <paramref name="moveOpenTasksTo"/>, or to the next milestone when that is
    /// null (see <see cref="IMilestoneRepository.FindNextAsync"/>); each moved task gets a Log note saying so.
    /// The milestone, the moved tasks and their notes are saved together, or not at all. Moving is an
    /// organisation change, like PUT /api/tasks/{id}/milestone: the tasks' version moves on, their UpdatedAt does not.
    /// Done and Cancelled tasks stay where they are. A milestone that is already Reached is returned unchanged.
    /// </summary>
    public async Task<ServiceResult<Milestone>> ReachAsync(
        int id, int? moveOpenTasksTo = null, string? ifMatch = null, CancellationToken ct = default)
    {
        var milestone = await milestones.GetForUpdateAsync(id, ct);
        if (milestone is null) return ServiceProblem.NotFound();

        if (!ETags.IfMatchAllows(ifMatch, milestone.RowVersion))
            return ServiceProblem.PreconditionFailed(What);

        // Already there: nothing to do, so retrying is harmless.
        if (milestone.Status == MilestoneStatus.Reached)
            return milestone;

        // A milestone with a finish task is reached by completing that task, which is checked like any completion.
        if (milestone.FinishTaskId is { } finishId && await milestones.GetTaskAsync(finishId, ct) is { } finish && StatusMoves.IsOpen(finish.Status))
            return ServiceProblem.Conflict(
                "Complete its finish task instead",
                shown.SeesTask(finishId)
                    ? $"Milestone {id} is reached by completing its finish task, task {finishId}: POST /api/tasks/{finishId}/complete " +
                        "(with moveOpenTasksTo when other tasks of the milestone are still open)."
                    : $"Milestone {id} is reached by completing its finish task, which is private: ask the project's owner.");

        if (moveOpenTasksTo is { } wanted && await CheckTargetAsync(id, wanted, ct) is { } badTarget)
            return badTarget;

        var now = Now;
        var open = await milestones.GetOpenTasksForUpdateAsync(id, ct);
        // Reaching moves the open tasks on, and a task someone may not see is not theirs to move.
        if (open.Any(t => !shown.SeesTask(t.Id)))
            return ServiceProblem.Conflict("Milestone has open tasks",
                $"Milestone {id} has open private tasks, so only the project's owner can reach it.");
        if (open.Count > 0)
        {
            var targetId = moveOpenTasksTo;
            if (targetId is null)
            {
                var next = await milestones.FindNextAsync(milestone.GroupId, id, milestone.TargetDate, ct);
                if (next is null)
                    return ServiceProblem.Conflict(
                        "Milestone has open tasks",
                        $"Milestone {id} still has {open.Count} open task(s) and there is no next milestone to move them to. " +
                        "Pass moveOpenTasksTo (the id of the milestone to move them to) in the body, or create another milestone first.");

                targetId = next.Id;
            }

            // The target is loaded tracked and written too, so its version is checked on save: if it is
            // reached (or changed) at the same moment, this save fails as a conflict instead of leaving
            // open tasks on a Reached milestone. A retry then sees its new state.
            var target = await milestones.GetForUpdateAsync(targetId.Value, ct);
            if (target is null || target.Status == MilestoneStatus.Reached)
                return (moveOpenTasksTo is not null ? await CheckTargetAsync(id, targetId.Value, ct) : null)
                    ?? ServiceProblem.Conflict("Milestone has changed", $"Milestone {targetId} changed while milestone {id} was being reached. Try again.");
            milestones.MarkChanged(target);

            foreach (var task in open)
            {
                task.MilestoneId = targetId;
                milestones.AddNote(new TaskNote
                {
                    TaskId = task.Id,
                    Body = MovedNote.For(milestone.Name),
                    Kind = NoteKind.Log,
                    CreatedAt = now,
                });
            }
        }

        milestone.Status = MilestoneStatus.Reached;
        milestone.ReachedAt = now; // the same clock reading as the notes on the moved tasks
        milestones.MarkChanged(milestone);

        // The target deleted since the check above (the foreign key refuses the move): the same validation
        // problem it gives now. Any other row changed under the save (the milestone or a task being moved)
        // saves nothing at all.
        if (await SaveGuard.SaveAsync(() => milestones.SaveChangesAsync(ct), ifMatch, What,
                recheck: async () => moveOpenTasksTo is { } t ? await CheckTargetAsync(id, t, ct) : null) is { } failed)
            return failed;

        return milestone;
    }

    // The conflict for a milestone that can't be deleted yet, or null when it can.
    private async Task<ServiceProblem?> DeleteBlockerAsync(int id, CancellationToken ct) =>
        await milestones.HasTasksAsync(id, ct)
            ? ServiceProblem.Conflict(
                "Milestone has tasks",
                "Move its tasks to another milestone, or take them off it, first.")
            : null;

    // Checks a create (milestoneId null) or update. `currentStatus` is the stored status of the milestone
    // being updated (null for a create). Invalid fields are validation problems, reported together; a name
    // a sibling already uses is a conflict. Null when fine.
    private async Task<ServiceProblem?> CheckRequestAsync(
        int? milestoneId, MilestoneRequest request, MilestoneStatus? currentStatus, CancellationToken ct)
    {
        var errors = new ValidationErrors();

        // Only POST /reach reaches a milestone. One that already is Reached may keep that status.
        if (request.Status == MilestoneStatus.Reached && currentStatus != MilestoneStatus.Reached)
            errors.Add(nameof(MilestoneRequest.Status),
                "A milestone is reached with POST /api/milestones/{id}/reach. Use Planned or Active here.");

        if (request.GroupId is { } groupId && !await milestones.GroupExistsAsync(groupId, ct))
            errors.Add(nameof(MilestoneRequest.GroupId), $"Group {groupId} does not exist.");

        if (request.FinishTaskId is { } finishId)
        {
            const string field = nameof(MilestoneRequest.FinishTaskId);
            var task = await milestones.GetTaskAsync(finishId, ct);
            if (task is null)
                errors.Add(field, $"Task {finishId} does not exist.");
            else if (milestoneId is null || task.MilestoneId != milestoneId)
                errors.Add(field, $"Task {finishId} does not point at this milestone. Give it this milestone first.");
            else if (task.Status == StatusType.Cancelled)
                errors.Add(field, $"Task {finishId} is Cancelled, so it can't finish the milestone.");
            else if (!string.IsNullOrWhiteSpace(task.Recurrence))
                errors.Add(field, $"Task {finishId} repeats, so completing it never makes it Done. Pick a task that doesn't repeat.");
        }

        if (!errors.IsEmpty) return errors.ToProblem();

        var name = request.Name.Trim();
        if (await milestones.NameTakenAsync(request.GroupId, name, milestoneId, ct))
            return ServiceProblem.Conflict(
                "Milestone name already used",
                $"A milestone called \"{name}\" already exists in the same group.");

        return null;
    }

    // Checks where the open tasks of milestone `id` are asked to go. Null when it can take them.
    private async Task<ServiceProblem?> CheckTargetAsync(int id, int target, CancellationToken ct)
    {
        const string field = nameof(ReachMilestoneRequest.MoveOpenTasksTo);

        if (target == id)
            return ServiceProblem.Validation(field, "A milestone's open tasks cannot be moved to the milestone itself.");

        var milestone = await milestones.GetAsync(target, ct);
        if (milestone is null)
            return ServiceProblem.Validation(field, $"Milestone {target} does not exist.");

        if (milestone.Status == MilestoneStatus.Reached)
            return ServiceProblem.Validation(field, $"Milestone {target} is already Reached, so it can't take open tasks.");

        return null;
    }
}
