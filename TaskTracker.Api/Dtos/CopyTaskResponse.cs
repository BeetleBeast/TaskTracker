using System.ComponentModel;

namespace TaskTracker.Api.Dtos
{
    /// <summary>What POST /api/tasks/{id}/copy created.</summary>
    public record CopyTaskResponse(
        [property: Description("The copy of the task itself, as it is now. Its Location and ETag are in the response headers.")] TaskResponse Root,
        [property: Description("Every task created, as a flat list: the root first, then its subtasks depth first (a task, then its own subtasks, in their order). Build the tree from parentId.")] IReadOnlyList<TaskResponse> Items,
        [property: Description("How many tasks were created (the length of items).")] int TasksCopied);
}
