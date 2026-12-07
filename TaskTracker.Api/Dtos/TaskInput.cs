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

        [Description("Reminders: up to 5 of { minutesBefore, of? }. Each fires minutesBefore minutes before the task's dueDate (of Due, the default) or its scheduledDate (of Scheduled). minutesBefore is 0 to 525600 (one year). Duplicates are merged, and the list comes back sorted. Replaced as a whole list, so leaving it out clears it. A reminder whose date the task doesn't have has no time (it is left out of reminderTimes). Optional.")]
        public List<ReminderDto>? Reminders { get; set; }

        [Description("How far along the task is, in progressUnit, e.g. 120 of 300 words: a number of 0 or more, up to 4 decimal places. With no progressTarget it is just a counter. Optional. Locked while the task is Done, like the other fields.")]
        public decimal? Progress { get; set; }

        [Description("The measure to reach, e.g. 300 (words) or 1000 (EUR): a number above 0. progressPercent is progress as a share of it. Optional; a recurring task starts its progress again at 0 each occurrence, keeping this target.")]
        public decimal? ProgressTarget { get; set; }

        [Description("What progress and progressTarget are counted in, e.g. words, pages or EUR: up to 20 characters after trimming. It needs a progress or a progressTarget (400 otherwise). Optional.")]
        public string? ProgressUnit { get; set; }

        [Description("Who the task is for, or who did it, e.g. Sam: free text, up to 100 characters after trimming; blank clears it. There are no accounts, so it grants nothing. Changeable on a Done task with PUT /api/tasks/{id}/assignee. Optional.")]
        public string? Assignee { get; set; }

        [Description("Where the task happens: a place name or address, up to 200 characters after trimming; blank clears it. Optional.")]
        public string? Location { get; set; }

        [Description("The place's latitude in decimal degrees, -90 to 90, kept to 6 decimal places. Send it together with longitude or not at all. Optional; no location text is needed.")]
        public decimal? Latitude { get; set; }

        [Description("The place's longitude in decimal degrees, -180 to 180, kept to 6 decimal places. Send it together with latitude or not at all. Optional.")]
        public decimal? Longitude { get; set; }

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

            foreach (var result in ReminderMappings.Validate(Reminders, nameof(Reminders)))
                yield return result;

            foreach (var result in ValidateProgress())
                yield return result;

            if (Assignee is { } assignee && assignee.Trim().Length > TaskItem.MaxAssigneeLength)
                yield return new ValidationResult(
                    $"The Assignee field can be at most {TaskItem.MaxAssigneeLength} characters (after trimming spaces).", [nameof(Assignee)]);

            foreach (var result in ValidateLocation())
                yield return result;

            if (GroupIds is { } groupIds && TooManyGroups(groupIds.Distinct().Count()) is { } groupsProblem)
                yield return new ValidationResult(groupsProblem, [nameof(GroupIds)]);

            if (BlockedBy is { } blockedBy && TooManyBlockers(blockedBy.Distinct().Count()) is { } blockersProblem)
                yield return new ValidationResult(blockersProblem, [nameof(BlockedBy)]);

            if (WaitingOn is { } waitingOn && waitingOn.Trim().Length > TaskItem.MaxWaitingOnLength)
                yield return new ValidationResult(
                    $"The WaitingOn field can be at most {TaskItem.MaxWaitingOnLength} characters (after trimming spaces).", [nameof(WaitingOn)]);
        }

        /// <summary>
        /// The rules for the progress fields: a progress of 0 or more, a target above 0, both within the decimal(18,4)
        /// columns, and a unit (after trimming, at most 20 characters) only when there is a progress or a target to measure.
        /// </summary>
        private IEnumerable<ValidationResult> ValidateProgress()
        {
            // Checked as they will be stored (rounded to 4 decimals), so a target like 0.00004 is a 400 here
            // rather than a value the database refuses on save.
            if (TaskMappings.AsProgress(Progress) is { } progress)
            {
                if (progress < 0)
                    yield return new ValidationResult("Progress can't be negative.", [nameof(Progress)]);
                else if (progress > TaskItem.MaxProgressValue)
                    yield return new ValidationResult($"Progress can be at most {TaskItem.MaxProgressValue}.", [nameof(Progress)]);
            }

            if (TaskMappings.AsProgress(ProgressTarget) is { } target)
            {
                if (target <= 0)
                    yield return new ValidationResult("ProgressTarget must be greater than 0 (it is kept to 4 decimal places). Leave it out for a plain counter.", [nameof(ProgressTarget)]);
                else if (target > TaskItem.MaxProgressValue)
                    yield return new ValidationResult($"ProgressTarget can be at most {TaskItem.MaxProgressValue}.", [nameof(ProgressTarget)]);
            }

            if (ProgressUnit is { } unit && !string.IsNullOrWhiteSpace(unit))
            {
                if (unit.Trim().Length > TaskItem.MaxProgressUnitLength)
                    yield return new ValidationResult(
                        $"The ProgressUnit field can be at most {TaskItem.MaxProgressUnitLength} characters (after trimming spaces).", [nameof(ProgressUnit)]);

                if (Progress is null && ProgressTarget is null)
                    yield return new ValidationResult(
                        "ProgressUnit needs a progress or a progressTarget to measure. Send one of them with it, or leave the unit out.", [nameof(ProgressUnit)]);
            }
        }

        private IEnumerable<ValidationResult> ValidateLocation()
        {
            if (Location is { } location && location.Trim().Length > TaskItem.MaxLocationLength)
                yield return new ValidationResult(
                    $"The Location field can be at most {TaskItem.MaxLocationLength} characters (after trimming spaces).", [nameof(Location)]);

            if (Latitude is < -90 or > 90)
                yield return new ValidationResult("Latitude must be between -90 and 90.", [nameof(Latitude)]);
            if (Longitude is < -180 or > 180)
                yield return new ValidationResult("Longitude must be between -180 and 180.", [nameof(Longitude)]);

            if (Latitude is null != Longitude is null)
                yield return new ValidationResult(
                    "Latitude and Longitude come together: send both or neither.",
                    [Latitude is null ? nameof(Latitude) : nameof(Longitude)]);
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
