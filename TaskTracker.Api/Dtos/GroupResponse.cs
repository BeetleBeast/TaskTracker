using System.ComponentModel;

namespace TaskTracker.Api.Dtos
{
    /// <summary>A group's place in a shared project.</summary>
    public record GroupShare(
        [property: Description("Your role: owner, coOwner or member.")] string Role,
        [property: Description("The owner's username.")] string? OwnerName);

    /// <summary>What the API returns for a group.</summary>
    public record GroupResponse(
        int Id,
        string Name,
        string? Description,
        [property: Description("Display colour as #rrggbb, or null.")] string? Color,
        [property: Description("true if the group is archived (hidden from the everyday view, but not deleted).")] bool Archived,
        int? ParentId,
        [property: Description("Web links, in the order they were set: { url, label, thumbnailUrl }.")] IReadOnlyList<LinkDto> Links,
        [property: Description("How many tasks are directly in this group. Tasks that are only in a subgroup, or only as subtasks of a task in the group, are not counted.")] int TaskCount,
        [property: Description("How many tasks are in this group or in any group nested inside it, at any depth, including subtasks (at any depth) of those tasks. Each task is counted once, even if it is in several of those groups. This is the number the task list returns for groupId=this group (with no other filter).")] int TotalTaskCount,
        [property: Description("Id of this group's Active milestone (what is being worked towards now, e.g. the release in development), or null when it has none. Read-only: change it by activating a milestone with PUT /api/milestones/{id}.")] int? ActiveMilestoneId,
        [property: Description("Id of the milestone of this group that was reached last (the latest reachedAt, e.g. the current release), or null when none has been reached. Read-only: set by POST /api/milestones/{id}/reach.")] int? LastReachedMilestoneId,
        [property: Description("The group's current version, e.g. 00000000000007D1. It changes every time the group's own fields are written (not when tasks join or leave it) and is the same value as the ETag header, without the quotes. Send it back as If-Match: \"<version>\" to make a change only if nobody has changed the group since you read it.")] string Version)
    {
        [Description("Id of the group this one is nested inside, or null for a top-level group.")]
        public int? ParentId { get; set; } = ParentId;

        [Description("For a group in a shared project: your role there and the owner's username. Null for any other group.")]
        public GroupShare? Shared { get; set; }
    }
}
