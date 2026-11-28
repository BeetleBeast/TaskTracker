using System.ComponentModel;

namespace TaskTracker.Api.Model
{
    [Description("Where a task stands. Backlog: an idea not yet committed to. ToDo: committed, not started. InProgress: being worked on. Waiting: blocked by someone or something outside (a client, a reply, a delivery); waitingOn and followUpDate say on whom and when to chase it up (POST /api/tasks/{id}/wait). InReview: done by you, being checked by someone else (POST /api/tasks/{id}/review). Done: finished (set by completing the task); locked against edits until it is reopened with POST /api/tasks/{id}/reopen, which makes it ToDo again. Cancelled: dropped. Backlog, ToDo, InProgress, Waiting and InReview are the open statuses. A new task can start in any status (Done records finished work, see POST /api/tasks). After that, Done can only be reached through POST /api/tasks/{id}/complete (or /skip, on the last occurrence of a repeating task).")]
    public enum StatusType
    {
        Backlog = 0,
        ToDo = 1,
        InProgress = 2,
        Done = 3,
        Cancelled = 4,
        // Added in V0.1.0. Numbered after the original five so their numbers stay as they were
        // (the database stores the names, so the order here only affects the numbers).
        Waiting = 5,
        InReview = 6,
    }
}
