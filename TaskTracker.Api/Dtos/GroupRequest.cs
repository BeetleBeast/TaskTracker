using System.ComponentModel;
using System.ComponentModel.DataAnnotations;

namespace TaskTracker.Api.Dtos
{
    /// <summary>
    /// The fields a client may set on a group. Create and update (PUT) share them, so leaving
    /// a field out clears it (archived goes back to false).
    /// </summary>
    public class GroupRequest : IValidatableObject
    {
        [Required, StringLength(Model.Group.MaxNameLength), NoPathSeparator("group")]
        [Description("The group's name. Required, up to 100 characters, and it can't contain '/' (an import reads that as the separator in a group path such as coding/TaskTracker). Must be unique among the groups under the same parent (ignoring upper/lower case).")]
        public required string Name { get; set; }

        [StringLength(500)]
        [Description("What the group is for. Optional, up to 500 characters.")]
        public string? Description { get; set; }

        [RegularExpression("^#[0-9a-fA-F]{6}$", ErrorMessageResourceType = typeof(Messages), ErrorMessageResourceName = nameof(Messages.ColorFormat))]
        [Description("A display colour for a UI, written #rrggbb, e.g. #3366cc. Optional.")]
        public string? Color { get; set; }

        [Description("true hides the group from the everyday view without deleting it. Its tasks stay in it. Default false.")]
        public bool Archived { get; set; }

        [Description("Id of an existing group to nest this one inside. Leave out for a top-level group. It cannot be the group itself or one of its own subgroups.")]
        public int? ParentId { get; set; }

        [Description("Web links, up to 20 of { url, label?, thumbnailUrl? }; url and thumbnailUrl must be absolute http/https URLs up to 2000 characters, label up to 200. Replaced as a whole list, so leaving it out clears them. Optional.")]
        public List<LinkDto>? Links { get; set; }

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext) =>
            LinkMappings.Validate(Links, nameof(Links));
    }
}
