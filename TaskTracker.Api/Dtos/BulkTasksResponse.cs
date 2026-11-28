using System.ComponentModel;

namespace TaskTracker.Api.Dtos
{
    /// <summary>The tasks a bulk operation changed, in the order their ids were sent.</summary>
    public record BulkTasksResponse(
        [property: Description("The tasks as they are after the change, in the order their ids were sent (a repeated id counts at its first place). A task that repeats comes back already moved on to its next occurrence.")] IReadOnlyList<TaskResponse> Items);
}
