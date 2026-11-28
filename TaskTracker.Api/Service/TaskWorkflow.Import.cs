using System.Text.Json;
using TaskTracker.Api.Dtos;
using TaskTracker.Api.Model;

namespace TaskTracker.Api.Service;

/// <summary>What an import created: the tasks in the order of the response, the id of each key, and how many groups and milestones it added.</summary>
public sealed record ImportOutcome(IReadOnlyList<TaskItem> Tasks, IReadOnlyDictionary<string, TaskItem> Keys, int GroupsCreated, int MilestonesCreated);

// Importing a tree of tasks, all or nothing. Each task is checked and built exactly as POST /api/tasks checks and builds
// one (ValidateBody, CheckNewTaskDates and StageNew are shared with CreateAsync); what a create looks up by id (its
// parent, groups, milestone, blockers) is instead resolved inside the import: the parent is the task it is nested in,
// groups and milestones are found by name (ImportNames), blockers by key. Like a bulk complete, the whole batch is
// staged in memory and saved once, or not at all.
public partial class TaskWorkflow
{
    private const string TasksField = "tasks";
    private const int MaxKeyLength = 100;

    /// <summary>
    /// Creates every task of <paramref name="request"/> (subtasks at every level) in one save, or none. Every problem
    /// of every task is reported in one validation problem, keyed by the path of the field in the body
    /// (tasks[2].subtasks[0].title). Subtasks keep the order sent (their ranks), and the top-level tasks go last in
    /// the top-level list, in order. Reads a fixed number of times however many tasks there are: the groups and the
    /// milestones once each (when any are named) and the last top-level rank.
    /// </summary>
    public async Task<ServiceResult<ImportOutcome>> ImportAsync(ImportRequest request, CancellationToken ct = default)
    {
        var errors = new ValidationErrors();
        var nodes = Flatten(request.Tasks, errors);
        if (!errors.IsEmpty)
            return errors.ToProblem();

        var now = Now;
        foreach (var node in nodes)
            CheckImportedTask(node, now, errors);

        CheckKeys(nodes, errors);

        var names = await ResolveNamesAsync(nodes, request.CreateMissing, errors, ct);

        if (!errors.IsEmpty)
            return errors.ToProblem();

        foreach (var group in names.NewGroups)
            tasks.AddGroup(group);
        foreach (var milestone in names.NewMilestones)
            tasks.AddMilestone(milestone);

        var nextTopRank = await tasks.NextRankAsync(null, ct);
        foreach (var node in nodes) // parents come before their subtasks
        {
            var create = node.Request;
            create.ParentId = node.Parent?.TempId;
            create.GroupIds = node.GroupIds.ToList();
            create.MilestoneId = node.MilestoneId;
            create.BlockedBy = node.Blockers.Select(b => b.TempId).ToList();

            var task = node.Task = StageNew(create, node.TempId, now);
            if (node.Parent is null)
            {
                task.Rank = nextTopRank;
                nextTopRank = Ranks.Last(nextTopRank);
            }
            else
            {
                task.Rank = Ranks.At(node.Place);
            }

            foreach (var note in node.Source.Notes ?? [])
            {
                NoteWorkflow.BodyProblem(note!.Body, out var body);
                tasks.AddNote(new TaskNote { TaskId = node.TempId, Body = body, Kind = note.Kind, CreatedAt = TaskMappings.AsFloating(note.CreatedAt) ?? now });
            }
        }

        // One save for everything. A group or milestone that another request created or deleted meanwhile (a unique
        // index or foreign key refuses the save): the names are looked up again, so the answer is the 400 they give now,
        // or, if they are all fine now, the usual conflict to retry.
        if (await SaveGuard.SaveAsync(() => tasks.SaveChangesAsync(ct), null, What, recheck: async () =>
            {
                var again = new ValidationErrors();
                await ResolveNamesAsync(nodes, request.CreateMissing, again, ct);
                return again.IsEmpty ? null : again.ToProblem();
            }) is { } failed)
            return failed;

        var keys = nodes.Where(n => n.Key is not null).ToDictionary(n => n.Key!, n => n.Task!, StringComparer.Ordinal);
        return new ImportOutcome(ResponseOrder(nodes).Select(n => n.Task!).ToList(), keys, names.NewGroups.Count, names.NewMilestones.Count);
    }

    // One task of the import: where it is in the body, what it becomes, and what the import resolved for it.
    private sealed class ImportNode(ImportTaskRequest source, string path, ImportNode? parent, int place, int index)
    {
        public ImportTaskRequest Source { get; } = source;

        /// <summary>Where it is in the body, e.g. tasks[2].subtasks[0]: the prefix of every problem with it.</summary>
        public string Path { get; } = path;

        public ImportNode? Parent { get; } = parent;

        /// <summary>Its place among its siblings, counting from 0.</summary>
        public int Place { get; } = place;

        /// <summary>Its place in the whole import, parents before subtasks, counting from 0.</summary>
        public int Index { get; } = index;

        /// <summary>The stand-in id the rows staged with it point at, until the save gives it its real one.</summary>
        public int TempId => -(Index + 1);

        public CreateTaskRequest Request { get; } = source.ToCreateRequest();

        public List<ImportNode> Children { get; } = [];

        /// <summary>Its key, when it has a usable one.</summary>
        public string? Key { get; set; }

        public List<int> GroupIds { get; } = [];

        public int? MilestoneId { get; set; }

        public List<ImportNode> Blockers { get; } = [];

        public TaskItem? Task { get; set; }

        public IEnumerable<ImportNode> Ancestors()
        {
            for (var above = Parent; above is not null; above = above.Parent)
                yield return above;
        }

        /// <summary>The path of one of its fields as the body spells it, e.g. tasks[2].title for the member Title.</summary>
        public string Field(string member) =>
            member.Length == 0 ? Path : $"{Path}.{JsonNamingPolicy.CamelCase.ConvertName(member)}";
    }

    // Every task of the import, parents before their subtasks (the body read depth first), or the problems with its
    // shape: no tasks, too many, a null entry, or subtasks nested deeper than an import allows.
    private static List<ImportNode> Flatten(List<ImportTaskRequest?>? top, ValidationErrors errors)
    {
        if (top is null || top.Count == 0)
        {
            errors.Add(TasksField, "Send at least one task.");
            return [];
        }

        // Counted first, so a body that is far too big isn't checked task by task.
        var total = 0;
        var pending = new Stack<List<ImportTaskRequest?>>([top]);
        while (pending.Count > 0)
            foreach (var task in pending.Pop().Where(t => t is not null))
            {
                total++;
                if (task!.Subtasks is { Count: > 0 } subtasks) pending.Push(subtasks);
            }

        if (total > ImportRequest.MaxTasks)
        {
            errors.Add(TasksField, $"An import can create at most {ImportRequest.MaxTasks} tasks, counting subtasks at every level; this one has {total}.");
            return [];
        }

        var nodes = new List<ImportNode>(total);
        void Walk(List<ImportTaskRequest?> list, string prefix, ImportNode? parent, int depth)
        {
            var place = 0;
            for (var i = 0; i < list.Count; i++)
            {
                var path = $"{prefix}[{i}]";
                if (list[i] is not { } source)
                {
                    errors.Add(path, "A task can't be null.");
                    continue;
                }

                if (depth > ImportRequest.MaxDepth)
                {
                    errors.Add(path, $"Subtasks can nest at most {ImportRequest.MaxDepth} levels below a top-level task.");
                    continue;
                }

                var node = new ImportNode(source, path, parent, place++, nodes.Count);
                nodes.Add(node);
                parent?.Children.Add(node);

                if (source.Subtasks is { Count: > 0 } subtasks)
                    Walk(subtasks, $"{path}.subtasks", node, depth + 1);
            }
        }

        Walk(top, TasksField, null, 0);
        return nodes;
    }

    // The checks of one task that need nothing outside the import: everything a create checks on its body and its
    // dates, that it isn't open work under a Done task, and its notes. (How many groups it names is counted once they
    // are resolved: see ResolveNamesAsync.)
    private static void CheckImportedTask(ImportNode node, DateTime now, ValidationErrors errors)
    {
        void Add(string member, string message) => errors.Add(node.Field(member), message);

        ValidateBody(node.Request, Add);
        CheckNewTaskDates(node.Request, now, Add);

        var status = node.Request.Status;
        if (CannotBeUnderDone(status) && node.Ancestors().FirstOrDefault(a => a.Request.Status == StatusType.Done) is { } done)
            Add(nameof(ImportTaskRequest.Status),
                $"{done.Path}, above this task, is Done, so this task can't be {status}: a Done task can't have open work. Make it Done or Cancelled, or the task above it open.");

        if (node.Source.Notes is not { } notes) return;

        if (notes.Count > ImportNoteRequest.MaxPerTask)
            Add(nameof(ImportTaskRequest.Notes), $"A task of an import can have at most {ImportNoteRequest.MaxPerTask} notes.");

        for (var i = 0; i < notes.Count; i++)
        {
            var path = $"{node.Path}.notes[{i}]";
            if (notes[i] is not { } note)
                errors.Add(path, "A note can't be null.");
            else if (NoteWorkflow.BodyProblem(note.Body, out _) is { } problem)
                errors.Add($"{path}.body", problem);
            else if (note.CreatedAt > now + FutureTolerance)
                errors.Add($"{path}.createdAt", "A note's createdAt can't be in the future.");
        }
    }

    // Keys and blockedBy: each key used once, each blocker the key of another task of the import, no loops, and a task
    // that starts InProgress not blocked by one that is open. Fills in each node's Key and Blockers.
    private static void CheckKeys(List<ImportNode> nodes, ValidationErrors errors)
    {
        var byKey = new Dictionary<string, ImportNode>(StringComparer.Ordinal);
        foreach (var node in nodes)
        {
            if (node.Source.Key is not { } key) continue;

            var field = node.Field(nameof(ImportTaskRequest.Key));
            if (string.IsNullOrWhiteSpace(key))
                errors.Add(field, "A key can't be empty: leave it out instead.");
            else if (key.Length > MaxKeyLength)
                errors.Add(field, $"A key can be at most {MaxKeyLength} characters.");
            else if (byKey.TryGetValue(key, out var other))
                errors.Add(field, $"The key '{key}' is already the key of {other.Path}: each key can be used once in an import.");
            else
                byKey[key] = node;

            if (byKey.GetValueOrDefault(key) == node)
                node.Key = key;
        }

        var mustGoBefore = new List<(int Before, int After)>();
        foreach (var node in nodes)
        {
            if (node.Source.BlockedBy is not { } blockedBy) continue;

            var field = node.Field(nameof(ImportTaskRequest.BlockedBy));
            if (TaskInput.TooManyBlockers(blockedBy.Distinct(StringComparer.Ordinal).Count()) is { } tooMany)
                errors.Add(field, tooMany);

            foreach (var key in blockedBy.Distinct(StringComparer.Ordinal))
            {
                if (string.IsNullOrWhiteSpace(key))
                    errors.Add(field, "A key in blockedBy can't be empty.");
                else if (!byKey.TryGetValue(key, out var blocker))
                    errors.Add(field, $"No task of this import has the key '{key}'.");
                else if (blocker == node)
                    errors.Add(field, "A task cannot be blocked by itself.");
                else
                {
                    node.Blockers.Add(blocker);
                    mustGoBefore.Add((blocker.Index, node.Index));
                }
            }
        }

        // A loop of blockers could never be worked through: none of them could ever be started or completed.
        var (_, stuck) = BatchOrder.Sort(nodes.Select(n => n.Index).ToList(), mustGoBefore);
        foreach (var index in stuck)
            errors.Add(nodes[index].Field(nameof(ImportTaskRequest.BlockedBy)),
                "It is in a loop of tasks of this import that block each other (or is blocked by a task in one): none of them could ever be started.");

        foreach (var node in nodes.Where(n => n.Request.Status == StatusType.InProgress))
            if (node.Blockers.Where(b => StatusMoves.IsOpen(b.Request.Status)).Select(b => b.Path).ToList() is { Count: > 0 } open)
                errors.Add(node.Field(nameof(ImportTaskRequest.Status)), StartsBlocked(open));
    }

    // Finds every group and milestone the tasks name (two queries in all, and none when nothing is named), filling in
    // each node's GroupIds and MilestoneId, and adds a problem for each name that stands for none, and for a task that
    // ends up in too many groups (counted once resolved: spellings of one group count once). Returns what it found,
    // with the groups and milestones to create. ImportNames is given every name first, so what it plans does not depend
    // on the order the tasks are in.
    private async Task<ImportNames> ResolveNamesAsync(List<ImportNode> nodes, bool createMissing, ValidationErrors errors, CancellationToken ct)
    {
        var groupNames = nodes.SelectMany(n => n.Source.Groups ?? []).ToList();
        var milestoneNames = nodes.Select(n => n.Source.Milestone).Where(m => m is not null).ToList();

        // Temporary ids after the tasks' own, so no two staged rows share one.
        var nextId = -(nodes.Count + 1);
        var names = new ImportNames(
            groupNames.Count > 0 || milestoneNames.Count > 0 ? await tasks.GetGroupNamesAsync(ct) : [],
            milestoneNames.Count > 0 ? await tasks.GetMilestoneNamesAsync(ct) : [],
            createMissing,
            () => nextId--,
            groupNames,
            milestoneNames);

        foreach (var node in nodes)
        {
            node.GroupIds.Clear();
            foreach (var name in node.Source.Groups ?? [])
            {
                var match = names.Group(name);
                if (match.Problem is { } problem)
                    errors.Add(node.Field(nameof(ImportTaskRequest.Groups)), problem);
                else if (!node.GroupIds.Contains(match.Id))
                    node.GroupIds.Add(match.Id);
            }

            if (TaskInput.TooManyGroups(node.GroupIds.Count) is { } tooMany)
                errors.Add(node.Field(nameof(ImportTaskRequest.Groups)), tooMany);

            node.MilestoneId = null;
            if (node.Source.Milestone is { } milestone)
            {
                var match = names.Milestone(milestone);
                if (match.Problem is { } problem)
                    errors.Add(node.Field(nameof(ImportTaskRequest.Milestone)), problem);
                else
                    node.MilestoneId = match.Id;
            }
        }

        return names;
    }

    // The order of the response: the top-level tasks as sent, then the subtasks of each of them in turn, depth first.
    private static IEnumerable<ImportNode> ResponseOrder(List<ImportNode> nodes)
    {
        var top = nodes.Where(n => n.Parent is null).ToList();
        foreach (var node in top)
            yield return node;

        static IEnumerable<ImportNode> Below(ImportNode node)
        {
            foreach (var child in node.Children)
            {
                yield return child;
                foreach (var deeper in Below(child))
                    yield return deeper;
            }
        }

        foreach (var node in top)
            foreach (var below in Below(node))
                yield return below;
    }
}
