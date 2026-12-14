using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using TaskTracker.Api.Dtos;
using TaskTracker.Api.Infrastructure;
using TaskTracker.Api.Repositories;
using TaskTracker.Api.Service;

namespace TaskTracker.Api.Controllers;

// Notes belong to a task, so they live under /api/tasks/{taskId}/notes. Reads go straight to the
// repository; adding goes through NoteWorkflow. There is no edit and no delete: notes are append-only.
[ApiController]
[Route("api/tasks/{taskId:int}/notes")]
public class NotesController(INoteRepository notes, NoteWorkflow workflow, SharedAccess access) : ControllerBase
{
    // GET /api/tasks/5/notes?limit=100&offset=0
    [HttpGet]
    [EndpointSummary("List a task's notes")]
    [EndpointDescription("Returns one page of the task's notes, oldest first, plus the total number of notes the task has. A task without notes returns an empty list. Returns 404 for an unknown task. Works the same for Done and Cancelled tasks.")]
    [ProducesResponseType<NoteListResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<NoteListResponse>> GetAll(
        int taskId,
        [FromQuery, Range(1, 500), Description("How many notes to return at most (1 to 500). Default 100.")]
        int limit = 100,
        [FromQuery, Range(0, int.MaxValue), Description("How many notes to skip before returning results. Use with limit to page through a long list. Default 0.")]
        int offset = 0,
        CancellationToken ct = default)
    {
        if (!await notes.TaskExistsAsync(taskId, ct)) return NotFound();

        var page = await notes.ListAsync(taskId, limit, offset, ct);
        return new NoteListResponse(page.Items.Select(n => n.ToResponse()).ToList(), page.Total);
    }

    // GET /api/tasks/5/notes/12
    [HttpGet("{noteId:int}")]
    [EndpointSummary("Get one note")]
    [EndpointDescription("Returns the note with this id on this task. Returns 404 if the task does not exist or has no such note.")]
    [ProducesResponseType<NoteResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<NoteResponse>> GetById(int taskId, int noteId, CancellationToken ct)
    {
        var note = await notes.GetAsync(taskId, noteId, ct);
        return note is null ? NotFound() : note.ToResponse();
    }

    // POST /api/tasks/5/notes
    [HttpPost]
    [EndpointSummary("Add a note to a task")]
    [EndpointDescription("Adds a note and returns it, with its new id and createdAt (set by the server), in the response body and its URL in the Location header. Only body is required (not empty, up to 4000 characters); kind is optional: Feedback, Decision or Log. Notes are append-only: there is no way to edit or delete one, and they go when their task is deleted. Allowed on any task, Done and Cancelled included. Adding a note does not change the task at all: its version (ETag) and updatedAt stay as they were, so If-Match is not used here. Returns 404 for an unknown task.")]
    [ProducesResponseType<NoteResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<NoteResponse>> Create(int taskId, NoteRequest request, CancellationToken ct)
    {
        var result = await access.OnTaskAsync(taskId, Need.Edit, [], () => workflow.AddAsync(taskId, request, ct), ct);
        if (result.Problem is { } problem) return this.ToActionResult(problem);

        var note = result.Value!;
        return CreatedAtAction(nameof(GetById), new { taskId, noteId = note.Id }, note.ToResponse());
    }
}
