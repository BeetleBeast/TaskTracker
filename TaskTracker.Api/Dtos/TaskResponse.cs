using TaskTracker.Api.Model;

namespace TaskTracker.Api.Dtos
{
    /// <summary>What the API returns for a task. Flat, so clients don't see internal nesting.</summary>
    public record TaskResponse(
        int Id,
        string Title,
        string? Description,
        StatusType Status,
        int? Priority,
        IReadOnlyList<string> Tags,
        int? ParentId,
        DateTime? DueDate,
        DateTime? ScheduledDate,
        string? Recurrence,
        RepeatFrom RepeatFrom,
        int CompletionCount,
        DateTime CreatedAt,
        DateTime UpdatedAt,
        DateTime? CompletedAt);
}
