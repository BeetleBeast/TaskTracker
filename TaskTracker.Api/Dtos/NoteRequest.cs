using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using TaskTracker.Api.Model;

namespace TaskTracker.Api.Dtos
{
    /// <summary>What a client sends to add a note to a task.</summary>
    public class NoteRequest
    {
        // [Required] also rejects empty and whitespace-only text. The 4000 limit is checked in
        // NoteWorkflow after trimming, so trailing spaces don't count against it.
        [Required]
        [Description("The note's text. Required, not empty or only spaces, up to 4000 characters. Leading and trailing spaces are removed.")]
        public required string Body { get; set; }

        [Description("Optional: Feedback, Decision or Log (not case sensitive). Leave out for a plain note.")]
        public NoteKind? Kind { get; set; }
    }
}
