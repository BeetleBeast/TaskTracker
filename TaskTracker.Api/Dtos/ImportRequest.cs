using System.ComponentModel;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using TaskTracker.Api.Model;

namespace TaskTracker.Api.Dtos
{
    /// <summary>
    /// The body of POST /api/tasks/import: a tree of tasks to create in one go, all or nothing. Groups and
    /// milestones are named, not given by id, and tasks of the import can block each other through keys.
    /// </summary>
    /// <remarks>
    /// MVC does not validate the tasks (<see cref="ValidateNeverAttribute"/>): TaskWorkflow checks each one
    /// as a create would (see <see cref="ImportTaskRequest.ToCreateRequest"/>) and reports every problem
    /// with its path in the body, e.g. tasks[2].subtasks[0].title, all in one 400. It also keeps MVC's
    /// validation from walking a deep tree of subtasks.
    /// </remarks>
    public class ImportRequest
    {
        /// <summary>The most tasks one import may create, counting subtasks at every level.</summary>
        public const int MaxTasks = 1000;

        /// <summary>How many levels of subtasks an import may have below a top-level task.</summary>
        public const int MaxDepth = 32;

        [Description("false (the default): every group and milestone named must already exist, or the import is a 400. true: the missing ones are created, in the same save as the tasks. A missing group is created at the top level (a plain name) or along its path (\"Parent/Child\", creating each missing part); a missing milestone is created Planned, without a group (a plain name) or in the group of its path (\"Group/v1.0\").")]
        public bool CreateMissing { get; set; }

        [ValidateNever]
        [Description("The top-level tasks to create, in order; each may have subtasks, nested. Between 1 and 1000 tasks in all, counting subtasks at every level. Required.")]
        public List<ImportTaskRequest?>? Tasks { get; set; }
    }

    /// <summary>
    /// One task of an import: the fields of a create (see <see cref="CreateTaskRequest"/>), with groups and the
    /// milestone by name, notes, subtasks and, for dependencies inside the import, a key and the keys it is blocked by.
    /// </summary>
    public class ImportTaskRequest
    {
        [Description("What needs doing. Required, up to 200 characters.")]
        public string? Title { get; set; }

        [Description("Extra detail. Optional, up to 4000 characters.")]
        public string? Description { get; set; }

        [Description("ToDo (the default), Backlog, InProgress, Waiting, InReview, Done or Cancelled, as on create. A Done task can't repeat, can't have open subtasks (at any depth) and keeps its own completedAt. InProgress is refused while a task in its blockedBy is open.")]
        public StatusType Status { get; set; } = StatusType.ToDo;

        [Description("1 to 10. Optional.")]
        public int? Priority { get; set; }

        [Description("Up to 20 tags of at most 50 characters, as on create. Optional.")]
        public List<string>? Tags { get; set; }

        [Description("Web links, as on create. Optional.")]
        public List<LinkDto>? Links { get; set; }

        [Description("Reminders, as on create: up to 5 of { minutesBefore, of? }, counted back from the task's dueDate or scheduledDate. Optional.")]
        public List<ReminderDto>? Reminders { get; set; }

        [Description("How far along the task is, as on create: a number of 0 or more. Optional.")]
        public decimal? Progress { get; set; }

        [Description("The measure to reach, as on create: a number above 0. Optional.")]
        public decimal? ProgressTarget { get; set; }

        [Description("What the progress is counted in, as on create: up to 20 characters, and needs a progress or a progressTarget. Optional.")]
        public string? ProgressUnit { get; set; }

        [Description("Who the task is for, or who did it, as on create: up to 100 characters. Optional.")]
        public string? Assignee { get; set; }

        [Description("Where the task happens, as on create: up to 200 characters. Optional.")]
        public string? Location { get; set; }

        [Description("The place's latitude, as on create: -90 to 90, together with longitude. Optional.")]
        public decimal? Latitude { get; set; }

        [Description("The place's longitude, as on create: -180 to 180. Optional.")]
        public decimal? Longitude { get; set; }

        [Description("A wall-clock time, as on create. Optional.")]
        public DateTime? DueDate { get; set; }

        [Description("A wall-clock time, which may be after dueDate, as on create. Optional.")]
        public DateTime? ScheduledDate { get; set; }

        [Description("An iCalendar RRULE, as on create. Optional; needs dueDate or scheduledDate, and can't be combined with Done.")]
        public string? Recurrence { get; set; }

        [Description("Schedule (the default) or Completion, as on create.")]
        public RepeatFrom RepeatFrom { get; set; } = RepeatFrom.Schedule;

        [Description("Only with status Waiting: who or what it waits on, up to 200 characters.")]
        public string? WaitingOn { get; set; }

        [Description("Only with status Waiting: when to chase it up, a wall-clock time.")]
        public DateTime? FollowUpDate { get; set; }

        [Description("When it was created, as on create: a wall-clock time, not in the future and not after completedAt. Left out, it is now (or the completedAt of a Done task that has one).")]
        public DateTime? CreatedAt { get; set; }

        [Description("Only with status Done: when it was completed, as on create. Left out, it stays empty and the completion log gets no entry.")]
        public DateTime? CompletedAt { get; set; }

        [Description("The groups to put it in, by name: up to 20 (counted once resolved, so two spellings of one group count once). A plain name (\"home\") must match exactly one group anywhere, ignoring case: one that exists, or one this import creates along a path (400 when it matches several: use its path). A path (\"coding/TaskTracker\") is followed from the top level down. A name that matches nothing is a 400 unless createMissing is true. '/' always separates, so a group whose own name contains '/' can't be named (400).")]
        public List<string?>? Groups { get; set; }

        [Description("The milestone it is aimed at, by name, e.g. \"v0.29.1\": it must match exactly one milestone, ignoring case. When several groups have a milestone of that name, put the group's path in front: \"TaskTracker/v0.29.1\" (the part before the last '/' is a group name or path, found as for groups). A name that matches nothing is a 400 unless createMissing is true. '/' always separates, so a milestone whose own name contains '/' can't be named (400). Optional.")]
        public string? Milestone { get; set; }

        [Description("Notes to add, kept in the order sent: { body, kind?, createdAt? } (up to 100). body and kind as on POST /api/tasks/{id}/notes; createdAt, a wall-clock time not in the future, is now when left out.")]
        public List<ImportNoteRequest?>? Notes { get; set; }

        [Description("Its subtasks, in order, each an import task like this one. They can nest up to 32 levels below a top-level task.")]
        public List<ImportTaskRequest?>? Subtasks { get; set; }

        [Description("A name for this task inside the import, so other tasks of the import can list it in blockedBy. Optional, up to 100 characters, unique within the import (compared exactly). Not stored.")]
        public string? Key { get; set; }

        [Description("The keys of the tasks of this import that block it: up to 20. Each must be the key of another task of the import, and they can't form a loop. Optional.")]
        public List<string?>? BlockedBy { get; set; }

        /// <summary>
        /// The create this task amounts to, without what the import resolves itself (parent, groups,
        /// milestone, blockers), so it goes through the same checks and the same mapping as POST /api/tasks.
        /// </summary>
        public CreateTaskRequest ToCreateRequest() => new()
        {
            Title = Title ?? string.Empty,
            Description = Description,
            Status = Status,
            Priority = Priority,
            Tags = Tags,
            Links = Links,
            Reminders = Reminders,
            Progress = Progress,
            ProgressTarget = ProgressTarget,
            ProgressUnit = ProgressUnit,
            Assignee = Assignee,
            Location = Location,
            Latitude = Latitude,
            Longitude = Longitude,
            DueDate = DueDate,
            ScheduledDate = ScheduledDate,
            Recurrence = Recurrence,
            RepeatFrom = RepeatFrom,
            WaitingOn = WaitingOn,
            FollowUpDate = FollowUpDate,
            CreatedAt = CreatedAt,
            CompletedAt = CompletedAt,
        };
    }

    /// <summary>A note on a task of an import.</summary>
    public class ImportNoteRequest
    {
        /// <summary>The most notes one task of an import may carry.</summary>
        public const int MaxPerTask = 100;

        [Description("The note's text. Required, not empty or only spaces, up to 4000 characters after trimming.")]
        public string? Body { get; set; }

        [Description("Optional: Feedback, Decision or Log (not case sensitive).")]
        public NoteKind? Kind { get; set; }

        [Description("When the note was written, a wall-clock time not in the future. Optional: left out, it is now.")]
        public DateTime? CreatedAt { get; set; }
    }
}
