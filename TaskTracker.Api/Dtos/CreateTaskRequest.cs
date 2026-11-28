using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using TaskTracker.Api.Model;

namespace TaskTracker.Api.Dtos
{
    /// <summary>
    /// Creates a task (POST /api/tasks), and is what each task of an import becomes (see
    /// <see cref="ImportTaskRequest.ToCreateRequest"/>), so the two are checked and mapped the same way.
    /// A task can be created in any status, Done included, so finished work can be recorded as it was.
    /// </summary>
    public class CreateTaskRequest : TaskInput
    {
        [EnumDataType(typeof(StatusType))]
        [Description("Where the new task starts: ToDo (the default), Backlog, InProgress, Waiting, InReview, Done or Cancelled. Done records finished work (it is locked like any Done task, completionCount is 1) and can't be combined with recurrence. InProgress is refused while a task in blockedBy is open, as starting would be.")]
        public StatusType Status { get; set; } = StatusType.ToDo;

        [Description("When the task was created, e.g. 2025-03-01T09:00:00, for recording older work. A wall-clock time like dueDate (no timezone offset). Optional: left out, it is now (or, for a Done task, its completedAt when that is given). Must not be in the future or after completedAt.")]
        public DateTime? CreatedAt { get; set; }

        [Description("Only for a task created as Done: when it was completed, a wall-clock time like dueDate. Optional: left out, it stays empty (an old changelog may have versions but no dates). Must not be in the future. When given, the task's completion log gets one entry with this time; without it the log stays empty.")]
        public DateTime? CompletedAt { get; set; }

        public override IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            foreach (var result in base.Validate(validationContext))
                yield return result;

            // A repeating task is never Done while it has occurrences left, and a new one has its whole series
            // ahead of it. (A series that has run out becomes Done by being completed.)
            if (Status == StatusType.Done && !string.IsNullOrWhiteSpace(Recurrence))
                yield return new ValidationResult(
                    "A repeating task can't be created as Done: its series hasn't run. Create it without recurrence, or create it open and complete it.", [nameof(Status)]);

            if (CompletedAt is not null && Status != StatusType.Done)
                yield return new ValidationResult(
                    $"CompletedAt can only be set on a task created as Done, and this one would be {Status}.", [nameof(CompletedAt)]);

            foreach (var result in ValidateWait(Status, "Create it with status Waiting to give it a wait."))
                yield return result;
        }
    }
}
