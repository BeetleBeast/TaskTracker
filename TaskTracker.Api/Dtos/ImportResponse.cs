using System.ComponentModel;

namespace TaskTracker.Api.Dtos
{
    /// <summary>What POST /api/tasks/import created.</summary>
    public record ImportResponse(
        [property: Description("Every task created, as a flat list: the top-level tasks first, in the order sent, then the subtasks of each top-level task in turn, depth first (a task, then its subtasks, in the order sent). Build the tree from parentId.")] IReadOnlyList<TaskResponse> Items,
        [property: Description("The id each key of the import was given, for the tasks that had one.")] IReadOnlyDictionary<string, int> Keys,
        [property: Description("How many tasks were created (the length of items).")] int TasksCreated,
        [property: Description("How many groups were created because createMissing was true (0 otherwise).")] int GroupsCreated,
        [property: Description("How many milestones were created because createMissing was true (0 otherwise).")] int MilestonesCreated);
}
