using System.Net;

namespace TaskTracker.Tests;

/// <summary>The web app (single-page app shell and its files) is served from the API's web root.</summary>
public class WebAppHostingTests
    : IClassFixture<WebAppHostingTests.Open>, IClassFixture<WebAppHostingTests.Keyed>, IClassFixture<WebAppHostingTests.Accounts>
{
    private const string Shell = "<!doctype html><title>TaskTracker</title><div id=\"app\"></div>";

    private readonly HttpClient _open;
    private readonly HttpClient _keyed;
    private readonly HttpClient _accounts;

    public WebAppHostingTests(Open open, Keyed keyed, Accounts accounts)
    {
        _open = open.CreateClient();
        _keyed = keyed.CreateClient();
        _accounts = accounts.CreateClient();
    }

    [Fact]
    public async Task The_root_returns_the_shell()
    {
        var response = await _open.GetAsync("/");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/html", response.Content.Headers.ContentType?.MediaType);
        Assert.Contains("id=\"app\"", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task A_deep_link_returns_the_shell()
    {
        var response = await _open.GetAsync("/tasks/42");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/html", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal(Shell, await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task A_deep_link_returns_the_shell_with_an_api_key_or_accounts_on()
    {
        foreach (var http in new[] { _keyed, _accounts })
        {
            var response = await http.GetAsync("/tasks/42");

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Equal("text/html", response.Content.Headers.ContentType?.MediaType);
            Assert.Equal(Shell, await response.Content.ReadAsStringAsync());
        }
    }

    [Fact]
    public async Task A_head_request_for_a_deep_link_is_200_html()
    {
        foreach (var http in new[] { _open, _keyed, _accounts })
        {
            var response = await http.SendAsync(new HttpRequestMessage(HttpMethod.Head, "/tasks/42"));

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.Equal("text/html", response.Content.Headers.ContentType?.MediaType);
        }
    }

    [Fact]
    public async Task With_auth_on_an_unknown_api_path_stays_401_not_the_shell()
    {
        foreach (var http in new[] { _keyed, _accounts })
        {
            var response = await http.GetAsync("/api/nope");

            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
            Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        }
    }

    [Theory]
    [InlineData("/")]
    [InlineData("/index.html")]
    [InlineData("/tasks/42")]
    public async Task The_shell_is_never_cached(string path)
    {
        var response = await _open.GetAsync(path);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("no-cache", response.Headers.CacheControl?.ToString());
    }

    [Fact]
    public async Task A_missing_file_is_404_not_the_shell()
    {
        var response = await _open.GetAsync("/assets/missing.js");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task An_existing_file_is_served()
    {
        var response = await _open.GetAsync("/assets/app.js");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Theory]
    [InlineData("/api/nope")]
    [InlineData("/openapi/nope")]
    public async Task Unknown_api_paths_keep_the_problem_404(string path)
    {
        var response = await _open.GetAsync(path);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task The_shell_and_files_need_no_key()
    {
        Assert.Equal(HttpStatusCode.OK, (await _keyed.GetAsync("/")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await _keyed.GetAsync("/assets/app.js")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await _keyed.GetAsync("/api/tasks")).StatusCode);
    }

    [Fact]
    public async Task Without_a_web_root_the_root_is_404()
    {
        var emptyWebRoot = Path.Combine(Path.GetTempPath(), $"tt_webroot_{Guid.NewGuid():N}");
        Directory.CreateDirectory(emptyWebRoot);
        var factory = new HardenedApiFactory(webRoot: emptyWebRoot);
        await factory.InitializeAsync();
        try
        {
            var response = await factory.CreateClient().GetAsync("/");

            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }
        finally
        {
            await factory.DisposeAsync();
            Directory.Delete(emptyWebRoot, recursive: true);
        }
    }

    public sealed class Open() : HardenedApiFactory(webRoot: TestWebRoot.Create());

    public sealed class Keyed() : HardenedApiFactory(
        new Dictionary<string, string?> { ["Auth:ApiKeys:0"] = "k" }, webRoot: TestWebRoot.Create());

    public sealed class Accounts() : HardenedApiFactory(
        new Dictionary<string, string?> { ["Auth:Accounts:Enabled"] = "true" }, webRoot: TestWebRoot.Create());
}

/// <summary>A throwaway web root holding a shell and one asset.</summary>
public static class TestWebRoot
{
    public static string Create()
    {
        var root = Path.Combine(Path.GetTempPath(), $"tt_webroot_{Guid.NewGuid():N}");
        Directory.CreateDirectory(Path.Combine(root, "assets"));
        File.WriteAllText(Path.Combine(root, "index.html"), "<!doctype html><title>TaskTracker</title><div id=\"app\"></div>");
        File.WriteAllText(Path.Combine(root, "assets", "app.js"), "console.log('hi');");
        return root;
    }
}
