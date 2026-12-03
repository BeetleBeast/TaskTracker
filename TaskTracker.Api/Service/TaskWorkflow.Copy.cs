using System.Text.Json;
using TaskTracker.Api.Dtos;
using TaskTracker.Api.Model;

namespace TaskTracker.Api.Service;

// Copying a task tree (a template is any ordinary task tree), with its dates moved to a new anchor. The copies are
// built as creates (a CreateTaskRequest each) and staged exactly as an import stages its tasks (StageNewAt: negative
// temporary ids, parents before their subtasks, one save), after the same body and date checks (ValidateBody and
// CheckNewTaskDates). The template is only read, never tracked or changed.
public partial class TaskWorkflow
{
    /// <summary>
    /// Copies task <paramref name="id"/> and, unless <paramref name="request"/> says otherwise, its whole tree of subtasks
    /// as new tasks, in one save (all of them or none). The tasks come back root first, then depth first. Cancelled
    /// subtasks are left out, with everything under them. Status: Backlog stays, everything else becomes ToDo, and the
    /// wait is dropped. Dates move by (new anchor - template's anchor), see <see cref="CopyTaskRequest"/>, and so does the UNTIL
    /// of a recurrence rule (<see cref="TaskService.ShiftUntil"/>). Blocked-by links between copied tasks point at the copies;
    /// links to tasks that were not copied but are below the root (a dropped Cancelled subtree, or every subtask without
    /// <see cref="CopyTaskRequest.IncludeSubtasks"/>) are left out, since those stay open in the template and would block the
    /// copy for good; the others (tasks outside the root's subtree) are kept as they are. Reads the template once, in a few
    /// queries (one per level of subtasks, and a fixed number for the rest); if it changes meanwhile, the copy is
    /// whatever was read.
    /// </summary>
    public async Task<ServiceResult<IReadOnlyList<TaskItem>>> CopyAsync(int id, CopyTaskRequest request, CancellationToken ct = default)
    {
        var tree = await tasks.GetTreeToCopyAsync(id, request.IncludeSubtasks, CopyTaskRequest.MaxTasks, ct);
        if (tree is null) return ServiceProblem.NotFound();

        if (tree.TooMany)
            return ServiceProblem.Validation(nameof(CopyTaskRequest.IncludeSubtasks),
                $"A copy can create at most {CopyTaskRequest.MaxTasks} tasks, counting the task itself and its subtasks at every level (Cancelled subtasks are not copied); this tree has more. " +
                "Copy a smaller part of it, or send includeSubtasks: false.");

        var nodes = CopyNodes(tree.Tasks);
        var errors = new ValidationErrors();

        var delta = await CopyShiftAsync(request, nodes, errors, ct);
        await CheckCopyReferencesAsync(request, CopyStatus(nodes[0].Source.Status), errors, ct);

        var now = Now;
        if (errors.IsEmpty)
        {
            var copyOf = nodes.ToDictionary(n => n.Source.Id, n => n.TempId);
            foreach (var node in nodes) // parents come before their subtasks
            {
                var create = node.Request = BuildCopy(node, request, delta);
                create.ParentId = node.Parent?.TempId ?? request.ParentId;
                create.BlockedBy = node.Source.Dependencies
                    .Where(d => !tree.DroppedBlockers.Contains(d.BlockedById))
                    .Select(d => copyOf.GetValueOrDefault(d.BlockedById, d.BlockedById))
                    .ToList();
            }

            // Reported once, not per date: a move that long takes every date of a big tree out of range.
            if (delta is { } by && nodes.Any(n => n.ShiftFailed))
                errors.Add(nameof(CopyTaskRequest.AnchorDate),
                    FormattableString.Invariant($"Moving the dates by {Math.Round(by.TotalDays, 2)} days would take some of them, or the UNTIL of a recurrence, out of range."));
        }

        if (errors.IsEmpty)
            foreach (var node in nodes)
            {
                // The same checks a create gets. A stored task passes them: what can fail is the root's own title.
                ValidateBody(node.Request!, (member, message) => errors.Add(node.Field(member), message));
                CheckNewTaskDates(node.Request!, now, (member, message) => errors.Add(node.Field(member), message));
            }

        if (!errors.IsEmpty)
            return errors.ToProblem();

        var rootRank = await tasks.NextRankAsync(request.ParentId, ct);
        foreach (var node in nodes)
            node.Task = StageNewAt(node.Request!, node.TempId, node.Parent is null ? rootRank : Ranks.At(node.Place), now);

        // One save for everything. A parent, group or milestone deleted since the checks above (a foreign key refuses the
        // save): the checks are made again, so the answer is the 400 they give now, or, if they are all fine, the usual
        // conflict to retry (a group or blocker of the template deleted meanwhile).
        if (await SaveGuard.SaveAsync(() => tasks.SaveChangesAsync(ct), null, What, recheck: async () =>
            {
                var again = new ValidationErrors();
                await CheckCopyReferencesAsync(request, nodes[0].Task!.Status, again, ct);
                await CheckMilestoneExistsAsync(request.MilestoneId, again, ct);
                return again.IsEmpty ? null : again.ToProblem();
            }) is { } failed)
            return failed;

        return nodes.Select(n => n.Task!).ToList();
    }

    // The status of the copy of a task: Backlog stays Backlog (an idea, not committed to), everything else is open work
    // to be done again: ToDo. (A Done task is a finished step of the template; a Waiting one has no wait yet.)
    private static StatusType CopyStatus(StatusType status) => status == StatusType.Backlog ? StatusType.Backlog : StatusType.ToDo;

    // One task of the copy: the template task it is made from, and where it goes.
    private sealed class CopyNode(TaskItem source, string path, CopyNode? parent, int place, int index)
    {
        public TaskItem Source { get; } = source;

        /// <summary>
        /// How its errors are named: tasks[7].member, 7 being its id in the template. The root's too, so a problem of
        /// stored data can't be mistaken for one of the request body (which are named by the bare member).
        /// </summary>
        public string Path { get; } = path;

        public CopyNode? Parent { get; } = parent;

        /// <summary>Its place among its siblings, counting from 0.</summary>
        public int Place { get; } = place;

        /// <summary>Its place in the whole copy, parents before subtasks (depth first), counting from 0.</summary>
        public int Index { get; } = index;

        /// <summary>The stand-in id the rows staged with it point at, until the save gives it its real one.</summary>
        public int TempId => -(Index + 1);

        public CreateTaskRequest? Request { get; set; }

        public TaskItem? Task { get; set; }

        /// <summary>Set when moving its dates (or the UNTIL of its rule) went out of range.</summary>
        public bool ShiftFailed { get; set; }

        public string Field(string member) =>
            member.Length == 0 ? Path : $"{Path}.{JsonNamingPolicy.CamelCase.ConvertName(member)}";
    }

    // The tasks to copy depth first, the root (found[0]) first, siblings in their manual order (rank, then id).
    private static List<CopyNode> CopyNodes(List<TaskItem> found)
    {
        var childrenOf = found.Skip(1).GroupBy(t => t.ParentId!.Value)
            .ToDictionary(g => g.Key, g => g.OrderBy(t => t.Rank).ThenBy(t => t.Id).ToList());

        var nodes = new List<CopyNode>(found.Count);
        void Walk(TaskItem task, CopyNode? parent, int place)
        {
            var node = new CopyNode(task, $"tasks[{task.Id}]", parent, place, nodes.Count);
            nodes.Add(node);

            var children = childrenOf.GetValueOrDefault(task.Id) ?? [];
            for (var i = 0; i < children.Count; i++)
                Walk(children[i], node, i);
        }

        Walk(found[0], null, 0);
        return nodes;
    }

    // The copy of a template task as a create, before its parent and blockers are filled in: the same fields a create
    // has, with the dates (and the UNTIL of the rule) moved. Not copied: notes, the completion log and count, createdAt and completedAt (a new task
    // is created now), the wait (a copy is never Waiting), and linkedTaskId (the copy follows up on nothing).
    private static CreateTaskRequest BuildCopy(CopyNode node, CopyTaskRequest request, TimeSpan? delta)
    {
        var source = node.Source;
        var isRoot = node.Parent is null;

        DateTime? Shift(DateTime? date)
        {
            if (date is not { } value || delta is not { } by) return date;

            try
            {
                return value + by;
            }
            catch (ArgumentOutOfRangeException)
            {
                node.ShiftFailed = true;
                return date;
            }
        }

        // The rule as stored, its UNTIL (if any) moved with the dates: a copy due in 2027 must not end in 2026.
        string? ShiftRule(string? rule)
        {
            if (rule is null || delta is not { } by) return rule;

            if (TaskService.ShiftUntil(rule, by) is { } shifted) return shifted;

            node.ShiftFailed = true;
            return rule;
        }

        return new CreateTaskRequest
        {
            Title = isRoot && request.Title is { } title ? title.Trim() : source.Title,
            Description = source.Description,
            Status = CopyStatus(source.Status),
            Priority = source.Priority,
            Tags = source.Tags.ToList(),
            Links = source.Links.ToDtos(),
            GroupIds = isRoot && request.GroupIds is { } groupIds ? groupIds.ToList() : source.Memberships.Select(m => m.GroupId).ToList(),
            MilestoneId = request.MilestoneId ?? source.MilestoneId,
            DueDate = Shift(source.DueDate),
            ScheduledDate = Shift(source.ScheduledDate),
            Recurrence = ShiftRule(source.Recurrence),
            RepeatFrom = source.RepeatFrom,
            Reminders = source.Reminders.ToDtos(),
            // Each copy is a fresh start: the progress is 0, with the target and unit kept. Without either there is
            // nothing to measure, so none is kept (a unit without a progress or a target would be refused).
            Progress = source.ProgressTarget is null && source.ProgressUnit is null ? null : 0m,
            ProgressTarget = source.ProgressTarget,
            ProgressUnit = source.ProgressUnit,
            Assignee = source.Assignee,
            Location = source.Location,
            Latitude = source.Latitude,
            Longitude = source.Longitude,
        };
    }

    // How far the dates move: the new anchor minus the template's. Null when they stay. Problems with the anchors, and
    // a milestone that doesn't exist, go to `errors`.
    private async Task<TimeSpan?> CopyShiftAsync(CopyTaskRequest request, List<CopyNode> nodes, ValidationErrors errors, CancellationToken ct)
    {
        var root = nodes[0].Source;

        var milestoneIds = new[] { request.MilestoneId, root.MilestoneId }.OfType<int>().Distinct().ToList();
        var targets = milestoneIds.Count > 0 ? await tasks.GetMilestoneTargetDatesAsync(milestoneIds, ct) : [];

        if (request.MilestoneId is { } wanted && !targets.ContainsKey(wanted))
            errors.Add(nameof(CopyTaskRequest.MilestoneId), $"Milestone {wanted} does not exist.");

        // Nothing to move when the template has no dates, so then no anchor is needed.
        if (!nodes.Any(n => n.Source.DueDate is not null || n.Source.ScheduledDate is not null))
            return null;

        // The new anchor: the date asked for, else the target date of the milestone.
        DateTime? newAnchor;
        string asked;
        if (TaskMappings.AsFloating(request.AnchorDate) is { } anchorDate)
        {
            (newAnchor, asked) = (anchorDate, nameof(CopyTaskRequest.AnchorDate));
        }
        else
        {
            (newAnchor, asked) = (request.MilestoneId is { } m ? targets.GetValueOrDefault(m) : null, nameof(CopyTaskRequest.MilestoneId));
            if (newAnchor is null && request.MilestoneId is { } known && targets.ContainsKey(known))
                errors.Add(asked,
                    $"Milestone {known} has no targetDate, so the dates of the copy have nothing to move to. Send anchorDate, or give the milestone a targetDate first.");
        }

        if (newAnchor is null)
            return null; // no move asked for: the dates are copied as they are

        // The template's anchor: its root's milestone target, else the root's own due date, else its scheduled date.
        var oldAnchor = root.MilestoneId is { } rootMilestone && targets.GetValueOrDefault(rootMilestone) is { } rootTarget
            ? rootTarget
            : root.DueDate ?? root.ScheduledDate;

        if (oldAnchor is null)
        {
            errors.Add(asked,
                $"Task {root.Id} has no anchor to move the dates from: it has no milestone with a targetDate, no dueDate and no scheduledDate. " +
                "Give it one (its subtasks' dates move by the same amount), or copy without anchorDate and milestoneId to keep the dates as they are.");
            return null;
        }

        return newAnchor.Value - oldAnchor.Value;
    }

    // What the copy points at has to be a valid place: the parent (for an open task) and the groups of the root.
    // (The groups and blockers of the template tasks exist, as the foreign keys keep them so; the milestone is
    // checked with the dates, since that needs its target date anyway.)
    private async Task CheckCopyReferencesAsync(CopyTaskRequest request, StatusType rootStatus, ValidationErrors errors, CancellationToken ct)
    {
        if (request.ParentId is { } parentId && await CheckParentAsync(null, parentId, rootStatus, ct) is { } parentProblem)
            errors.Add(nameof(CopyTaskRequest.ParentId), parentProblem);

        await CheckGroupsExistAsync(request.GroupIds, errors, ct);
    }
}
