using TaskTracker.Api.Http;
using TaskTracker.Api.Model;
using TaskTracker.Api.Repositories;

namespace TaskTracker.Api.Dtos
{
    /// <summary>Hand-written conversions between the group API shapes and the stored entity.</summary>
    public static class GroupMappings
    {
        public static Group ToEntity(this GroupRequest request)
        {
            var group = new Group { Name = request.Name.Trim() };
            request.ApplyTo(group);
            return group;
        }

        /// <summary>Copies every editable field of a request onto a group (Id is never touched).</summary>
        public static void ApplyTo(this GroupRequest request, Group group)
        {
            ArgumentNullException.ThrowIfNull(group);

            group.Name = request.Name.Trim();
            group.Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim();
            group.Color = string.IsNullOrWhiteSpace(request.Color) ? null : request.Color.Trim().ToLowerInvariant();
            group.Archived = request.Archived;
            group.ParentId = request.ParentId;
            group.Links = request.Links.ToLinks();
        }

        public static GroupResponse ToResponse(this Group group, GroupTaskCount counts) => new(
            group.Id,
            group.Name,
            group.Description,
            group.Color,
            group.Archived,
            group.ParentId,
            group.Links.ToDtos(),
            counts.Direct,
            counts.Total,
            ETags.Version(group.RowVersion));
    }
}
