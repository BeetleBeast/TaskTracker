using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using TaskTracker.Api.Model;
using TaskTracker.Api.Service;

namespace TaskTracker.Api.Dtos
{
    /// <summary>
    /// The fields a client may set on a task, plus the rules they must satisfy. Create and
    /// update share these; the things only the server controls (Id, history, completion
    /// count) are deliberately absent.
    /// </summary>
    public abstract class TaskInput : IValidatableObject
    {
        public const int MaxTags = 20;
        public const int MaxTagLength = 50;
        public const int MaxGroups = 20;
        public const int MaxBlockedBy = 20;

        [Required, StringLength(200)]
        [Description("What needs doing. Required, up to 200 characters.")]
        public required string Title { get; set; }

        [StringLength(4000)]
        [Description("Extra detail. Optional, up to 4000 characters.")]
        public string? Description { get; set; }

        [Range(1, 10)]
        [Description("How important it is, from 1 to 10. Optional.")]
        public int? Priority { get; set; }

        // Nullable on purpose: with nullable reference types on, a non-nullable property
        // would make MVC treat it as required.
        [Description("Free-form labels such as home or errand. Up to 20 tags of at most 50 characters; duplicates (ignoring case) are merged. Optional.")]
        public List<string>? Tags { get; set; }

        [Description("Web links, e.g. a ticket or a document: up to 20 of { url, label?, thumbnailUrl? }. url (and thumbnailUrl) must be absolute http/https URLs up to 2000 characters, label up to 200. Replaced as a whole list. Optional.")]
        public List<LinkDto>? Links { get; set; }

        [Description("Ids of existing groups this task belongs to, e.g. a project and a general direction at once. Up to 20; duplicates are merged. Optional. A task in a subgroup also counts as being in the groups above it, and a subtask counts as being in every group its parent is in (and the groups above those), so list only the most specific one.")]
        public List<int>? GroupIds { get; set; }

        [Description("Id of an existing task to make this one a subtask of. Leave out for a top-level task. It cannot be the task itself or one of its own subtasks.")]
        public int? ParentId { get; set; }

        [Description("Id of an earlier task this one follows up on or relates to, e.g. a new task for more work found after something was marked Done. The link lives on the new task and points back, so the earlier task is left as it is. Optional; cannot be the task itself.")]
        public int? LinkedTaskId { get; set; }

        [Description("Id of an existing milestone (a release, an event day, a deadline) this task is aimed at. Optional. A Reached milestone is allowed, for history and imports.")]
        public int? MilestoneId { get; set; }

        [Description("Ids of existing tasks that block this one: it can't be started or completed while any of them is open (neither Done nor Cancelled). Any task may be a blocker, a sibling, an unrelated task or a Done one. Up to 20; duplicates are merged. Replaced as a whole list, so leaving it out clears it. A task can't block itself, and the dependencies can't form a loop. Optional.")]
        public List<int>? BlockedBy { get; set; }

        [Description("When it must be done, e.g. 2026-12-01T00:00:00 (use 00:00:00 if only the day matters). Send no timezone offset: the value is a wall-clock time, not a moment. Optional.")]
        public DateTime? DueDate { get; set; }
        [Description("When you plan to work on it, in the same format as dueDate. Must not be after dueDate. Optional.")]
        public DateTime? ScheduledDate { get; set; }

        [StringLength(500)]
        [Description("Makes the task repeat. An iCalendar RRULE, e.g. FREQ=DAILY, FREQ=WEEKLY;BYDAY=MO (every Monday), FREQ=WEEKLY;INTERVAL=2;BYDAY=FR (every second Friday), FREQ=MONTHLY;BYMONTHDAY=1, FREQ=DAILY;INTERVAL=7, FREQ=HOURLY;INTERVAL=4 (every 4 hours), FREQ=MINUTELY;INTERVAL=30. Add COUNT=10 to stop after 10 occurrences or UNTIL=20271231T000000Z to stop on a date. Can be as frequent as every minute (FREQ=MINUTELY, FREQ=HOURLY;INTERVAL=4) but not every second. The task needs a dueDate or scheduledDate. Leave out for a one-off task.")]
        public string? Recurrence { get; set; }

        [EnumDataType(typeof(RepeatFrom))]
        [Description("For a repeating task: Schedule counts the next date from the calendar (every Monday stays on Mondays), Completion counts it from the moment you complete the task. Ignored for one-off tasks. Default Schedule.")]
        public RepeatFrom RepeatFrom { get; set; } = RepeatFrom.Schedule;

        // The 200 limit is checked in Validate after trimming, so surrounding spaces don't count against it.
        [Description("Only for a Waiting task: who or what it is waiting on, e.g. a client's reply or a delivery. Up to 200 characters; leading and trailing spaces are removed, and blank text counts as none. Setting it on a task that isn't (or isn't becoming) Waiting is a 400. Cleared when the task leaves Waiting. Optional.")]
        public string? WaitingOn { get; set; }

        [Description("Only for a Waiting task: when to chase it up, in the same format as dueDate (no timezone offset). Setting it on a task that isn't (or isn't becoming) Waiting is a 400. Cleared when the task leaves Waiting. Optional.")]
        public DateTime? FollowUpDate { get; set; }

        public virtual IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (DueDate is { } due && ScheduledDate is { } scheduled && scheduled > due)
                yield return new ValidationResult("ScheduledDate must be on or before DueDate.", [nameof(ScheduledDate)]);

            if (!string.IsNullOrWhiteSpace(Recurrence))
            {
                if (DueDate is null && ScheduledDate is null)
                    yield return new ValidationResult("A recurring task needs a DueDate or a ScheduledDate.", [nameof(Recurrence)]);

                if (TaskService.ValidateRecurrence(Recurrence) is { } problem)
                    yield return new ValidationResult(problem, [nameof(Recurrence)]);
            }

            if (Tags is { } tags)
            {
                if (tags.Count > MaxTags)
                    yield return new ValidationResult($"A task can have at most {MaxTags} tags.", [nameof(Tags)]);

                if (tags.Any(t => string.IsNullOrWhiteSpace(t) || t.Trim().Length > MaxTagLength))
                    yield return new ValidationResult($"Tags must be non-empty and at most {MaxTagLength} characters.", [nameof(Tags)]);
            }

            foreach (var result in LinkMappings.Validate(Links, nameof(Links)))
                yield return result;

            if (GroupIds is { } groupIds && TooManyGroups(groupIds.Distinct().Count()) is { } groupsProblem)
                yield return new ValidationResult(groupsProblem, [nameof(GroupIds)]);

            if (BlockedBy is { } blockedBy && TooManyBlockers(blockedBy.Distinct().Count()) is { } blockersProblem)
                yield return new ValidationResult(blockersProblem, [nameof(BlockedBy)]);

            if (WaitingOn is { } waitingOn && waitingOn.Trim().Length > TaskItem.MaxWaitingOnLength)
                yield return new ValidationResult(
                    $"The WaitingOn field can be at most {TaskItem.MaxWaitingOnLength} characters (after trimming spaces).", [nameof(WaitingOn)]);
        }

        /// <summary>The problem with a task in this many distinct groups, or null when it is allowed (an import names them instead of using ids).</summary>
        public static string? TooManyGroups(int distinct) =>
            distinct > MaxGroups ? $"A task can be in at most {MaxGroups} groups." : null;

        /// <summary>The problem with a task blocked by this many distinct tasks, or null when it is allowed (an import names them by key).</summary>
        public static string? TooManyBlockers(int distinct) =>
            distinct > MaxBlockedBy ? $"A task can be blocked by at most {MaxBlockedBy} tasks." : null;

        /// <summary>
        /// WaitingOn and FollowUpDate describe a wait, so a task that ends up with any other
        /// <paramref name="status"/> can't have them. Called by the subclasses, which know the status;
        /// <paramref name="howToWait"/> ends the message with what to do instead.
        /// </summary>
        protected IEnumerable<ValidationResult> ValidateWait(StatusType status, string howToWait)
        {
            if (status == StatusType.Waiting) yield break;

            if (!string.IsNullOrWhiteSpace(WaitingOn))
                yield return new ValidationResult(
                    $"WaitingOn can only be set on a Waiting task, and this one would be {status}. {howToWait}", [nameof(WaitingOn)]);

            if (FollowUpDate is not null)
                yield return new ValidationResult(
                    $"FollowUpDate can only be set on a Waiting task, and this one would be {status}. {howToWait}", [nameof(FollowUpDate)]);
        }
    }
}
