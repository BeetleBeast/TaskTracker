using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TaskTracker.Api.Data;
using static TaskTracker.Tests.OwnerSeamTests;

namespace TaskTracker.Tests;

/// <summary>
/// Every endpoint, asked by account B about account A's rows, answers exactly as it does about rows that don't
/// exist. A new endpoint fails <see cref="Every_endpoint_has_an_isolation_case"/> until it gets a case here.
/// </summary>
public class EndpointIsolationTests
{
    private const string UserA = "a@endpoints.test";
    private const string UserB = "b@endpoints.test";
    private const int Missing = 999999;

    /// <summary>The rows a request names that are not the caller's own.</summary>
    private sealed record Named(int Task, int Group, int Milestone, int Note, string GroupName, string MilestoneName);

    /// <summary>
    /// The caller's own rows, to hang a foreign reference on. <c>Filed</c> is the groups its tasks have to stay in: the
    /// project, when the rows are a shared project's.
    /// </summary>
    private sealed record Own(int Task, int OtherTask, int Group, int Milestone, int PlainMilestone, int[] Filed);

    private sealed record Call(string Route, string Path, object? Body = null, bool NamesARow = true);

    private static Call Get(string route, string path) => new("GET " + route, path);

    private static IEnumerable<Call> Calls(Named other, Own own)
    {
        const string tasks = "api/Tasks";
        const string task = "api/Tasks/{id:int}";

        // Lists filtered by someone else's row.
        yield return Get(tasks, $"/api/tasks?parentId={other.Task}");
        yield return Get(tasks, $"/api/tasks?linkedTaskId={other.Task}");
        yield return Get(tasks, $"/api/tasks?groupId={other.Group}");
        yield return Get(tasks, $"/api/tasks?milestoneId={other.Milestone}");
        yield return Get("api/Tags", $"/api/tags?groupId={other.Group}");
        yield return new("GET api/Groups", "/api/groups", NamesARow: false);
        yield return new("GET api/Milestones", $"/api/milestones?groupId={other.Group}");

        // Someone else's row in the address.
        yield return Get(task, $"/api/tasks/{other.Task}");
        yield return Get("api/tasks/{id:int}/calendar.ics", $"/api/tasks/{other.Task}/calendar.ics");
        yield return Get("api/Tasks/{id:int}/completions", $"/api/tasks/{other.Task}/completions");
        yield return Get("api/tasks/{taskId:int}/notes", $"/api/tasks/{other.Task}/notes");
        yield return Get("api/tasks/{taskId:int}/notes/{noteId:int}", $"/api/tasks/{other.Task}/notes/{other.Note}");
        yield return Get("api/tasks/{taskId:int}/notes/{noteId:int}", $"/api/tasks/{own.Task}/notes/{other.Note}");
        yield return new("POST api/tasks/{taskId:int}/notes", $"/api/tasks/{other.Task}/notes", new { body = "mine" });
        yield return new("PUT " + task, $"/api/tasks/{other.Task}", new { title = "mine", status = "ToDo" });
        yield return new("PATCH " + task, $"/api/tasks/{other.Task}", new { title = "mine" });
        yield return new("DELETE " + task, $"/api/tasks/{other.Task}");
        yield return new($"POST {task}/complete", $"/api/tasks/{other.Task}/complete", new { });
        yield return new($"POST {task}/skip", $"/api/tasks/{other.Task}/skip", new { });
        yield return new($"POST {task}/start", $"/api/tasks/{other.Task}/start");
        yield return new($"POST {task}/wait", $"/api/tasks/{other.Task}/wait", new { waitingOn = "x" });
        yield return new($"POST {task}/review", $"/api/tasks/{other.Task}/review");
        yield return new($"POST {task}/cancel", $"/api/tasks/{other.Task}/cancel");
        yield return new($"POST {task}/reopen", $"/api/tasks/{other.Task}/reopen");
        yield return new($"POST {task}/move", $"/api/tasks/{other.Task}/move", new { position = "First" });
        yield return new($"POST {task}/copy", $"/api/tasks/{other.Task}/copy", new { });
        yield return new($"PUT {task}/groups", $"/api/tasks/{other.Task}/groups", new { groupIds = Array.Empty<int>() });
        yield return new($"PUT {task}/links", $"/api/tasks/{other.Task}/links", new { links = Array.Empty<object>() });
        yield return new($"PUT {task}/milestone", $"/api/tasks/{other.Task}/milestone", new { milestoneId = (int?)null });
        yield return new($"PUT {task}/assignee", $"/api/tasks/{other.Task}/assignee", new { assignee = "me" });
        yield return new($"PUT {task}/history", $"/api/tasks/{other.Task}/history", new { createdAt = "2026-01-01T00:00:00" });
        yield return new($"PUT {task}/blocked-by", $"/api/tasks/{other.Task}/blocked-by", new { blockedBy = Array.Empty<int>() });
        yield return Get("api/Groups/{id:int}", $"/api/groups/{other.Group}");
        yield return new("PUT api/Groups/{id:int}", $"/api/groups/{other.Group}", new { name = "mine" });
        yield return new("DELETE api/Groups/{id:int}", $"/api/groups/{other.Group}");
        const string members = "api/groups/{id:int}/members";
        yield return Get(members, $"/api/groups/{other.Group}/members");
        yield return Get(members + "/candidates", $"/api/groups/{other.Group}/members/candidates?search=an");
        yield return new("PUT " + members, $"/api/groups/{other.Group}/members", new { username = "anyone", coOwner = false });
        yield return new("DELETE " + members + "/{memberId}", $"/api/groups/{other.Group}/members/anyone");
        yield return new("POST api/groups/{id:int}/owner", $"/api/groups/{other.Group}/owner", new { memberId = "anyone" });
        yield return Get("api/Milestones/{id:int}", $"/api/milestones/{other.Milestone}");
        yield return new("PUT api/Milestones/{id:int}", $"/api/milestones/{other.Milestone}", new { name = "mine", status = "Planned" });
        yield return new("DELETE api/Milestones/{id:int}", $"/api/milestones/{other.Milestone}");
        yield return new("POST api/Milestones/{id:int}/reach", $"/api/milestones/{other.Milestone}/reach", new { });

        // Someone else's row named by a new row, or by one of the caller's own.
        foreach (var (field, value) in new (string, object)[]
        {
            ("parentId", other.Task),
            ("linkedTaskId", other.Task),
            ("milestoneId", other.Milestone),
            ("groupIds", own.Filed.Append(other.Group).ToArray()),
            ("blockedBy", new[] { other.Task }),
        })
        {
            yield return new("POST " + tasks, "/api/tasks", new Dictionary<string, object> { ["title"] = "new", [field] = value });
            var replaced = new Dictionary<string, object> { ["title"] = "own", ["status"] = "ToDo", ["groupIds"] = own.Filed };
            replaced[field] = value;
            yield return new("PUT " + task, $"/api/tasks/{own.Task}", replaced);
            yield return new("PATCH " + task, $"/api/tasks/{own.Task}", new Dictionary<string, object> { [field] = value });
        }

        yield return new($"PUT {task}/groups", $"/api/tasks/{own.Task}/groups", new { groupIds = own.Filed.Append(other.Group).ToArray() });
        yield return new($"PUT {task}/milestone", $"/api/tasks/{own.Task}/milestone", new { milestoneId = other.Milestone });
        yield return new($"PUT {task}/blocked-by", $"/api/tasks/{own.Task}/blocked-by", new { blockedBy = new[] { other.Task } });
        yield return new($"POST {task}/move", $"/api/tasks/{own.Task}/move", new { before = other.Task });
        yield return new($"POST {task}/move", $"/api/tasks/{own.Task}/move", new { after = other.Task });
        yield return new($"POST {task}/copy", $"/api/tasks/{own.Task}/copy", new { parentId = other.Task });
        yield return new($"POST {task}/copy", $"/api/tasks/{own.Task}/copy", new { milestoneId = other.Milestone });
        yield return new($"POST {task}/copy", $"/api/tasks/{own.Task}/copy", new { groupIds = new[] { other.Group } });
        yield return new($"POST {task}/complete", $"/api/tasks/{own.OtherTask}/complete", new { moveOpenTasksTo = other.Milestone });
        yield return new("POST api/Tasks/bulk/complete", "/api/tasks/bulk/complete", new { ids = new[] { own.Task, other.Task } });
        yield return new("POST api/Tasks/import", "/api/tasks/import",
            new { tasks = new[] { new { title = "new", groups = new[] { other.GroupName } } } });
        yield return new("POST api/Tasks/import", "/api/tasks/import",
            new { tasks = new[] { new { title = "new", milestone = other.MilestoneName } } });
        yield return new("POST api/Groups", "/api/groups", new { name = "new", parentId = other.Group });
        yield return new("PUT api/Groups/{id:int}", $"/api/groups/{own.Group}", new { name = "own", parentId = other.Group });
        yield return new("POST api/Milestones", "/api/milestones", new { name = "new", groupId = other.Group });
        yield return new("POST api/Milestones", "/api/milestones", new { name = "new", finishTaskId = other.Task });
        yield return new("PUT api/Milestones/{id:int}", $"/api/milestones/{own.Milestone}", new { name = "own", status = "Planned", groupId = other.Group });
        yield return new("PUT api/Milestones/{id:int}", $"/api/milestones/{own.Milestone}", new { name = "own", status = "Planned", finishTaskId = other.Task });
        yield return new("POST api/Milestones/{id:int}/reach", $"/api/milestones/{own.PlainMilestone}/reach", new { moveOpenTasksTo = other.Milestone });

        // These name no row, so there is nothing to swap; both runs still must not show the other list.
        yield return new("GET api/calendar", "/api/calendar", NamesARow: false);
    }

    /// <summary>Endpoints with no case here, each with what covers it instead.</summary>
    private static bool Exempt(string route) =>
        // No list of anyone's: liveness, readiness and the API description.
        route.Contains("health", StringComparison.OrdinalIgnoreCase)
        || route.Contains("openapi", StringComparison.OrdinalIgnoreCase)
        // Names nothing and says only "changed", to whoever can see the change: LiveUpdateTests.
        || route.Contains("api/events", StringComparison.Ordinal)
        // Act on the signed-in account itself: AccountSignInTests, AccountCommandTests and DeviceTokenTests.
        // Signing up and the admin's list of requests: SignUpTests.
        || route.Contains("api/account", StringComparison.OrdinalIgnoreCase)
        // The secret picks the owner: AccountsIsolationTests.Each_account_has_its_own_calendar_feed.
        || route.EndsWith("api/calendar/feed/{token}.ics", StringComparison.Ordinal)
        // Make or remove the caller's own feed, naming nothing: the same test.
        || route is "POST api/calendar/token" or "DELETE api/calendar/token";

    [Fact]
    public async Task Every_endpoint_has_an_isolation_case()
    {
        await using var factory = await StartAsync(AccountsOn);

        var routes = factory.Services.GetRequiredService<EndpointDataSource>().Endpoints
            .OfType<RouteEndpoint>()
            .SelectMany(e => (e.Metadata.GetMetadata<HttpMethodMetadata>()?.HttpMethods ?? ["ANY"])
                .Select(method => $"{method} {e.RoutePattern.RawText!.TrimStart('/')}"))
            .Where(route => !Exempt(route))
            .Distinct()
            .Order(StringComparer.Ordinal)
            .ToList();
        var cases = Calls(new Named(1, 1, 1, 1, "g", "m"), new Own(2, 3, 2, 2, 3, []))
            .Select(c => c.Route)
            .Distinct()
            .Order(StringComparer.Ordinal)
            .ToList();

        Assert.Equal(routes, cases);
        var shared = SharedCalls(new Rows(), "someone", "me")
            .Select(c => c.Call.Route)
            .Distinct()
            .Order(StringComparer.Ordinal)
            .ToList();
        Assert.Equal(routes, shared);
    }

    // The same with nothing shared, and with B in a project of A's: then B naming A's private rows from B's own rows, or
    // from the project's, must still be answered as for rows that don't exist.
    [Theory]
    [InlineData(null, false)]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public async Task Another_accounts_id_answers_like_a_missing_one(bool? coOwner, bool fromTheProject)
    {
        await using var factory = await StartAsync(AccountsOn);
        await CreateUserAsync(factory, UserA);
        var bId = await CreateUserAsync(factory, UserB);
        var a = await SignedInAsync(factory, UserA);
        var b = await SignedInAsync(factory, UserB);

        // A's ids start far from anything else, so they can be told apart in an answer.
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<TaskDbContext>();
            foreach (var table in new[] { "Groups", "Milestones", "Tasks", "TaskNotes" })
                await db.Database.ExecuteSqlRawAsync($"DBCC CHECKIDENT ('{table}', RESEED, 700000)");
        }

        var group = await CreateAsync(a, "/api/groups", new { name = "a-secret-group" });
        var milestone = await CreateAsync(a, "/api/milestones", new { name = "a-secret-milestone", groupId = group });
        var task = await CreateAsync(a, "/api/tasks", new
        {
            title = "a-secret-task", tags = new[] { "a-secret-tag" }, groupIds = new[] { group }, milestoneId = milestone,
            dueDate = "2026-12-20T10:00:00",
        });
        await CreateAsync(a, "/api/tasks", new { title = "a-secret-subtask", parentId = task });
        var note = await CreateAsync(a, $"/api/tasks/{task}/notes", new { body = "a-secret-note" });
        var others = new Named(task, group, milestone, note, "a-secret-group", "a-secret-milestone");
        var missing = new Named(Missing, Missing, Missing, Missing, "no-such-group", "no-such-milestone");

        int? project = null;
        if (coOwner is { } role)
        {
            project = await CreateAsync(a, "/api/groups", new { name = "shared-project" });
            await SharedSetup.ShareAsync(factory, project.Value, bId, role);
        }

        var maker = fromTheProject ? a : b;
        int[] filed = fromTheProject ? [project!.Value] : [];
        var own = new Own(
            await CreateAsync(maker, "/api/tasks", new { title = "b-task", groupIds = filed }),
            await CreateAsync(maker, "/api/tasks", new { title = "b-other-task", groupIds = filed }),
            fromTheProject ? project!.Value : await CreateAsync(b, "/api/groups", new { name = "b-group" }),
            await CreateAsync(maker, "/api/milestones", new { name = "b-milestone", groupId = project is { } p && fromTheProject ? p : (int?)null }),
            await CreateAsync(maker, "/api/milestones", new { name = "b-plain-milestone", groupId = project is { } q && fromTheProject ? q : (int?)null }),
            filed);
        // b-milestone has an open task and a finish task, so the requests that move open tasks have something to check.
        foreach (var id in new[] { own.Task, own.OtherTask })
            Assert.Equal(HttpStatusCode.OK,
                (await maker.PutAsJsonAsync($"/api/tasks/{id}/milestone", new { milestoneId = own.Milestone })).StatusCode);
        Assert.Equal(HttpStatusCode.OK,
            (await maker.PutAsJsonAsync($"/api/milestones/{own.Milestone}",
                new { name = "b-milestone", status = "Planned", groupId = fromTheProject ? project : null, finishTaskId = own.OtherTask })).StatusCode);

        var before = await EverythingAsync(a, others);
        var problems = new List<string>();
        foreach (var (foreign, absent) in Calls(others, own).Zip(Calls(missing, own)))
        {
            var (status, body) = await SendAsync(b, foreign);
            var (missingStatus, missingBody) = await SendAsync(b, absent);
            var what = $"{foreign.Route[..foreign.Route.IndexOf(' ')]} {foreign.Path} {JsonSerializer.Serialize(foreign.Body)}";

            if (status != missingStatus || Blank(body, others) != Blank(missingBody, missing))
                problems.Add($"{what}\n    theirs:  {(int)status} {body}\n    missing: {(int)missingStatus} {missingBody}");
            // Without this a request that is wrong for some other reason would pass both times alike.
            else if (foreign.NamesARow && missingStatus is not (HttpStatusCode.OK or HttpStatusCode.NotFound)
                && !(fromTheProject && missingStatus == HttpStatusCode.Forbidden)
                && !missingBody.Contains(Missing.ToString()) && !missingBody.Contains("no-such-"))
                problems.Add($"{what}\n    refused for another reason: {(int)missingStatus} {missingBody}");

            // Names the request itself sent may be echoed back; no other word of A's may appear.
            var sent = foreign.Path + JsonSerializer.Serialize(foreign.Body);
            foreach (Match secret in Regex.Matches(body, "a-secret-[a-z]+"))
                if (!sent.Contains(secret.Value))
                    problems.Add($"{what}\n    shows {secret.Value}: {(int)status} {body}");
        }

        Assert.True(problems.Count == 0, string.Join("\n", problems));
        Assert.Equal(before, await EverythingAsync(a, others));
    }

    private static string Blank(string body, Named named)
    {
        var text = Regex.Replace(body, "\"traceId\":\"[^\"]*\"", "");
        foreach (var id in new[] { named.Task, named.Group, named.Milestone, named.Note }.Distinct())
            text = Regex.Replace(text, $@"\b{id}\b", "#");
        return text.Replace(named.GroupName, "(group)").Replace(named.MilestoneName, "(milestone)");
    }

    private static async Task<(HttpStatusCode, string)> SendAsync(HttpClient http, Call call)
    {
        using var request = new HttpRequestMessage(new HttpMethod(call.Route[..call.Route.IndexOf(' ')]), call.Path);
        if (call.Body is not null)
            request.Content = new StringContent(JsonSerializer.Serialize(call.Body), Encoding.UTF8, "application/json");
        var response = await http.SendAsync(request);
        return (response.StatusCode, await response.Content.ReadAsStringAsync());
    }

    private static async Task<string> EverythingAsync(HttpClient owner, Named rows)
    {
        var all = new StringBuilder();
        foreach (var path in new[]
        {
            "/api/tasks?sort=Title", "/api/groups", "/api/milestones",
            $"/api/tasks/{rows.Task}/notes", $"/api/tasks/{rows.Task}/completions",
        })
        {
            var response = await owner.GetAsync(path);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            all.AppendLine(await response.Content.ReadAsStringAsync());
        }
        return all.ToString();
    }

    /// <summary>The rows of a project that B is in, for every endpoint to be tried on.</summary>
    private sealed record Rows
    {
        public int Project { get; init; }
        public int Sub { get; init; }
        public int EmptySub { get; init; }
        public int Refs { get; init; }
        public int Plain { get; init; }
        public int Moved { get; init; }
        public int Note { get; init; }
        public int Stateful { get; init; }
        public int Repeating { get; init; }
        public int Doomed { get; init; }
        public int Milestone { get; init; }
        public int PlainMilestone { get; init; }
        public int EmptyMilestone { get; init; }
        public int DoomedMilestone { get; init; }
    }

    private sealed record Allowed(Call Call, HttpStatusCode Member, HttpStatusCode CoOwner);

    // What each role gets from every endpoint. The order matters: the calls that take rows away come last.
    private static IEnumerable<Allowed> SharedCalls(Rows r, string thirdId, string me)
    {
        const string tasks = "api/Tasks";
        const string task = "api/Tasks/{id:int}";
        const string members = "api/groups/{id:int}/members";
        const HttpStatusCode ok = HttpStatusCode.OK, created = HttpStatusCode.Created, gone = HttpStatusCode.NoContent,
            no = HttpStatusCode.Forbidden;

        static Allowed Both(string route, string path, HttpStatusCode status, object? body = null) =>
            new(new Call(route, path, body), status, status);
        static Allowed Read(string route, string path) => Both("GET " + route, path, ok);
        static Allowed Manage(string route, string path, HttpStatusCode coOwner, object? body = null) =>
            new(new Call(route, path, body), no, coOwner);

        yield return Read(tasks, "/api/tasks");
        yield return Read(tasks, "/api/tasks?blocked=true");
        yield return Read(tasks, $"/api/tasks?groupId={r.Project}");
        yield return Read(tasks, $"/api/tasks?milestoneId={r.Milestone}");
        yield return Read("api/Tags", "/api/tags");
        yield return Read("api/Groups", "/api/groups");
        yield return Read("api/Groups/{id:int}", $"/api/groups/{r.Project}");
        yield return Read("api/Milestones", "/api/milestones");
        yield return Read("api/Milestones/{id:int}", $"/api/milestones/{r.Milestone}");
        yield return Read(task, $"/api/tasks/{r.Refs}");
        yield return Read("api/tasks/{id:int}/calendar.ics", $"/api/tasks/{r.Refs}/calendar.ics");
        yield return Read("api/Tasks/{id:int}/completions", $"/api/tasks/{r.Refs}/completions");
        yield return Read("api/tasks/{taskId:int}/notes", $"/api/tasks/{r.Moved}/notes");
        yield return Read("api/tasks/{taskId:int}/notes/{noteId:int}", $"/api/tasks/{r.Moved}/notes/{r.Note}");
        yield return Read("api/calendar", "/api/calendar");
        yield return Read(members, $"/api/groups/{r.Project}/members");

        yield return Both("POST api/tasks/{taskId:int}/notes", $"/api/tasks/{r.Refs}/notes", created, new { body = "seen" });
        yield return Both("POST " + tasks, "/api/tasks", created, new { title = "added", groupIds = new[] { r.Project } });
        yield return Both("PUT " + task, $"/api/tasks/{r.Refs}", ok, new { title = "hidden refs", status = "ToDo", groupIds = new[] { r.Project } });
        yield return Both("PATCH " + task, $"/api/tasks/{r.Refs}", ok, new { description = "seen" });
        yield return Both($"PUT {task}/groups", $"/api/tasks/{r.Refs}/groups", ok, new { groupIds = new[] { r.Sub } });
        yield return Both($"PUT {task}/blocked-by", $"/api/tasks/{r.Refs}/blocked-by", ok, new { blockedBy = Array.Empty<int>() });
        yield return Both($"PUT {task}/links", $"/api/tasks/{r.Refs}/links", ok, new { links = Array.Empty<object>() });
        yield return Both($"PUT {task}/assignee", $"/api/tasks/{r.Refs}/assignee", ok, new { assignee = "me" });
        yield return Both($"PUT {task}/history", $"/api/tasks/{r.Refs}/history", ok, new { createdAt = "2026-01-01T00:00:00" });
        yield return Both($"PUT {task}/milestone", $"/api/tasks/{r.Plain}/milestone", ok, new { milestoneId = r.PlainMilestone });
        yield return Both($"POST {task}/move", $"/api/tasks/{r.Plain}/move", ok, new { position = "First" });
        yield return Both($"POST {task}/copy", $"/api/tasks/{r.Refs}/copy", created, new { });
        yield return Both($"POST {task}/start", $"/api/tasks/{r.Stateful}/start", ok);
        yield return Both($"POST {task}/wait", $"/api/tasks/{r.Stateful}/wait", ok, new { waitingOn = "x" });
        yield return Both($"POST {task}/review", $"/api/tasks/{r.Stateful}/review", ok);
        yield return Both($"POST {task}/cancel", $"/api/tasks/{r.Stateful}/cancel", ok);
        yield return Both($"POST {task}/reopen", $"/api/tasks/{r.Stateful}/reopen", ok);
        yield return Both($"POST {task}/complete", $"/api/tasks/{r.Stateful}/complete", ok, new { });
        yield return Both($"POST {task}/skip", $"/api/tasks/{r.Repeating}/skip", ok, new { });
        yield return Both("POST api/Tasks/bulk/complete", "/api/tasks/bulk/complete", ok, new { ids = new[] { r.Plain } });
        yield return Both("POST api/Tasks/import", "/api/tasks/import", created, new { tasks = new[] { new { title = "imported" } } });

        yield return Manage("POST api/Groups", "/api/groups", created, new { name = "added", parentId = r.Project });
        yield return Manage("PUT api/Groups/{id:int}", $"/api/groups/{r.Sub}", ok, new { name = "Sub renamed", parentId = r.Project });
        yield return Manage("PUT api/Groups/{id:int}", $"/api/groups/{r.Project}", ok, new { name = "Project renamed" });
        yield return Manage("POST api/Milestones", "/api/milestones", created, new { name = "added", groupId = r.Sub });
        yield return Manage("PUT api/Milestones/{id:int}", $"/api/milestones/{r.EmptyMilestone}", ok,
            new { name = "renamed", status = "Planned", groupId = r.Sub });
        yield return Manage("POST api/Milestones/{id:int}/reach", $"/api/milestones/{r.EmptyMilestone}/reach", ok, new { });
        // It has a task of the owner's that nobody else may see, so only the owner can reach it.
        yield return Manage("POST api/Milestones/{id:int}/reach", $"/api/milestones/{r.Milestone}/reach", HttpStatusCode.Conflict, new { });
        yield return Manage("GET " + members + "/candidates", $"/api/groups/{r.Project}/members/candidates?search=th", ok);
        yield return Manage("PUT " + members, $"/api/groups/{r.Project}/members", ok, new { username = "third", coOwner = false });
        yield return Manage("DELETE " + members + "/{memberId}", $"/api/groups/{r.Project}/members/{thirdId}", gone);
        yield return Both("POST api/groups/{id:int}/owner", $"/api/groups/{r.Project}/owner", no, new { memberId = me });
        yield return Manage("DELETE " + task, $"/api/tasks/{r.Doomed}", gone);
        yield return Manage("DELETE api/Milestones/{id:int}", $"/api/milestones/{r.DoomedMilestone}", gone);
        yield return Manage("DELETE api/Groups/{id:int}", $"/api/groups/{r.EmptySub}", gone);
        yield return Both("DELETE api/Groups/{id:int}", $"/api/groups/{r.Project}", no);
        yield return Both("DELETE " + members + "/{memberId}", $"/api/groups/{r.Project}/members/{me}", gone);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A_shared_project_allows_each_role_its_part_and_names_nothing_private(bool coOwner)
    {
        await using var factory = await StartAsync(AccountsOn);
        await CreateUserAsync(factory, UserA);
        var bId = await CreateUserAsync(factory, UserB);
        var thirdId = await CreateUserAsync(factory, "c@endpoints.test");
        var a = await SignedInAsync(factory, UserA);
        var b = await SignedInAsync(factory, UserB);
        var c = await SignedInAsync(factory, "c@endpoints.test");
        foreach (var (http, username) in new[] { (a, "anna"), (b, "bert"), (c, "third") })
            Assert.True((await http.PutAsJsonAsync("/api/account/username", new { username })).IsSuccessStatusCode);

        async Task<HttpResponseMessage> Ok(Task<HttpResponseMessage> sending)
        {
            var response = await sending;
            Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
            return response;
        }

        // The owner's alone, all named "a-secret-…".
        var folder = await CreateAsync(a, "/api/groups", new { name = "a-secret-folder" });
        var privateGroup = await CreateAsync(a, "/api/groups", new { name = "a-secret-group" });
        var parent = await CreateAsync(a, "/api/tasks", new { title = "a-secret-parent", groupIds = new[] { privateGroup } });
        var privateTask = await CreateAsync(a, "/api/tasks",
            new { title = "a-secret-task", tags = new[] { "a-secret-tag" }, groupIds = new[] { privateGroup } });
        await CreateAsync(a, $"/api/tasks/{privateTask}/notes", new { body = "a-secret-note" });
        var privateMilestone = await CreateAsync(a, "/api/milestones", new { name = "a-secret-milestone", groupId = privateGroup });
        var reached = await CreateAsync(a, "/api/milestones", new { name = "a-secret-reached", groupId = privateGroup });

        // The project, inside a folder of the owner's.
        var project = await CreateAsync(a, "/api/groups", new { name = "Project", parentId = folder });
        var sub = await CreateAsync(a, "/api/groups", new { name = "Sub", parentId = project });
        var emptySub = await CreateAsync(a, "/api/groups", new { name = "Empty", parentId = project });
        Task<int> InProject(string title) => CreateAsync(a, "/api/tasks", new { title, groupIds = new[] { project } });
        Task<int> Milestone(string name) => CreateAsync(a, "/api/milestones", new { name, groupId = sub });
        var milestone = await Milestone("shared milestone");

        var rows = new Rows
        {
            Project = project,
            Sub = sub,
            EmptySub = emptySub,
            // Points at the owner's things in every way a task can.
            Refs = await CreateAsync(a, "/api/tasks", new
            {
                title = "hidden refs",
                groupIds = new[] { project, privateGroup },
                parentId = parent,
                linkedTaskId = privateTask,
                milestoneId = privateMilestone,
                blockedBy = new[] { privateTask },
                dueDate = "2026-12-21T10:00:00",
            }),
            Plain = await InProject("plain"),
            Moved = await CreateAsync(a, "/api/tasks", new { title = "moved", groupIds = new[] { project }, milestoneId = reached }),
            Stateful = await InProject("stateful"),
            Repeating = await CreateAsync(a, "/api/tasks", new
            {
                title = "repeating", groupIds = new[] { project }, dueDate = "2026-12-20T10:00:00",
                recurrence = "FREQ=DAILY",
            }),
            Doomed = await InProject("doomed"),
            Milestone = milestone,
            PlainMilestone = await Milestone("plain milestone"),
            EmptyMilestone = await Milestone("empty milestone"),
            DoomedMilestone = await Milestone("doomed milestone"),
        };
        // A private task finishes the shared milestone, and another waits on a shared one.
        var finish = await CreateAsync(a, "/api/tasks", new { title = "a-secret-finish", milestoneId = milestone });
        await Ok(a.PutAsJsonAsync($"/api/milestones/{milestone}",
            new { name = "shared milestone", groupId = sub, status = "Planned", finishTaskId = finish }));
        await Ok(a.PutAsJsonAsync($"/api/tasks/{privateTask}/blocked-by", new { blockedBy = new[] { rows.Doomed } }));
        // Leaves a Log note on a shared task that names one of the owner's private milestones.
        await Ok(a.PostAsJsonAsync($"/api/milestones/{reached}/reach", new { moveOpenTasksTo = privateMilestone }));
        using (var notes = JsonDocument.Parse(await TextAsync(a, $"/api/tasks/{rows.Moved}/notes")))
        {
            var log = Assert.Single(notes.RootElement.GetProperty("items").EnumerateArray());
            Assert.Contains("a-secret-reached", log.GetProperty("body").GetString());
            rows = rows with { Note = log.GetProperty("id").GetInt32() };
        }
        await SharedSetup.ShareAsync(factory, project, bId, coOwner);

        var problems = new List<string>();
        foreach (var (call, member, asCoOwner) in SharedCalls(rows, thirdId, bId))
        {
            // The third person has to be there to be removed, also when B may not add anyone.
            if (call.Route.StartsWith("DELETE") && call.Path.EndsWith(thirdId) && !coOwner)
                await SharedSetup.ShareAsync(factory, project, thirdId);

            var (status, body) = await SendAsync(b, call);
            var what = $"{call.Route[..call.Route.IndexOf(' ')]} {call.Path} {JsonSerializer.Serialize(call.Body)}";
            var expected = coOwner ? asCoOwner : member;
            if (status != expected)
                problems.Add($"{what}\n    expected {(int)expected}: {(int)status} {body}");
            foreach (Match secret in Regex.Matches(body, "a-secret-[a-z]+"))
                problems.Add($"{what}\n    shows {secret.Value}: {(int)status} {body}");
        }

        Assert.True(problems.Count == 0, string.Join("\n", problems));

        // Nothing B did took away what B could not see.
        using var refs = JsonDocument.Parse(await TextAsync(a, $"/api/tasks/{rows.Refs}"));
        var after = refs.RootElement;
        Assert.Equal(parent, after.GetProperty("parentId").GetInt32());
        Assert.Equal(privateTask, after.GetProperty("linkedTaskId").GetInt32());
        Assert.Equal(privateMilestone, after.GetProperty("milestoneId").GetInt32());
        Assert.Equal([privateTask], HiddenRefs.Ints(after, "blockedBy"));
        Assert.Contains(privateGroup, HiddenRefs.Ints(after, "groupIds"));
        using var root = JsonDocument.Parse(await TextAsync(a, $"/api/groups/{project}"));
        Assert.Equal(folder, root.RootElement.GetProperty("parentId").GetInt32());
    }

    private static async Task<(HardenedApiFactory Factory, HttpClient A, HttpClient B)> StartTwoAsync()
    {
        var factory = await StartAsync(AccountsOn);
        await CreateUserAsync(factory, UserA);
        await CreateUserAsync(factory, UserB);
        return (factory, await SignedInAsync(factory, UserA), await SignedInAsync(factory, UserB));
    }

    private static async Task<string> TextAsync(HttpClient http, string path)
    {
        var response = await http.GetAsync(path);
        var text = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == HttpStatusCode.OK, $"{path}: {text}");
        return text;
    }

    private static async Task<List<string>> TitlesAsync(HttpClient http, string query)
    {
        using var document = JsonDocument.Parse(await TextAsync(http, "/api/tasks" + query));
        return document.RootElement.GetProperty("items").EnumerateArray().Select(t => t.GetProperty("title").GetString()!).ToList();
    }

    [Fact]
    public async Task Import_creates_its_own_group_of_the_same_name()
    {
        var (factory, a, b) = await StartTwoAsync();
        await using var _ = factory;
        var group = await CreateAsync(a, "/api/groups", new { name = "Home" });
        var theirs = await TextAsync(a, "/api/groups");

        var import = await b.PostAsJsonAsync("/api/tasks/import",
            new { createMissing = true, tasks = new[] { new { title = "paint", groups = new[] { "Home" } } } });

        Assert.Equal(HttpStatusCode.Created, import.StatusCode);
        using var mine = JsonDocument.Parse(await TextAsync(b, "/api/groups"));
        var made = Assert.Single(mine.RootElement.EnumerateArray());
        Assert.Equal("Home", made.GetProperty("name").GetString());
        Assert.NotEqual(group, made.GetProperty("id").GetInt32());
        Assert.Equal(theirs, await TextAsync(a, "/api/groups"));
    }

    [Fact]
    public async Task Tag_counts_are_per_account()
    {
        var (factory, a, b) = await StartTwoAsync();
        await using var _ = factory;
        await CreateAsync(a, "/api/tasks", new { title = "a1", tags = new[] { "home", "theirs" } });
        await CreateAsync(b, "/api/tasks", new { title = "b1", tags = new[] { "home" } });

        using var tags = JsonDocument.Parse(await TextAsync(b, "/api/tags"));

        var only = Assert.Single(tags.RootElement.EnumerateArray());
        Assert.Equal("home", only.GetProperty("tag").GetString());
        Assert.Equal(1, only.GetProperty("count").GetInt32());
    }

    [Fact]
    public async Task The_reminder_filter_is_per_account()
    {
        var (factory, a, b) = await StartTwoAsync();
        await using var _ = factory;
        foreach (var (http, title) in new[] { (a, "theirs"), (b, "mine") })
            await CreateAsync(http, "/api/tasks",
                new { title, dueDate = "2026-12-20T10:00:00", reminders = new[] { new { minutesBefore = 0, of = "Due" } } });

        var titles = await TitlesAsync(b, "?remindFrom=2026-12-20T00:00:00&remindTo=2026-12-21T00:00:00");

        Assert.Equal(["mine"], titles);
    }

    [Fact]
    public async Task Rank_order_is_per_account()
    {
        var (factory, a, b) = await StartTwoAsync();
        await using var _ = factory;
        await CreateAsync(a, "/api/tasks", new { title = "a1" });
        await CreateAsync(a, "/api/tasks", new { title = "a2" });
        var theirs = await TextAsync(a, "/api/tasks?sort=Rank");
        await CreateAsync(b, "/api/tasks", new { title = "b1" });
        var second = await CreateAsync(b, "/api/tasks", new { title = "b2" });

        var move = await b.PostAsJsonAsync($"/api/tasks/{second}/move", new { position = "First" });

        Assert.Equal(HttpStatusCode.OK, move.StatusCode);
        Assert.Equal(["b2", "b1"], await TitlesAsync(b, "?sort=Rank"));
        Assert.Equal(theirs, await TextAsync(a, "/api/tasks?sort=Rank"));
    }

    [Fact]
    public async Task A_copy_cannot_start_from_another_accounts_task()
    {
        var (factory, a, b) = await StartTwoAsync();
        await using var _ = factory;
        var task = await CreateAsync(a, "/api/tasks", new { title = "theirs" });

        var copy = await b.PostAsync($"/api/tasks/{task}/copy", null);

        Assert.Equal(HttpStatusCode.NotFound, copy.StatusCode);
        Assert.Empty(await TitlesAsync(b, ""));
    }

    [Fact]
    public async Task The_same_idempotency_key_makes_each_account_its_own_task()
    {
        var (factory, a, b) = await StartTwoAsync();
        await using var _ = factory;
        var key = Guid.NewGuid().ToString();

        async Task<HttpResponseMessage> CreateWithKey(HttpClient http, string title)
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, "/api/tasks") { Content = JsonContent.Create(new { title }) };
            request.Headers.Add("Idempotency-Key", key);
            return await http.SendAsync(request);
        }

        Assert.Equal(HttpStatusCode.Created, (await CreateWithKey(a, "theirs")).StatusCode);
        Assert.Equal(HttpStatusCode.Created, (await CreateWithKey(b, "mine")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await CreateWithKey(b, "mine")).StatusCode);
        Assert.Equal(["mine"], await TitlesAsync(b, ""));
    }

    [Fact]
    public async Task Two_accounts_use_the_same_group_and_milestone_names()
    {
        var (factory, a, b) = await StartTwoAsync();
        await using var _ = factory;

        foreach (var http in new[] { a, b })
        {
            var group = await CreateAsync(http, "/api/groups", new { name = "Home" });
            await CreateAsync(http, "/api/milestones", new { name = "Move", groupId = group });
            await CreateAsync(http, "/api/milestones", new { name = "Move" });
        }
    }
}
