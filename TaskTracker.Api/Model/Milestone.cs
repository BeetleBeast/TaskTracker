namespace TaskTracker.Api.Model
{
    /// <summary>
    /// A target that tasks are aimed at: a release (v0.29.1), an event day, a design delivery, a
    /// course deadline. It belongs to a group (the project) or to none, and tasks point at it
    /// through TaskItem.MilestoneId.
    /// </summary>
    public class Milestone
    {
        public const int MaxNameLength = 100;
        public const int MaxKindLength = 50;
        public const int MaxDescriptionLength = 500;

        // Assigned by the database (identity column).
        public int Id { get; set; }

        public required string Name { get; set; }

        // Free-text label such as release, event, delivery or deadline.
        public string? Kind { get; set; }

        public string? Description { get; set; }

        // A wall-clock value without a timezone, like a task's DueDate.
        public DateTime? TargetDate { get; set; }

        public MilestoneStatus Status { get; set; } = MilestoneStatus.Planned;

        // Set by the server when the milestone is reached; null otherwise.
        public DateTime? ReachedAt { get; set; }

        // Progress set by hand, 0 to 100. Null: progress comes from the milestone's tasks.
        public int? ProgressOverride { get; set; }

        // The task whose completion reaches the milestone. It points at this milestone; the link is cleared when the
        // task moves to another milestone, is cancelled, starts repeating or is deleted (see TaskDbContext).
        public int? FinishTaskId { get; set; }

        // When the target date was last set or changed (server time). The start of the pace line, and what
        // "added since the target was set" counts from. Null without a target date.
        public DateTime? TargetSetAt { get; set; }

        // The group (project) it belongs to. Null: not in a group; those milestones count as one group.
        public int? GroupId { get; set; }

        // The account that created it (AppUser.Id); null when made with the API key or with accounts off. Stored,
        // never sent in a response, and nothing filters by it yet.
        public string? OwnerId { get; set; }

        // SQL Server rowversion, changed by the database on every write to the row. Concurrency
        // token and ETag, like Group.RowVersion.
        public byte[] RowVersion { get; set; } = [];
    }
}
