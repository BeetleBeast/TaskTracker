using System.ComponentModel;

namespace TaskTracker.Api.Model
{
    [Description("What a note is. Feedback: a reaction or comment on the work. Decision: something that was decided, and why. Log: a plain record of what happened. A note does not need a kind.")]
    public enum NoteKind
    {
        Feedback = 0,
        Decision = 1,
        Log = 2,
    }
}
