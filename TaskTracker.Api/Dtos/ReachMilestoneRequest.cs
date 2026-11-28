using System.ComponentModel;

namespace TaskTracker.Api.Dtos
{
    /// <summary>The optional body of POST /api/milestones/{id}/reach.</summary>
    public class ReachMilestoneRequest
    {
        [Description("Id of the existing milestone that the open tasks pointing at the milestone being reached (those not Done and not Cancelled) move to; it cannot be the milestone itself or one that is already Reached. Leave out to move them to the next milestone: the same group, not Reached, earliest targetDate (none last), then lowest id.")]
        public int? MoveOpenTasksTo { get; set; }
    }
}
