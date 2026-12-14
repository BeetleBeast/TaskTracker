using System.Net;
using System.Net.Http.Json;
using TaskTracker.Api.Hardening;
using static TaskTracker.Tests.OwnerSeamTests;
using static TaskTracker.Tests.SharedSetup;

namespace TaskTracker.Tests;

/// <summary>"Something changed", sent to the open apps of whoever can see what changed.</summary>
public class LiveUpdateTests
{
    private const string Client = "X-TaskTracker-Client";
    private static readonly TimeSpan Soon = TimeSpan.FromSeconds(10);
    // Long enough for a message that was going to come.
    private static readonly TimeSpan Quiet = TimeSpan.FromSeconds(1.5);

    /// <summary>One open app: the stream of an account, read line by line.</summary>
    private sealed class Listening : IDisposable
    {
        private readonly HttpResponseMessage response;
        private readonly StreamReader reader;
        private Task<string?>? pending;

        private Listening(HttpResponseMessage response, StreamReader reader) => (this.response, this.reader) = (response, reader);

        /// <summary>Every line so far.</summary>
        public List<string> Lines { get; } = [];

        public bool Ended { get; private set; }

        public static async Task<Listening> OpenAsync(HttpClient http, string? client = null)
        {
            var request = new HttpRequestMessage(HttpMethod.Get, "/api/events");
            if (client is not null) request.Headers.Add(Client, client);
            var response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Equal("text/event-stream", response.Content.Headers.ContentType?.MediaType);
            var listening = new Listening(response, new StreamReader(await response.Content.ReadAsStreamAsync()));
            // The server has taken its first look once it says it is listening.
            Assert.StartsWith(":", await listening.LineAsync(Soon));
            return listening;
        }

        private async Task<string?> LineAsync(TimeSpan within)
        {
            pending ??= reader.ReadLineAsync();
            if (await Task.WhenAny(pending, Task.Delay(within)) != pending) return null;
            var line = await pending;
            pending = null;
            if (line is null) Ended = true;
            else Lines.Add(line);
            return line;
        }

        public async Task<bool> HearsAsync(TimeSpan? within = null)
        {
            var end = DateTime.UtcNow + (within ?? Soon);
            while (!Ended && DateTime.UtcNow < end)
                if (await LineAsync(end - DateTime.UtcNow) is { } line && line.StartsWith("data:"))
                    return true;
            return false;
        }

        public void Dispose()
        {
            reader.Dispose();
            response.Dispose();
        }
    }

    private static async Task Ok(Task<HttpResponseMessage> request)
    {
        var response = await request;
        Assert.True(response.IsSuccessStatusCode,
            $"{response.RequestMessage!.Method} {response.RequestMessage.RequestUri}: {(int)response.StatusCode} {await response.Content.ReadAsStringAsync()}");
    }

    private static Task RenameAsync(HttpClient http, int task, string title) =>
        Ok(http.PatchAsJsonAsync($"/api/tasks/{task}", new { title }));

    [Fact]
    public async Task The_others_in_a_project_hear_of_a_change_in_it_and_nothing_more()
    {
        await using var s = await StartAsync();
        using var b = await Listening.OpenAsync(s.B);

        await RenameAsync(s.A, s.InProject, "renamed");

        Assert.True(await b.HearsAsync());
        Assert.All(b.Lines, line => Assert.True(line is "" or "data: changed" || line.StartsWith(':'), line));
    }

    [Fact]
    public async Task A_note_on_a_shared_task_is_heard()
    {
        await using var s = await StartAsync();
        using var b = await Listening.OpenAsync(s.B);

        await Ok(s.A.PostAsJsonAsync($"/api/tasks/{s.InSub}/notes", new { body = "bring a tent" }));

        Assert.True(await b.HearsAsync());
    }

    [Fact]
    public async Task The_admin_hears_of_a_request_and_others_do_not()
    {
        await using var factory = await OwnerSeamTests.StartAsync(SignUpTests.Open());
        await CreateUserAsync(factory, SignUpTests.Admin);
        await CreateUserAsync(factory, "other@signup.test");
        using var admin = await Listening.OpenAsync(await SignedInAsync(factory, SignUpTests.Admin));
        using var other = await Listening.OpenAsync(await SignedInAsync(factory, "other@signup.test"));

        await Ok(SignUpTests.AskAsync(factory));

        Assert.True(await admin.HearsAsync());
        Assert.False(await other.HearsAsync(Quiet));
    }

    [Fact]
    public async Task The_admin_hears_when_a_request_is_handled_elsewhere()
    {
        await using var factory = await OwnerSeamTests.StartAsync(SignUpTests.Open());
        await CreateUserAsync(factory, SignUpTests.Admin);
        await Ok(SignUpTests.AskAsync(factory));
        var here = await SignedInAsync(factory, SignUpTests.Admin);
        var there = await SignedInAsync(factory, SignUpTests.Admin);
        var id = System.Text.Json.JsonDocument.Parse(await here.GetStringAsync("/api/account/requests")).RootElement[0].GetProperty("id").GetString();
        using var listening = await Listening.OpenAsync(there);

        await Ok(here.DeleteAsync($"/api/account/requests/{id}"));

        Assert.True(await listening.HearsAsync());
    }

    [Fact]
    public async Task Nobody_hears_of_what_they_cannot_see()
    {
        await using var s = await StartAsync();
        var bGroup = await CreateAsync(s.B, "/api/groups", new { name = "B's own" });
        using var b = await Listening.OpenAsync(s.B);

        await RenameAsync(s.A, s.PrivateTask, "still private");
        await CreateAsync(s.A, "/api/tasks", new { title = "another private one", groupIds = new[] { s.PrivateGroup } });
        Assert.False(await b.HearsAsync(Quiet));

        // What B files a shared task in is B's alone.
        await Ok(s.B.PutAsJsonAsync($"/api/tasks/{s.InProject}/groups", new { groupIds = new[] { s.Project, bGroup } }));
        Assert.True(await b.HearsAsync());
    }

    // The task editor patches; the menus replace the groups.
    [Theory]
    [InlineData("PATCH", "")]
    [InlineData("PUT", "/groups")]
    public async Task Filing_into_a_private_group_is_not_heard_by_the_owner_and_leaves_the_task_as_it_was(string method, string path)
    {
        await using var s = await StartAsync();
        var bGroup = await CreateAsync(s.B, "/api/groups", new { name = "B's own" });
        var before = (await JsonAsync(s.A, $"/api/tasks/{s.InProject}")).GetRawText();
        using var a = await Listening.OpenAsync(s.A);
        using var b = await Listening.OpenAsync(s.B);
        var request = new HttpRequestMessage(new HttpMethod(method), $"/api/tasks/{s.InProject}{path}")
        {
            Content = JsonContent.Create(new { groupIds = new[] { s.Project, bGroup } },
                new System.Net.Http.Headers.MediaTypeHeaderValue(method == "PATCH" ? "application/merge-patch+json" : "application/json")),
        };

        await Ok(s.B.SendAsync(request));

        Assert.True(await b.HearsAsync()); // the filer's own view did change
        Assert.False(await a.HearsAsync(Quiet));
        Assert.Equal(before, (await JsonAsync(s.A, $"/api/tasks/{s.InProject}")).GetRawText());
        Assert.Equal([s.Project, bGroup], (await GroupIdsAsync(s.B, s.InProject)).Order());
    }

    [Fact]
    public async Task Somebody_taken_out_of_a_project_hears_it()
    {
        await using var s = await StartAsync();
        using var b = await Listening.OpenAsync(s.B);

        await Ok(s.A.DeleteAsync($"/api/groups/{s.Project}/members/{s.BId}"));

        Assert.True(await b.HearsAsync());
    }

    [Fact]
    public async Task A_new_username_is_heard_by_those_who_see_it()
    {
        await using var s = await StartAsync();
        using var b = await Listening.OpenAsync(s.B);

        await Ok(s.A.PutAsJsonAsync("/api/account/username", new { username = "anna" }));

        Assert.True(await b.HearsAsync());
    }

    [Fact]
    public async Task A_window_is_not_told_of_its_own_change_but_your_other_ones_are()
    {
        await using var s = await StartAsync();
        using var here = await Listening.OpenAsync(s.A, "this-window");
        using var there = await Listening.OpenAsync(s.A, "the-phone");

        var request = new HttpRequestMessage(HttpMethod.Patch, $"/api/tasks/{s.PrivateTask}")
        {
            Content = JsonContent.Create(new { title = "changed here" }, new System.Net.Http.Headers.MediaTypeHeaderValue("application/merge-patch+json")),
        };
        request.Headers.Add(Client, "this-window");
        await Ok(s.A.SendAsync(request));

        Assert.True(await there.HearsAsync());
        Assert.False(await here.HearsAsync(Quiet));
    }

    [Fact]
    public async Task A_disabled_account_is_told_nothing_more_and_its_stream_ends()
    {
        await using var s = await StartAsync();
        using var b = await Listening.OpenAsync(s.B);

        Assert.Equal(0, await AccountTool.RunAsync(["disable-user", EmailB], TextReader.Null, new StringWriter(), s.Factory.Services));
        await RenameAsync(s.A, s.InProject, "after");

        Assert.False(await b.HearsAsync());
        Assert.True(b.Ended);
    }

    [Fact]
    public async Task Listening_needs_a_sign_in()
    {
        await using var s = await StartAsync();
        var anonymous = s.Factory.CreateClient(new() { BaseAddress = new Uri("https://localhost") });

        var response = await anonymous.GetAsync("/api/events", HttpCompletionOption.ResponseHeadersRead);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task With_accounts_off_every_window_hears()
    {
        await using var factory = await OwnerSeamTests.StartAsync([]);
        var http = factory.CreateClient(new() { BaseAddress = new Uri("https://localhost") });
        using var open = await Listening.OpenAsync(http);

        await CreateAsync(http, "/api/tasks", new { title = "new" });

        Assert.True(await open.HearsAsync());
    }
}
