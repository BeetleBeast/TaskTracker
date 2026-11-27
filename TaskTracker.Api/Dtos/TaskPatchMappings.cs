using TaskTracker.Api.Model;

namespace TaskTracker.Api.Dtos
{
    /// <summary>
    /// Turns a partial update into a full one: the task's current state is copied into an
    /// <see cref="UpdateTaskRequest"/>, the patch is laid over it, and the result goes through
    /// exactly the same validation and <see cref="TaskMappings.ApplyTo"/> as a PUT.
    /// </summary>
    public static class TaskPatchMappings
    {
        /// <summary>
        /// The update request that would leave the task as it is (a PUT of its current state).
        /// Every editable field is copied, so applying it changes nothing but UpdatedAt.
        /// </summary>
        public static UpdateTaskRequest ToUpdateRequest(this TaskItem task)
        {
            ArgumentNullException.ThrowIfNull(task);

            return new UpdateTaskRequest
            {
                Title = task.Title,
                Status = task.Status,
                Description = task.Description,
                Priority = task.Priority,
                Tags = [.. task.Tags],
                Links = task.Links.ToDtos(),
                GroupIds = [.. task.Memberships.Select(m => m.GroupId).Order()],
                ParentId = task.ParentId,
                LinkedTaskId = task.LinkedTaskId,
                DueDate = task.DueDate,
                ScheduledDate = task.ScheduledDate,
                Recurrence = task.Recurrence,
                RepeatFrom = task.RepeatFrom,
            };
        }

        /// <summary>
        /// Lays the patch over a full update request (RFC 7396): fields in the patch replace,
        /// null clears, fields left out stay. A null Title is copied through so validation
        /// reports it; a null Status is skipped (the patch's own validation already rejects it).
        /// </summary>
        public static void ApplyTo(this TaskPatchRequest patch, UpdateTaskRequest target)
        {
            ArgumentNullException.ThrowIfNull(target);

            if (patch.IsSet(nameof(TaskPatchRequest.Title))) target.Title = patch.Title!;
            if (patch.IsSet(nameof(TaskPatchRequest.Status)) && patch.Status is { } status) target.Status = status;
            if (patch.IsSet(nameof(TaskPatchRequest.Description))) target.Description = patch.Description;
            if (patch.IsSet(nameof(TaskPatchRequest.Priority))) target.Priority = patch.Priority;
            if (patch.IsSet(nameof(TaskPatchRequest.Tags))) target.Tags = patch.Tags;
            if (patch.IsSet(nameof(TaskPatchRequest.Links))) target.Links = patch.Links;
            if (patch.IsSet(nameof(TaskPatchRequest.GroupIds))) target.GroupIds = patch.GroupIds;
            if (patch.IsSet(nameof(TaskPatchRequest.ParentId))) target.ParentId = patch.ParentId;
            if (patch.IsSet(nameof(TaskPatchRequest.LinkedTaskId))) target.LinkedTaskId = patch.LinkedTaskId;
            if (patch.IsSet(nameof(TaskPatchRequest.DueDate))) target.DueDate = patch.DueDate;
            if (patch.IsSet(nameof(TaskPatchRequest.ScheduledDate))) target.ScheduledDate = patch.ScheduledDate;
            if (patch.IsSet(nameof(TaskPatchRequest.Recurrence))) target.Recurrence = patch.Recurrence;
            if (patch.IsSet(nameof(TaskPatchRequest.RepeatFrom))) target.RepeatFrom = patch.RepeatFrom ?? RepeatFrom.Schedule;
        }
    }
}
