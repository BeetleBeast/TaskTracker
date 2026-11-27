namespace TaskTracker.Api.Model
{
    /// <summary>
    /// A web link attached to a task or group: a reference, a ticket, a document. Stored as part
    /// of the owner's row, as a JSON array.
    /// </summary>
    public sealed record Link(string Url, string? Label, string? ThumbnailUrl);
}
