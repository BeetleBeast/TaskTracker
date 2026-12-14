namespace TaskTracker.Api.Model
{
    /// <summary>
    /// Someone's private filing of a task shared with them, in a group of their own. Kept apart from
    /// <see cref="TaskGroup"/> on purpose: a filing never decides who else sees a task.
    /// </summary>
    public class TaskFiling
    {
        public int TaskId { get; set; }

        /// <summary>The group it is filed in; that group's owner is the person who filed it.</summary>
        public int GroupId { get; set; }
    }
}
