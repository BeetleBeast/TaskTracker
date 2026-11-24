using System.ComponentModel;

namespace TaskTracker.Api.Model
{
    [Description("Where a task stands. Backlog: an idea not yet committed to. ToDo: committed, not started. InProgress: being worked on. Done: finished (set by completing the task). Cancelled: dropped. A new task can only start as Backlog or ToDo, and Done can only be reached through POST /api/tasks/{id}/complete.")]
    public enum StatusType
    {
        Backlog = 0,
        ToDo = 1,
        InProgress = 2,
        Done = 3,
        Cancelled = 4

    }
}
