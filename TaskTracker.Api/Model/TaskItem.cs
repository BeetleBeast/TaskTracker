using System;
using System.ComponentModel.DataAnnotations;

namespace TaskTracker.Api.Model
{
    public class TaskItem
    {
        // Assigned by the database (identity column).
        public int Id { get; set; }
        [Required]
        public required string Title { get; set; }

        public string? Description { get; set; }

        public StatusType Status { get; set; } = StatusType.ToDo;

        public const int MaxWaitingOnLength = 200;

        // Only while the task is Waiting: who or what it is waiting on, and when to chase it up
        // (a wall-clock time, like DueDate). They describe that wait, so leaving Waiting clears them.
        public string? WaitingOn { get; set; }
        public DateTime? FollowUpDate { get; set; }

        [Range(1, 10)]
        public int? Priority { get; set; }

        public List<string> Tags { get; set; } = [];

        // Web links, kept in order. Stored as a JSON array in the row.
        public List<Link> Links { get; set; } = [];

        public int? ParentId { get; set; }

        // The task's manual position among its siblings (the tasks with the same ParentId; all
        // top-level tasks are one list). Lower is earlier; ties are broken by Id. Neighbours are
        // RankGap apart, so a move only has to write the moved task (see Service/Ranks.cs).
        // Maintained by the server: a new task goes last, a task given a new parent goes last in
        // it, and POST /api/tasks/{id}/move places it.
        public long Rank { get; set; }

        public const long RankGap = 1024;

        // An earlier task this one follows up on or relates to (e.g. a task that was marked Done
        // and led to more work). The link lives on the newer task and points back, so the earlier
        // task is never touched.
        public int? LinkedTaskId { get; set; }

        // The milestone (a release, an event day, a deadline) this task is aimed at.
        public int? MilestoneId { get; set; }

        // When MilestoneId was last set (server time), kept by TaskDbContext. Null without a milestone, and for
        // tasks given theirs before this was recorded.
        public DateTime? MilestoneSetAt { get; set; }

        // Reminders: each is a time MinutesBefore one of the task's dates (see Dtos/ReminderDto.cs). Only the
        // data is kept here; notifying is the consumer's job. Relative to the dates, so a recurring task's
        // reminders move with it. Stored as a JSON array in the row, like Links.
        public List<Reminder> Reminders { get; set; } = [];

        // Progress towards a measure, e.g. 120 of 300 words. Progress is a counter (a target is not needed); the
        // target, when there is one, is above 0; the unit is a short label. Stored as decimal(18,4).
        public decimal? Progress { get; set; }
        public decimal? ProgressTarget { get; set; }
        public string? ProgressUnit { get; set; }

        public const int MaxProgressUnitLength = 20;

        // The largest value the decimal(18,4) columns hold.
        public const decimal MaxProgressValue = 99999999999999.9999m;

        // Who the task is for, or who did it. Free text: there are no accounts, so no permissions hang on it.
        public string? Assignee { get; set; }

        public const int MaxAssigneeLength = 100;

        // Where the task happens: a place name or address, and optionally its coordinates (both or neither),
        // stored as decimal(9,6).
        public string? Location { get; set; }
        public decimal? Latitude { get; set; }
        public decimal? Longitude { get; set; }

        public const int MaxLocationLength = 200;

        public DateTime? DueDate { get; set; }
        public DateTime? ScheduledDate { get; set; }

        public string? Recurrence { get; set; }     // RRULE
        public RepeatFrom RepeatFrom { get; set; } = RepeatFrom.Schedule;

        public int CompletionCount { get; set; }

        // The groups this task is directly in. Being in a subgroup also counts as being in the
        // groups above it, and being a subtask counts as being in the groups of its parent task.
        // That is worked out when listing, not stored here.
        public List<TaskGroup> Memberships { get; set; } = [];

        // The tasks that block this one (this task is TaskId in each row). Only loaded when a
        // request reads or replaces the list; whether a blocker is still open is worked out when
        // reading, not stored here.
        public List<TaskDependency> Dependencies { get; set; } = [];

        public HistoryModel History { get; set; } = new HistoryModel();

        // The account that created it (AppUser.Id); null when made with the API key or with accounts off. Stored,
        // never sent in a response, and nothing filters by it yet.
        public string? OwnerId { get; set; }

        // The Idempotency-Key a client sent when creating it (POST /api/tasks), so a retry gets this task back instead of
        // making a second one. Stored, never sent in a response. Null for tasks created without one.
        public Guid? ClientKey { get; set; }

        // SQL Server rowversion: the database changes it on every write to the row. Used as the
        // concurrency token (a save based on an old value fails) and sent to clients as the ETag.
        public byte[] RowVersion { get; set; } = [];

        /// <summary>Forgets the wait (WaitingOn and FollowUpDate), for a task that is leaving Waiting.</summary>
        public void ClearWait()
        {
            WaitingOn = null;
            FollowUpDate = null;
        }

    }
}
