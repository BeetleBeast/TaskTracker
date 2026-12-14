using System.ComponentModel;
using TaskTracker.Api.Model;

namespace TaskTracker.Api.Dtos
{
    /// <summary>What the API returns for a milestone.</summary>
    public record MilestoneResponse(
        int Id,
        string Name,
        [property: Description("What sort of target it is (release, event, delivery, deadline, anything), or null.")] string? Kind,
        string? Description,
        [property: Description("When the target is (wall-clock time, no offset), or null.")] DateTime? TargetDate,
        [property: Description("Planned, Active or Reached.")] MilestoneStatus Status,
        [property: Description("When the milestone was reached (server time, no offset); null unless it is Reached.")] DateTime? ReachedAt,
        [property: Description("Id of the group (the project) the milestone belongs to, or null.")] int? GroupId,
        [property: Description("Progress set by hand, 0 to 100, or null when it is counted from the tasks (done / (done + open)).")] int? ProgressOverride,
        int? FinishTaskId,
        string? FinishTaskTitle,
        [property: Description("When the target date was last set or changed (server time), or null without a target date. Where the pace line starts.")] DateTime? TargetSetAt,
        [property: Description("Tasks pointing at it that are Done.")] int Done,
        [property: Description("Tasks pointing at it that are open (neither Done nor Cancelled).")] int Open,
        [property: Description("Tasks pointing at it that are Cancelled.")] int Cancelled,
        [property: Description("Open tasks other than the finish task: what the finish task waits on. 0 without a finish task.")] int OpenBesideFinish,
        [property: Description("Tasks (not Cancelled) that were given this milestone after its target date was last set.")] int AddedSinceTarget,
        [property: Description("Tasks of this milestone completed in the last 14 days.")] int CompletedLast14Days,
        [property: Description("The day the open tasks are done at the pace of the last 14 days, or null with nothing open or fewer than 2 completions in that time.")] DateTime? ForecastDate,
        [property: Description("The milestone's current version, e.g. 00000000000007D1. It changes every time the milestone's own row is written (not when tasks are assigned to it) and is the same value as the ETag header, without the quotes. Send it back as If-Match: \"<version>\" to make a change only if nobody has changed the milestone since you read it.")] string Version)
    {
        [Description("Id of the task whose completion reaches the milestone, or null.")]
        public int? FinishTaskId { get; set; } = FinishTaskId;

        [Description("The title of the finish task, or null without one.")]
        public string? FinishTaskTitle { get; set; } = FinishTaskTitle;

        [Description("True when a task you may not see finishes this milestone; finishTaskId and finishTaskTitle are then null.")]
        public bool HiddenFinishTask { get; set; }
    }
}
