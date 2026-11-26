using TaskTracker.Api.Dtos;
using TaskTracker.Api.Repositories;

namespace TaskTracker.Api.Service;

/// <summary>
/// The rules for changing groups: where a group may be nested, that sibling names are unique,
/// and when a group may be deleted. Each operation either saves its changes or saves nothing
/// and returns the <see cref="ServiceProblem"/> that stopped it.
/// </summary>
public class GroupWorkflow(IGroupRepository groups)
{
    // Guards the parent-loop check against bad data; real trees are nowhere near this deep.
    public const int MaxNesting = 1000;

    public async Task<ServiceResult<GroupWithCount>> CreateAsync(GroupRequest request, CancellationToken ct = default)
    {
        if (await CheckRequestAsync(null, request, ct) is { } problem)
            return problem;

        var group = request.ToEntity();
        groups.Add(group);
        await groups.SaveChangesAsync(ct);

        return new GroupWithCount(group, 0);
    }

    public async Task<ServiceResult<GroupWithCount>> UpdateAsync(int id, GroupRequest request, CancellationToken ct = default)
    {
        var group = await groups.GetForUpdateAsync(id, ct);
        if (group is null) return ServiceProblem.NotFound();

        if (await CheckRequestAsync(id, request, ct) is { } problem)
            return problem;

        request.ApplyTo(group);
        await groups.SaveChangesAsync(ct);

        return new GroupWithCount(group, await groups.CountTasksAsync(id, ct));
    }

    /// <summary>Deletes the group. Refused while it still has subgroups or tasks directly in it.</summary>
    public async Task<ServiceResult> DeleteAsync(int id, CancellationToken ct = default)
    {
        var group = await groups.GetForUpdateAsync(id, ct);
        if (group is null) return ServiceProblem.NotFound();

        if (await groups.HasSubgroupsAsync(id, ct))
            return ServiceProblem.Conflict(
                "Group has subgroups",
                "Delete or move its subgroups first, or archive the group instead.");

        if (await groups.HasTasksAsync(id, ct))
            return ServiceProblem.Conflict(
                "Group has tasks",
                "Take its tasks out of the group first, or archive the group instead.");

        groups.Remove(group);
        await groups.SaveChangesAsync(ct);

        return ServiceResult.Success();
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
