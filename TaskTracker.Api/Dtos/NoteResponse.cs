using System.ComponentModel;
using TaskTracker.Api.Model;

namespace TaskTracker.Api.Dtos
{
    /// <summary>What the API returns for a note.</summary>
    public record NoteResponse(
        int Id,
        [property: Description("Id of the task the note belongs to.")] int TaskId,
        string Body,
        [property: Description("Feedback, Decision or Log, or null for a note without a kind.")] NoteKind? Kind,
        [property: Description("When the note was added (server time, no offset). Notes are never edited, so this is also when its text was written.")] DateTime CreatedAt)
    {
        // Settable so that the result filter can take a name out of a Log note.
        public string Body { get; set; } = Body;
    }

    /// <summary>One page of a task's notes plus how many it has in all.</summary>
    public record NoteListResponse(
        [property: Description("The notes on this page, oldest first.")] IReadOnlyList<NoteResponse> Items,
        [property: Description("How many notes the task has in all, ignoring limit and offset.")] int Total);

    public static class NoteMappings
    {
        public static NoteResponse ToResponse(this TaskNote note) =>
            new(note.Id, note.TaskId, note.Body, note.Kind, note.CreatedAt);
    }
}
