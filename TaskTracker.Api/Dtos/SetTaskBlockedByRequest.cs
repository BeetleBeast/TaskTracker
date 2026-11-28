using System.ComponentModel;
using System.ComponentModel.DataAnnotations;

namespace TaskTracker.Api.Dtos
{
    /// <summary>The complete new blocked-by list of one task (PUT /api/tasks/{id}/blocked-by).</summary>
    public class SetTaskBlockedByRequest : IValidatableObject
    {
        [Description("Ids of the existing tasks that block this one. Replaces the current list; send an empty list to remove them all. Up to 20; duplicates are merged. A task can't block itself, and the dependencies can't form a loop. Required.")]
        public required List<int> BlockedBy { get; set; }

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (BlockedBy is { } ids && ids.Distinct().Count() > TaskInput.MaxBlockedBy)
                yield return new ValidationResult($"A task can be blocked by at most {TaskInput.MaxBlockedBy} tasks.", [nameof(BlockedBy)]);
        }
    }
}
