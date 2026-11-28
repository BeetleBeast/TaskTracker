namespace TaskTracker.Api.Model
{
    /// <summary>
    /// One task being blocked by another (the join table between the two): <see cref="TaskId"/> is
    /// blocked by <see cref="BlockedById"/>. The blocker may be any task, in any status.
    /// </summary>
    public class TaskDependency
    {
        public int TaskId { get; set; }
        public int BlockedById { get; set; }
    }
}
