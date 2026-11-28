using System.ComponentModel;
using System.ComponentModel.DataAnnotations;

namespace TaskTracker.Api.Dtos
{
    /// <summary>The complete new links of one task (PUT /api/tasks/{id}/links).</summary>
    public class SetTaskLinksRequest : IValidatableObject
    {
        [Description("Every link the task should have. Replaces the current links; send an empty list to remove them all. Up to 20 links, each { url, label?, thumbnailUrl? }. Required.")]
        public required List<LinkDto> Links { get; set; }

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext) =>
            LinkMappings.Validate(Links, nameof(Links));
    }
}
