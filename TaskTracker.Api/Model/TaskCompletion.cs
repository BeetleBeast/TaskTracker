namespace TaskTracker.Api.Model
{
    /// <summary>
    /// One entry in a task's completion log: written by every successful complete or skip, in the same
    /// save as the task change. Entries are never edited, and only go when their task is deleted. They
    /// live in their own table with no navigation from the task, so writing one never moves the task's
    /// version by itself.
    /// </summary>
    public class TaskCompletion
    {
        public const int MaxNoteLength = 4000;

        // Assigned by the database (identity column).
        public int Id { get; set; }

        public int TaskId { get; set; }

        // Set by the server, from the app's clock (and time zone), like the task's own times.
        public DateTime CompletedAt { get; set; }

        // True when the occurrence was skipped rather than done (recurring tasks only).
        public bool Skipped { get; set; }

        // Optional text sent with the complete or skip; trimmed, blank stored as null.
        public string? Note { get; set; }

        // The occurrence this entry is for: the task's dates just before it moved on.
        public DateTime? DueDate { get; set; }
        public DateTime? ScheduledDate { get; set; }
    }
}
