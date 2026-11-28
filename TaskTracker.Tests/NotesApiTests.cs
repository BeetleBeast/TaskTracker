using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TaskTracker.Api.Data;
using TaskTracker.Api.Dtos;
using TaskTracker.Api.Model;

namespace TaskTracker.Tests;

/// <summary>End-to-end tests for the notes on a task: real HTTP requests into the real app and a real SQL Server.</summary>
public class NotesApiTests : IClassFixture<ApiFixture>
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    private readonly ApiFixture _api;
    private readonly HttpClient _http;

    public NotesApiTests(ApiFixture api)
    {
        _api = api;
        _http = api.CreateClient();
        _api.Clock.Now = new DateTime(2026, 11, 24, 9, 0, 0);
    }

    private async Task<TaskResponse> CreateTask(string title = "A task")
    {
        var response = await _http.PostAsJsonAsync("/api/tasks", new { title }, Json);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<TaskResponse>(Json))!;
    }

    private async Task<TaskResponse> GetTask(int id) =>
        (await _http.GetFromJsonAsync<TaskResponse>($"/api/tasks/{id}", Json))!;

    private async Task<NoteResponse> AddNote(int taskId, object body)
    {
        var response = await _http.PostAsJsonAsync($"/api/tasks/{taskId}/notes", body, Json);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<NoteResponse>(Json))!;
    }

    private async Task<NoteListResponse> ListNotes(int taskId, string query = "") =>
        (await _http.GetFromJsonAsync<NoteListResponse>($"/api/tasks/{taskId}/notes{query}", Json))!;

    [Fact]
    public async Task Adding_a_note_returns_201_with_a_location_and_the_server_time()
    {
        var task = await CreateTask();
        _api.Clock.Now = new DateTime(2026, 11, 25, 14, 15, 0);

        var response = await _http.PostAsJsonAsync($"/api/tasks/{task.Id}/notes", new { body = "  Talked to Sam  ", kind = "decision" }, Json);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var note = (await response.Content.ReadFromJsonAsync<NoteResponse>(Json))!;
        Assert.Equal(task.Id, note.TaskId);
        Assert.Equal("Talked to Sam", note.Body);
        Assert.Equal(NoteKind.Decision, note.Kind);
        Assert.Equal(new DateTime(2026, 11, 25, 14, 15, 0), note.CreatedAt);
        Assert.EndsWith($"/api/tasks/{task.Id}/notes/{note.Id}", response.Headers.Location!.AbsolutePath);

        var fetched = (await _http.GetFromJsonAsync<NoteResponse>(response.Headers.Location, Json))!;
        Assert.Equal(note, fetched);
    }

    [Fact]
    public async Task Notes_are_listed_oldest_first()
    {
        var task = await CreateTask();
        _api.Clock.Now = new DateTime(2026, 11, 24, 10, 0, 0);
        await AddNote(task.Id, new { body = "second in time" });
        _api.Clock.Now = new DateTime(2026, 11, 24, 9, 0, 0);
        await AddNote(task.Id, new { body = "first in time" });
        _api.Clock.Now = new DateTime(2026, 11, 24, 11, 0, 0);
        await AddNote(task.Id, new { body = "third in time" });

        var list = await ListNotes(task.Id);

        Assert.Equal(3, list.Total);
        Assert.Equal(["first in time", "second in time", "third in time"], list.Items.Select(n => n.Body));
    }

    [Fact]
    public async Task Notes_with_the_same_time_keep_the_order_they_were_added_in()
    {
        var task = await CreateTask();
        foreach (var body in new[] { "a", "b", "c" })
            await AddNote(task.Id, new { body });

        Assert.Equal(["a", "b", "c"], (await ListNotes(task.Id)).Items.Select(n => n.Body));
    }

    [Fact]
    public async Task The_list_can_be_paged()
    {
        var task = await CreateTask();
        foreach (var body in new[] { "a", "b", "c" })
            await AddNote(task.Id, new { body });

        var page = await ListNotes(task.Id, "?limit=2&offset=1");

        Assert.Equal(3, page.Total);
        Assert.Equal(["b", "c"], page.Items.Select(n => n.Body));

        Assert.Equal(HttpStatusCode.BadRequest, (await _http.GetAsync($"/api/tasks/{task.Id}/notes?limit=0")).StatusCode);
    }

    [Fact]
    public async Task A_task_only_lists_its_own_notes()
    {
        var one = await CreateTask("one");
        var two = await CreateTask("two");
        await AddNote(one.Id, new { body = "on one" });

        Assert.Empty((await ListNotes(two.Id)).Items);

        // A note id belongs to its task: another task's URL for it is a 404.
        var note = (await ListNotes(one.Id)).Items.Single();
        Assert.Equal(HttpStatusCode.NotFound, (await _http.GetAsync($"/api/tasks/{two.Id}/notes/{note.Id}")).StatusCode);
    }

    [Fact]
    public async Task The_kind_is_optional_and_can_only_be_one_of_the_three()
    {
        var task = await CreateTask();

        Assert.Null((await AddNote(task.Id, new { body = "plain" })).Kind);
        Assert.Equal(NoteKind.Feedback, (await AddNote(task.Id, new { body = "f", kind = "Feedback" })).Kind);
        Assert.Equal(NoteKind.Log, (await AddNote(task.Id, new { body = "l", kind = "log" })).Kind);

        foreach (var kind in new object[] { "idea", 1 })
        {
            var response = await _http.PostAsJsonAsync($"/api/tasks/{task.Id}/notes", new { body = "x", kind }, Json);
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }
    }

    [Fact]
    public async Task A_missing_empty_blank_or_too_long_body_is_a_400()
    {
        var task = await CreateTask();

        foreach (var body in new object?[] { null, "", "   ", new string('x', 4001) })
        {
            var response = await _http.PostAsJsonAsync($"/api/tasks/{task.Id}/notes", new { body }, Json);
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

        var missing = await _http.PostAsJsonAsync($"/api/tasks/{task.Id}/notes", new { kind = "log" }, Json);
        Assert.Equal(HttpStatusCode.BadRequest, missing.StatusCode);

        Assert.Empty((await ListNotes(task.Id)).Items);
    }

    [Fact]
    public async Task A_body_of_exactly_4000_characters_is_accepted()
    {
        var task = await CreateTask();

        var note = await AddNote(task.Id, new { body = new string('x', 4000) });

        Assert.Equal(4000, note.Body.Length);
    }

    [Fact]
    public async Task Spaces_around_the_body_do_not_count_against_the_limit()
    {
        var task = await CreateTask();

        var note = await AddNote(task.Id, new { body = "  " + new string('x', 4000) + "   " });

        Assert.Equal(4000, note.Body.Length);
    }

    [Fact]
    public async Task An_unknown_task_is_a_404_for_both_endpoints()
    {
        Assert.Equal(HttpStatusCode.NotFound, (await _http.PostAsJsonAsync("/api/tasks/999999/notes", new { body = "x" }, Json)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _http.GetAsync("/api/tasks/999999/notes")).StatusCode);
    }

    [Fact]
    public async Task Notes_can_be_added_to_Done_and_Cancelled_tasks()
    {
        var done = await CreateTask("done");
        var complete = await _http.PostAsync($"/api/tasks/{done.Id}/complete", null);
        Assert.Equal(HttpStatusCode.OK, complete.StatusCode);

        var cancelled = await CreateTask("cancelled");
        Assert.Equal(HttpStatusCode.OK, (await _http.PostAsync($"/api/tasks/{cancelled.Id}/cancel", null)).StatusCode);

        await AddNote(done.Id, new { body = "retro" });
        await AddNote(cancelled.Id, new { body = "why we dropped it" });

        Assert.Single((await ListNotes(done.Id)).Items);
        Assert.Single((await ListNotes(cancelled.Id)).Items);
    }

    [Fact]
    public async Task Adding_a_note_changes_neither_the_version_nor_updatedAt_of_the_task()
    {
        var task = await CreateTask();
        var before = await GetTask(task.Id);
        var etagBefore = (await _http.GetAsync($"/api/tasks/{task.Id}")).Headers.ETag;

        _api.Clock.Now = new DateTime(2026, 12, 1, 8, 0, 0);
        await AddNote(task.Id, new { body = "first" });
        await AddNote(task.Id, new { body = "second", kind = "log" });

        var after = await GetTask(task.Id);
        Assert.Equal(before.Version, after.Version);
        Assert.Equal(before.UpdatedAt, after.UpdatedAt);
        Assert.Equal(etagBefore, (await _http.GetAsync($"/api/tasks/{task.Id}")).Headers.ETag);

        // So an If-Match taken before the notes still works afterwards.
        var update = new HttpRequestMessage(HttpMethod.Patch, $"/api/tasks/{task.Id}")
        {
            Content = new StringContent("""{"title":"Renamed"}""", System.Text.Encoding.UTF8, "application/merge-patch+json"),
        };
        update.Headers.TryAddWithoutValidation("If-Match", etagBefore!.ToString());
        Assert.Equal(HttpStatusCode.OK, (await _http.SendAsync(update)).StatusCode);
    }

    [Fact]
    public async Task Deleting_a_task_deletes_its_notes()
    {
        var task = await CreateTask();
        var note = await AddNote(task.Id, new { body = "bye" });

        Assert.Equal(HttpStatusCode.NoContent, (await _http.DeleteAsync($"/api/tasks/{task.Id}")).StatusCode);

        Assert.Equal(HttpStatusCode.NotFound, (await _http.GetAsync($"/api/tasks/{task.Id}/notes")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _http.GetAsync($"/api/tasks/{task.Id}/notes/{note.Id}")).StatusCode);

        using var scope = _api.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<TaskDbContext>();
        Assert.False(await db.Notes.AnyAsync(n => n.TaskId == task.Id));
    }

    [Fact]
    public async Task Notes_are_append_only_so_there_is_no_edit_or_delete()
    {
        var task = await CreateTask();
        var note = await AddNote(task.Id, new { body = "fixed" });
        var url = $"/api/tasks/{task.Id}/notes/{note.Id}";

        Assert.Equal(HttpStatusCode.MethodNotAllowed, (await _http.DeleteAsync(url)).StatusCode);
        Assert.Equal(HttpStatusCode.MethodNotAllowed, (await _http.PutAsJsonAsync(url, new { body = "changed" }, Json)).StatusCode);
        Assert.Equal("fixed", (await ListNotes(task.Id)).Items.Single().Body);
    }
}
