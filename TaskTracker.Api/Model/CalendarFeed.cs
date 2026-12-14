namespace TaskTracker.Api.Model
{
    /// <summary>
    /// The secret address of a calendar feed, at most one per account. Only the SHA-256 of the secret is stored, so
    /// it can't be read back.
    /// </summary>
    public class CalendarFeed
    {
        public int Id { get; set; }

        /// <summary>The account whose dates the feed serves; null with accounts off.</summary>
        public string? OwnerId { get; set; }

        public required byte[] TokenHash { get; set; }

        // A wall-clock time in the server's time zone, like the tasks' history.
        public DateTime CreatedAt { get; set; }
    }
}
