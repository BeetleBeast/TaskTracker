using System.ComponentModel;
using System.ComponentModel.DataAnnotations;

namespace TaskTracker.Api.Dtos
{
    /// <summary>The tasks to complete together, and the optional note for all of them (POST /api/tasks/bulk/complete).</summary>
    public class BulkCompleteRequest : IValidatableObject
    {
        public const int MaxIds = 100;

        // Nullable so that leaving it out is reported on Ids, like every other problem with the list.
        [Required]
        [Description("Ids of the tasks to complete. Between 1 and 100; duplicates are merged. Every id must be an existing task. Required.")]
        public List<int>? Ids { get; set; }

        // The 4000 limit is checked in TaskWorkflow after trimming, as for a single complete.
        [Description("Optional text for the completion log, put on the entry of every task completed. Up to 4000 characters; leading and trailing spaces are removed, and blank text is stored as no note.")]
        public string? Note { get; set; }

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (Ids is not { } ids) yield break;

            if (ids.Count == 0)
                yield return new ValidationResult("Send at least one task id.", [nameof(Ids)]);
            else if (ids.Distinct().Count() > MaxIds)
                yield return new ValidationResult($"At most {MaxIds} tasks can be completed at once.", [nameof(Ids)]);
        }
    }
}
