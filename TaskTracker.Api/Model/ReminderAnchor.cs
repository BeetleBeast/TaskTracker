using System.ComponentModel;

namespace TaskTracker.Api.Model
{
    [Description("The date a reminder counts back from: Due (the task's dueDate, the default) or Scheduled (its scheduledDate).")]
    public enum ReminderAnchor
    {
        Due,
        Scheduled,
    }
}
