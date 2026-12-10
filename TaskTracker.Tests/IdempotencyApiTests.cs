using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using TaskTracker.Api.Dtos;

namespace TaskTracker.Tests;

/// <summary>
/// POST /api/tasks with an Idempotency-Key: a client that could not tell whether its first try arrived (the phone app's
/// outbox) sends again with the same key and gets the task the first try made, never a second one.
/// </summary>
public class IdempotencyApiTests : IClassFixture<ApiFixture>
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    private readonly ApiFixture _api;
    private readonly HttpClient _http;

    public IdempotencyApiTests(ApiFixture api)
    {
        _api = api;
        _http = api.CreateClient();
    }

    private Task<HttpResponseMessage> Post(object body, string? key)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/tasks") { Content = JsonContent.Create(body, options: Json) };
        if (key is not null) request.Headers.Add("Idempotency-Key", key);
        return _http.SendAsync(request);
    }

    private static async Task<TaskResponse> Read(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<TaskResponse>(Json))!;

    private async Task<int> CountTitled(string title)
    {
        var page = await _http.GetFromJsonAsync<JsonElement>($"/api/tasks?search={Uri.EscapeDataString(title)}&searchIn=Title&limit=500");
        return page.GetProperty("items").EnumerateArray().Count(t => t.GetProperty("title").GetString() == title);
    }

    [Fact]
    public async Task A_new_key_creates_the_task()
    {
        var response = await Post(new { title = "Idem new" }, Guid.NewGuid().ToString());

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal("Idem new", (await Read(response)).Title);
    }

    [Fact]
    public async Task The_same_key_again_returns_the_first_task_and_creates_nothing()
    {
        var key = Guid.NewGuid().ToString();
        var first = await Post(new { title = "Idem first" }, key);
        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        var created = await Read(first);

        var again = await Post(new { title = "Idem second body" }, key);

        Assert.Equal(HttpStatusCode.OK, again.StatusCode);
        var returned = await Read(again);
        Assert.Equal(created.Id, returned.Id);
        Assert.Equal("Idem first", returned.Title);
        Assert.Equal(first.Headers.ETag, again.Headers.ETag);
        Assert.Equal(0, await CountTitled("Idem second body"));
        Assert.Equal(1, await CountTitled("Idem first"));
    }

    [Fact]
    public async Task Two_different_keys_create_two_tasks()
    {
        Assert.Equal(HttpStatusCode.Created, (await Post(new { title = "Idem two keys" }, Guid.NewGuid().ToString())).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await Post(new { title = "Idem two keys" }, Guid.NewGuid().ToString())).StatusCode);

        Assert.Equal(2, await CountTitled("Idem two keys"));
    }

    [Fact]
    public async Task Without_the_header_two_posts_create_two_tasks()
    {
        Assert.Equal(HttpStatusCode.Created, (await Post(new { title = "Idem no header" }, null)).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await Post(new { title = "Idem no header" }, null)).StatusCode);

        Assert.Equal(2, await CountTitled("Idem no header"));
    }

    [Fact]
    public async Task A_key_that_is_not_a_uuid_is_a_400()
    {
        var response = await Post(new { title = "Idem bad key" }, "abc");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(problem.GetProperty("errors").TryGetProperty("Idempotency-Key", out _));
        Assert.Equal(0, await CountTitled("Idem bad key"));
    }

    [Fact]
    public async Task Racing_requests_with_one_key_create_one_task()
    {
        var key = Guid.NewGuid().ToString();
        const int racers = 5;
        _api.SaveGate.Arm(racers);

        var responses = await Task.WhenAll(Enumerable.Range(0, racers).Select(_ => Task.Run(() => Post(new { title = "Idem race" }, key))));

        Assert.All(responses, r => Assert.Contains(r.StatusCode, new[] { HttpStatusCode.OK, HttpStatusCode.Created }));
        Assert.Single(responses, r => r.StatusCode == HttpStatusCode.Created);
        var ids = new HashSet<int>();
        foreach (var r in responses) ids.Add((await Read(r)).Id);
        Assert.Single(ids);
        Assert.Equal(1, await CountTitled("Idem race"));
    }

    [Fact]
    public async Task The_key_is_not_in_the_task_json()
    {
        var response = await Post(new { title = "Idem hidden" }, Guid.NewGuid().ToString());

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.False(body.TryGetProperty("clientKey", out _));
        Assert.False(body.TryGetProperty("idempotencyKey", out _));
    }
}
