using System.Net;
using System.Text.Json;

namespace TaskTracker.Tests;

public class RateLimitOffTests : IClassFixture<RateLimitOffTests.Factory>
{
    public sealed class Factory() : HardenedApiFactory();

    private readonly Factory _api;

    public RateLimitOffTests(Factory api) => _api = api;

    [Fact]
    public async Task Rate_limiting_is_off_by_default()
    {
        var http = _api.CreateClient();

        for (var i = 0; i < 40; i++)
            Assert.Equal(HttpStatusCode.OK, (await http.GetAsync("/api/groups")).StatusCode);
    }
}

public class FixedWindowRateLimitTests : IClassFixture<FixedWindowRateLimitTests.Factory>
{
    public sealed class Factory() : HardenedApiFactory(new()
    {
        ["RateLimiting:Enabled"] = "true",
        ["RateLimiting:PermitLimit"] = "3",
        ["RateLimiting:WindowSeconds"] = "3600",
    });

    private readonly Factory _api;

    public FixedWindowRateLimitTests(Factory api) => _api = api;

    [Fact]
    public async Task Requests_over_the_limit_get_429_problem_details_with_retry_after()
    {
        var http = _api.CreateClient();

        for (var i = 0; i < 3; i++)
            Assert.Equal(HttpStatusCode.OK, (await http.GetAsync("/api/groups")).StatusCode);

        var response = await http.GetAsync("/api/groups");

        Assert.Equal(HttpStatusCode.TooManyRequests, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(429, body.RootElement.GetProperty("status").GetInt32());
        Assert.True(response.Headers.RetryAfter?.Delta > TimeSpan.Zero);
    }
}

public class SlidingWindowRateLimitTests : IClassFixture<SlidingWindowRateLimitTests.Factory>
{
    public sealed class Factory() : HardenedApiFactory(new()
    {
        ["RateLimiting:Enabled"] = "true",
        ["RateLimiting:Mode"] = "Sliding",
        ["RateLimiting:PermitLimit"] = "2",
        ["RateLimiting:WindowSeconds"] = "3600",
        ["RateLimiting:SegmentsPerWindow"] = "4",
    });

    private readonly Factory _api;

    public SlidingWindowRateLimitTests(Factory api) => _api = api;

    [Fact]
    public async Task The_sliding_window_limits_too()
    {
        var http = _api.CreateClient();

        Assert.Equal(HttpStatusCode.OK, (await http.GetAsync("/api/groups")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await http.GetAsync("/api/groups")).StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, (await http.GetAsync("/api/groups")).StatusCode);
    }
}

public class RateLimitBeforeAuthTests : IClassFixture<RateLimitBeforeAuthTests.Factory>
{
    public sealed class Factory() : HardenedApiFactory(new()
    {
        ["Auth:ApiKeys"] = "the-real-key",
        ["RateLimiting:Enabled"] = "true",
        ["RateLimiting:PermitLimit"] = "2",
        ["RateLimiting:WindowSeconds"] = "3600",
    });

    private readonly Factory _api;

    public RateLimitBeforeAuthTests(Factory api) => _api = api;

    [Fact]
    public async Task Guessing_keys_is_throttled()
    {
        var http = _api.CreateClient();

        async Task<HttpStatusCode> Guess(string key)
        {
            var request = new HttpRequestMessage(HttpMethod.Get, "/api/groups");
            request.Headers.Add("X-Api-Key", key);
            return (await http.SendAsync(request)).StatusCode;
        }

        Assert.Equal(HttpStatusCode.Unauthorized, await Guess("guess-1"));
        Assert.Equal(HttpStatusCode.Unauthorized, await Guess("guess-2"));
        Assert.Equal(HttpStatusCode.TooManyRequests, await Guess("the-real-key"));
    }
}
