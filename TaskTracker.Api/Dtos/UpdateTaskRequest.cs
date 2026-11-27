using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using TaskTracker.Api.Model;

namespace TaskTracker.Api.Dtos
{
    /// <summary>
    /// Replaces the editable fields of a task (PUT). Everything is sent every time, so
    /// leaving a field out clears it.
    /// </summary>
    public class UpdateTaskRequest : TaskInput
    {
        [EnumDataType(typeof(StatusType))]
        [Description("The task's new status. Required. Done can't be set here: use the complete endpoint. Any status other than Waiting clears waitingOn and followUpDate, and sending either with another status is a 400. A task that is Done is locked: it cannot be updated at all until it is reopened (POST /api/tasks/{id}/reopen).")]
        public required StatusType Status { get; set; }

        public override IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            foreach (var result in base.Validate(validationContext))
                yield return result;

            // Completing has side effects (recurring tasks reset), so it goes through
            // POST /api/tasks/{id}/complete rather than a plain field edit.
            if (Status == StatusType.Done)
                yield return new ValidationResult("Use POST /api/tasks/{id}/complete to complete a task.", [nameof(Status)]);

            foreach (var result in ValidateWait(Status, "Set status to Waiting in the same request, or use POST /api/tasks/{id}/wait."))
                yield return result;
        }
    }
}
