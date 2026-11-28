using System.ComponentModel;

namespace TaskTracker.Api.Model
{
    [Description("Where a milestone stands. Planned: a target that is not being worked towards yet. Active: the one being worked towards now (at most one per group). Reached: it has been reached (set by POST /api/milestones/{id}/reach, never by a plain update); a Reached milestone can go back to Planned or Active with an update.")]
    public enum MilestoneStatus
    {
        Planned = 0,
        Active = 1,
        Reached = 2,
    }
}
