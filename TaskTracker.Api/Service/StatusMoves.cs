using TaskTracker.Api.Model;

namespace TaskTracker.Api.Service;

/// <summary>
/// One status move endpoint: the status it moves to, the statuses it may start from, the past
/// participle for its 409 title ("Task cannot be started") and the sentence saying what is allowed.
/// </summary>
public sealed record StatusMove(StatusType To, StatusType[] From, string Done, string Allowed);

/// <summary>
/// Which status moves the endpoints allow (complete and skip have rules of their own: any open task).
/// Kept in one place so the controller, the tests and the README's transition table agree.
/// </summary>
public static class StatusMoves
{
    /// <summary>The statuses of a task that is still to be finished: everything but Done and Cancelled.</summary>
    public static readonly StatusType[] Open =
        [StatusType.Backlog, StatusType.ToDo, StatusType.InProgress, StatusType.Waiting, StatusType.InReview];

    public static bool IsOpen(StatusType status) => status is not (StatusType.Done or StatusType.Cancelled);

    /// <summary>InProgress. From Waiting when the wait is over, from InReview when changes were asked for.</summary>
    public static readonly StatusMove Start = new(
        StatusType.InProgress,
        [StatusType.Backlog, StatusType.ToDo, StatusType.Waiting, StatusType.InReview],
        "started",
        "Only a Backlog, ToDo, Waiting or InReview task can be started. Reopen a Cancelled task first.");

    /// <summary>Waiting, blocked by someone or something outside.</summary>
    public static readonly StatusMove Wait = new(
        StatusType.Waiting,
        [StatusType.Backlog, StatusType.ToDo, StatusType.InProgress, StatusType.InReview],
        "set to Waiting",
        "Only a Backlog, ToDo, InProgress or InReview task can be set to Waiting. Reopen a Cancelled task first.");

    /// <summary>InReview: done by you, being checked by someone else.</summary>
    public static readonly StatusMove Review = new(
        StatusType.InReview,
        [StatusType.ToDo, StatusType.InProgress, StatusType.Waiting],
        "sent for review",
        "Only a ToDo, InProgress or Waiting task can be sent for review. Start a Backlog task first, and reopen a Cancelled one.");

    /// <summary>Cancelled, from any open status.</summary>
    public static readonly StatusMove Cancel = new(
        StatusType.Cancelled,
        Open,
        "cancelled",
        "Only an open task (Backlog, ToDo, InProgress, Waiting or InReview) can be cancelled.");

    /// <summary>ToDo again. The only move that may start from Done.</summary>
    public static readonly StatusMove Reopen = new(
        StatusType.ToDo,
        [StatusType.Cancelled, StatusType.Backlog, StatusType.Done],
        "reopened",
        "Only a Cancelled, Backlog or Done task can be reopened.");
}
