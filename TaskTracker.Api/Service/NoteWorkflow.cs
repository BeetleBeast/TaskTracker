using TaskTracker.Api.Dtos;
using TaskTracker.Api.Model;
using TaskTracker.Api.Repositories;

namespace TaskTracker.Api.Service;

/// <summary>
/// The rules for adding notes to a task. Notes are append-only and live in their own table, so adding
/// one never touches the task's row: its version (ETag) and updatedAt stay as they were, and it works
/// on a Done or Cancelled task too.
/// </summary>
public class NoteWorkflow(INoteRepository notes, TimeProvider time)
{
    private const string What = "Task";

    public async Task<ServiceResult<TaskNote>> AddAsync(int taskId, NoteRequest request, CancellationToken ct = default)
    {
        if (!await notes.TaskExistsAsync(taskId, ct))
            return ServiceProblem.NotFound();

        if (BodyProblem(request.Body, out var body) is { } problem)
            return ServiceProblem.Validation(nameof(NoteRequest.Body), problem);

        var note = new TaskNote
        {
            TaskId = taskId,
            Body = body,
            Kind = request.Kind,
            CreatedAt = time.GetLocalNow().DateTime,
        };
        notes.Add(note);

        // The task deleted since the check above (the foreign key refuses the note): what the check gives now.
        if (await SaveGuard.SaveAsync(() => notes.SaveChangesAsync(ct), null, What,
                recheck: async () => await notes.TaskExistsAsync(taskId, ct) ? null : ServiceProblem.NotFound()) is { } failed)
            return failed;

        return note;
    }

    /// <summary>
    /// The rule for a note's text, shared by this endpoint and an import's notes: trimmed, not empty, at most
    /// <see cref="TaskNote.MaxBodyLength"/> characters. Returns the problem, or null with the text to store in <paramref name="body"/>.
    /// </summary>
    public static string? BodyProblem(string? text, out string body)
    {
        body = text?.Trim() ?? string.Empty;
        if (body.Length == 0)
            return "The Body field is required and cannot be empty.";
        if (body.Length > TaskNote.MaxBodyLength)
            return $"The Body field can be at most {TaskNote.MaxBodyLength} characters (after trimming spaces).";
        return null;
    }
}
