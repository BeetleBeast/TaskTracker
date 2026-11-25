namespace TaskTracker.Api.Model
{
    /// <summary>
    /// A way to organise tasks, such as a project ("TaskTracker") or a general direction
    /// ("coding"). Groups nest through ParentId, and a task can be in several groups.
    /// </summary>
    public class Group
    {
        public int Id { get; set; }

        public required string Name { get; set; }

        public string? Description { get; set; }

        // "#rrggbb", lower case.
        public string? Color { get; set; }

        public bool Archived { get; set; }

        public int? ParentId { get; set; }
    }
}
