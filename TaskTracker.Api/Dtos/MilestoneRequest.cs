using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using TaskTracker.Api.Model;

namespace TaskTracker.Api.Dtos
{
    /// <summary>
    /// The fields a client may set on a milestone. Create and update (PUT) share them, so leaving a
    /// field out clears it (status goes back to Planned).
    /// </summary>
    public class MilestoneRequest
    {
        [Required, StringLength(Milestone.MaxNameLength), NoPathSeparator("milestone")]
        [Description("The milestone's name, e.g. v0.29.1. Required, up to 100 characters, and it can't contain '/' (an import reads Group/name as a group and a milestone). Must be unique among the milestones of the same group (ignoring upper/lower case).")]
        public required string Name { get; set; }

        [StringLength(Milestone.MaxKindLength)]
        [Description("A free-text label for what sort of target it is, e.g. release, event, delivery or deadline. Optional, up to 50 characters.")]
        public string? Kind { get; set; }

        [StringLength(Milestone.MaxDescriptionLength)]
        [Description("What the milestone is. Optional, up to 500 characters.")]
        public string? Description { get; set; }

        [Description("When the target is, e.g. 2026-12-01T00:00:00 (use 00:00:00 if only the day matters). Send no timezone offset: the value is a wall-clock time, not a moment, like a task's dueDate. Optional.")]
        public DateTime? TargetDate { get; set; }

        [EnumDataType(typeof(MilestoneStatus))]
        [Description("Planned (the default) or Active; both mean the milestone is open. Reached cannot be set here: use POST /api/milestones/{id}/reach. (An update of a milestone that is already Reached may send Reached to keep it so; sending Planned or Active takes it back, which clears reachedAt.)")]
        public MilestoneStatus Status { get; set; } = MilestoneStatus.Planned;

        [Description("Id of the existing group (the project) this milestone belongs to. Leave out for a milestone without a group.")]
        public int? GroupId { get; set; }

        [Range(0, 100)]
        [Description("Progress set by hand, 0 to 100. Leave out (or null) to have progress counted from the milestone's tasks.")]
        public int? ProgressOverride { get; set; }

        [Description("Id of the task whose completion reaches the milestone: one that points at this milestone, isn't Cancelled and doesn't repeat (400 otherwise). Completing it while other tasks of the milestone are open is refused (409) unless they are moved (see POST /api/tasks/{id}/complete). Leave out for none. A new milestone has no tasks yet, so it can't have one.")]
        public int? FinishTaskId { get; set; }
    }
}
