using System.ComponentModel;
using TaskTracker.Api.Model;

namespace TaskTracker.Api.Dtos
{
    /// <summary>What the API returns for a task. Flat, so clients don't see internal nesting.</summary>
    public record TaskResponse(
        int Id,
        string Title,
        string? Description,
        [property: Description("Where the task stands right now.")] StatusType Status,
        [property: Description("Who or what a Waiting task is waiting on, or null. Always null when the task isn't Waiting.")] string? WaitingOn,
        [property: Description("When to chase up a Waiting task (a wall-clock time like dueDate), or null. Always null when the task isn't Waiting.")] DateTime? FollowUpDate,
        int? Priority,
        IReadOnlyList<string> Tags,
        [property: Description("Web links, in the order they were set: { url, label, thumbnailUrl }.")] IReadOnlyList<LinkDto> Links,
        IReadOnlyList<int> GroupIds,
        int? ParentId,
        [property: Description("How many direct subtasks the task has, Cancelled ones not counted. Read-only.")] int SubtaskCount,
        [property: Description("How many of those direct subtasks are Done. Read-only.")] int SubtasksDone,
        [property: Description("The task's manual position among its siblings (the tasks with the same parentId; all top-level tasks are one list). Lower comes first; ties are broken by id. Read-only: place a task with POST /api/tasks/{id}/move. Only the order matters: the numbers have gaps and may be renumbered, so don't treat them as positions.")] long Rank,
        int? LinkedTaskId,
        int? MilestoneId,
        IReadOnlyList<int> BlockedBy,
        [property: Description("True when at least one task in blockedBy is open (neither Done nor Cancelled). Read-only, worked out whenever the task is read, whatever the task's own status. A Cancelled or Done blocker does not block.")] bool Blocked,
        [property: Description("Ids of the tasks this one blocks, lowest first (the other side of blockedBy). Read-only: change it by changing those tasks' blockedBy.")] IReadOnlyList<int> Blocking,
        [property: Description("When it must be done. For a repeating task this is the current occurrence; it advances each time the task is completed.")] DateTime? DueDate,
        [property: Description("When it's planned to be worked on. For a repeating task this advances along with dueDate.")] DateTime? ScheduledDate,
        [property: Description("The repeat rule (an iCalendar RRULE), or null for a one-off task. If it has COUNT, the number shown is how many occurrences are left including the current one.")] string? Recurrence,
        [property: Description("For a repeating task: whether the next date is counted from the calendar (Schedule) or from when it is completed (Completion). Ignored for one-off tasks.")] RepeatFrom RepeatFrom,
        [property: Description("The reminders, sorted by minutesBefore (smallest first), then Due before Scheduled: { minutesBefore, of }.")] IReadOnlyList<ReminderDto> Reminders,
        [property: Description("Read-only: the times the reminders fire, sorted, for the task's current dates (each date minus its minutesBefore). A reminder whose date the task doesn't have is left out. Moves with the dates, so a recurring task's reminders follow it.")] IReadOnlyList<DateTime> ReminderTimes,
        [property: Description("How far along the task is, in progressUnit, or null.")] decimal? Progress,
        [property: Description("The measure to reach, or null when the task has no target.")] decimal? ProgressTarget,
        [property: Description("What progress and progressTarget are counted in, e.g. words, or null.")] string? ProgressUnit,
        [property: Description("Read-only: progress as a percentage of progressTarget, rounded to 1 decimal place. It can be over 100. Null when either is missing.")] decimal? ProgressPercent,
        [property: Description("Who the task is for, or who did it, or null.")] string? Assignee,
        [property: Description("Where the task happens (a place name or address), or null.")] string? Location,
        [property: Description("The place's latitude in decimal degrees, or null. Set together with longitude.")] decimal? Latitude,
        [property: Description("The place's longitude in decimal degrees, or null.")] decimal? Longitude,
        [property: Description("How many times this task has been completed. Repeating tasks reset after each completion, so this is their only history.")] int CompletionCount,
        DateTime CreatedAt,
        DateTime UpdatedAt,
        [property: Description("When it was last completed, or null if never.")] DateTime? CompletedAt,
        [property: Description("The task's current version, e.g. 00000000000007D1. It changes every time the task is written (group changes included) and is the same value as the ETag header, without the quotes. Send it back as If-Match: \"<version>\" to make a change only if nobody has changed the task since you read it.")] string Version)
    {
        [Description("Ids of the groups the task was put in directly, lowest first. Groups it is only in through a subgroup or through its parent task are not listed; use the groupId filter on the list endpoint to include those.")]
        public IReadOnlyList<int> GroupIds { get; set; } = GroupIds;

        public int? ParentId { get; set; } = ParentId;

        [Description("Id of the earlier task this one links back to (a follow-up or related task), or null.")]
        public int? LinkedTaskId { get; set; } = LinkedTaskId;

        [Description("Id of the milestone (a release, an event day, a deadline) the task is aimed at, or null.")]
        public int? MilestoneId { get; set; } = MilestoneId;

        [Description("Ids of the tasks that block this one, lowest first. Any of them being open (neither Done nor Cancelled) stops this task being started or completed; see blocked.")]
        public IReadOnlyList<int> BlockedBy { get; set; } = BlockedBy;

        [Description("What you may do with a task in a shared project: owner, coOwner or member. Null for a task that is not in one.")]
        public string? Access { get; set; }

        [Description("The shared groups this task is in, directly or through a parent task. Empty for a task in no shared project.")]
        public IReadOnlyList<int> ProjectIds { get; set; } = [];

        [Description("How many tasks in this task's blockers you may not see. They are left out of blockedBy and still count towards blocked.")]
        public int HiddenBlockers { get; set; }

        [Description("True when the task has a parent you may not see; parentId is then null.")]
        public bool HiddenParent { get; set; }

        [Description("True when the task links back to a task you may not see; linkedTaskId is then null.")]
        public bool HiddenLink { get; set; }

        [Description("True when the task has a milestone you may not see; milestoneId is then null.")]
        public bool HiddenMilestone { get; set; }
    }
}
