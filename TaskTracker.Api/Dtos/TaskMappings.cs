using TaskTracker.Api.Http;
using TaskTracker.Api.Model;

namespace TaskTracker.Api.Dtos
{
    /// <summary>
    /// Hand-written conversions between the API shapes (DTOs) and the stored entity. Every
    /// field is copied explicitly, so adding a field to a DTO without mapping it shows up here.
    /// </summary>
    public static class TaskMappings
    {
        /// <summary>Builds a new entity from a create request. The server sets Id and history.</summary>
        public static TaskItem ToEntity(this CreateTaskRequest request, DateTime now)
        {
            var task = new TaskItem
            {
                Title = request.Title.Trim(),
                Status = request.Status,
                CompletionCount = 0,
                History = new HistoryModel { CreatedAt = now, UpdatedAt = now },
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

        public static TaskResponse ToResponse(this TaskItem task) => new(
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
            task.LinkedTaskId,
            task.MilestoneId,
            task.DueDate,
            task.ScheduledDate,
            task.Recurrence,
            task.RepeatFrom,
            task.CompletionCount,
            task.History.CreatedAt,
            task.History.UpdatedAt,
            task.History.CompletedAt,
            ETags.Version(task.RowVersion));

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
            task.DueDate = AsFloating(input.DueDate);
            task.ScheduledDate = AsFloating(input.ScheduledDate);
            task.Recurrence = string.IsNullOrWhiteSpace(input.Recurrence) ? null : input.Recurrence.Trim();
            task.RepeatFrom = input.RepeatFrom;
            // Validation has made sure these are empty unless the task is (becoming) Waiting.
            task.WaitingOn = CleanWaitingOn(input.WaitingOn);
            task.FollowUpDate = AsFloating(input.FollowUpDate);
        }

        /// <summary>Trims the text and turns blank into null, as stored.</summary>
        public static string? CleanWaitingOn(string? waitingOn) =>
            string.IsNullOrWhiteSpace(waitingOn) ? null : waitingOn.Trim();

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
