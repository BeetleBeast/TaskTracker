using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using TaskTracker.Api.Model;

namespace TaskTracker.Tests;

public class AccountSignInTests
{
    private const string Email = "me@test.local";
    private const string Password = "a long enough password";
    private const string ApiKey = "account-tests-key";

    private static readonly Dictionary<string, string?> AccountsOn = new()
    {
        ["Auth:Accounts:Enabled"] = "true",
        ["Auth:LoginAttemptsPerMinute"] = "1000", // the test clients all share one address
    };

    private static async Task<HardenedApiFactory> StartAsync(Dictionary<string, string?>? settings)
    {
        var factory = new HardenedApiFactory(settings);
        await factory.InitializeAsync();
        return factory;
    }

    private static async Task EnsureUserAsync(HardenedApiFactory factory)
    {
        using var scope = factory.Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        if (await users.FindByEmailAsync(Email) is not null) return;
        var result = await users.CreateAsync(new AppUser { UserName = Email, Email = Email }, Password);
        Assert.True(result.Succeeded);
    }

    /// <summary>Over https, so the Secure cookie is sent back; cookies are kept between requests.</summary>
    private static HttpClient Client(HardenedApiFactory factory) =>
        factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });

    private static Task<HttpResponseMessage> LoginAsync(HttpClient http, string password, string email = Email) =>
        http.PostAsJsonAsync("/api/account/login?useCookies=true", new { email, password });

    private static StringContent Json(string body) => new(body, Encoding.UTF8, "application/json");

    [Fact]
    public async Task With_accounts_off_the_account_endpoints_do_not_exist_and_the_api_stays_open()
    {
        await using var factory = await StartAsync(null);
        var http = Client(factory);

        Assert.Equal(HttpStatusCode.NotFound, (await LoginAsync(http, Password)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await http.GetAsync("/api/tasks")).StatusCode);
    }

    [Fact]
    public async Task With_keys_on_and_accounts_off_the_account_paths_need_a_key_as_before()
    {
        await using var factory = await StartAsync(new() { ["Auth:ApiKeys:0"] = ApiKey });
        var http = Client(factory);

        var login = await LoginAsync(http, Password);
        Assert.Equal(HttpStatusCode.Unauthorized, login.StatusCode);
        Assert.Equal("application/problem+json", login.Content.Headers.ContentType?.MediaType);
        Assert.Equal(HttpStatusCode.Unauthorized, (await http.PostAsync("/api/account/logout", Json("{}"))).StatusCode);

        using var body = JsonDocument.Parse(await login.Content.ReadAsStringAsync());
        Assert.Equal("A valid API key is required in the X-Api-Key header.", body.RootElement.GetProperty("detail").GetString());
    }

    [Fact]
    public async Task With_accounts_on_the_401_detail_mentions_signing_in()
    {
        await using var factory = await StartAsync(AccountsOn);

        var response = await Client(factory).GetAsync("/api/tasks");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("Sign in, or send a valid API key in the X-Api-Key header.", body.RootElement.GetProperty("detail").GetString());
    }

    [Fact]
    public async Task With_accounts_on_and_no_users_everything_is_401()
    {
        await using var factory = await StartAsync(AccountsOn);

        var response = await Client(factory).GetAsync("/api/tasks");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.Null(response.Headers.Location);
        // One problem document: the cookie scheme's challenge sets only the status.
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(401, body.RootElement.GetProperty("status").GetInt32());

        Assert.Equal(HttpStatusCode.Unauthorized, (await Client(factory).GetAsync("/api/account/manage/info")).StatusCode);
        Assert.Contains(factory.Logs, l => l.StartsWith("Information:") && l.Contains("Sign-in accounts are on"));
        Assert.DoesNotContain(factory.Logs, l => l.Contains("No API key is configured"));
    }

    [Fact]
    public async Task A_wrong_password_is_401_with_no_cookie()
    {
        await using var factory = await StartAsync(AccountsOn);
        await EnsureUserAsync(factory);

        var response = await LoginAsync(Client(factory), "not the password at all");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.False(response.Headers.Contains("Set-Cookie"));
    }

    [Fact]
    public async Task The_right_password_signs_in_with_a_strict_secure_httponly_cookie_for_30_days()
    {
        await using var factory = await StartAsync(AccountsOn);
        await EnsureUserAsync(factory);
        var http = Client(factory);

        var response = await LoginAsync(http, Password);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var cookie = Assert.Single(response.Headers.GetValues("Set-Cookie"), c => c.StartsWith("tt_session="));
        var parts = cookie.Split(';', StringSplitOptions.TrimEntries).Select(p => p.ToLowerInvariant()).ToList();
        Assert.Contains("httponly", parts);
        Assert.Contains("secure", parts);
        Assert.Contains("samesite=strict", parts);
        var expires = DateTimeOffset.Parse(cookie.Split(';', StringSplitOptions.TrimEntries)
            .Single(p => p.StartsWith("expires=", StringComparison.OrdinalIgnoreCase))["expires=".Length..]);
        Assert.InRange(expires - DateTimeOffset.UtcNow, TimeSpan.FromDays(29.9), TimeSpan.FromDays(30.1));

        Assert.Equal(HttpStatusCode.OK, (await http.GetAsync("/api/tasks")).StatusCode);
    }

    [Fact]
    public async Task Logout_clears_the_cookie()
    {
        await using var factory = await StartAsync(AccountsOn);
        await EnsureUserAsync(factory);
        var http = Client(factory);
        Assert.Equal(HttpStatusCode.OK, (await LoginAsync(http, Password)).StatusCode);

        var logout = await http.PostAsync("/api/account/logout", null);

        Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await http.GetAsync("/api/tasks")).StatusCode);
    }

    [Fact]
    public async Task An_api_key_still_works_beside_accounts()
    {
        await using var factory = await StartAsync(new(AccountsOn) { ["Auth:ApiKeys"] = $"{Email}={ApiKey}" });
        await EnsureUserAsync(factory);
        var request = new HttpRequestMessage(HttpMethod.Get, "/api/tasks");
        request.Headers.Add("X-Api-Key", ApiKey);

        Assert.Equal(HttpStatusCode.OK, (await Client(factory).SendAsync(request)).StatusCode);
    }

    [Fact]
    public async Task A_garbage_cookie_is_401_not_500()
    {
        await using var factory = await StartAsync(AccountsOn);
        var request = new HttpRequestMessage(HttpMethod.Get, "/api/tasks");
        request.Headers.Add("Cookie", "tt_session=CfDJ8garbage-not-a-real-ticket");

        var response = await Client(factory).SendAsync(request);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task The_unwanted_identity_endpoints_answer_404()
    {
        await using var factory = await StartAsync(AccountsOn);
        await EnsureUserAsync(factory);
        var anonymous = Client(factory);
        var signedIn = Client(factory);
        Assert.Equal(HttpStatusCode.OK, (await LoginAsync(signedIn, Password)).StatusCode);

        foreach (var http in new[] { anonymous, signedIn })
        {
            var requests = new (HttpMethod Method, string Path, string? Body)[]
            {
                (HttpMethod.Post, "register", """{ "email": "new@test.local", "password": "another long password" }"""),
                (HttpMethod.Post, "refresh", """{ "refreshToken": "x" }"""),
                (HttpMethod.Post, "forgotPassword", $$"""{ "email": "{{Email}}" }"""),
                (HttpMethod.Post, "resetPassword", $$"""{ "email": "{{Email}}", "resetCode": "x", "newPassword": "another long password" }"""),
                (HttpMethod.Post, "resendConfirmationEmail", $$"""{ "email": "{{Email}}" }"""),
                (HttpMethod.Get, "confirmEmail", null),
                (HttpMethod.Post, "manage/2fa", "{}"),
            };
            foreach (var (method, path, body) in requests)
            {
                var request = new HttpRequestMessage(method, $"/api/account/{path}");
                if (body is not null) request.Content = Json(body);
                var response = await http.SendAsync(request);
                Assert.True(response.StatusCode == HttpStatusCode.NotFound, $"{method} {path}: {(int)response.StatusCode}");
            }
        }

        using var scope = factory.Services.CreateScope();
        Assert.Null(await scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>().FindByEmailAsync("new@test.local"));
    }

    [Fact]
    public async Task manage_info_changes_the_password()
    {
        await using var factory = await StartAsync(AccountsOn);
        await EnsureUserAsync(factory);
        var http = Client(factory);
        Assert.Equal(HttpStatusCode.OK, (await LoginAsync(http, Password)).StatusCode);

        var info = await http.GetAsync("/api/account/manage/info");
        Assert.Equal(HttpStatusCode.OK, info.StatusCode);
        Assert.Contains(Email, await info.Content.ReadAsStringAsync());

        const string newPassword = "a brand new long password";
        var change = await http.PostAsJsonAsync("/api/account/manage/info", new { oldPassword = Password, newPassword });
        Assert.Equal(HttpStatusCode.OK, change.StatusCode);

        Assert.Equal(HttpStatusCode.OK, (await LoginAsync(Client(factory), newPassword)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await LoginAsync(Client(factory), Password)).StatusCode);
    }

    [Fact]
    public async Task Bad_login_bodies_are_400_and_a_huge_one_is_413()
    {
        await using var factory = await StartAsync(AccountsOn);
        await EnsureUserAsync(factory);
        var http = Client(factory);
        const string login = "/api/account/login?useCookies=true";

        Assert.Equal(HttpStatusCode.BadRequest, (await http.PostAsync(login, Json(""))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await http.PostAsync(login, Json("not json"))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await http.PostAsync(login, Json("{}"))).StatusCode);
        // Only the session cookie is offered: no bearer tokens.
        Assert.Equal(HttpStatusCode.BadRequest,
            (await http.PostAsJsonAsync("/api/account/login", new { email = Email, password = Password })).StatusCode);

        var huge = await LoginAsync(http, new string('x', 1_000_000));
        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, huge.StatusCode);
    }

    [Fact]
    public async Task Only_login_is_throttled_not_manage_info_or_logout()
    {
        await using var factory = await StartAsync(new() { ["Auth:Accounts:Enabled"] = "true" }); // default limit 5
        await EnsureUserAsync(factory);
        var http = Client(factory);
        Assert.Equal(HttpStatusCode.OK, (await LoginAsync(http, Password)).StatusCode);

        for (var i = 0; i < 6; i++)
            Assert.Equal(HttpStatusCode.OK, (await http.GetAsync("/api/account/manage/info")).StatusCode);
        for (var i = 0; i < 6; i++)
            Assert.Equal(HttpStatusCode.NoContent, (await http.PostAsync("/api/account/logout", null)).StatusCode);
    }

    [Fact]
    public async Task The_login_throttle_works_without_rate_limiting_enabled()
    {
        await using var factory = await StartAsync(new() { ["Auth:Accounts:Enabled"] = "true" });
        await EnsureUserAsync(factory);
        var http = Client(factory);

        var statuses = new List<HttpStatusCode>();
        HttpResponseMessage last = null!;
        for (var i = 0; i < 6; i++)
        {
            last = await LoginAsync(http, "not the password at all");
            statuses.Add(last.StatusCode);
        }

        Assert.Equal(Enumerable.Repeat(HttpStatusCode.Unauthorized, 5).Append(HttpStatusCode.TooManyRequests), statuses);
        Assert.Equal("application/problem+json", last.Content.Headers.ContentType?.MediaType);
        Assert.True(last.Headers.RetryAfter?.Delta > TimeSpan.Zero);

        for (var i = 0; i < 10; i++)
            Assert.NotEqual(HttpStatusCode.TooManyRequests, (await http.GetAsync("/api/groups")).StatusCode);
    }
}
