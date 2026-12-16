using System.ComponentModel;
using System.ComponentModel.DataAnnotations;

namespace TaskTracker.Api.Dtos
{
    /// <summary>The account's username: what other people find and see it by. Its email is never shown to them.</summary>
    public record UsernameResponse(
        [property: Description("Your username, or null before you choose one.")] string? Username);

    public class UsernameRequest
    {
        // Letters, digits, dot, dash and underscore only, so a username can never be an email address.
        [Required, RegularExpression("^[A-Za-z0-9._-]{3,30}$",
            ErrorMessageResourceType = typeof(Messages), ErrorMessageResourceName = nameof(Messages.UsernameRule))]
        [Description("3 to 30 letters, digits, dot, dash or underscore. Unique, ignoring case.")]
        public required string Username { get; set; }
    }

    public record PersonResponse(
        string Id,
        [property: Description("Their username, or null if they have not chosen one.")] string? Username);

    public record MemberResponse(string Id, string? Username,
        [property: Description("A co-owner also manages the project's groups, milestones and members.")] bool CoOwner);

    /// <summary>Who is in a shared project.</summary>
    public record MembersResponse(PersonResponse Owner, IReadOnlyList<MemberResponse> Members);

    public class HandoverRequest
    {
        [Required]
        [Description("Id of the member who becomes the owner (from the members list).")]
        public required string MemberId { get; set; }
    }

    public class MemberRequest
    {
        [Required]
        [Description("The username of the person to add or change.")]
        public required string Username { get; set; }

        [Description("Whether they are a co-owner. Only the owner can make or unmake one.")]
        public bool CoOwner { get; set; }
    }
}
