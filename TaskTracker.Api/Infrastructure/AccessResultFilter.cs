using System.Collections;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;
using TaskTracker.Api.Data;
using TaskTracker.Api.Dtos;
using TaskTracker.Api.Model;
using TaskTracker.Api.Service;

namespace TaskTracker.Api.Infrastructure;

/// <summary>
/// The one place that decides what a response may name once something is shared. A shared task can point at things that
/// are its owner's alone (a parent, a blocker, a linked task, a milestone); those ids are taken out here and counted or
/// flagged, so the reader learns that there is something and nothing about what. It also adds the reader's own filings
/// to a task's groups and says on each task and group what the reader may do there.
/// <para>
/// It finds tasks, groups and milestones anywhere inside a response, so an endpoint added later is covered without
/// anyone remembering to.
/// </para>
/// </summary>
public sealed class AccessResultFilter(TaskDbContext db) : IAsyncResultFilter
{
    public async Task OnResultExecutionAsync(ResultExecutingContext context, ResultExecutionDelegate next)
    {
        // With nothing shared with the caller, or by them, there is nothing to hide and nothing to add.
        if (context.Result is ObjectResult { Value: { } value } && db.Access is { Groups.Count: > 0 })
        {
            var ct = context.HttpContext.RequestAborted;
            var found = new Found();
            found.Look(value);
            await ApplyAsync(found, db.Access!, ct);
        }

        await next();
    }

    private async Task ApplyAsync(Found found, AccessScope access, CancellationToken ct)
    {
        // Every query here runs under the account filters: what comes back is what the reader may see.
        var taskRefs = found.Tasks
            .SelectMany(t => t.BlockedBy.Concat(new[] { t.ParentId, t.LinkedTaskId }.OfType<int>()))
            .Concat(found.Milestones.Select(m => m.FinishTaskId).OfType<int>())
            .Distinct().ToArray();
        var tasks = taskRefs.Length == 0 ? [] : await db.Tasks.Where(t => taskRefs.Contains(t.Id)).Select(t => t.Id).ToHashSetAsync(ct);

        var milestoneRefs = found.Tasks.Select(t => t.MilestoneId).OfType<int>().Distinct().ToArray();
        var milestones = milestoneRefs.Length == 0 ? [] : await db.Milestones.Where(m => milestoneRefs.Contains(m.Id)).Select(m => m.Id).ToHashSetAsync(ct);

        // A write answers with the task as the work loaded it, which is as its owner sees it.
        var groupRefs = found.Tasks.SelectMany(t => t.GroupIds)
            .Concat(found.Groups.Select(g => g.ParentId).OfType<int>())
            .Distinct().ToArray();
        var groups = groupRefs.Length == 0 ? [] : await db.Groups.Where(g => groupRefs.Contains(g.Id)).Select(g => g.Id).ToHashSetAsync(ct);

        var taskIds = found.Tasks.Select(t => t.Id).ToArray();
        var filings = taskIds.Length == 0 ? null : (await db.Filings.AsNoTracking().Where(f => taskIds.Contains(f.TaskId)).ToListAsync(ct))
            .ToLookup(f => f.TaskId, f => f.GroupId);

        foreach (var task in found.Tasks)
        {
            task.Access = access.Tasks.TryGetValue(task.Id, out var role) ? Name(role) : null;
            task.ProjectIds = access.ProjectsOf(task.Id);
            task.GroupIds = task.GroupIds.Where(groups.Contains).Union(filings?[task.Id] ?? []).Order().ToList();

            var blockers = task.BlockedBy.Where(tasks.Contains).ToList();
            task.HiddenBlockers = task.BlockedBy.Count - blockers.Count;
            task.BlockedBy = blockers;
            if (task.ParentId is { } parent && !tasks.Contains(parent))
                (task.ParentId, task.HiddenParent) = (null, true);
            if (task.LinkedTaskId is { } linked && !tasks.Contains(linked))
                (task.LinkedTaskId, task.HiddenLink) = (null, true);
            if (task.MilestoneId is { } milestone && !milestones.Contains(milestone))
                (task.MilestoneId, task.HiddenMilestone) = (null, true);
        }

        foreach (var milestone in found.Milestones)
        {
            if (milestone.FinishTaskId is { } finish && !tasks.Contains(finish))
                (milestone.FinishTaskId, milestone.FinishTaskTitle, milestone.HiddenFinishTask) = (null, null, true);
        }

        await UnnameAsync(found.Notes, access, ct);

        if (found.Groups.Count == 0) return;

        var sharedIds = found.Groups.Select(g => g.Id).Where(access.Groups.ContainsKey).ToArray();
        var owners = sharedIds.Length == 0 ? [] : await (
                from grp in db.Groups
                join user in db.Users on grp.OwnerId equals user.Id
                where sharedIds.Contains(grp.Id)
                select new { grp.Id, user.Handle })
            .ToDictionaryAsync(g => g.Id, g => g.Handle, ct);

        foreach (var group in found.Groups)
        {
            if (group.ParentId is { } parent && !groups.Contains(parent))
                group.ParentId = null;
            if (access.Groups.TryGetValue(group.Id, out var role))
                group.Shared = new GroupShare(Name(role), owners.GetValueOrDefault(group.Id));
        }
    }

    // A Log note written when a milestone was reached names it, and on another account's task that milestone may be one
    // the owner keeps to themselves.
    private async Task UnnameAsync(List<NoteResponse> notes, AccessScope access, CancellationToken ct)
    {
        var naming = notes
            .Where(n => n.Kind == NoteKind.Log && access.Tasks.TryGetValue(n.TaskId, out var role) && role != ProjectRole.Owner)
            .Select(n => (Note: n, Milestone: MovedNote.NameIn(n.Body)))
            .Where(n => n.Milestone is not null)
            .ToList();
        if (naming.Count == 0) return;

        var names = naming.Select(n => n.Milestone!).Distinct().ToArray();
        var seen = await db.Milestones.Where(m => names.Contains(m.Name)).Select(m => m.Name).ToListAsync(ct);
        foreach (var (note, milestone) in naming)
            if (!seen.Contains(milestone!))
                note.Body = MovedNote.Unnamed;
    }

    private static string Name(ProjectRole role) => role switch
    {
        ProjectRole.Owner => "owner",
        ProjectRole.CoOwner => "coOwner",
        _ => "member",
    };

    private sealed class Found
    {
        public List<TaskResponse> Tasks { get; } = [];

        public List<GroupResponse> Groups { get; } = [];

        public List<MilestoneResponse> Milestones { get; } = [];

        public List<NoteResponse> Notes { get; } = [];

        public void Look(object? value)
        {
            switch (value)
            {
                case null or string:
                    return;
                case TaskResponse task:
                    Tasks.Add(task);
                    return;
                case GroupResponse group:
                    Groups.Add(group);
                    return;
                case MilestoneResponse milestone:
                    Milestones.Add(milestone);
                    return;
                case NoteResponse note:
                    Notes.Add(note);
                    return;
                case IEnumerable items:
                    foreach (var item in items)
                        Look(item);
                    return;
            }

            // A wrapper such as a page of tasks: look inside our own response types only.
            var type = value.GetType();
            if (type.Namespace != typeof(TaskResponse).Namespace) return;
            foreach (var property in type.GetProperties())
                Look(property.GetValue(value));
        }
    }
}
