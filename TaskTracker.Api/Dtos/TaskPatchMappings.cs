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
                Reminders = task.Reminders.ToDtos(),
                Progress = task.Progress,
                ProgressTarget = task.ProgressTarget,
                ProgressUnit = task.ProgressUnit,
                Assignee = task.Assignee,
                Location = task.Location,
                Latitude = task.Latitude,
                Longitude = task.Longitude,
                GroupIds = [.. task.Memberships.Select(m => m.GroupId).Order()],
                ParentId = task.ParentId,
                LinkedTaskId = task.LinkedTaskId,
                MilestoneId = task.MilestoneId,
                BlockedBy = [.. task.Dependencies.Select(d => d.BlockedById).Order()],
                DueDate = task.DueDate,
                ScheduledDate = task.ScheduledDate,
                Recurrence = task.Recurrence,
                RepeatFrom = task.RepeatFrom,
                WaitingOn = task.WaitingOn,
                FollowUpDate = task.FollowUpDate,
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
            if (patch.IsSet(nameof(TaskPatchRequest.Reminders))) target.Reminders = patch.Reminders;
            if (patch.IsSet(nameof(TaskPatchRequest.Progress))) target.Progress = patch.Progress;
            if (patch.IsSet(nameof(TaskPatchRequest.ProgressTarget))) target.ProgressTarget = patch.ProgressTarget;
            if (patch.IsSet(nameof(TaskPatchRequest.ProgressUnit))) target.ProgressUnit = patch.ProgressUnit;
            if (patch.IsSet(nameof(TaskPatchRequest.Assignee))) target.Assignee = patch.Assignee;
            if (patch.IsSet(nameof(TaskPatchRequest.Location))) target.Location = patch.Location;
            if (patch.IsSet(nameof(TaskPatchRequest.Latitude))) target.Latitude = patch.Latitude;
            if (patch.IsSet(nameof(TaskPatchRequest.Longitude))) target.Longitude = patch.Longitude;
            if (patch.IsSet(nameof(TaskPatchRequest.GroupIds))) target.GroupIds = patch.GroupIds;
            if (patch.IsSet(nameof(TaskPatchRequest.ParentId))) target.ParentId = patch.ParentId;
            if (patch.IsSet(nameof(TaskPatchRequest.LinkedTaskId))) target.LinkedTaskId = patch.LinkedTaskId;
            if (patch.IsSet(nameof(TaskPatchRequest.MilestoneId))) target.MilestoneId = patch.MilestoneId;
            if (patch.IsSet(nameof(TaskPatchRequest.BlockedBy))) target.BlockedBy = patch.BlockedBy;
            if (patch.IsSet(nameof(TaskPatchRequest.DueDate))) target.DueDate = patch.DueDate;
            if (patch.IsSet(nameof(TaskPatchRequest.ScheduledDate))) target.ScheduledDate = patch.ScheduledDate;
            if (patch.IsSet(nameof(TaskPatchRequest.Recurrence))) target.Recurrence = patch.Recurrence;
            if (patch.IsSet(nameof(TaskPatchRequest.RepeatFrom))) target.RepeatFrom = patch.RepeatFrom ?? RepeatFrom.Schedule;
            if (patch.IsSet(nameof(TaskPatchRequest.WaitingOn))) target.WaitingOn = patch.WaitingOn;
            if (patch.IsSet(nameof(TaskPatchRequest.FollowUpDate))) target.FollowUpDate = patch.FollowUpDate;

            // The task's current wait goes when the result isn't Waiting (e.g. a patch of only the
            // status, from Waiting to InProgress). A wait the patch itself sends is kept, so that
            // validation reports it: it can't be set on a task that won't be Waiting.
            if (target.Status != StatusType.Waiting)
            {
                if (!patch.IsSet(nameof(TaskPatchRequest.WaitingOn))) target.WaitingOn = null;
                if (!patch.IsSet(nameof(TaskPatchRequest.FollowUpDate))) target.FollowUpDate = null;
            }
        }

        /// <summary>
        /// The update request that would make the task <paramref name="status"/> and change nothing
        /// else, except that leaving Waiting also drops the wait (WaitingOn and FollowUpDate). Used by
        /// the status moves.
        /// </summary>
        public static UpdateTaskRequest ToMoveRequest(this TaskItem task, StatusType status)
        {
            var request = task.ToUpdateRequest();
            request.Status = status;
            if (status != StatusType.Waiting)
            {
                request.WaitingOn = null;
                request.FollowUpDate = null;
            }
            return request;
        }
    }
}
