using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using TaskTracker.Api.Dtos;

namespace TaskTracker.Tests;

/// <summary>subtaskCount and subtasksDone on task responses: real HTTP into the real app and SQL Server.</summary>
public class SubtaskCountApiTests(ApiFixture api) : IClassFixture<ApiFixture>
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    private readonly HttpClient _http = api.CreateClient();

    private async Task<TaskResponse> Create(object body)
    {
        var response = await _http.PostAsJsonAsync("/api/tasks", body, Json);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<TaskResponse>(Json))!;
    }

    private async Task<TaskResponse> Get(int id) => (await _http.GetFromJsonAsync<TaskResponse>($"/api/tasks/{id}", Json))!;

    private async Task<List<TaskResponse>> List(string query) =>
        (await _http.GetFromJsonAsync<TaskListResponse>($"/api/tasks?{query}&limit=500", Json))!.Items.ToList();

    [Fact]
    public async Task A_task_counts_its_direct_subtasks_and_the_done_ones_leaving_cancelled_ones_out()
    {
        var parent = await Create(new { title = "parent" });
        var open = await Create(new { title = "open", parentId = parent.Id });
        await Create(new { title = "done", parentId = parent.Id, status = "Done" });
        await Create(new { title = "cancelled", parentId = parent.Id, status = "Cancelled" });
        await Create(new { title = "grandchild", parentId = open.Id });

        var read = await Get(parent.Id);
        Assert.Equal(2, read.SubtaskCount);
        Assert.Equal(1, read.SubtasksDone);

        var listed = await List("topLevel=true");
        var inList = listed.Single(t => t.Id == parent.Id);
        Assert.Equal((2, 1), (inList.SubtaskCount, inList.SubtasksDone));
    }

    [Fact]
    public async Task A_task_without_subtasks_counts_none()
    {
        var task = await Create(new { title = "alone" });

        Assert.Equal((0, 0), (task.SubtaskCount, task.SubtasksDone));
        var read = await Get(task.Id);
        Assert.Equal((0, 0), (read.SubtaskCount, read.SubtasksDone));
    }

    [Fact]
    public async Task Completing_a_subtask_answers_with_its_own_counts_and_moves_the_parents()
    {
        var parent = await Create(new { title = "p" });
        var child = await Create(new { title = "c", parentId = parent.Id });

        var completed = await _http.PostAsync($"/api/tasks/{child.Id}/complete", null);
        Assert.Equal(HttpStatusCode.OK, completed.StatusCode);

        Assert.Equal(1, (await Get(parent.Id)).SubtasksDone);
        // A write to the parent answers with the counts too.
        var patched = await _http.SendAsync(new HttpRequestMessage(HttpMethod.Patch, $"/api/tasks/{parent.Id}")
        {
            Content = new StringContent("""{ "priority": 3 }""", System.Text.Encoding.UTF8, "application/merge-patch+json"),
        });
        var body = (await patched.Content.ReadFromJsonAsync<TaskResponse>(Json))!;
        Assert.Equal((1, 1), (body.SubtaskCount, body.SubtasksDone));
    }

    [Fact]
    public async Task Counting_does_not_query_once_per_task()
    {
        var parent = await Create(new { title = "n1-parent" });
        await Create(new { title = "n1-child", parentId = parent.Id });

        var before = api.Commands.Count;
        await List($"parentId={parent.Id}");
        var one = api.Commands.Count - before;

        for (var i = 0; i < 5; i++)
        {
            var child = await Create(new { title = "n1-more", parentId = parent.Id });
            await Create(new { title = "n1-grandchild", parentId = child.Id });
        }

        before = api.Commands.Count;
        await List($"parentId={parent.Id}");
        Assert.Equal(one, api.Commands.Count - before);
    }
}
