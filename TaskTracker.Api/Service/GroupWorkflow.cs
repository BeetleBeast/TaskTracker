using TaskTracker.Api.Dtos;
using TaskTracker.Api.Http;
using TaskTracker.Api.Repositories;

namespace TaskTracker.Api.Service;

/// <summary>
/// The rules for changing groups: where a group may be nested, that sibling names are unique,
/// and when a group may be deleted (not while it has subgroups, tasks or milestones). Each operation either saves its changes or saves nothing
/// and returns the <see cref="ServiceProblem"/> that stopped it.
/// </summary>
public class GroupWorkflow(IGroupRepository groups)
{
    // Guards the parent-loop check against bad data; real trees are nowhere near this deep.
    public const int MaxNesting = 1000;

    private const string What = "Group";

    public async Task<ServiceResult<GroupWithCount>> CreateAsync(GroupRequest request, CancellationToken ct = default)
    {
        if (await CheckRequestAsync(null, request, ct) is { } problem)
            return problem;

        var group = request.ToEntity();
        groups.Add(group);

        // A sibling with the same name created, or the parent deleted, since the check above
        // (IX_Groups_OwnerId_ParentId_Name or the parent foreign key refuses it): the same conflict or
        // validation problem it gives now.
        if (await SaveGuard.SaveAsync(() => groups.SaveChangesAsync(ct), null, What,
                recheck: () => CheckRequestAsync(null, request, ct)) is { } failed)
            return failed;

        return new GroupWithCount(group, new GroupTaskCount(0, 0));
    }

    /// <summary>
    /// Replaces the group's fields. With <paramref name="ifMatch"/>, only if the group still has that
    /// version (see <see cref="SaveGuard"/>).
    /// </summary>
    public async Task<ServiceResult<GroupWithCount>> UpdateAsync(
        int id, GroupRequest request, string? ifMatch = null, CancellationToken ct = default)
    {
        var group = await groups.GetForUpdateAsync(id, ct);
        if (group is null) return ServiceProblem.NotFound();

        if (!ETags.IfMatchAllows(ifMatch, group.RowVersion))
            return ServiceProblem.PreconditionFailed(What);

        if (await CheckRequestAsync(id, request, ct) is { } problem)
            return problem;

        request.ApplyTo(group);

        // Always write the row, even when nothing changed, so the save checks the version read above.
        groups.MarkChanged(group);
        if (await SaveGuard.SaveAsync(() => groups.SaveChangesAsync(ct), ifMatch, What,
                recheck: () => CheckRequestAsync(id, request, ct)) is { } failed)
            return failed;

        var milestones = await groups.GetMilestonesAsync([id], ct);
        return new GroupWithCount(group, await groups.CountTasksAsync(id, ct)) { Milestones = milestones.GetValueOrDefault(id) };
    }

    /// <summary>Deletes the group. Refused while it still has subgroups or tasks directly in it.</summary>
    public async Task<ServiceResult> DeleteAsync(int id, string? ifMatch = null, CancellationToken ct = default)
    {
        var group = await groups.GetForUpdateAsync(id, ct);
        if (group is null) return ServiceProblem.NotFound();

        if (!ETags.IfMatchAllows(ifMatch, group.RowVersion))
            return ServiceProblem.PreconditionFailed(What);

        if (await DeleteBlockerAsync(id, ct) is { } blocked)
            return blocked;

        groups.Remove(group);

        // A subgroup or task added since the check above: the same conflict the check gives now.
        // Deleted by another request in the meantime: without If-Match that is simply a 404.
        if (await SaveGuard.SaveAsync(() => groups.SaveChangesAsync(ct), ifMatch, What,
                recheck: () => DeleteBlockerAsync(id, ct),
                onConcurrency: async () => ifMatch is null && !await groups.ExistsAsync(id, ct) ? ServiceProblem.NotFound() : null) is { } failed)
            return failed;

        return ServiceResult.Success();
    }

    // The conflict for a group that can't be deleted yet, or null when it can.
    private async Task<ServiceProblem?> DeleteBlockerAsync(int id, CancellationToken ct)
    {
        if (await groups.HasSubgroupsAsync(id, ct))
            return ServiceProblem.Conflict(
                "Group has subgroups",
                "Delete or move its subgroups first, or archive the group instead.");

        if (await groups.HasTasksAsync(id, ct))
            return ServiceProblem.Conflict(
                "Group has tasks",
                "Take its tasks out of the group first, or archive the group instead.");

        if (await groups.HasMilestonesAsync(id, ct))
            return ServiceProblem.Conflict(
                "Group has milestones",
                "Delete its milestones, or move them to another group, first, or archive the group instead.");

        return null;
    }

    // Checks a create (groupId null) or update. A bad parent is a validation problem on ParentId
    // and is reported on its own; a name that a sibling already uses is a conflict. Returns null
    // when the request is fine.
    private async Task<ServiceProblem?> CheckRequestAsync(int? groupId, GroupRequest request, CancellationToken ct)
    {
        if (request.ParentId is { } parentId && await CheckParentAsync(groupId, parentId, ct) is { } parentProblem)
            return ServiceProblem.Validation(nameof(GroupRequest.ParentId), parentProblem);

        var name = request.Name.Trim();
        return await groups.NameTakenAsync(request.ParentId, name, groupId, ct)
            ? ServiceProblem.Conflict(
                "Group name already used",
                $"A group called \"{name}\" already exists under the same parent.")
            : null;
    }

    // Returns a message if `parentId` can't be the parent of `groupId` (null groupId = new group).
    private async Task<string?> CheckParentAsync(int? groupId, int parentId, CancellationToken ct)
    {
        // Walk up from the proposed parent. Meeting the group itself on the way means a loop.
        int? current = parentId;
        for (var depth = 0; current is { } id; depth++)
        {
            if (id == groupId)
                return id == parentId
                    ? "A group cannot be its own parent."
                    : "That group is one of this group's own subgroups, which would create a loop.";

            if (depth > MaxNesting)
                return "Groups are nested too deeply.";

            var row = await groups.GetParentLinkAsync(id, ct);

            if (row is null)
                return depth == 0 ? $"Group {parentId} does not exist." : null;

            current = row.ParentId;
        }

        return null;
    }
}
