using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Runtime.CompilerServices;
using TaskTracker.Api.Model;

namespace TaskTracker.Api.Dtos
{
    /// <summary>
    /// A JSON merge patch (RFC 7396) for a task (PATCH /api/tasks/{id}). A field that is left out
    /// keeps its current value; a field sent as null is cleared; any other value replaces it.
    /// Lists (tags, links, reminders, groupIds, blockedBy) are replaced as a whole, never merged item by item.
    /// </summary>
    /// <remarks>
    /// "Left out" and "null" both arrive as a null property value, so each setter records that it
    /// was called. System.Text.Json only calls the setters of members present in the body, so
    /// <see cref="IsSet"/> tells them apart. The properties stay plain nullable values, which keeps
    /// the OpenAPI schema an ordinary object with the same field names as the task.
    /// The patch is not validated on its own beyond the basics: it is applied to a copy of the
    /// task (<see cref="TaskPatchMappings.ApplyTo"/>) and the merged result is checked with the
    /// same rules as PUT.
    /// </remarks>
    public sealed class TaskPatchRequest : IValidatableObject
    {
        private readonly HashSet<string> _set = new(StringComparer.Ordinal);

        private string? _title;
        private string? _description;
        private StatusType? _status;
        private int? _priority;
        private List<string>? _tags;
        private List<LinkDto>? _links;
        private List<ReminderDto>? _reminders;
        private decimal? _progress;
        private decimal? _progressTarget;
        private string? _progressUnit;
        private string? _assignee;
        private string? _location;
        private decimal? _latitude;
        private decimal? _longitude;
        private List<int>? _groupIds;
        private int? _parentId;
        private int? _linkedTaskId;
        private int? _milestoneId;
        private List<int>? _blockedBy;
        private DateTime? _dueDate;
        private DateTime? _scheduledDate;
        private string? _recurrence;
        private RepeatFrom? _repeatFrom;
        private string? _waitingOn;
        private DateTime? _followUpDate;

        [StringLength(200)]
        [Description("New title, up to 200 characters. Can't be null or blank.")]
        public string? Title { get => _title; set => Set(ref _title, value); }

        [StringLength(4000)]
        [Description("New description, up to 4000 characters. null clears it.")]
        public string? Description { get => _description; set => Set(ref _description, value); }

        [EnumDataType(typeof(StatusType))]
        [Description("New status. Can't be null, and can't be Done: use the complete endpoint.")]
        public StatusType? Status { get => _status; set => Set(ref _status, value); }

        [Range(1, 10)]
        [Description("New priority, from 1 to 10. null clears it.")]
        public int? Priority { get => _priority; set => Set(ref _priority, value); }

        [Description("The complete new list of tags (up to 20, each up to 50 characters). Replaces the current tags; null or [] clears them.")]
        public List<string>? Tags { get => _tags; set => Set(ref _tags, value); }

        [Description("The complete new list of links (up to 20 of { url, label?, thumbnailUrl? }). Replaces the current links; null or [] clears them.")]
        public List<LinkDto>? Links { get => _links; set => Set(ref _links, value); }

        [Description("The complete new list of reminders (up to 5 of { minutesBefore, of? }). Replaces the current reminders; null or [] clears them.")]
        public List<ReminderDto>? Reminders { get => _reminders; set => Set(ref _reminders, value); }

        [Description("New progress, 0 or more. null clears it.")]
        public decimal? Progress { get => _progress; set => Set(ref _progress, value); }

        [Description("New progress target, above 0. null clears it (the progress then counts on its own).")]
        public decimal? ProgressTarget { get => _progressTarget; set => Set(ref _progressTarget, value); }

        [Description("New unit of the progress, up to 20 characters. null clears it. Needs a progress or a progressTarget once merged (400 otherwise).")]
        public string? ProgressUnit { get => _progressUnit; set => Set(ref _progressUnit, value); }

        [Description("New assignee, up to 100 characters (after trimming). null clears it.")]
        public string? Assignee { get => _assignee; set => Set(ref _assignee, value); }

        [Description("New location, up to 200 characters (after trimming). null clears it.")]
        public string? Location { get => _location; set => Set(ref _location, value); }

        [Description("New latitude, -90 to 90. null clears it. The task must end up with both coordinates or neither (400 otherwise).")]
        public decimal? Latitude { get => _latitude; set => Set(ref _latitude, value); }

        [Description("New longitude, -180 to 180. null clears it.")]
        public decimal? Longitude { get => _longitude; set => Set(ref _longitude, value); }

        [Description("The complete new list of group ids (up to 20). Replaces the current groups; null or [] takes the task out of all of them.")]
        public List<int>? GroupIds { get => _groupIds; set => Set(ref _groupIds, value); }

        [Description("Id of the task to make this one a subtask of. null makes it a top-level task.")]
        public int? ParentId { get => _parentId; set => Set(ref _parentId, value); }

        [Description("Id of the earlier task this one links back to. null removes the link.")]
        public int? LinkedTaskId { get => _linkedTaskId; set => Set(ref _linkedTaskId, value); }

        [Description("Id of the milestone to aim the task at. null takes it off its milestone.")]
        public int? MilestoneId { get => _milestoneId; set => Set(ref _milestoneId, value); }

        [Description("The complete new list of ids of the tasks that block this one (up to 20). Replaces the current list; null or [] clears it. While any of them is open the task can't be started or completed.")]
        public List<int>? BlockedBy { get => _blockedBy; set => Set(ref _blockedBy, value); }

        [Description("New due date, without a timezone offset, e.g. 2026-12-01T17:00:00. null clears it.")]
        public DateTime? DueDate { get => _dueDate; set => Set(ref _dueDate, value); }

        [Description("New scheduled date, in the same format as dueDate. May be after dueDate. null clears it.")]
        public DateTime? ScheduledDate { get => _scheduledDate; set => Set(ref _scheduledDate, value); }

        [StringLength(500)]
        [Description("New repeat rule (an iCalendar RRULE such as FREQ=WEEKLY;BYDAY=MO). The task must end up with a dueDate or scheduledDate. null makes it a one-off task.")]
        public string? Recurrence { get => _recurrence; set => Set(ref _recurrence, value); }

        [EnumDataType(typeof(RepeatFrom))]
        [Description("Schedule or Completion. null puts it back to the default, Schedule.")]
        public RepeatFrom? RepeatFrom { get => _repeatFrom; set => Set(ref _repeatFrom, value); }

        [Description("Who or what the task is waiting on, up to 200 characters (after trimming). Only for a task that is, or with this patch becomes, Waiting (400 otherwise). null clears it. Left out, it is kept while the task stays Waiting and cleared when it leaves.")]
        public string? WaitingOn { get => _waitingOn; set => Set(ref _waitingOn, value); }

        [Description("When to chase the wait up, in the same format as dueDate. Only for a task that is, or with this patch becomes, Waiting (400 otherwise). null clears it. Left out, it is kept while the task stays Waiting and cleared when it leaves.")]
        public DateTime? FollowUpDate { get => _followUpDate; set => Set(ref _followUpDate, value); }

        /// <summary>Whether the field (a property name, e.g. nameof(Title)) was in the patch, as a value or as null.</summary>
        public bool IsSet(string property) => _set.Contains(property);

        /// <summary>Whether that field is the only one in the patch.</summary>
        public bool SetsOnly(string property) => _set.Count == 1 && IsSet(property);

        private void Set<T>(ref T field, T value, [CallerMemberName] string property = "")
        {
            field = value;
            _set.Add(property);
        }

        // Only what the merged result can't show: a required field sent as null. (A null Status
        // can't even be copied onto the merged request.) Everything else is checked after merging.
        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (IsSet(nameof(Title)) && Title is null)
                yield return new ValidationResult("Title can't be cleared. Leave it out to keep the current title.", [nameof(Title)]);

            if (IsSet(nameof(Status)) && Status is null)
                yield return new ValidationResult("Status can't be cleared. Leave it out to keep the current status.", [nameof(Status)]);
        }
    }
}
