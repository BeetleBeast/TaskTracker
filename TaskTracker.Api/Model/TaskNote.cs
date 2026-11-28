namespace TaskTracker.Api.Model
{
    /// <summary>
    /// One note on a task. Notes are append-only: they are added and read, never edited, and only
    /// go when their task is deleted. Adding one never touches the task's own row.
    /// </summary>
    public class TaskNote
    {
        public const int MaxBodyLength = 4000;

        // Assigned by the database (identity column).
        public int Id { get; set; }

        public int TaskId { get; set; }

        public required string Body { get; set; }

        public NoteKind? Kind { get; set; }

        // Set by the server, from the app's clock (and time zone), like the task's own times.
        public DateTime CreatedAt { get; set; }
    }
}
