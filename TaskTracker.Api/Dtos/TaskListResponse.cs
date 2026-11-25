using System.ComponentModel;

namespace TaskTracker.Api.Dtos
{
    /// <summary>One page of tasks plus the size of the whole result, so a client can work out how many pages exist.</summary>
    public record TaskListResponse(
        [property: Description("The tasks on this page.")] IReadOnlyList<TaskResponse> Items,
        [property: Description("How many tasks match the filters in all, ignoring limit and offset. Divide by limit to get the number of pages.")] int Total);
}
