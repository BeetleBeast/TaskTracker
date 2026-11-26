using System.Net;
using System.Text.Json;

namespace TaskTracker.Tests;

public class AuthOffTests : IClassFixture<AuthOffTests.Factory>
{
    public sealed class Factory() : HardenedApiFactory();

    private readonly Factory _api;

    public AuthOffTests(Factory api) => _api = api;

    [Fact]
    public async Task Without_a_configured_key_the_api_stays_open_and_warns_at_startup()
    {
        var response = await _api.CreateClient().GetAsync("/api/tasks");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains(_api.Logs, l => l.StartsWith("Warning:") && l.Contains("No API key is configured"));
    }

    [Fact]
    public async Task Without_a_configured_key_the_openapi_document_has_no_security_scheme()
    {
        var json = await _api.CreateClient().GetStringAsync("/openapi/v1.json");

        Assert.DoesNotContain("securitySchemes", json);
    }
}

public class AuthOnTests : IClassFixture<AuthOnTests.Factory>
{
    private const string Key = "test-key-1";
    private const string OtherKey = "test-key-2";

    public sealed class Factory() : HardenedApiFactory(new()
    {
        ["Auth:ApiKeys:0"] = Key,
        ["Auth:ApiKeys:1"] = OtherKey,
    });

    private readonly Factory _api;

    public AuthOnTests(Factory api) => _api = api;

    private static HttpRequestMessage Get(string path, string? key)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, path);
        if (key is not null) request.Headers.Add("X-Api-Key", key);
        return request;
    }

    [Fact]
    public async Task A_request_without_a_key_is_401_problem_details()
    {
        var response = await _api.CreateClient().SendAsync(Get("/api/tasks", null));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.Contains("ApiKey", response.Headers.WwwAuthenticate.ToString());
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(401, body.RootElement.GetProperty("status").GetInt32());
    }

    [Theory]
    [InlineData("wrong")]
    [InlineData("")]
    [InlineData("test-key-")]
    [InlineData("test-key-1 ")]
    public async Task A_wrong_key_is_401(string key)
    {
        var response = await _api.CreateClient().SendAsync(Get("/api/groups", key));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [InlineData(Key)]
    [InlineData(OtherKey)]
    public async Task Any_configured_key_is_accepted(string key)
    {
        var response = await _api.CreateClient().SendAsync(Get("/api/tasks", key));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task The_key_is_also_required_for_writes()
    {
        var response = await _api.CreateClient().PostAsync("/api/tasks/1/complete", null);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task The_openapi_document_stays_reachable_and_describes_the_api_key_scheme()
    {
        var response = await _api.CreateClient().SendAsync(Get("/openapi/v1.json", null));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var scheme = doc.RootElement.GetProperty("components").GetProperty("securitySchemes").GetProperty("ApiKey");
        Assert.Equal("apiKey", scheme.GetProperty("type").GetString());
        Assert.Equal("header", scheme.GetProperty("in").GetString());
        Assert.Equal("X-Api-Key", scheme.GetProperty("name").GetString());
        Assert.Equal(JsonValueKind.Array, doc.RootElement.GetProperty("security").ValueKind);
    }

    [Fact]
    public void Startup_says_authentication_is_on_without_logging_the_keys()
    {
        _ = _api.CreateClient();

        Assert.Contains(_api.Logs, l => l.Contains("API-key authentication is on (2 key(s))"));
        Assert.DoesNotContain(_api.Logs, l => l.Contains(Key));
    }
}

public class AuthEnvironmentVariableStyleTests
{
    [Fact]
    public async Task Keys_can_be_given_as_one_comma_separated_value()
    {
        // Auth__ApiKeys=a,b in the environment becomes the single value "Auth:ApiKeys" = "a,b".
        var api = new HardenedApiFactory(new() { ["Auth:ApiKeys"] = "first-key, second-key" });
        await api.InitializeAsync();
        try
        {
            foreach (var key in new[] { "first-key", "second-key" })
            {
                var request = new HttpRequestMessage(HttpMethod.Get, "/api/tasks");
                request.Headers.Add("X-Api-Key", key);
                Assert.Equal(HttpStatusCode.OK, (await api.CreateClient().SendAsync(request)).StatusCode);
            }

            Assert.Equal(HttpStatusCode.Unauthorized, (await api.CreateClient().GetAsync("/api/tasks")).StatusCode);
        }
        finally
        {
            await api.DisposeAsync();
        }
    }
}
