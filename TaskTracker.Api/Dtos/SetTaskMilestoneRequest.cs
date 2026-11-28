using System.ComponentModel;

namespace TaskTracker.Api.Dtos
{
    /// <summary>The new milestone of one task (PUT /api/tasks/{id}/milestone).</summary>
    public class SetTaskMilestoneRequest
    {
        [Description("Id of the existing milestone to aim the task at, or null to take it off its milestone. Required (send null to clear it).")]
        public required int? MilestoneId { get; set; }
    }
}
