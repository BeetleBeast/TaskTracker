using TaskTracker.Api.Dtos;
using TaskTracker.Api.Model;
using TaskTracker.Api.Repositories;

namespace TaskTracker.Api.Service;

// Operations on several tasks at once. Each task gets exactly what the single operation gives it (the
// per-task work is shared: see FinishInMemoryAsync), and the whole batch is saved together or not at all.
public partial class TaskWorkflow
{
    private const string BatchRefused = "Some tasks cannot be completed";

    /// <summary>
    /// Completes every task in <paramref name="ids"/> (duplicates merged) in one save, each exactly as
    /// <see cref="CompleteAsync"/> would complete it, with the same optional <paramref name="note"/> on every
    /// completion-log entry. All or nothing: an id that is not a task is a validation problem, a task
    /// that can't be completed is a conflict that lists every such task and why, and either way nothing is saved.
    /// <para>
    /// A task's open subtasks and open blockers that are in the batch don't stop it: the batch is worked
    /// through children before parents and blockers before what they block, and what it has completed
    /// counts as done. Tasks that wait for each other in a loop can't be ordered and are refused. A
    /// recurring task that moves on resets its subtasks after the whole batch is completed, so a subtask
    /// completed in the batch goes back to ToDo (its log entry stays).
    /// </para>
    /// <para>
    /// No If-Match: there is no single version to send. Every task is written, so each is saved against
    /// the version it was read with, and a request that changes any of them meanwhile makes this fail.
    /// </para>
    /// </summary>
    /// <returns>The tasks, in the order their ids were sent (a repeated id at its first place).</returns>
    public async Task<ServiceResult<IReadOnlyList<TaskItem>>> CompleteManyAsync(
        IReadOnlyCollection<int> ids, string? note, CancellationToken ct = default)
    {
        var wanted = ids.Distinct().ToList();

        var errors = new ValidationErrors();
        if (CleanNote(note, out var cleanNote) is { } invalidNote)
            foreach (var (field, messages) in invalidNote.Errors)
                foreach (var message in messages)
                    errors.Add(field, message);

        // Tracked, so changing them and saving checks the version of each.
        var found = await tasks.GetManyForUpdateAsync(wanted, withGroups: true, withBlockers: true, ct);
        var batch = found.ToDictionary(t => t.Id);

        var missing = wanted.Where(id => !batch.ContainsKey(id)).Order().ToList();
        if (missing.Count > 0)
            errors.Add(nameof(BulkCompleteRequest.Ids), DoNotExist("Task", missing));

        if (!errors.IsEmpty)
            return errors.ToProblem();

        // Children before parents, blockers before what they block.
        var goesBefore = new List<(int Before, int After)>();
        foreach (var task in found)
        {
            if (task.ParentId is { } parentId)
                goesBefore.Add((task.Id, parentId));

            foreach (var blocker in task.Dependencies)
                goesBefore.Add((blocker.BlockedById, task.Id));
        }

        var work = await BatchOpenWork.ReadAsync(tasks, found, ct);

        // A finish task after the other tasks of its milestone that are in the batch.
        foreach (var (finishId, hold) in work.Holds)
            foreach (var sibling in hold.OpenSiblings.Where(batch.ContainsKey))
                goesBefore.Add((sibling, finishId));

        var (order, stuck) = BatchOrder.Sort(wanted, goesBefore);
        var refused = new Dictionary<int, string>();
        var movedOn = new List<int>();

        foreach (var id in order)
        {
            var outcome = await FinishInMemoryAsync(batch[id], skip: false, cleanNote, work, ct);
            if (outcome.Refusal is { } refusal)
            {
                refused[id] = refusal.Why;
                continue;
            }

            // Only a task that is now Done counts as done for the rest of the batch. A repeating one that
            // moved on is open again (ToDo at its next occurrence), so, as with single completes one after
            // the other, it still holds back its parent and what it blocks.
            if (outcome.BecameDone)
                work.Completed.Add(id);
            else
                movedOn.Add(id);
        }

        foreach (var id in stuck)
            refused[id] = $"Task {id} is in a loop of tasks in this request that wait for each other (a subtask for its parent, a task for its blocker), or waits for one, so it can't go first.";

        // Whatever was completed before this is only in memory: nothing is saved, and the work is dropped with the request.
        if (refused.Count > 0)
            return RefusedBatch(wanted.Where(refused.ContainsKey).ToList(), refused);

        // After everything is completed, so a subtask completed in this batch is reset too.
        if (movedOn.Count > 0)
            await ResetSubtasksAsync(movedOn, Now, ct);

        foreach (var task in found)
            tasks.MarkChanged(task);

        // One save: every task, subtask and log entry changes together or not at all, and each task is
        // saved against the version read above. A task deleted meanwhile fails the save: a 400 naming it when the
        // recheck sees it gone, or the usual 409 when its UPDATE is the statement that finds no row (EF's order decides).
        if (await SaveGuard.SaveAsync(() => tasks.SaveChangesAsync(ct), null, What, recheck: async () =>
            {
                var gone = wanted.Except(await tasks.GetExistingTaskIdsAsync(wanted, ct)).Order().ToList();
                return gone.Count > 0 ? ServiceProblem.Validation(nameof(BulkCompleteRequest.Ids), DoNotExist("Task", gone)) : null;
            }) is { } failed)
            return failed;

        return wanted.Select(id => batch[id]).ToList();
    }

    // The one conflict for a batch with tasks that can't be completed: every one of them and why, in the order sent.
    private static ServiceProblem RefusedBatch(IReadOnlyList<int> refusedIds, Dictionary<int, string> why) =>
        ServiceProblem.Conflict(
            BatchRefused,
            "Nothing was completed. " + string.Join(" ", refusedIds.Select(id => why[id])),
            refusedIds.ToDictionary(id => id.ToString(), id => new[] { why[id] }));

    // The open work of the tasks in a batch: read for all of them up front, in a fixed number of
    // queries, and then adjusted for what the batch has completed so far.
    private sealed class BatchOpenWork : IOpenWork
    {
        private readonly HashSet<int> inBatch;
        private readonly HashSet<int> openAtStart;
        private readonly HashSet<int> openOutside;
        private readonly Dictionary<int, List<int>> openSubtasks;

        private BatchOpenWork(HashSet<int> inBatch, HashSet<int> openAtStart, HashSet<int> openOutside, Dictionary<int, List<int>> openSubtasks, Dictionary<int, FinishHold> holds)
        {
            Holds = holds;
            this.inBatch = inBatch;
            this.openAtStart = openAtStart;
            this.openOutside = openOutside;
            this.openSubtasks = openSubtasks;
        }

        /// <summary>The tasks of the batch that are Done so far. A repeating one that moved on doesn't count: it is open again.</summary>
        public HashSet<int> Completed { get; } = [];

        /// <summary>The tasks of the batch that finish a milestone, by task id, as they were before the batch.</summary>
        public Dictionary<int, FinishHold> Holds { get; }

        public static async Task<BatchOpenWork> ReadAsync(ITaskRepository tasks, IReadOnlyCollection<TaskItem> batch, CancellationToken ct)
        {
            var inBatch = batch.Select(t => t.Id).ToHashSet();
            var openAtStart = batch.Where(t => StatusMoves.IsOpen(t.Status)).Select(t => t.Id).ToHashSet();

            // Blockers outside the batch are as they are in the database; those inside are judged by the batch.
            var outside = batch.SelectMany(t => t.Dependencies).Select(d => d.BlockedById).Where(b => !inBatch.Contains(b)).Distinct().ToList();
            var openOutside = outside.Count == 0 ? [] : (await tasks.GetOpenTaskIdsAsync(outside, ct)).ToHashSet();

            return new BatchOpenWork(inBatch, openAtStart, openOutside,
                await tasks.GetOpenSubtaskIdsByParentAsync(openAtStart, ct), await tasks.GetFinishHoldsAsync(inBatch, ct));
        }

        public Task<IReadOnlyCollection<int>> OpenBlockersAsync(TaskItem task, CancellationToken ct) =>
            Task.FromResult<IReadOnlyCollection<int>>(task.Dependencies
                .Select(d => d.BlockedById)
                .Where(b => inBatch.Contains(b) ? openAtStart.Contains(b) && !Completed.Contains(b) : openOutside.Contains(b))
                .Order()
                .ToList());

        public Task<FinishHold?> FinishHoldAsync(TaskItem task, CancellationToken ct) =>
            Task.FromResult(Holds.GetValueOrDefault(task.Id) is { } hold
                ? hold with { OpenSiblings = hold.OpenSiblings.Where(id => !Completed.Contains(id)).ToList() }
                : null);

        public Task<IReadOnlyCollection<int>> OpenSubtasksAsync(TaskItem task, CancellationToken ct) =>
            Task.FromResult<IReadOnlyCollection<int>>(
                openSubtasks.GetValueOrDefault(task.Id)?.Where(c => !Completed.Contains(c)).ToList() ?? []);
    }
}
