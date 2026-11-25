namespace TaskTracker.Api.Model
{
    /// <summary>One task being a direct member of one group (the join table between the two).</summary>
    public class TaskGroup
    {
        public int TaskId { get; set; }
        public int GroupId { get; set; }
    }
}
