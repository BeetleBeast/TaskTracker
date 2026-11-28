using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using TaskTracker.Api.Model;

namespace TaskTracker.Api.Dtos
{
    /// <summary>The new assignee of one task (PUT /api/tasks/{id}/assignee).</summary>
    public class SetTaskAssigneeRequest : IValidatableObject
    {
        [Description("Who the task is for, or who did it, e.g. Sam: up to 100 characters after trimming. Blank or null clears it. Required (send null to clear it).")]
        public required string? Assignee { get; set; }

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (Assignee is { } assignee && assignee.Trim().Length > TaskItem.MaxAssigneeLength)
                yield return new ValidationResult(
                    $"The Assignee field can be at most {TaskItem.MaxAssigneeLength} characters (after trimming spaces).", [nameof(Assignee)]);
        }
    }
}
