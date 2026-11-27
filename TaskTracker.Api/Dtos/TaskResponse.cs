using System.ComponentModel;
using TaskTracker.Api.Model;

namespace TaskTracker.Api.Dtos
{
    /// <summary>What the API returns for a task. Flat, so clients don't see internal nesting.</summary>
    public record TaskResponse(
        int Id,
        string Title,
        string? Description,
        [property: Description("Where the task stands right now.")] StatusType Status,
        [property: Description("Who or what a Waiting task is waiting on, or null. Always null when the task isn't Waiting.")] string? WaitingOn,
        [property: Description("When to chase up a Waiting task (a wall-clock time like dueDate), or null. Always null when the task isn't Waiting.")] DateTime? FollowUpDate,
        int? Priority,
        IReadOnlyList<string> Tags,
        [property: Description("Web links, in the order they were set: { url, label, thumbnailUrl }.")] IReadOnlyList<LinkDto> Links,
        [property: Description("Ids of the groups the task was put in directly, lowest first. Groups it is only in through a subgroup or through its parent task are not listed; use the groupId filter on the list endpoint to include those.")] IReadOnlyList<int> GroupIds,
        int? ParentId,
        [property: Description("Id of the earlier task this one links back to (a follow-up or related task), or null.")] int? LinkedTaskId,
        [property: Description("Id of the milestone (a release, an event day, a deadline) the task is aimed at, or null.")] int? MilestoneId,
        [property: Description("When it must be done. For a repeating task this is the current occurrence; it advances each time the task is completed.")] DateTime? DueDate,
        [property: Description("When it's planned to be worked on. For a repeating task this advances along with dueDate.")] DateTime? ScheduledDate,
        [property: Description("The repeat rule (an iCalendar RRULE), or null for a one-off task. If it has COUNT, the number shown is how many occurrences are left including the current one.")] string? Recurrence,
        [property: Description("For a repeating task: whether the next date is counted from the calendar (Schedule) or from when it is completed (Completion). Ignored for one-off tasks.")] RepeatFrom RepeatFrom,
        [property: Description("How many times this task has been completed. Repeating tasks reset after each completion, so this is their only history.")] int CompletionCount,
        DateTime CreatedAt,
        DateTime UpdatedAt,
        [property: Description("When it was last completed, or null if never.")] DateTime? CompletedAt,
        [property: Description("The task's current version, e.g. 00000000000007D1. It changes every time the task is written (group changes included) and is the same value as the ETag header, without the quotes. Send it back as If-Match: \"<version>\" to make a change only if nobody has changed the task since you read it.")] string Version);
}
