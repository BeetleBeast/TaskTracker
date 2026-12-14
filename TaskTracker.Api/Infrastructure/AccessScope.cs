using Microsoft.EntityFrameworkCore;
using TaskTracker.Api.Data;
using TaskTracker.Api.Repositories;

namespace TaskTracker.Api.Infrastructure;

/// <summary>What an account may do in a shared project.</summary>
public enum ProjectRole
{
    Member = 1,
    CoOwner = 2,
    Owner = 3,
}

/// <summary>
/// Every shared project as one account sees it: the groups and tasks in the projects shared with it, and in its own
/// projects that have members, each with the account's highest role there. A project is a shared group and everything
/// below it; a task is in it when it is in one of its groups, directly or through a parent task.
/// <para>
/// Worked out in memory like <see cref="GroupMembership"/>, and for the same reasons. It is read without the account
/// filters, so it is the one thing that decides what those filters let through.
/// </para>
/// </summary>
public sealed class AccessScope
{
    private static readonly IReadOnlyDictionary<int, ProjectRole> None = new Dictionary<int, ProjectRole>();

    private AccessScope(
        string userId, IReadOnlyDictionary<int, ProjectRole> groups, IReadOnlyDictionary<int, ProjectRole> tasks,
        IReadOnlyDictionary<int, int> projectOf, ILookup<int, int> projectsOfTasks)
    {
        projects = projectsOfTasks;
        ProjectOf = projectOf;
        UserId = userId;
        Groups = groups;
        Tasks = tasks;
        GroupIds = [.. groups.Keys];
        TaskIds = [.. tasks.Keys];
    }

    private readonly ILookup<int, int> projects;

    public string UserId { get; }

    public IReadOnlyDictionary<int, ProjectRole> Groups { get; }

    public IReadOnlyDictionary<int, ProjectRole> Tasks { get; }

    /// <summary>The shared group each group in <see cref="Groups"/> belongs to: itself for the shared group.</summary>
    public IReadOnlyDictionary<int, int> ProjectOf { get; }

    public int[] GroupIds { get; }

    public int[] TaskIds { get; }

    /// <summary>The shared groups a task is in, directly or through a parent task; none for one in no shared project.</summary>
    public IReadOnlyList<int> ProjectsOf(int taskId) => [.. projects[taskId].Order()];

    public static async Task<AccessScope> LoadAsync(TaskDbContext db, string userId, CancellationToken ct = default)
    {
        // The projects shared with the account, and its own that are shared with somebody.
        var shares = await (
                from member in db.GroupMembers
                join grp in db.Groups on member.GroupId equals grp.Id
                where member.UserId == userId || grp.OwnerId == userId
                select new { member.GroupId, member.UserId, member.CoOwner, grp.OwnerId })
            .IgnoreQueryFilters()
            .AsNoTracking()
            .ToListAsync(ct);
        if (shares.Count == 0)
            return new AccessScope(userId, None, None, new Dictionary<int, int>(), Array.Empty<int>().ToLookup(id => id));

        var roots = new Dictionary<int, ProjectRole>();
        foreach (var share in shares)
            Raise(roots, share.GroupId, share.OwnerId == userId ? ProjectRole.Owner
                : share.CoOwner ? ProjectRole.CoOwner : ProjectRole.Member);

        var owners = shares.Select(s => s.OwnerId!).Distinct().ToList();
        var links = await db.Groups.IgnoreQueryFilters().AsNoTracking()
            .Where(g => owners.Contains(g.OwnerId!))
            .Select(g => new GroupLink(g.Id, g.ParentId))
            .ToListAsync(ct);
        var tree = new GroupTree(links);

        var groups = new Dictionary<int, ProjectRole>();
        var projectOf = new Dictionary<int, int>();
        foreach (var (root, role) in roots)
            foreach (var id in tree.SubtreeOf(root))
            {
                Raise(groups, id, role);
                projectOf[id] = root;
            }

        var groupIds = groups.Keys.ToArray();
        var direct = await db.TaskGroups.IgnoreQueryFilters().AsNoTracking()
            .Where(m => groupIds.Contains(m.GroupId))
            .Select(m => new { m.GroupId, m.TaskId })
            .ToListAsync(ct);
        var subtasks = await db.Tasks.IgnoreQueryFilters().AsNoTracking()
            .Where(t => t.ParentId != null && owners.Contains(t.OwnerId!))
            .Select(t => new { t.Id, t.ParentId })
            .ToListAsync(ct);
        var subtasksOf = subtasks.ToLookup(t => t.ParentId!.Value, t => t.Id);

        // Highest role first, so a task reached twice keeps the higher one and each is walked once.
        var tasks = new Dictionary<int, ProjectRole>();
        foreach (var role in new[] { ProjectRole.Owner, ProjectRole.CoOwner, ProjectRole.Member })
        {
            var pending = new Queue<int>(direct.Where(m => groups[m.GroupId] == role).Select(m => m.TaskId));
            while (pending.Count > 0)
            {
                var id = pending.Dequeue();
                if (!tasks.TryAdd(id, role)) continue;
                foreach (var child in subtasksOf[id])
                    pending.Enqueue(child);
            }
        }

        // The same walk once for each project, as a task can be in several.
        var inProjects = new List<(int Task, int Project)>();
        foreach (var project in direct.GroupBy(m => projectOf[m.GroupId]))
        {
            var seen = new HashSet<int>();
            var pending = new Queue<int>(project.Select(m => m.TaskId));
            while (pending.Count > 0)
            {
                var id = pending.Dequeue();
                if (!seen.Add(id)) continue;
                inProjects.Add((id, project.Key));
                foreach (var child in subtasksOf[id])
                    pending.Enqueue(child);
            }
        }

        return new AccessScope(userId, groups, tasks, projectOf, inProjects.ToLookup(x => x.Task, x => x.Project));
    }

    private static void Raise(Dictionary<int, ProjectRole> roles, int id, ProjectRole role)
    {
        if (!roles.TryGetValue(id, out var current) || role > current)
            roles[id] = role;
    }
}

public static class AccessScopeExtensions
{
    /// <summary>
    /// Reads what is shared with the caller, once per request. Call after <c>UseAuthorization</c>: only then is the
    /// account behind a session cookie or a phone token known.
    /// </summary>
    public static IApplicationBuilder UseAccessScope(this IApplicationBuilder app) => app.Use(async (context, next) =>
    {
        if (context.RequestServices.GetRequiredService<ICurrentUser>() is { Restricted: true, Id: not null })
            await context.RequestServices.GetRequiredService<TaskDbContext>().LoadAccessAsync(context.RequestAborted);
        await next(context);
    });
}
