using System.Net;

namespace TaskTracker.Tests;

public class CorsDefaultTests : IClassFixture<CorsDefaultTests.Factory>
{
    public sealed class Factory() : HardenedApiFactory();

    private readonly Factory _api;

    public CorsDefaultTests(Factory api) => _api = api;

    [Fact]
    public async Task By_default_no_origin_is_allowed()
    {
        var request = new HttpRequestMessage(HttpMethod.Get, "/api/tasks");
        request.Headers.Add("Origin", "https://app.example.com");

        var response = await _api.CreateClient().SendAsync(request);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.False(response.Headers.Contains("Access-Control-Allow-Origin"));
    }
}

public class CorsAllowListTests : IClassFixture<CorsAllowListTests.Factory>
{
    public sealed class Factory() : HardenedApiFactory(new()
    {
        ["Cors:AllowedOrigins:0"] = "https://app.example.com",
        ["Cors:AllowedOrigins:1"] = "https://admin.example.com",
        ["Auth:ApiKeys"] = "cors-test-key",
    });

    private readonly Factory _api;

    public CorsAllowListTests(Factory api) => _api = api;

    private static HttpRequestMessage Get(string origin)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, "/api/tasks");
        request.Headers.Add("Origin", origin);
        request.Headers.Add("X-Api-Key", "cors-test-key");
        return request;
    }

    [Theory]
    [InlineData("https://app.example.com")]
    [InlineData("https://admin.example.com")]
    public async Task A_listed_origin_is_allowed(string origin)
    {
        var response = await _api.CreateClient().SendAsync(Get(origin));

        Assert.Equal(origin, Assert.Single(response.Headers.GetValues("Access-Control-Allow-Origin")));
    }

    [Theory]
    [InlineData("https://evil.example.com")]
    [InlineData("http://app.example.com")]
    [InlineData("https://app.example.com.evil.test")]
    public async Task An_unlisted_origin_gets_no_cors_headers(string origin)
    {
        var response = await _api.CreateClient().SendAsync(Get(origin));

        Assert.False(response.Headers.Contains("Access-Control-Allow-Origin"));
    }

    [Fact]
    public async Task A_preflight_is_answered_without_an_api_key()
    {
        var request = new HttpRequestMessage(HttpMethod.Options, "/api/tasks");
        request.Headers.Add("Origin", "https://app.example.com");
        request.Headers.Add("Access-Control-Request-Method", "POST");
        request.Headers.Add("Access-Control-Request-Headers", "x-api-key,content-type");

        var response = await _api.CreateClient().SendAsync(request);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal("https://app.example.com", Assert.Single(response.Headers.GetValues("Access-Control-Allow-Origin")));
        Assert.Contains("x-api-key", response.Headers.GetValues("Access-Control-Allow-Headers").Single(), StringComparison.OrdinalIgnoreCase);
    }
}

public class AllowedHostsTests
{
    private static async Task<HttpStatusCode> Status(HardenedApiFactory api, string host)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, "/api/tasks");
        request.Headers.Host = host;
        return (await api.CreateClient().SendAsync(request)).StatusCode;
    }

    private static async Task Run(HardenedApiFactory api, Func<Task> test)
    {
        await api.InitializeAsync();
        try { await test(); }
        finally { await api.DisposeAsync(); }
    }

    [Fact]
    public async Task Outside_development_only_localhost_is_allowed_until_configured()
    {
        var api = new HardenedApiFactory(environment: "Production");
        await Run(api, async () =>
        {
            Assert.Equal(HttpStatusCode.OK, await Status(api, "localhost"));
            Assert.Equal(HttpStatusCode.BadRequest, await Status(api, "api.example.com"));
        });
    }

    [Fact]
    public async Task AllowedHosts_can_be_set_from_configuration()
    {
        var api = new HardenedApiFactory(new() { ["AllowedHosts"] = "api.example.com" }, environment: "Production");
        await Run(api, async () =>
        {
            Assert.Equal(HttpStatusCode.OK, await Status(api, "api.example.com"));
            Assert.Equal(HttpStatusCode.BadRequest, await Status(api, "localhost"));
        });
    }

    [Fact]
    public async Task Development_allows_any_host()
    {
        var api = new HardenedApiFactory(environment: "Development");
        await Run(api, async () => Assert.Equal(HttpStatusCode.OK, await Status(api, "anything.test")));
    }

    [Fact]
    public async Task A_wildcard_outside_development_is_logged_as_a_warning()
    {
        var api = new HardenedApiFactory(new() { ["AllowedHosts"] = "*" }, environment: "Production");
        await Run(api, () =>
        {
            _ = api.CreateClient();
            Assert.Contains(api.Logs, l => l.StartsWith("Warning:") && l.Contains("AllowedHosts"));
            return Task.CompletedTask;
        });
    }
}

/// <summary>The phone app runs at https://localhost (Capacitor's Android origin) and calls the API across origins.</summary>
public class CorsPhoneOriginTests : IClassFixture<CorsPhoneOriginTests.Factory>
{
    public sealed class Factory() : HardenedApiFactory(new() { ["Cors:AllowedOrigins:0"] = "https://localhost" });

    private readonly Factory _api;

    public CorsPhoneOriginTests(Factory api) => _api = api;

    [Fact]
    public async Task The_phone_origin_can_send_a_task_with_an_idempotency_key()
    {
        var preflight = new HttpRequestMessage(HttpMethod.Options, "/api/tasks");
        preflight.Headers.Add("Origin", "https://localhost");
        preflight.Headers.Add("Access-Control-Request-Method", "POST");
        preflight.Headers.Add("Access-Control-Request-Headers", "content-type,idempotency-key");

        var response = await _api.CreateClient().SendAsync(preflight);

        Assert.Equal("https://localhost", Assert.Single(response.Headers.GetValues("Access-Control-Allow-Origin")));
        var allowed = string.Join(",", response.Headers.GetValues("Access-Control-Allow-Headers")).ToLowerInvariant();
        Assert.Contains("idempotency-key", allowed);
        Assert.Contains("content-type", allowed);
    }
}
