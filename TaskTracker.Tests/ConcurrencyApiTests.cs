using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc;
using TaskTracker.Api.Dtos;
using TaskTracker.Api.Model;

namespace TaskTracker.Tests;

/// <summary>
/// ETags, If-Match and what happens when requests race each other: real HTTP requests into the
/// real app and a real SQL Server. The races are made to happen with <see cref="SaveGate"/>.
/// </summary>
public class ConcurrencyApiTests : IClassFixture<ApiFixture>
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    private readonly ApiFixture _api;
    private readonly HttpClient _http;

    public ConcurrencyApiTests(ApiFixture api)
    {
        _api = api;
        _http = api.CreateClient();
        _api.Clock.Now = new DateTime(2026, 11, 24, 9, 0, 0);
    }

    // ---- helpers -------------------------------------------------------------------

    // Unique per test: the fixture shares one database, and sibling group names must be unique.
    private static string NewName() => "g" + Guid.NewGuid().ToString("N")[..12];

    private Task<HttpResponseMessage> Send(HttpMethod method, string url, object? body = null, string? ifMatch = null)
    {
        var request = new HttpRequestMessage(method, url);
        if (body is not null) request.Content = JsonContent.Create(body, options: Json);
        if (ifMatch is not null) request.Headers.TryAddWithoutValidation("If-Match", ifMatch);
        return _http.SendAsync(request);
    }

    private async Task<TaskResponse> CreateTask(object body)
    {
        var response = await Send(HttpMethod.Post, "/api/tasks", body);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<TaskResponse>(Json))!;
    }

    private async Task<GroupResponse> CreateGroup(object body)
    {
        var response = await Send(HttpMethod.Post, "/api/groups", body);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<GroupResponse>(Json))!;
    }

    private async Task<TaskResponse> GetTask(int id) =>
        (await _http.GetFromJsonAsync<TaskResponse>($"/api/tasks/{id}", Json))!;

    // Records compare list fields (links) by reference, so compare what goes over the wire.
    private static void AssertSameGroup(GroupResponse expected, GroupResponse actual) =>
        Assert.Equal(JsonSerializer.Serialize(expected, Json), JsonSerializer.Serialize(actual, Json));

    private async Task<GroupResponse> GetGroup(int id) =>
        (await _http.GetFromJsonAsync<GroupResponse>($"/api/groups/{id}", Json))!;

    private static string Quoted(string version) => $"\"{version}\"";

    private static string? ETag(HttpResponseMessage response) => response.Headers.ETag?.ToString();

    private static async Task<T> Body<T>(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<T>(Json))!;

    private static async Task<string?> ProblemTitle(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<ProblemDetails>())!.Title;

    // Starts the requests together and holds each at SaveChanges until all have got there, so
    // they all read the same state and then race to write it.
    private async Task<HttpResponseMessage[]> Race(params Func<Task<HttpResponseMessage>>[] requests)
    {
        _api.SaveGate.Arm(requests.Length);
        return await Task.WhenAll(requests.Select(r => Task.Run(r)));
    }

    // ---- ETags ---------------------------------------------------------------------

    [Fact]
    public async Task Task_reads_and_writes_return_the_version_as_a_strong_ETag_that_moves_on_every_write()
    {
        var group = await CreateGroup(new { name = NewName() });

        var created = await Send(HttpMethod.Post, "/api/tasks", new { title = "versioned" });
        var task = await Body<TaskResponse>(created);
        Assert.Matches("^[0-9A-F]{16}$", task.Version);
        Assert.Equal(Quoted(task.Version), ETag(created));

        var read = await _http.GetAsync($"/api/tasks/{task.Id}");
        Assert.Equal(ETag(created), ETag(read));
        Assert.Equal(task.Version, (await _http.GetFromJsonAsync<TaskListResponse>($"/api/tasks?search={task.Title}", Json))!.Items.Single(t => t.Id == task.Id).Version);

        var seen = new HashSet<string> { task.Version };
        foreach (var write in new Func<Task<HttpResponseMessage>>[]
                 {
                     () => Send(HttpMethod.Put, $"/api/tasks/{task.Id}", new { title = "versioned", status = "ToDo" }), // same values: still a write
                     () => Send(HttpMethod.Put, $"/api/tasks/{task.Id}/groups", new { groupIds = new[] { group.Id } }),
                     () => Send(HttpMethod.Post, $"/api/tasks/{task.Id}/complete"),
                 })
        {
            var response = await write();
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var body = await Body<TaskResponse>(response);
            Assert.Equal(Quoted(body.Version), ETag(response));
            Assert.True(seen.Add(body.Version), "every write gets a new version");
            Assert.Equal(body.Version, (await GetTask(task.Id)).Version);
        }
    }

    [Fact]
    public async Task Group_reads_and_writes_return_the_version_as_an_ETag()
    {
        var created = await Send(HttpMethod.Post, "/api/groups", new { name = NewName() });
        var group = await Body<GroupResponse>(created);
        Assert.Equal(Quoted(group.Version), ETag(created));
        Assert.Equal(ETag(created), ETag(await _http.GetAsync($"/api/groups/{group.Id}")));
        Assert.Equal(group.Version, (await _http.GetFromJsonAsync<List<GroupResponse>>("/api/groups", Json))!.Single(g => g.Id == group.Id).Version);

        var updated = await Send(HttpMethod.Put, $"/api/groups/{group.Id}", new { name = group.Name });
        var body = await Body<GroupResponse>(updated);
        Assert.NotEqual(group.Version, body.Version);
        Assert.Equal(Quoted(body.Version), ETag(updated));
    }

    // ---- If-Match ------------------------------------------------------------------

    [Fact]
    public async Task A_stale_If_Match_on_a_task_gets_412_and_changes_nothing()
    {
        var group = await CreateGroup(new { name = NewName() });
        var task = await CreateTask(new { title = "Water the plants", dueDate = "2026-11-30T09:00:00", recurrence = "FREQ=WEEKLY;BYDAY=MO" });
        var stale = Quoted(task.Version);

        // Someone else edits it, so the version we hold is out of date.
        var edited = await Send(HttpMethod.Put, $"/api/tasks/{task.Id}",
            new { title = "Water the plants", status = "InProgress", dueDate = "2026-11-30T09:00:00", recurrence = "FREQ=WEEKLY;BYDAY=MO" });
        var current = await Body<TaskResponse>(edited);

        var update = await Send(HttpMethod.Put, $"/api/tasks/{task.Id}", new { title = "Mine", status = "ToDo" }, stale);
        var complete = await Send(HttpMethod.Post, $"/api/tasks/{task.Id}/complete", ifMatch: stale);
        var groups = await Send(HttpMethod.Put, $"/api/tasks/{task.Id}/groups", new { groupIds = new[] { group.Id } }, stale);
        var delete = await Send(HttpMethod.Delete, $"/api/tasks/{task.Id}", ifMatch: stale);

        foreach (var response in new[] { update, complete, groups, delete })
        {
            Assert.Equal(HttpStatusCode.PreconditionFailed, response.StatusCode);
            Assert.Equal("Task has changed", await ProblemTitle(response));
        }

        var after = await GetTask(task.Id);
        Assert.Equal(current.Version, after.Version);
        Assert.Equal(StatusType.InProgress, after.Status);
        Assert.Equal(0, after.CompletionCount);
        Assert.Empty(after.GroupIds);

        // With the current version the same change goes through.
        var retried = await Send(HttpMethod.Post, $"/api/tasks/{task.Id}/complete", ifMatch: ETag(edited));
        Assert.Equal(HttpStatusCode.OK, retried.StatusCode);
        Assert.Equal(1, (await Body<TaskResponse>(retried)).CompletionCount);
    }

    [Fact]
    public async Task A_stale_If_Match_on_a_group_gets_412_and_changes_nothing()
    {
        var group = await CreateGroup(new { name = NewName(), description = "first" });
        var stale = Quoted(group.Version);
        var current = await Body<GroupResponse>(await Send(HttpMethod.Put, $"/api/groups/{group.Id}", new { name = group.Name, description = "second" }));

        var update = await Send(HttpMethod.Put, $"/api/groups/{group.Id}", new { name = group.Name, description = "mine" }, stale);
        var delete = await Send(HttpMethod.Delete, $"/api/groups/{group.Id}", ifMatch: stale);

        Assert.Equal(HttpStatusCode.PreconditionFailed, update.StatusCode);
        Assert.Equal("Group has changed", await ProblemTitle(update));
        Assert.Equal(HttpStatusCode.PreconditionFailed, delete.StatusCode);
        AssertSameGroup(current, await GetGroup(group.Id));

        var deleted = await Send(HttpMethod.Delete, $"/api/groups/{group.Id}", ifMatch: Quoted(current.Version));
        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
    }

    [Fact]
    public async Task If_Match_accepts_the_current_tag_in_a_list_a_star_or_a_bare_token_but_never_a_weak_tag()
    {
        var task = await CreateTask(new { title = "x" });
        var body = new { title = "x", status = "ToDo" };

        var weak = await Send(HttpMethod.Put, $"/api/tasks/{task.Id}", body, $"W/{Quoted(task.Version)}");
        Assert.Equal(HttpStatusCode.PreconditionFailed, weak.StatusCode);

        var listed = await Send(HttpMethod.Put, $"/api/tasks/{task.Id}", body, $"\"0000000000000001\", {Quoted(task.Version)}");
        Assert.Equal(HttpStatusCode.OK, listed.StatusCode);

        var bare = await Send(HttpMethod.Put, $"/api/tasks/{task.Id}", body, (await Body<TaskResponse>(listed)).Version.ToLowerInvariant());
        Assert.Equal(HttpStatusCode.OK, bare.StatusCode);

        var star = await Send(HttpMethod.Put, $"/api/tasks/{task.Id}", body, "*");
        Assert.Equal(HttpStatusCode.OK, star.StatusCode);
    }

    [Fact]
    public async Task If_Match_on_an_unknown_task_is_still_404()
    {
        var response = await Send(HttpMethod.Put, "/api/tasks/987654", new { title = "x", status = "ToDo" }, "\"0000000000000001\"");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    // ---- racing writes -------------------------------------------------------------

    [Fact]
    public async Task Simultaneous_completions_of_a_recurring_task_count_once_and_the_rest_get_409()
    {
        // Every Monday; 2026-11-30 is the next one.
        var task = await CreateTask(new { title = "Weekly review", dueDate = "2026-11-30T09:00:00", recurrence = "FREQ=WEEKLY;BYDAY=MO" });

        var responses = await Race(Enumerable.Range(0, 5)
            .Select(_ => (Func<Task<HttpResponseMessage>>)(() => Send(HttpMethod.Post, $"/api/tasks/{task.Id}/complete")))
            .ToArray());

        Assert.Single(responses, r => r.StatusCode == HttpStatusCode.OK);
        var losers = responses.Where(r => r.StatusCode != HttpStatusCode.OK).ToList();
        Assert.Equal(4, losers.Count);
        foreach (var loser in losers)
        {
            Assert.Equal(HttpStatusCode.Conflict, loser.StatusCode);
            Assert.Equal("Task was changed by another request", await ProblemTitle(loser));
        }

        var after = await GetTask(task.Id);
        Assert.Equal(1, after.CompletionCount);
        Assert.Equal(new DateTime(2026, 12, 7, 9, 0, 0), after.DueDate); // moved on one week, not five
        Assert.Equal(StatusType.ToDo, after.Status);
        Assert.Equal(1, (await Completions(task.Id)).Total);              // and logged once
    }

    private async Task<CompletionListResponse> Completions(int id) =>
        (await _http.GetFromJsonAsync<CompletionListResponse>($"/api/tasks/{id}/completions", Json))!;

    [Fact]
    public async Task Simultaneous_skips_with_If_Match_count_once_and_the_rest_get_412()
    {
        var task = await CreateTask(new { title = "Pay rent", dueDate = "2026-12-01T00:00:00", recurrence = "FREQ=MONTHLY;BYMONTHDAY=1;COUNT=12" });
        var ifMatch = Quoted(task.Version);

        var responses = await Race(Enumerable.Range(0, 3)
            .Select(_ => (Func<Task<HttpResponseMessage>>)(() => Send(HttpMethod.Post, $"/api/tasks/{task.Id}/skip", ifMatch: ifMatch)))
            .ToArray());

        Assert.Single(responses, r => r.StatusCode == HttpStatusCode.OK);
        Assert.Equal(2, responses.Count(r => r.StatusCode == HttpStatusCode.PreconditionFailed));

        var after = await GetTask(task.Id);
        Assert.Equal(0, after.CompletionCount);
        Assert.Equal(new DateTime(2027, 1, 1), after.DueDate);
        Assert.Equal("FREQ=MONTHLY;BYMONTHDAY=1;COUNT=11", after.Recurrence);
        var entry = Assert.Single((await Completions(task.Id)).Items);
        Assert.True(entry.Skipped);
    }

    [Fact]
    public async Task A_skip_racing_a_completion_lets_only_one_through()
    {
        var task = await CreateTask(new { title = "Weekly review", dueDate = "2026-11-30T09:00:00", recurrence = "FREQ=WEEKLY;BYDAY=MO" });

        var responses = await Race(
            () => Send(HttpMethod.Post, $"/api/tasks/{task.Id}/complete", new { note = "done" }),
            () => Send(HttpMethod.Post, $"/api/tasks/{task.Id}/skip", new { note = "skipped" }));

        Assert.Equal([HttpStatusCode.OK, HttpStatusCode.Conflict], responses.Select(r => r.StatusCode).Order());
        Assert.Equal(new DateTime(2026, 12, 7, 9, 0, 0), (await GetTask(task.Id)).DueDate);
        Assert.Single((await Completions(task.Id)).Items);
    }

    [Fact]
    public async Task Simultaneous_completions_with_If_Match_count_once_and_the_rest_get_412()
    {
        var task = await CreateTask(new { title = "Pay rent", dueDate = "2026-12-01T00:00:00", recurrence = "FREQ=MONTHLY;BYMONTHDAY=1;COUNT=12" });
        var ifMatch = Quoted(task.Version);

        var responses = await Race(Enumerable.Range(0, 3)
            .Select(_ => (Func<Task<HttpResponseMessage>>)(() => Send(HttpMethod.Post, $"/api/tasks/{task.Id}/complete", ifMatch: ifMatch)))
            .ToArray());

        Assert.Single(responses, r => r.StatusCode == HttpStatusCode.OK);
        Assert.Equal(2, responses.Count(r => r.StatusCode == HttpStatusCode.PreconditionFailed));

        var after = await GetTask(task.Id);
        Assert.Equal(1, after.CompletionCount);
        Assert.Equal(new DateTime(2027, 1, 1), after.DueDate);
        Assert.Equal("FREQ=MONTHLY;BYMONTHDAY=1;COUNT=11", after.Recurrence);
    }

    [Fact]
    public async Task Simultaneous_completions_of_a_one_off_task_finish_it_once()
    {
        var task = await CreateTask(new { title = "Book the dentist" });

        var responses = await Race(
            () => Send(HttpMethod.Post, $"/api/tasks/{task.Id}/complete"),
            () => Send(HttpMethod.Post, $"/api/tasks/{task.Id}/complete"));

        Assert.Equal([HttpStatusCode.OK, HttpStatusCode.Conflict], responses.Select(r => r.StatusCode).Order());
        var after = await GetTask(task.Id);
        Assert.Equal(StatusType.Done, after.Status);
        Assert.Equal(1, after.CompletionCount);
        Assert.Equal(1, (await Completions(task.Id)).Total);
    }

    [Fact]
    public async Task Simultaneous_updates_of_a_group_with_the_same_If_Match_let_only_the_first_through()
    {
        var group = await CreateGroup(new { name = NewName() });
        var ifMatch = Quoted(group.Version);

        var responses = await Race(
            () => Send(HttpMethod.Put, $"/api/groups/{group.Id}", new { name = group.Name, description = "A" }, ifMatch),
            () => Send(HttpMethod.Put, $"/api/groups/{group.Id}", new { name = group.Name, description = "B" }, ifMatch));

        var winner = Assert.Single(responses, r => r.StatusCode == HttpStatusCode.OK);
        Assert.Single(responses, r => r.StatusCode == HttpStatusCode.PreconditionFailed);
        Assert.Equal((await Body<GroupResponse>(winner)).Description, (await GetGroup(group.Id)).Description);
    }

    [Fact]
    public async Task Simultaneous_deletes_of_a_task_give_one_204_and_one_404()
    {
        var task = await CreateTask(new { title = "Delete me" });

        var responses = await Race(
            () => Send(HttpMethod.Delete, $"/api/tasks/{task.Id}"),
            () => Send(HttpMethod.Delete, $"/api/tasks/{task.Id}"));

        Assert.Equal([HttpStatusCode.NoContent, HttpStatusCode.NotFound], responses.Select(r => r.StatusCode).Order());
    }

    // ---- racing past the pre-checks into a database constraint ---------------------
    //
    // Each request passes its own checks (the name is free, the parent exists, nothing is in the
    // group), then the database refuses whichever writes second. That must come back as the very
    // answer the check would have given, never a 500. Which request wins is up to SQL Server, so the
    // tests accept either outcome but check it is a consistent one, and run a few rounds.

    private const int Rounds = 3;

    private static async Task AssertValidationErrorOn(HttpResponseMessage response, string field)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var errors = (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errors");
        Assert.Contains(errors.EnumerateObject(), p => string.Equals(p.Name, field, StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task Two_groups_created_with_the_same_sibling_name_at_once_give_one_201_and_one_409()
    {
        var parent = await CreateGroup(new { name = NewName() });

        for (var round = 0; round < Rounds; round++)
        {
            var name = NewName();
            var responses = await Race(
                () => Send(HttpMethod.Post, "/api/groups", new { name, parentId = parent.Id }),
                () => Send(HttpMethod.Post, "/api/groups", new { name = name.ToUpperInvariant(), parentId = parent.Id }));

            Assert.Single(responses, r => r.StatusCode == HttpStatusCode.Created);
            var loser = Assert.Single(responses, r => r.StatusCode != HttpStatusCode.Created);
            Assert.Equal(HttpStatusCode.Conflict, loser.StatusCode);
            Assert.Equal("Group name already used", await ProblemTitle(loser));

            var groups = await _http.GetFromJsonAsync<List<GroupResponse>>("/api/groups", Json);
            Assert.Single(groups!, g => g.ParentId == parent.Id && string.Equals(g.Name, name, StringComparison.OrdinalIgnoreCase));
        }
    }

    [Fact]
    public async Task Two_groups_renamed_to_the_same_sibling_name_at_once_give_one_200_and_one_409()
    {
        var first = await CreateGroup(new { name = NewName() });
        var second = await CreateGroup(new { name = NewName() });

        for (var round = 0; round < Rounds; round++)
        {
            var name = NewName();
            var responses = await Race(
                () => Send(HttpMethod.Put, $"/api/groups/{first.Id}", new { name }),
                () => Send(HttpMethod.Put, $"/api/groups/{second.Id}", new { name }));

            Assert.Single(responses, r => r.StatusCode == HttpStatusCode.OK);
            var loser = Assert.Single(responses, r => r.StatusCode != HttpStatusCode.OK);
            Assert.Equal(HttpStatusCode.Conflict, loser.StatusCode);
            Assert.Equal("Group name already used", await ProblemTitle(loser));
            Assert.Single(new[] { await GetGroup(first.Id), await GetGroup(second.Id) }, g => g.Name == name);
        }
    }

    [Theory]
    [InlineData("parentId", "Task has subtasks")]
    [InlineData("linkedTaskId", "Task is linked from other tasks")]
    public async Task Deleting_a_task_while_another_task_starts_pointing_at_it_refuses_one_of_them(string field, string deleteRefusal)
    {
        for (var round = 0; round < Rounds; round++)
        {
            var target = await CreateTask(new { title = "target" });
            var pointing = new Dictionary<string, object> { ["title"] = "pointing", [field] = target.Id };

            var responses = await Race(
                () => Send(HttpMethod.Delete, $"/api/tasks/{target.Id}"),
                () => Send(HttpMethod.Post, "/api/tasks", pointing));
            var (delete, create) = (responses[0], responses[1]);

            if (delete.StatusCode == HttpStatusCode.NoContent)
            {
                // The delete won: creating then fails exactly as it would for a task that is gone.
                await AssertValidationErrorOn(create, field);
                Assert.Equal(HttpStatusCode.NotFound, (await _http.GetAsync($"/api/tasks/{target.Id}")).StatusCode);
            }
            else
            {
                // The create won: the delete is refused exactly as it would be now.
                Assert.Equal(HttpStatusCode.Conflict, delete.StatusCode);
                Assert.Equal(deleteRefusal, await ProblemTitle(delete));
                Assert.Equal(HttpStatusCode.Created, create.StatusCode);
                Assert.Equal(target.Id, (await GetTask(target.Id)).Id);
            }
        }
    }

    [Fact]
    public async Task Deleting_a_group_while_a_subgroup_is_added_refuses_one_of_them()
    {
        for (var round = 0; round < Rounds; round++)
        {
            var parent = await CreateGroup(new { name = NewName() });

            var responses = await Race(
                () => Send(HttpMethod.Delete, $"/api/groups/{parent.Id}"),
                () => Send(HttpMethod.Post, "/api/groups", new { name = NewName(), parentId = parent.Id }));
            var (delete, create) = (responses[0], responses[1]);

            if (delete.StatusCode == HttpStatusCode.NoContent)
            {
                await AssertValidationErrorOn(create, "ParentId");
            }
            else
            {
                Assert.Equal(HttpStatusCode.Conflict, delete.StatusCode);
                Assert.Equal("Group has subgroups", await ProblemTitle(delete));
                Assert.Equal(HttpStatusCode.Created, create.StatusCode);
            }
        }
    }

    [Fact]
    public async Task Deleting_a_group_while_a_task_is_put_in_it_refuses_one_of_them()
    {
        var task = await CreateTask(new { title = "filed" });

        for (var round = 0; round < Rounds; round++)
        {
            var group = await CreateGroup(new { name = NewName() });

            var responses = await Race(
                () => Send(HttpMethod.Delete, $"/api/groups/{group.Id}"),
                () => Send(HttpMethod.Put, $"/api/tasks/{task.Id}/groups", new { groupIds = new[] { group.Id } }));
            var (delete, setGroups) = (responses[0], responses[1]);

            if (delete.StatusCode == HttpStatusCode.NoContent)
            {
                await AssertValidationErrorOn(setGroups, "GroupIds");
            }
            else
            {
                Assert.Equal(HttpStatusCode.Conflict, delete.StatusCode);
                Assert.Equal("Group has tasks", await ProblemTitle(delete));
                Assert.Equal(HttpStatusCode.OK, setGroups.StatusCode);
                Assert.Equal([group.Id], (await GetTask(task.Id)).GroupIds);
            }
        }
    }
}
