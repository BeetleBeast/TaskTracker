using TaskTracker.Api.Http;
using TaskTracker.Api.Model;
using TaskTracker.Api.Repositories;

namespace TaskTracker.Api.Dtos
{
    /// <summary>
    /// Hand-written conversions between the API shapes (DTOs) and the stored entity. Every
    /// field is copied explicitly, so adding a field to a DTO without mapping it shows up here.
    /// </summary>
    public static class TaskMappings
    {
        /// <summary>
        /// Builds a new entity from a create request. The server sets Id and UpdatedAt (now). A task created as
        /// Done counts as completed once, with the request's CompletedAt (which may be empty); any other task has
        /// never been completed. CreatedAt is the request's; left out, it is the CompletedAt of a Done task when
        /// that is known (a task isn't completed before it exists), otherwise now.
        /// </summary>
        public static TaskItem ToEntity(this CreateTaskRequest request, DateTime now)
        {
            var done = request.Status == StatusType.Done;
            var completedAt = done ? AsFloating(request.CompletedAt) : null;
            var task = new TaskItem
            {
                Title = request.Title.Trim(),
                Status = request.Status,
                CompletionCount = done ? 1 : 0,
                History = new HistoryModel
                {
                    CreatedAt = AsFloating(request.CreatedAt) ?? completedAt ?? now,
                    UpdatedAt = now,
                    CompletedAt = completedAt,
                },
            };
            CopyInputFields(request, task);
            return task;
        }

        /// <summary>
        /// Copies an update request onto an existing entity. Id, CompletionCount and the
        /// created/completed history are left alone; UpdatedAt is refreshed.
        /// </summary>
        public static void ApplyTo(this UpdateTaskRequest request, TaskItem task, DateTime now)
        {
            ArgumentNullException.ThrowIfNull(task);

            task.Title = request.Title.Trim();
            task.Status = request.Status;
            CopyInputFields(request, task);
            task.History.UpdatedAt = now;
        }

        /// <summary>
        /// The task as the API returns it. <paramref name="dependencies"/> is what it is blocked by and
        /// blocks (see <see cref="ITaskRepository.GetDependencyViewsAsync"/>): without it, blockedBy is read
        /// from the task's loaded rows, and blocked and blocking stay empty.
        /// </summary>
        public static TaskResponse ToResponse(this TaskItem task, TaskDependencyView? dependencies = null) => new(
            task.Id,
            task.Title,
            task.Description,
            task.Status,
            task.WaitingOn,
            task.FollowUpDate,
            task.Priority,
            task.Tags,
            task.Links.ToDtos(),
            task.Memberships.Select(m => m.GroupId).Order().ToList(),
            task.ParentId,
            dependencies?.SubtaskCount ?? 0,
            dependencies?.SubtasksDone ?? 0,
            task.Rank,
            task.LinkedTaskId,
            task.MilestoneId,
            Dependencies(task, dependencies).BlockedBy,
            Dependencies(task, dependencies).Blocked,
            Dependencies(task, dependencies).Blocking,
            task.DueDate,
            task.ScheduledDate,
            task.Recurrence,
            task.RepeatFrom,
            task.Reminders.ToDtos(),
            ReminderMappings.TimesOf(task),
            task.Progress,
            task.ProgressTarget,
            task.ProgressUnit,
            ProgressPercent(task.Progress, task.ProgressTarget),
            task.Assignee,
            task.Location,
            task.Latitude,
            task.Longitude,
            task.CompletionCount,
            task.History.CreatedAt,
            task.History.UpdatedAt,
            task.History.CompletedAt,
            ETags.Version(task.RowVersion));

        private static TaskDependencyView Dependencies(TaskItem task, TaskDependencyView? given) =>
            given ?? new TaskDependencyView(task.Dependencies.Select(d => d.BlockedById).Order().ToList(), [], []);

        // The fields create and update have in common (everything on TaskInput except Title,
        // which both trim themselves above).
        private static void CopyInputFields(TaskInput input, TaskItem task)
        {
            task.Description = string.IsNullOrWhiteSpace(input.Description) ? null : input.Description.Trim();
            task.Priority = input.Priority;
            task.Tags = CleanTags(input.Tags);
            task.Links = input.Links.ToLinks();
            task.SetGroups(input.GroupIds ?? []);
            task.ParentId = input.ParentId;
            task.LinkedTaskId = input.LinkedTaskId;
            task.MilestoneId = input.MilestoneId;
            task.SetBlockedBy(input.BlockedBy ?? []);
            task.DueDate = AsFloating(input.DueDate);
            task.ScheduledDate = AsFloating(input.ScheduledDate);
            task.Recurrence = string.IsNullOrWhiteSpace(input.Recurrence) ? null : input.Recurrence.Trim();
            task.RepeatFrom = input.RepeatFrom;
            // Validation has made sure these are empty unless the task is (becoming) Waiting.
            task.WaitingOn = CleanWaitingOn(input.WaitingOn);
            task.FollowUpDate = AsFloating(input.FollowUpDate);
            task.Reminders = input.Reminders.ToReminders();
            task.Progress = AsProgress(input.Progress);
            task.ProgressTarget = AsProgress(input.ProgressTarget);
            task.ProgressUnit = CleanText(input.ProgressUnit);
            task.Assignee = CleanText(input.Assignee);
            task.Location = CleanText(input.Location);
            task.Latitude = AsCoordinate(input.Latitude);
            task.Longitude = AsCoordinate(input.Longitude);
        }

        /// <summary>Trims the text and turns blank into null, as stored.</summary>
        public static string? CleanWaitingOn(string? waitingOn) => CleanText(waitingOn);

        /// <summary>Trims the text and turns blank into null, as stored.</summary>
        public static string? CleanText(string? text) =>
            string.IsNullOrWhiteSpace(text) ? null : text.Trim();

        /// <summary>A progress as stored: rounded to the 4 decimal places the column keeps.</summary>
        public static decimal? AsProgress(decimal? value) =>
            value is { } v ? Math.Round(v, 4, MidpointRounding.AwayFromZero) : null;

        /// <summary>A coordinate as stored: rounded to the 6 decimal places the column keeps.</summary>
        public static decimal? AsCoordinate(decimal? value) =>
            value is { } v ? Math.Round(v, 6, MidpointRounding.AwayFromZero) : null;

        /// <summary>
        /// progress as a percentage of its target, rounded to 1 decimal place (it can go over 100). Null when either
        /// is missing.
        /// </summary>
        public static decimal? ProgressPercent(decimal? progress, decimal? target) =>
            progress is { } p && target is { } t
                ? Math.Round(p / t * 100, 1, MidpointRounding.AwayFromZero)
                : null;

        /// <summary>
        /// Makes the task's memberships exactly these groups: drops the others and adds the
        /// missing ones, leaving existing rows alone so EF never sees the same key twice.
        /// </summary>
        public static void SetGroups(this TaskItem task, IEnumerable<int> groupIds)
        {
            var wanted = groupIds.ToHashSet();
            task.Memberships.RemoveAll(m => !wanted.Contains(m.GroupId));

            var present = task.Memberships.Select(m => m.GroupId).ToHashSet();
            foreach (var id in wanted.Where(id => !present.Contains(id)).Order())
                task.Memberships.Add(new TaskGroup { GroupId = id });
        }

        /// <summary>
        /// Makes the task's blocked-by rows exactly these tasks, the same way as <see cref="SetGroups"/>.
        /// The task's <see cref="TaskItem.Dependencies"/> must have been loaded (or be a new task's).
        /// </summary>
        public static void SetBlockedBy(this TaskItem task, IEnumerable<int> blockedByIds)
        {
            var wanted = blockedByIds.ToHashSet();
            task.Dependencies.RemoveAll(d => !wanted.Contains(d.BlockedById));

            var present = task.Dependencies.Select(d => d.BlockedById).ToHashSet();
            foreach (var id in wanted.Where(id => !present.Contains(id)).Order())
                task.Dependencies.Add(new TaskDependency { BlockedById = id });
        }

        // Trim, drop duplicates (ignoring case, keeping the first spelling), keep order.
        private static List<string> CleanTags(List<string>? tags) =>
            tags is null
                ? []
                : tags.Select(t => t.Trim())
                      .Distinct(StringComparer.OrdinalIgnoreCase)
                      .ToList();

        // Task dates are "wall clock" values, not instants: "Friday 17:00" means 17:00 wherever
        // you are. Drop any UTC/local marker so nothing converts them later.
        public static DateTime? AsFloating(DateTime? value) =>
            value is { } v ? DateTime.SpecifyKind(v, DateTimeKind.Unspecified) : null;
    }
}
