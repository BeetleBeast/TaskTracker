namespace TaskTracker.Api.Model
{
    /// <summary>
    /// A reminder on a task: a time <see cref="MinutesBefore"/> the date named by <see cref="Of"/> (the task's due or
    /// scheduled date). Stored in the task's row as a JSON array, the way links are.
    /// </summary>
    public sealed record Reminder(int MinutesBefore, ReminderAnchor Of);
}
