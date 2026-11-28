using System.ComponentModel.DataAnnotations;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using TaskTracker.Api.Dtos;
using TaskTracker.Api.Model;
using TaskTracker.Api.Service;
using TaskTracker.Tests.Fakes;

namespace TaskTracker.Tests;

/// <summary>Links on tasks and groups: validation, mapping and the workflow (no HTTP, no SQL).</summary>
public class LinksRuleTests
{
    private static readonly DateTime Now = new(2026, 11, 24, 9, 0, 0);

    private static List<ValidationResult> Validate(object model)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(model, new ValidationContext(model), results, validateAllProperties: true);
        return results;
    }

    private static CreateTaskRequest Create(params LinkDto[] links) => new() { Title = "t", Links = [.. links] };

    private static LinkDto L(string? url, string? label = null, string? thumb = null) =>
        new() { Url = url, Label = label, ThumbnailUrl = thumb };

    private static void AssertInvalid(object model, string field) =>
        Assert.Contains(Validate(model), r => r.MemberNames.Contains(field));

    [Fact]
    public void Valid_links_pass_on_tasks_and_groups()
    {
        var links = new[] { L("https://example.com/a", "A", "http://example.com/a.png"), L("http://example.com") };

        Assert.Empty(Validate(Create(links)));
        Assert.Empty(Validate(new GroupRequest { Name = "g", Links = [.. links] }));
        Assert.Empty(Validate(new SetTaskLinksRequest { Links = [.. links] }));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData("example.com/page")]
    [InlineData("/relative/path")]
    [InlineData("ftp://example.com/file")]
    [InlineData("javascript:alert(1)")]
    public void A_missing_or_non_http_url_is_rejected(string? url)
    {
        AssertInvalid(Create(L(url)), nameof(TaskInput.Links));
        AssertInvalid(new GroupRequest { Name = "g", Links = [L(url)] }, nameof(GroupRequest.Links));
    }

    [Fact]
    public void A_bad_thumbnail_url_is_rejected() =>
        AssertInvalid(Create(L("https://example.com", thumb: "not a url")), nameof(TaskInput.Links));

    [Fact]
    public void Too_long_url_or_label_is_rejected()
    {
        var longUrl = "https://example.com/" + new string('a', LinkMappings.MaxUrlLength);
        AssertInvalid(Create(L(longUrl)), nameof(TaskInput.Links));
        AssertInvalid(Create(L("https://example.com", label: new string('x', LinkMappings.MaxLabelLength + 1))), nameof(TaskInput.Links));
        Assert.Empty(Validate(Create(L("https://example.com", label: new string('x', LinkMappings.MaxLabelLength)))));
    }

    [Fact]
    public void More_than_20_links_is_rejected()
    {
        var many = Enumerable.Range(0, LinkMappings.MaxLinks + 1).Select(i => L($"https://example.com/{i}")).ToArray();
        AssertInvalid(Create(many), nameof(TaskInput.Links));
        AssertInvalid(new SetTaskLinksRequest { Links = [.. many] }, nameof(SetTaskLinksRequest.Links));
        Assert.Empty(Validate(Create(many.Take(LinkMappings.MaxLinks).ToArray())));
    }

    [Fact]
    public void A_null_entry_is_rejected()
    {
        var request = new CreateTaskRequest { Title = "t", Links = [null!] };
        AssertInvalid(request, nameof(TaskInput.Links));
    }

    [Fact]
    public void Create_trims_links_and_blanks_become_null_and_the_order_is_kept()
    {
        var task = Create(L(" https://b.example ", "  B  ", " "), L("https://a.example", "")).ToEntity(Now);

        Assert.Equal(
            [new Link("https://b.example", "B", null), new Link("https://a.example", null, null)],
            task.Links);
    }

    [Fact]
    public void Update_with_no_links_clears_them_and_the_response_returns_them()
    {
        var task = new TaskItem { Title = "t", Links = [new Link("https://a.example", "A", null)] };

        var response = task.ToResponse();
        Assert.Equal("https://a.example", Assert.Single(response.Links).Url);

        new UpdateTaskRequest { Title = "t", Status = StatusType.ToDo }.ApplyTo(task, Now);
        Assert.Empty(task.Links);
    }

    [Fact]
    public void Patch_replaces_clears_or_keeps_links()
    {
        var json = new JsonSerializerOptions(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };
        var task = new TaskItem { Title = "t", Links = [new Link("https://a.example", null, null)] };

        var replaced = task.ToUpdateRequest();
        JsonSerializer.Deserialize<TaskPatchRequest>("""{ "links": [{ "url": "https://b.example" }] }""", json)!.ApplyTo(replaced);
        Assert.Equal("https://b.example", Assert.Single(replaced.Links!).Url);

        var cleared = task.ToUpdateRequest();
        JsonSerializer.Deserialize<TaskPatchRequest>("""{ "links": null }""", json)!.ApplyTo(cleared);
        Assert.Null(cleared.Links);

        var kept = task.ToUpdateRequest();
        JsonSerializer.Deserialize<TaskPatchRequest>("""{ "title": "x" }""", json)!.ApplyTo(kept);
        Assert.Equal("https://a.example", Assert.Single(kept.Links!).Url);
    }

    [Fact]
    public void Group_requests_map_links_both_ways()
    {
        var group = new GroupRequest { Name = "g", Links = [L("https://a.example", "A")] }.ToEntity();

        Assert.Equal([new Link("https://a.example", "A", null)], group.Links);
        Assert.Equal("A", Assert.Single(group.ToResponse(new Api.Repositories.GroupTaskCount(0, 0)).Links).Label);
    }

    // ---- workflow ----------------------------------------------------------------------

    private static TaskWorkflow NewWorkflow(FakeTaskRepository repo)
    {
        var clock = new FixedClock(Now);
        return new TaskWorkflow(repo, new TaskService(clock), clock);
    }

    [Fact]
    public async Task Links_can_be_set_on_a_Done_task_without_touching_UpdatedAt()
    {
        var repo = new FakeTaskRepository();
        var task = repo.Seed("done", StatusType.Done);
        var updatedAt = task.History.UpdatedAt;

        var result = await NewWorkflow(repo).SetLinksAsync(task.Id, new SetTaskLinksRequest { Links = [L("https://a.example", "A")] });

        Assert.True(result.Succeeded);
        Assert.Equal([new Link("https://a.example", "A", null)], task.Links);
        Assert.Equal(updatedAt, task.History.UpdatedAt);
        Assert.Equal(StatusType.Done, task.Status);
    }

    [Fact]
    public async Task An_empty_list_clears_the_links()
    {
        var repo = new FakeTaskRepository();
        var task = repo.Seed("task");
        task.Links = [new Link("https://a.example", null, null)];

        Assert.True((await NewWorkflow(repo).SetLinksAsync(task.Id, new SetTaskLinksRequest { Links = [] })).Succeeded);

        Assert.Empty(task.Links);
    }

    [Fact]
    public async Task Setting_links_on_a_missing_task_is_not_found()
    {
        var result = await NewWorkflow(new FakeTaskRepository()).SetLinksAsync(5, new SetTaskLinksRequest { Links = [] });

        Assert.Equal(ProblemKind.NotFound, result.Problem?.Kind);
    }

    [Fact]
    public async Task Setting_links_with_a_stale_if_match_is_refused_and_changes_nothing()
    {
        var repo = new FakeTaskRepository();
        var task = repo.Seed("task");
        task.RowVersion = [0, 0, 0, 0, 0, 0, 0, 1];

        var result = await NewWorkflow(repo).SetLinksAsync(
            task.Id, new SetTaskLinksRequest { Links = [L("https://a.example")] }, "\"0000000000000002\"");

        Assert.Equal(ProblemKind.PreconditionFailed, result.Problem?.Kind);
        Assert.Empty(task.Links);
    }
}

/// <summary>Links end to end: real HTTP requests into the real app and a real SQL Server.</summary>
public class LinksApiTests : IClassFixture<ApiFixture>
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    private readonly HttpClient _http;

    public LinksApiTests(ApiFixture api)
    {
        _http = api.CreateClient();
        api.Clock.Now = new DateTime(2026, 11, 24, 9, 0, 0);
    }

    private static readonly object TwoLinks = new[]
    {
        new { url = "https://example.com/a", label = (string?)"Ticket", thumbnailUrl = (string?)"https://example.com/a.png" },
        new { url = "https://example.com/b", label = (string?)null, thumbnailUrl = (string?)null },
    };

    private async Task<TaskResponse> Create(object body)
    {
        var response = await _http.PostAsJsonAsync("/api/tasks", body, Json);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<TaskResponse>(Json))!;
    }

    private async Task<TaskResponse> Get(int id) => (await _http.GetFromJsonAsync<TaskResponse>($"/api/tasks/{id}", Json))!;

    private Task<HttpResponseMessage> SetLinks(int id, object body, string? ifMatch = null)
    {
        var request = new HttpRequestMessage(HttpMethod.Put, $"/api/tasks/{id}/links") { Content = JsonContent.Create(body, options: Json) };
        if (ifMatch is not null) request.Headers.TryAddWithoutValidation("If-Match", ifMatch);
        return _http.SendAsync(request);
    }

    private Task<HttpResponseMessage> Patch(int id, string json) =>
        _http.SendAsync(new HttpRequestMessage(HttpMethod.Patch, $"/api/tasks/{id}")
        {
            Content = new StringContent(json, System.Text.Encoding.UTF8, "application/merge-patch+json"),
        });

    private static string NewName() => "g" + Guid.NewGuid().ToString("N")[..12];

    private static void AssertLinks(IReadOnlyList<LinkDto> links)
    {
        Assert.Equal(2, links.Count);
        Assert.Equal(("https://example.com/a", "Ticket", "https://example.com/a.png"), (links[0].Url, links[0].Label, links[0].ThumbnailUrl));
        Assert.Equal(("https://example.com/b", null, null), (links[1].Url, links[1].Label, links[1].ThumbnailUrl));
    }

    [Fact]
    public async Task A_new_task_has_no_links_and_created_links_round_trip_in_order()
    {
        Assert.Empty((await Create(new { title = "plain" })).Links);

        var created = await Create(new { title = "with links", links = TwoLinks });

        AssertLinks(created.Links);
        AssertLinks((await Get(created.Id)).Links);
    }

    [Fact]
    public async Task Put_replaces_links_and_leaving_them_out_clears_them()
    {
        var task = await Create(new { title = "t", links = TwoLinks });

        var replaced = await _http.PutAsJsonAsync($"/api/tasks/{task.Id}",
            new { title = "t", status = "ToDo", links = new[] { new { url = "https://example.com/c" } } }, Json);
        Assert.Equal(HttpStatusCode.OK, replaced.StatusCode);
        Assert.Equal(["https://example.com/c"], (await Get(task.Id)).Links.Select(l => l.Url));

        await _http.PutAsJsonAsync($"/api/tasks/{task.Id}", new { title = "t", status = "ToDo" }, Json);
        Assert.Empty((await Get(task.Id)).Links);
    }

    [Fact]
    public async Task Patch_replaces_clears_and_leaves_links()
    {
        var task = await Create(new { title = "t", links = TwoLinks });

        Assert.Equal(HttpStatusCode.OK, (await Patch(task.Id, """{ "title": "renamed" }""")).StatusCode);
        AssertLinks((await Get(task.Id)).Links);

        await Patch(task.Id, """{ "links": [{ "url": "https://example.com/z", "label": "Z" }] }""");
        var replaced = Assert.Single((await Get(task.Id)).Links);
        Assert.Equal(("https://example.com/z", "Z"), (replaced.Url, replaced.Label));

        await Patch(task.Id, """{ "links": null }""");
        Assert.Empty((await Get(task.Id)).Links);
    }

    [Fact]
    public async Task Invalid_links_are_a_400_on_Links_for_create_put_patch_and_the_links_endpoint()
    {
        var task = await Create(new { title = "t" });
        var bad = new[] { new { url = "ftp://example.com" } };

        var create = await _http.PostAsJsonAsync("/api/tasks", new { title = "x", links = bad }, Json);
        var put = await _http.PutAsJsonAsync($"/api/tasks/{task.Id}", new { title = "x", status = "ToDo", links = bad }, Json);
        var patch = await Patch(task.Id, """{ "links": [{ "label": "no url" }] }""");
        var set = await SetLinks(task.Id, new { links = bad });

        foreach (var response in new[] { create, put, patch, set })
        {
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            var errors = (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errors");
            Assert.Contains(errors.EnumerateObject(), p => string.Equals(p.Name, "Links", StringComparison.OrdinalIgnoreCase));
        }
        Assert.Empty((await Get(task.Id)).Links);
    }

    [Fact]
    public async Task The_links_endpoint_works_on_a_Done_task_and_keeps_UpdatedAt_but_moves_the_version()
    {
        var task = await Create(new { title = "t" });
        var done = (await (await _http.PostAsync($"/api/tasks/{task.Id}/complete", null)).Content.ReadFromJsonAsync<TaskResponse>(Json))!;

        // A normal edit is refused, the links endpoint is not.
        Assert.Equal(HttpStatusCode.Conflict, (await Patch(task.Id, """{ "links": [] }""")).StatusCode);
        var response = await SetLinks(task.Id, new { links = TwoLinks });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = (await response.Content.ReadFromJsonAsync<TaskResponse>(Json))!;
        AssertLinks(body.Links);
        Assert.Equal(StatusType.Done, body.Status);
        Assert.Equal(done.UpdatedAt, body.UpdatedAt);
        Assert.NotEqual(done.Version, body.Version);
        Assert.Equal($"\"{body.Version}\"", response.Headers.ETag?.Tag);

        await SetLinks(task.Id, new { links = Array.Empty<object>() });
        Assert.Empty((await Get(task.Id)).Links);
    }

    [Fact]
    public async Task The_links_endpoint_honours_If_Match_and_404s_on_unknown_tasks()
    {
        var task = await Create(new { title = "t" });

        Assert.Equal(HttpStatusCode.PreconditionFailed, (await SetLinks(task.Id, new { links = TwoLinks }, "\"0000000000000001\"")).StatusCode);
        Assert.Empty((await Get(task.Id)).Links);

        Assert.Equal(HttpStatusCode.OK, (await SetLinks(task.Id, new { links = TwoLinks }, $"\"{task.Version}\"")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await SetLinks(int.MaxValue, new { links = TwoLinks })).StatusCode);
    }

    [Fact]
    public async Task Setting_links_leaves_the_groups_alone()
    {
        var groupResponse = await _http.PostAsJsonAsync("/api/groups", new { name = NewName() }, Json);
        var group = (await groupResponse.Content.ReadFromJsonAsync<GroupResponse>(Json))!;
        var task = await Create(new { title = "t", groupIds = new[] { group.Id } });

        await SetLinks(task.Id, new { links = TwoLinks });

        Assert.Equal([group.Id], (await Get(task.Id)).GroupIds);
    }

    [Fact]
    public async Task Groups_take_links_on_create_and_put_and_return_them()
    {
        var created = await _http.PostAsJsonAsync("/api/groups", new { name = NewName(), links = TwoLinks }, Json);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var group = (await created.Content.ReadFromJsonAsync<GroupResponse>(Json))!;
        AssertLinks(group.Links);

        var fetched = (await _http.GetFromJsonAsync<GroupResponse>($"/api/groups/{group.Id}", Json))!;
        AssertLinks(fetched.Links);
        Assert.Contains(await _http.GetFromJsonAsync<List<GroupResponse>>("/api/groups", Json) ?? [], g => g.Id == group.Id && g.Links.Count == 2);

        var replaced = await _http.PutAsJsonAsync($"/api/groups/{group.Id}",
            new { name = group.Name, links = new[] { new { url = "https://example.com/c", label = "C" } } }, Json);
        Assert.Equal(HttpStatusCode.OK, replaced.StatusCode);
        Assert.Equal("C", Assert.Single((await replaced.Content.ReadFromJsonAsync<GroupResponse>(Json))!.Links).Label);

        await _http.PutAsJsonAsync($"/api/groups/{group.Id}", new { name = group.Name }, Json);
        Assert.Empty((await _http.GetFromJsonAsync<GroupResponse>($"/api/groups/{group.Id}", Json))!.Links);
    }

    [Fact]
    public async Task Invalid_group_links_are_a_400()
    {
        var response = await _http.PostAsJsonAsync("/api/groups", new { name = NewName(), links = new[] { new { url = "nope" } } }, Json);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var errors = (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errors");
        Assert.Contains(errors.EnumerateObject(), p => string.Equals(p.Name, "Links", StringComparison.OrdinalIgnoreCase));
    }
}
