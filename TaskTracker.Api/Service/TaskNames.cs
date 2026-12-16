namespace TaskTracker.Api.Service;

/// <summary>
/// How a message refers to another task or milestone. A rule may be about one the reader may not see, and then it says
/// that there is one and nothing about which.
/// </summary>
public interface ITaskNames
{
    bool SeesTask(int id);

    bool SeesMilestone(int id);

    /// <summary>The ids in a message, e.g. "3, 4" or "3, a private task".</summary>
    string List(IEnumerable<int> ids);
}

/// <summary>Everything is named until a write into another account's project limits it to what the writer sees.</summary>
public sealed class TaskNames : ITaskNames
{
    private IReadOnlySet<int>? tasks;
    private IReadOnlySet<int>? milestones;

    public void Limit(IReadOnlySet<int> seenTasks, IReadOnlySet<int> seenMilestones) => (tasks, milestones) = (seenTasks, seenMilestones);

    public void Lift() => (tasks, milestones) = (null, null);

    public bool SeesTask(int id) => tasks?.Contains(id) ?? true;

    public bool SeesMilestone(int id) => milestones?.Contains(id) ?? true;

    public string List(IEnumerable<int> ids)
    {
        var all = ids.ToList();
        var named = all.Where(SeesTask).Select(id => id.ToString()).ToList();
        var hidden = all.Count - named.Count;
        if (hidden > 0)
            named.Add(hidden == 1 ? Messages.OnePrivateTaskInList : Messages.PrivateTasksInList(hidden));
        return string.Join(", ", named);
    }
}
