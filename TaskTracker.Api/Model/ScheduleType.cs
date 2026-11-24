using System.ComponentModel;

namespace TaskTracker.Api.Model
{
    [Description("What a repeating task's next date is counted from. Schedule: the calendar, so 'every Monday' stays on Mondays even if you finish late or early. Completion: the day you actually complete it, e.g. 7 days after you last did it. Ignored for tasks that don't repeat.")]
    public enum RepeatFrom
    {
        Schedule,
        Completion,
    }
}
