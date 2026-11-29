namespace TaskTracker.Api.Model
{
    /// <summary>
    /// A way to organise tasks, such as a project ("TaskTracker") or a general direction
    /// ("coding"). Groups nest through ParentId, and a task can be in several groups.
    /// </summary>
    public class Group
    {
        public const int MaxNameLength = 100;

        public int Id { get; set; }

        public required string Name { get; set; }

        public string? Description { get; set; }

        // "#rrggbb", lower case.
        public string? Color { get; set; }

        public bool Archived { get; set; }

        public int? ParentId { get; set; }

        // Web links, kept in order. Stored as a JSON array in the row.
        public List<Link> Links { get; set; } = [];

        // The account that created it (AppUser.Id); null when made with the API key or with accounts off. Stored,
        // never sent in a response, and nothing filters by it yet.
        public string? OwnerId { get; set; }

        // SQL Server rowversion, changed by the database on every write to the row. Concurrency
        // token and ETag, like TaskItem.RowVersion.
        public byte[] RowVersion { get; set; } = [];
    }
}
