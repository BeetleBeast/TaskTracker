using Microsoft.EntityFrameworkCore;
using TaskTracker.Api.Data;
using TaskTracker.Api.Dtos;
using TaskTracker.Api.Model;
using TaskTracker.Api.Repositories;
using TaskTracker.Api.Service;

namespace TaskTracker.Api.Infrastructure;

/// <summary>Whose rows a write is about. <see cref="Role"/> is null when they are the caller's own.</summary>
public sealed record Target(string? OwnerId, ProjectRole? Role);

/// <summary>What a write needs: any place in the project, a co-owner's, or the owner's.</summary>
public enum Need
{
    Edit,
    Manage,
    Own,
}

public enum RefKind
{
    Task,
    Group,
    Milestone,
}

/// <summary>An id a request names, with the field to report it on.</summary>
public sealed record Ref(string Field, RefKind Kind, int Id);

/// <summary>
/// A change made ready to run: the ids it names, to be checked, and the caller's private groups it files the task in
/// (null when the change says nothing about groups, or the task is the caller's own).
/// </summary>
public sealed record Adapted(List<Ref> Refs, List<int>? Filings);

/// <summary>
/// The one way into a write once something is shared. It checks what the caller may do there and that every id the
/// request names is one they see and belongs to the same account as what is being written, then runs the ordinary
/// workflow as that account, seeing only that account's rows. So today's rules apply unchanged, and nothing can join two
/// accounts' things.
/// </summary>
public sealed class SharedAccess(TaskDbContext db, ICurrentUser currentUser, TaskNames names)
{
    // With nothing shared with the caller or by them, every row they can see is their own, and the workflow's own
    // checks are all there is to check.
    private AccessScope? Sharing => db.Access is { Groups.Count: > 0 } access ? access : null;

    private Target Mine => new(currentUser.Id, null);

    /// <summary>The caller's own list.</summary>
    public Target Own() => Mine;

    /// <summary>Whose task this is, or null when the caller may not see it.</summary>
    public async Task<Target?> OfTaskAsync(int id, CancellationToken ct)
    {
        if (Sharing is not { } access) return Mine;

        var task = await db.Tasks.Where(t => t.Id == id).Select(t => new { t.OwnerId }).SingleOrDefaultAsync(ct);
        if (task is null) return null;
        return task.OwnerId == currentUser.Id ? Mine : new Target(task.OwnerId, access.Tasks[id]);
    }

    /// <summary>Whose group this is, or null when the caller may not see it.</summary>
    public async Task<Target?> OfGroupAsync(int id, CancellationToken ct)
    {
        if (Sharing is not { } access) return Mine;

        var group = await db.Groups.Where(g => g.Id == id).Select(g => new { g.OwnerId }).SingleOrDefaultAsync(ct);
        if (group is null) return null;
        return group.OwnerId == currentUser.Id ? Mine : new Target(group.OwnerId, access.Groups[id]);
    }

    /// <summary>Whose milestone this is, or null when the caller may not see it.</summary>
    public async Task<Target?> OfMilestoneAsync(int id, CancellationToken ct)
    {
        if (Sharing is not { } access) return Mine;

        var milestone = await db.Milestones.Where(m => m.Id == id).Select(m => new { m.OwnerId, m.GroupId }).SingleOrDefaultAsync(ct);
        if (milestone is null) return null;
        return milestone.OwnerId == currentUser.Id ? Mine : new Target(milestone.OwnerId, access.Groups[milestone.GroupId!.Value]);
    }

    /// <summary>Whose a new group or milestone will be: the group it goes in decides, else it is the caller's.</summary>
    public async Task<Target> OfPlaceAsync(int? groupId, CancellationToken ct) =>
        groupId is { } id && await OfGroupAsync(id, ct) is { } place ? place : Mine;

    /// <summary>
    /// What changing or moving a group needs beyond its role: only the owner moves one into or out of a project, and no
    /// project goes inside another. Puts back the parent of a shared group, which its members can't see to send.
    /// </summary>
    public async Task<ServiceProblem?> AdaptGroupAsync(Target target, int id, GroupRequest request, CancellationToken ct)
    {
        if (Sharing is not { } access) return null;

        var current = await db.Groups.Where(g => g.Id == id).Select(g => new { g.ParentId }).SingleOrDefaultAsync(ct);
        if (current is null) return null;

        if (target.Role is { } role)
        {
            if (!Allows(role, Need.Manage)) return Refused(Need.Manage);

            var isProject = access.ProjectOf[id] == id;
            if (isProject && request.ParentId is null && current.ParentId is { } above && !access.Groups.ContainsKey(above))
                request.ParentId = above;

            var moved = request.ParentId != current.ParentId;
            var stays = request.ParentId is { } to && access.ProjectOf.TryGetValue(to, out var project) && project == access.ProjectOf[id];
            // A parent the caller can't see is left to the check of the ids, which says it does not exist.
            var seen = request.ParentId is not { } asked || await db.Groups.AnyAsync(g => g.Id == asked && g.OwnerId == target.OwnerId, ct);
            if (moved && seen && (isProject || !stays)) return ServiceProblem.Forbidden("Only the project's owner may move it there.");
            return null;
        }

        if (request.ParentId is { } parent && parent != current.ParentId && access.ProjectOf.TryGetValue(parent, out var into))
        {
            var tree = new GroupTree(await db.Groups.Select(g => new GroupLink(g.Id, g.ParentId)).ToListAsync(ct));
            var moving = tree.SubtreeOf(id).ToHashSet();
            // Into its own subtree is a loop, which the workflow reports.
            if (!moving.Contains(into) && moving.Any(g => access.ProjectOf.TryGetValue(g, out var own) && own == g))
                return ServiceProblem.Validation(nameof(GroupRequest.ParentId),
                    "A shared group can't go inside another shared project: a subtree has one set of members.");
        }
        return null;
    }

    /// <summary>Whether this group is the shared group itself, which only the owner may delete.</summary>
    public bool IsProject(int groupId) => Sharing is { } access && access.ProjectOf.TryGetValue(groupId, out var project) && project == groupId;

    /// <summary>Whether anything is shared by or with the caller.</summary>
    public bool Involved => Sharing is not null;

    /// <summary>
    /// For a co-owner: a milestone stays in its project (moving it out is the owner's), and the finish task they can't
    /// see stays when they send none.
    /// </summary>
    public async Task<ServiceProblem?> AdaptMilestoneAsync(Target target, int id, MilestoneRequest request, CancellationToken ct)
    {
        if (target.Role is not { } role || Sharing is not { } access) return null;
        if (!Allows(role, Need.Manage)) return Refused(Need.Manage);

        var current = await db.Milestones.Where(m => m.Id == id).Select(m => new { m.GroupId, m.FinishTaskId }).SingleOrDefaultAsync(ct);
        if (current?.GroupId is not { } from) return null;

        var seen = request.GroupId is not { } asked || await db.Groups.AnyAsync(g => g.Id == asked && g.OwnerId == target.OwnerId, ct);
        if (seen && !(request.GroupId is { } to && access.ProjectOf.TryGetValue(to, out var project) && project == access.ProjectOf[from]))
            return ServiceProblem.Forbidden("Only the project's owner may move a milestone out of it.");

        if (request.FinishTaskId is null && current.FinishTaskId is { } finish && !await db.Tasks.AnyAsync(t => t.Id == finish, ct))
            request.FinishTaskId = finish;
        return null;
    }

    /// <summary>A write that answers with no value, such as a delete.</summary>
    public async Task<ServiceResult> RunAsync(Target target, Need need, Func<Task<ServiceResult>> work, CancellationToken ct)
    {
        var result = await RunAsync<bool>(target, need, [], async () => (await work()).Problem is { } problem ? problem : true, ct);
        return result.Problem is { } refused ? refused : ServiceResult.Success();
    }

    /// <summary>
    /// Whose a new task will be: decided by where it is placed, its parent or else a group of another account's
    /// project. What it is blocked by, links to or is aimed at never decides it.
    /// </summary>
    public async Task<Target> OfNewTaskAsync(int? parentId, IReadOnlyCollection<int>? groupIds, CancellationToken ct)
    {
        if (Sharing is not { } access) return Mine;

        if (parentId is { } parent && await OfTaskAsync(parent, ct) is { } ofParent) return ofParent;

        var ids = (groupIds ?? []).ToList();
        var theirs = ids.Count == 0 ? null : await db.Groups
            .Where(g => ids.Contains(g.Id) && g.OwnerId != currentUser.Id)
            .OrderBy(g => g.Id)
            .Select(g => new { g.Id, g.OwnerId })
            .FirstOrDefaultAsync(ct);
        return theirs is null ? Mine : new Target(theirs.OwnerId, access.Groups[theirs.Id]);
    }

    /// <summary><see cref="RunAsync"/> for a write on one task: not seeing it is a 404.</summary>
    public async Task<ServiceResult<T>> OnTaskAsync<T>(
        int id, Need need, IReadOnlyList<Ref> refs, Func<Task<ServiceResult<T>>> work, CancellationToken ct)
    {
        if (await OfTaskAsync(id, ct) is not { } target) return ServiceProblem.NotFound();
        return await RunAsync(target, need, refs, work, ct, () => HeldByTaskAsync(id, ct));
    }

    /// <summary>
    /// Checks the role and the ids, then runs <paramref name="work"/> as the target's account. An id the written thing
    /// already has in the same field (<paramref name="held"/>) is not refused: the request only leaves it as it is.
    /// </summary>
    public async Task<ServiceResult<T>> RunAsync<T>(
        Target target, Need need, IReadOnlyList<Ref> refs, Func<Task<ServiceResult<T>>> work, CancellationToken ct,
        Func<Task<HashSet<(string Field, int Id)>>>? held = null)
    {
        if (Sharing is not { } access) return await work();

        if (!Allows(target.Role, need)) return Refused(need);

        if (await CheckRefsAsync(target.OwnerId, refs, held, ct) is { } problem) return problem;

        var theirs = target.OwnerId != currentUser.Id;
        if (theirs)
            names.Limit(access.Tasks.Keys.ToHashSet(), await db.Milestones.Select(m => m.Id).ToHashSetAsync(ct));
        // Seeing nothing shared, the work can't read, renumber or write a row of anybody else's.
        db.ClearAccess();
        if (theirs)
            currentUser.ActAs(target.OwnerId);
        try
        {
            return await work();
        }
        finally
        {
            if (theirs)
            {
                currentUser.ActAs(null);
                names.Lift();
            }
            // The write may have changed what is in a project, and the answer is read as the caller.
            await db.LoadAccessAsync(ct);
        }
    }

    /// <summary>A change to one task, with what the request says made ready by <paramref name="adapt"/> first.</summary>
    public async Task<ServiceResult<TaskItem>> ChangeTaskAsync(
        int id, Func<Target, Task<ServiceResult<Adapted>>> adapt, Func<Task<ServiceResult<TaskItem>>> work, CancellationToken ct)
    {
        if (await OfTaskAsync(id, ct) is not { } target) return ServiceProblem.NotFound();

        var adapted = await adapt(target);
        if (adapted.Problem is { } problem) return problem;

        var (refs, filings) = adapted.Value!;
        return await WithFilingsAsync(filings, task => task.Id,
            () => RunAsync(target, Need.Edit, refs, work, ct, () => HeldByTaskAsync(id, ct)), ct);
    }

    /// <summary>
    /// Runs <paramref name="write"/> and, when it works, files the task it wrote in the caller's private groups:
    /// both or neither.
    /// </summary>
    public async Task<ServiceResult<T>> WithFilingsAsync<T>(
        List<int>? filings, Func<T, int> taskId, Func<Task<ServiceResult<T>>> write, CancellationToken ct)
    {
        if (filings is null) return await write();

        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var result = await write();
        if (result.Problem is not null) return result;

        // Read as the caller, so these are their own filings only.
        var id = taskId(result.Value!);
        var mine = await db.Filings.Where(f => f.TaskId == id).ToListAsync(ct);
        db.Filings.RemoveRange(mine.Where(f => !filings.Contains(f.GroupId)));
        db.Filings.AddRange(filings.Except(mine.Select(f => f.GroupId)).Select(groupId => new TaskFiling { TaskId = id, GroupId = groupId }));
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return result;
    }

    /// <summary>A create (<paramref name="taskId"/> null) or a full update, which says everything about where the task sits.</summary>
    public async Task<ServiceResult<Adapted>> AdaptAsync(Target target, int? taskId, TaskInput request, CancellationToken ct)
    {
        var placing = new Placing
        {
            SetsParent = true,
            ParentId = request.ParentId,
            SetsLink = true,
            LinkedTaskId = request.LinkedTaskId,
            SetsMilestone = true,
            MilestoneId = request.MilestoneId,
            GroupIds = taskId is null ? request.GroupIds : request.GroupIds ?? [],
            BlockedBy = taskId is null ? request.BlockedBy : request.BlockedBy ?? [],
        };
        var adapted = await AdaptAsync(target, taskId, placing, ct);
        if (adapted.Succeeded && target.Role is not null)
        {
            request.ParentId = placing.ParentId;
            request.LinkedTaskId = placing.LinkedTaskId;
            request.MilestoneId = placing.MilestoneId;
            request.GroupIds = placing.GroupIds;
            request.BlockedBy = placing.BlockedBy;
        }
        return adapted;
    }

    /// <summary>A partial update: only what it sets.</summary>
    public async Task<ServiceResult<Adapted>> AdaptAsync(Target target, int taskId, TaskPatchRequest patch, CancellationToken ct)
    {
        var placing = new Placing
        {
            SetsParent = patch.IsSet(nameof(TaskPatchRequest.ParentId)),
            ParentId = patch.ParentId,
            SetsLink = patch.IsSet(nameof(TaskPatchRequest.LinkedTaskId)),
            LinkedTaskId = patch.LinkedTaskId,
            SetsMilestone = patch.IsSet(nameof(TaskPatchRequest.MilestoneId)),
            MilestoneId = patch.MilestoneId,
            GroupIds = patch.IsSet(nameof(TaskPatchRequest.GroupIds)) ? patch.GroupIds ?? [] : null,
            BlockedBy = patch.IsSet(nameof(TaskPatchRequest.BlockedBy)) ? patch.BlockedBy ?? [] : null,
        };
        var adapted = await AdaptAsync(target, taskId, placing, ct);
        if (adapted.Succeeded && target.Role is not null)
        {
            // Setting a property marks it as sent, so only what was sent is written back.
            if (placing.SetsParent) patch.ParentId = placing.ParentId;
            if (placing.SetsLink) patch.LinkedTaskId = placing.LinkedTaskId;
            if (placing.SetsMilestone) patch.MilestoneId = placing.MilestoneId;
            if (placing.GroupIds is not null) patch.GroupIds = placing.GroupIds;
            if (placing.BlockedBy is not null) patch.BlockedBy = placing.BlockedBy;
        }
        return adapted;
    }

    public async Task<ServiceResult<Adapted>> AdaptAsync(Target target, int taskId, SetTaskGroupsRequest request, CancellationToken ct)
    {
        var placing = new Placing { GroupIds = request.GroupIds };
        var adapted = await AdaptAsync(target, taskId, placing, ct);
        if (adapted.Succeeded) request.GroupIds = placing.GroupIds!;
        return adapted;
    }

    public async Task<ServiceResult<Adapted>> AdaptAsync(Target target, int taskId, SetTaskMilestoneRequest request, CancellationToken ct)
    {
        var placing = new Placing { SetsMilestone = true, MilestoneId = request.MilestoneId };
        var adapted = await AdaptAsync(target, taskId, placing, ct);
        if (adapted.Succeeded) request.MilestoneId = placing.MilestoneId;
        return adapted;
    }

    public async Task<ServiceResult<Adapted>> AdaptAsync(Target target, int taskId, SetTaskBlockedByRequest request, CancellationToken ct)
    {
        var placing = new Placing { BlockedBy = request.BlockedBy };
        var adapted = await AdaptAsync(target, taskId, placing, ct);
        if (adapted.Succeeded) request.BlockedBy = placing.BlockedBy!;
        return adapted;
    }

    // In another account's project: takes the caller's private groups out of the request (they become filings), refuses
    // a change that would take the task out of the project, and puts back what the caller could not see to send.
    private async Task<ServiceResult<Adapted>> AdaptAsync(Target target, int? taskId, Placing placing, CancellationToken ct)
    {
        List<int>? filings = null;
        if (target.Role is not null && placing.GroupIds is { } wanted)
        {
            var split = await SplitGroupsAsync(wanted, ct);
            if (split.Problem is { } shared) return shared;
            (placing.GroupIds, filings) = split.Value;
        }

        // What is checked is what the caller sent, not what is put back below.
        var refs = Refs(
            placing.SetsParent ? placing.ParentId : null, placing.SetsLink ? placing.LinkedTaskId : null,
            placing.SetsMilestone ? placing.MilestoneId : null, placing.GroupIds, placing.BlockedBy);

        if (target.Role is not null)
        {
            var leaving = taskId is { } id
                ? await MergeHiddenAsync(target.OwnerId, id, placing, ct)
                : await CheckNewPlaceAsync(target.OwnerId, placing, ct);
            if (leaving is not null) return leaving;
        }

        return new Adapted(refs, filings);
    }

    // The caller's own groups among those asked for are filings; the rest must be the project's.
    private async Task<ServiceResult<(List<int> Project, List<int> Filings)>> SplitGroupsAsync(List<int> wanted, CancellationToken ct)
    {
        var mine = currentUser.Id;
        var own = await db.Groups.Where(g => wanted.Contains(g.Id) && g.OwnerId == mine).Select(g => g.Id).OrderBy(id => id).ToListAsync(ct);
        var shared = own.Where(Sharing!.Groups.ContainsKey).ToList();
        if (shared.Count > 0)
            return ServiceProblem.Validation(nameof(TaskInput.GroupIds),
                $"Group {shared[0]} is shared. Only a group of your own that you share with nobody can hold a shared task.");

        return (wanted.Except(own).ToList(), own);
    }

    // Puts back the parent, link, milestone, blockers and groups the caller may not see and so could not send. Returns
    // the problem when the change would move the task: only the owner changes which projects it is in.
    private async Task<ServiceProblem?> MergeHiddenAsync(string? ownerId, int id, Placing placing, CancellationToken ct)
    {
        var current = await db.Tasks.Where(t => t.Id == id)
            .Select(t => new { t.ParentId, t.LinkedTaskId, t.MilestoneId }).SingleOrDefaultAsync(ct);
        if (current is null) return null;

        var blockers = await db.Dependencies.IgnoreQueryFilters().Where(d => d.TaskId == id).Select(d => d.BlockedById).ToListAsync(ct);
        var groups = await db.TaskGroups.IgnoreQueryFilters().Where(m => m.TaskId == id).Select(m => m.GroupId).ToListAsync(ct);
        var taskRefs = blockers.Concat(new[] { current.ParentId, current.LinkedTaskId }.OfType<int>()).ToList();
        var seenTasks = await db.Tasks.Where(t => taskRefs.Contains(t.Id)).Select(t => t.Id).ToHashSetAsync(ct);
        var seenGroups = await db.Groups.Where(g => groups.Contains(g.Id)).Select(g => g.Id).ToHashSetAsync(ct);

        var before = await ProjectsAsync(ownerId, [], id, ct);
        var after = before;
        if (placing.SetsParent || placing.GroupIds is not null)
        {
            after = await ProjectsAsync(
                ownerId, placing.GroupIds ?? groups, placing.SetsParent ? placing.ParentId : current.ParentId, ct);
            if (!after.SetEquals(before))
                return Stays(placing.GroupIds is null ? nameof(TaskInput.ParentId) : nameof(TaskInput.GroupIds));
        }
        if (placing.SetsMilestone && placing.MilestoneId != current.MilestoneId
            && await IsOutsideAsync(ownerId, placing.MilestoneId, after, ct))
            return Stays(nameof(TaskInput.MilestoneId));

        if (placing.SetsParent && placing.ParentId is null && current.ParentId is { } hiddenParent && !seenTasks.Contains(hiddenParent))
            placing.ParentId = hiddenParent;
        if (placing.SetsLink && placing.LinkedTaskId is null && current.LinkedTaskId is { } hiddenLink && !seenTasks.Contains(hiddenLink))
            placing.LinkedTaskId = hiddenLink;
        if (placing.SetsMilestone && placing.MilestoneId is null && current.MilestoneId is { } milestone
            && !await db.Milestones.AnyAsync(m => m.Id == milestone, ct))
            placing.MilestoneId = milestone;
        if (placing.BlockedBy is not null)
            placing.BlockedBy = placing.BlockedBy.Union(blockers.Where(b => !seenTasks.Contains(b))).ToList();
        if (placing.GroupIds is not null)
            placing.GroupIds = placing.GroupIds.Union(groups.Where(g => !seenGroups.Contains(g))).ToList();

        return null;
    }

    // What a request says about where a task sits. A null list and an unset flag say nothing.
    private sealed class Placing
    {
        public bool SetsParent { get; set; }
        public int? ParentId { get; set; }
        public bool SetsLink { get; set; }
        public int? LinkedTaskId { get; set; }
        public bool SetsMilestone { get; set; }
        public int? MilestoneId { get; set; }
        public List<int>? GroupIds { get; set; }
        public List<int>? BlockedBy { get; set; }
    }

    /// <summary>
    /// A batch over tasks that may be several accounts': once per account, inside one transaction, so it is still all or
    /// nothing. The tasks come back in the order asked for.
    /// </summary>
    public async Task<ServiceResult<IReadOnlyList<TaskItem>>> RunPerOwnerAsync(
        IReadOnlyCollection<int> ids, string field,
        Func<IReadOnlyCollection<int>, Task<ServiceResult<IReadOnlyList<TaskItem>>>> work, CancellationToken ct)
    {
        if (Sharing is not { } access) return await work(ids);

        var wanted = ids.Distinct().ToList();
        var owners = await db.Tasks.Where(t => wanted.Contains(t.Id)).ToDictionaryAsync(t => t.Id, t => t.OwnerId, ct);
        var missing = wanted.Where(id => !owners.ContainsKey(id)).Order().ToList();
        if (missing.Count > 0)
            return ServiceProblem.Validation(field, DoNotExist(RefKind.Task, missing));

        var batches = wanted.GroupBy(id => owners[id]).ToList();
        await using var transaction = batches.Count > 1 ? await db.Database.BeginTransactionAsync(ct) : null;

        var done = new Dictionary<int, TaskItem>();
        foreach (var batch in batches)
        {
            var theirs = batch.ToList();
            var target = batch.Key == currentUser.Id ? Mine : new Target(batch.Key, access.Tasks[theirs[0]]);
            var result = await RunAsync(target, Need.Edit, [], () => work(theirs), ct);
            if (result.Problem is { } problem) return problem;
            foreach (var task in result.Value!)
                done[task.Id] = task;
        }

        if (transaction is not null)
            await transaction.CommitAsync(ct);
        return wanted.Select(id => done[id]).ToList();
    }

    /// <summary>
    /// A copy made in another account's project has to land in it: with no place asked for, it goes under the
    /// template's parent when the template is in the project only through that parent. Null when the place is fine.
    /// </summary>
    public async Task<ServiceProblem?> KeepCopyInProjectAsync(Target target, int templateId, CopyTaskRequest request, CancellationToken ct)
    {
        if (target.Role is null || Sharing is not { } access) return null;

        if (request.ParentId is null && request.GroupIds is { Count: 0 })
            return ServiceProblem.Validation(nameof(CopyTaskRequest.GroupIds), "A copy of a shared task stays in its project.");

        var projectGroups = access.GroupIds;
        if (request.ParentId is null && request.GroupIds is null
            && !await db.TaskGroups.AnyAsync(m => m.TaskId == templateId && projectGroups.Contains(m.GroupId), ct))
            request.ParentId = await db.Tasks.Where(t => t.Id == templateId).Select(t => t.ParentId).SingleOrDefaultAsync(ct);

        // The copy keeps the template's groups unless it says otherwise, and lands in no project the template isn't in.
        var groups = request.GroupIds
            ?? await db.TaskGroups.IgnoreQueryFilters().Where(m => m.TaskId == templateId).Select(m => m.GroupId).ToListAsync(ct);
        var from = await ProjectsAsync(target.OwnerId, [], templateId, ct);
        if (!(await ProjectsAsync(target.OwnerId, groups, request.ParentId, ct)).IsSubsetOf(from))
            return Stays(request.GroupIds is null ? nameof(CopyTaskRequest.ParentId) : nameof(CopyTaskRequest.GroupIds));
        return await IsOutsideAsync(target.OwnerId, request.MilestoneId, from, ct) ? Stays(nameof(CopyTaskRequest.MilestoneId)) : null;
    }

    /// <summary>
    /// The open tasks a completion (of <paramref name="taskId"/>) or a reached milestone moves on stay in its project.
    /// </summary>
    public async Task<ServiceProblem?> KeepOpenTasksInProjectAsync(
        Target target, int? moveTo, int? taskId, int? milestoneId, CancellationToken ct)
    {
        if (target.Role is null || Sharing is null || moveTo is null) return null;

        var groups = await db.Milestones.Where(m => m.Id == milestoneId && m.GroupId != null).Select(m => m.GroupId!.Value).ToListAsync(ct);
        var from = await ProjectsAsync(target.OwnerId, groups, taskId, ct);
        return await IsOutsideAsync(target.OwnerId, moveTo, from, ct) ? Stays(nameof(CompletionRequest.MoveOpenTasksTo)) : null;
    }

    // A new task in another account's project goes where its parent is, or into one project: never into a second one.
    private async Task<ServiceProblem?> CheckNewPlaceAsync(string? ownerId, Placing placing, CancellationToken ct)
    {
        var into = await ProjectsAsync(ownerId, placing.GroupIds ?? [], null, ct);
        var above = await ProjectsAsync(ownerId, [], placing.ParentId, ct);
        if (above.Count > 0 ? !into.IsSubsetOf(above) : into.Count > 1)
            return Stays(nameof(TaskInput.GroupIds));

        return await IsOutsideAsync(ownerId, placing.MilestoneId, above.Count > 0 ? above : into, ct)
            ? Stays(nameof(TaskInput.MilestoneId))
            : null;
    }

    // The owner's shared projects, of those the caller sees, that a task with these groups under this parent is in.
    // A parent the caller can't see is in none of them, or they would see it.
    private async Task<HashSet<int>> ProjectsAsync(string? ownerId, IEnumerable<int> groupIds, int? parentId, CancellationToken ct)
    {
        var access = Sharing!;
        var groups = groupIds.ToList();
        var walked = new HashSet<int>();
        while (parentId is { } parent && walked.Add(parent))
        {
            var row = await db.Tasks.Where(t => t.Id == parent && t.OwnerId == ownerId)
                .Select(t => new { t.ParentId }).SingleOrDefaultAsync(ct);
            if (row is null) break;
            groups.AddRange(await db.TaskGroups.IgnoreQueryFilters()
                .Where(m => m.TaskId == parent).Select(m => m.GroupId).ToListAsync(ct));
            parentId = row.ParentId;
        }

        var owned = await db.Groups.Where(g => groups.Contains(g.Id) && g.OwnerId == ownerId).Select(g => g.Id).ToListAsync(ct);
        return owned.Where(access.ProjectOf.ContainsKey).Select(g => access.ProjectOf[g]).ToHashSet();
    }

    // Whether this milestone belongs to a shared project that is none of these.
    private async Task<bool> IsOutsideAsync(string? ownerId, int? milestoneId, HashSet<int> projects, CancellationToken ct)
    {
        if (milestoneId is not { } id) return false;

        var group = await db.Milestones.Where(m => m.Id == id && m.OwnerId == ownerId).Select(m => m.GroupId).SingleOrDefaultAsync(ct);
        return group is { } g && Sharing!.ProjectOf.TryGetValue(g, out var project) && !projects.Contains(project);
    }

    private static ServiceProblem Stays(string field) => ServiceProblem.Validation(field, "A shared task stays in its project.");

    public static List<Ref> Refs(
        int? parent = null, int? linked = null, int? milestone = null, IEnumerable<int>? groups = null, IEnumerable<int>? blockers = null)
    {
        var refs = new List<Ref>();
        if (parent is { } p) refs.Add(new(nameof(TaskInput.ParentId), RefKind.Task, p));
        if (linked is { } l) refs.Add(new(nameof(TaskInput.LinkedTaskId), RefKind.Task, l));
        if (milestone is { } m) refs.Add(new(nameof(TaskInput.MilestoneId), RefKind.Milestone, m));
        refs.AddRange((groups ?? []).Select(id => new Ref(nameof(TaskInput.GroupIds), RefKind.Group, id)));
        refs.AddRange((blockers ?? []).Select(id => new Ref(nameof(TaskInput.BlockedBy), RefKind.Task, id)));
        return refs;
    }

    private static ServiceProblem Refused(Need need) => ServiceProblem.Forbidden(need == Need.Own
        ? "Only the project's owner may do this."
        : "Only the project's owner or a co-owner may do this.");

    private static bool Allows(ProjectRole? role, Need need) => role is not { } has || need switch
    {
        Need.Edit => true,
        Need.Manage => has >= ProjectRole.CoOwner,
        _ => has == ProjectRole.Owner,
    };

    private async Task<ServiceProblem?> CheckRefsAsync(
        string? ownerId, IReadOnlyList<Ref> refs, Func<Task<HashSet<(string Field, int Id)>>>? held, CancellationToken ct)
    {
        var errors = new ValidationErrors();
        HashSet<(string Field, int Id)>? kept = null;

        foreach (var group in refs.GroupBy(r => (r.Field, r.Kind)))
        {
            var ids = group.Select(r => r.Id).Distinct().ToList();
            var found = group.Key.Kind switch
            {
                RefKind.Task => await db.Tasks.Where(t => ids.Contains(t.Id) && t.OwnerId == ownerId).Select(t => t.Id).ToListAsync(ct),
                RefKind.Group => await db.Groups.Where(g => ids.Contains(g.Id) && g.OwnerId == ownerId).Select(g => g.Id).ToListAsync(ct),
                _ => await db.Milestones.Where(m => ids.Contains(m.Id) && m.OwnerId == ownerId).Select(m => m.Id).ToListAsync(ct),
            };

            var missing = ids.Except(found).Order().ToList();
            if (missing.Count > 0 && held is not null)
            {
                kept ??= await held();
                missing.RemoveAll(id => kept.Contains((group.Key.Field, id)));
            }
            if (missing.Count > 0)
                errors.Add(group.Key.Field, DoNotExist(group.Key.Kind, missing));
        }

        return errors.IsEmpty ? null : errors.ToProblem();
    }

    // Everything the task points at, hidden or not: only asked once the task is known to be visible.
    private async Task<HashSet<(string Field, int Id)>> HeldByTaskAsync(int id, CancellationToken ct)
    {
        var held = new HashSet<(string Field, int Id)>();
        var task = await db.Tasks.Where(t => t.Id == id).Select(t => new { t.ParentId, t.LinkedTaskId, t.MilestoneId }).SingleOrDefaultAsync(ct);
        if (task?.ParentId is { } parent) held.Add((nameof(TaskInput.ParentId), parent));
        if (task?.LinkedTaskId is { } linked) held.Add((nameof(TaskInput.LinkedTaskId), linked));
        if (task?.MilestoneId is { } milestone) held.Add((nameof(TaskInput.MilestoneId), milestone));
        foreach (var blocker in await db.Dependencies.IgnoreQueryFilters().Where(d => d.TaskId == id).Select(d => d.BlockedById).ToListAsync(ct))
            held.Add((nameof(TaskInput.BlockedBy), blocker));
        foreach (var groupId in await db.TaskGroups.IgnoreQueryFilters().Where(m => m.TaskId == id).Select(m => m.GroupId).ToListAsync(ct))
            held.Add((nameof(TaskInput.GroupIds), groupId));
        return held;
    }

    // The same words the workflow uses for an id that names nothing.
    private static string DoNotExist(RefKind kind, IReadOnlyList<int> missing) =>
        missing.Count == 1 ? $"{kind} {missing[0]} does not exist." : $"{kind}s {string.Join(", ", missing)} do not exist.";
}
