using System.ComponentModel;
using TaskTracker.Api.Model;

namespace TaskTracker.Api.Dtos
{
    /// <summary>What the API returns for one entry of a task's completion log.</summary>
    public record CompletionResponse(
        int Id,
        [property: Description("Id of the task this entry belongs to.")] int TaskId,
        [property: Description("When the task was completed or skipped (server time, no offset).")] DateTime CompletedAt,
        [property: Description("true when the occurrence was skipped (POST /api/tasks/{id}/skip) rather than done. Skips don't count in the task's completionCount.")] bool Skipped,
        [property: Description("The note sent with the complete or skip, or null.")] string? Note,
        [property: Description("The task's dueDate at that moment: for a repeating task, the occurrence that was done or skipped. null if it had none.")] DateTime? DueDate,
        [property: Description("The task's scheduledDate at that moment, or null if it had none.")] DateTime? ScheduledDate);

    /// <summary>One page of a task's completion log plus how many entries it has in all.</summary>
    public record CompletionListResponse(
        [property: Description("The entries on this page, newest first.")] IReadOnlyList<CompletionResponse> Items,
        [property: Description("How many entries the task has in all, ignoring limit and offset. Tasks completed before the log existed may have a completionCount but no entries.")] int Total);

    public static class CompletionMappings
    {
        public static CompletionResponse ToResponse(this TaskCompletion completion) =>
            new(completion.Id, completion.TaskId, completion.CompletedAt, completion.Skipped, completion.Note,
                completion.DueDate, completion.ScheduledDate);
    }
}
