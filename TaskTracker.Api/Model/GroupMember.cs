namespace TaskTracker.Api.Model
{
    /// <summary>
    /// A person a group is shared with. The shared group and everything below it is one project; its owner is the
    /// group's own <see cref="Group.OwnerId"/>, who is not listed here.
    /// </summary>
    public class GroupMember
    {
        public int GroupId { get; set; }

        public required string UserId { get; set; }

        /// <summary>Also adds and removes members, groups, milestones and tasks of the project.</summary>
        public bool CoOwner { get; set; }
    }
}
