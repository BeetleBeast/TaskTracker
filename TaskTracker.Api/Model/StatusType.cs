using System.ComponentModel;

namespace TaskTracker.Api.Model
{
    [Description("Where a task stands. Backlog: an idea not yet committed to. ToDo: committed, not started. InProgress: being worked on. Done: finished (set by completing the task); locked against edits until it is reopened with POST /api/tasks/{id}/reopen, which makes it ToDo again. Cancelled: dropped. A new task can only start as Backlog or ToDo, and Done can only be reached through POST /api/tasks/{id}/complete (or /skip, on the last occurrence of a repeating task).")]
    public enum StatusType
    {
        Backlog = 0,
        ToDo = 1,
        InProgress = 2,
        Done = 3,
        Cancelled = 4

    }
}
