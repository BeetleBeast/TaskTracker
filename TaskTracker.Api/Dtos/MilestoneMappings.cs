using TaskTracker.Api.Http;
using TaskTracker.Api.Model;
using TaskTracker.Api.Service;

namespace TaskTracker.Api.Dtos
{
    /// <summary>Hand-written conversions between the milestone API shapes and the stored entity.</summary>
    public static class MilestoneMappings
    {
        public static Milestone ToEntity(this MilestoneRequest request)
        {
            var milestone = new Milestone { Name = request.Name.Trim() };
            request.ApplyTo(milestone);
            return milestone;
        }

        /// <summary>
        /// Copies every editable field of a request onto a milestone (Id is never touched). The status
        /// is taken as sent, and a milestone that is not Reached has no ReachedAt: the workflow has
        /// already refused Reached unless the milestone was Reached to begin with, whose ReachedAt stays.
        /// </summary>
        public static void ApplyTo(this MilestoneRequest request, Milestone milestone)
        {
            ArgumentNullException.ThrowIfNull(milestone);

            milestone.Name = request.Name.Trim();
            milestone.Kind = string.IsNullOrWhiteSpace(request.Kind) ? null : request.Kind.Trim();
            milestone.Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim();
            // A wall-clock value, not an instant: drop any UTC/local marker so nothing converts it later.
            milestone.TargetDate = request.TargetDate is { } target ? DateTime.SpecifyKind(target, DateTimeKind.Unspecified) : null;
            milestone.Status = request.Status;
            if (request.Status != MilestoneStatus.Reached)
                milestone.ReachedAt = null;
            milestone.GroupId = request.GroupId;
            milestone.ProgressOverride = request.ProgressOverride;
            milestone.FinishTaskId = request.FinishTaskId;
        }

        public static MilestoneResponse ToResponse(this Milestone milestone, MilestoneStats stats) => new(
            milestone.Id,
            milestone.Name,
            milestone.Kind,
            milestone.Description,
            milestone.TargetDate,
            milestone.Status,
            milestone.ReachedAt,
            milestone.GroupId,
            milestone.ProgressOverride,
            milestone.FinishTaskId,
            stats.FinishTaskTitle,
            milestone.TargetSetAt,
            stats.Done,
            stats.Open,
            stats.Cancelled,
            stats.OpenBesideFinish,
            stats.AddedSinceTarget,
            stats.CompletedLast14Days,
            stats.ForecastDate,
            ETags.Version(milestone.RowVersion));
    }
}
