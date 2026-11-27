using System.ComponentModel;
using TaskTracker.Api.Model;

namespace TaskTracker.Api.Dtos
{
    /// <summary>What the API returns for a milestone.</summary>
    public record MilestoneResponse(
        int Id,
        string Name,
        [property: Description("What sort of target it is (release, event, delivery, deadline, anything), or null.")] string? Kind,
        string? Description,
        [property: Description("When the target is (wall-clock time, no offset), or null.")] DateTime? TargetDate,
        [property: Description("Planned, Active or Reached.")] MilestoneStatus Status,
        [property: Description("When the milestone was reached (server time, no offset); null unless it is Reached.")] DateTime? ReachedAt,
        [property: Description("Id of the group (the project) the milestone belongs to, or null.")] int? GroupId,
        [property: Description("The milestone's current version, e.g. 00000000000007D1. It changes every time the milestone's own row is written (not when tasks are assigned to it) and is the same value as the ETag header, without the quotes. Send it back as If-Match: \"<version>\" to make a change only if nobody has changed the milestone since you read it.")] string Version);
}
