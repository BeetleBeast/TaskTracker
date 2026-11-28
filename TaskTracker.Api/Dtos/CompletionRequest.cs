using System.ComponentModel;

namespace TaskTracker.Api.Dtos
{
    /// <summary>
    /// The optional body of complete and skip. Sending no body at all, or an empty one, is the same as
    /// sending no note.
    /// </summary>
    public class CompletionRequest
    {
        // The 4000 limit is checked in TaskWorkflow after trimming, so surrounding spaces don't count against it.
        [Description("Optional text for the completion log, e.g. how it went or why it was skipped. Up to 4000 characters; leading and trailing spaces are removed, and blank text is stored as no note.")]
        public string? Note { get; set; }
    }
}
