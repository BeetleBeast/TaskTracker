using System.ComponentModel;

namespace TaskTracker.Api.Dtos
{
    /// <summary>What the API returns for a group.</summary>
    public record GroupResponse(
        int Id,
        string Name,
        string? Description,
        [property: Description("Display colour as #rrggbb, or null.")] string? Color,
        [property: Description("true if the group is archived (hidden from the everyday view, but not deleted).")] bool Archived,
        [property: Description("Id of the group this one is nested inside, or null for a top-level group.")] int? ParentId,
        [property: Description("How many tasks are directly in this group. Tasks that are only in a subgroup are not counted.")] int TaskCount,
        [property: Description("How many tasks are in this group or in any group nested inside it, at any depth. Each task is counted once, even if it is in several of those groups. This is the number the task list returns for groupId=this group (with no other filter).")] int TotalTaskCount);
}
