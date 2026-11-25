using System.ComponentModel;
using System.ComponentModel.DataAnnotations;

namespace TaskTracker.Api.Dtos
{
    /// <summary>The complete new group membership of one task (PUT /api/tasks/{id}/groups).</summary>
    public class SetTaskGroupsRequest : IValidatableObject
    {
        [Description("Every group the task should be directly in. Replaces the current membership; send an empty list to take the task out of all groups. Up to 20 groups; duplicates are merged. Required.")]
        public required List<int> GroupIds { get; set; }

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (GroupIds is { } ids && ids.Distinct().Count() > TaskInput.MaxGroups)
                yield return new ValidationResult($"A task can be in at most {TaskInput.MaxGroups} groups.", [nameof(GroupIds)]);
        }
    }
}
