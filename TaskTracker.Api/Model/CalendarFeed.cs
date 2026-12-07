namespace TaskTracker.Api.Model
{
    /// <summary>
    /// The secret address of the calendar feed. There is at most one (Id 1): the feed covers the whole task list,
    /// which nothing divides by account. Only the SHA-256 of the secret is stored, so it can't be read back.
    /// </summary>
    public class CalendarFeed
    {
        public const int OnlyId = 1;

        public int Id { get; set; } = OnlyId;

        public required byte[] TokenHash { get; set; }

        // A wall-clock time in the server's time zone, like the tasks' history.
        public DateTime CreatedAt { get; set; }
    }
}
