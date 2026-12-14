using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TaskTracker.Api.Data;
using TaskTracker.Api.Hardening;
using TaskTracker.Api.Model;
using static TaskTracker.Tests.OwnerSeamTests;

namespace TaskTracker.Tests;

/// <summary>The phone's sign-in: an email and password are swapped once for a token the phone keeps.</summary>
public class DeviceTokenTests
{
    private const string Email = "a@device.test";

    private static HttpClient Client(HardenedApiFactory factory, string? token = null)
    {
        var http = factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
        if (token is not null) http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return http;
    }

    private static Task<HttpResponseMessage> SignInAsync(HardenedApiFactory factory, string password, string email = Email) =>
        Client(factory).PostAsJsonAsync("/api/account/device", new { email, password });

    private static async Task<string> TokenAsync(HardenedApiFactory factory)
    {
        var response = await SignInAsync(factory, Password);
        var text = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == HttpStatusCode.OK, $"{(int)response.StatusCode}: {text}");
        using var document = JsonDocument.Parse(text);
        Assert.Equal(Email, document.RootElement.GetProperty("email").GetString());
        return document.RootElement.GetProperty("token").GetString()!;
    }

    private static async Task<HttpStatusCode> StatusAsync(HardenedApiFactory factory, string token) =>
        (await Client(factory, token).GetAsync("/api/tasks")).StatusCode;

    private static async Task<(HardenedApiFactory Factory, string Id)> StartWithUserAsync()
    {
        var factory = await StartAsync(AccountsOn);
        return (factory, await CreateUserAsync(factory, Email));
    }

    [Fact]
    public async Task A_token_reads_and_writes_as_its_account()
    {
        var (factory, userId) = await StartWithUserAsync();
        await using var _ = factory;
        await CreateUserAsync(factory, "b@device.test");
        var other = await SignedInAsync(factory, "b@device.test");
        await CreateAsync(other, "/api/tasks", new { title = "theirs" });
        var phone = Client(factory, await TokenAsync(factory));

        var id = await CreateAsync(phone, "/api/tasks", new { title = "from the phone" });

        var list = await phone.GetStringAsync("/api/tasks");
        Assert.Contains("from the phone", list);
        Assert.DoesNotContain("theirs", list);
        Assert.Equal(HttpStatusCode.NotFound, (await other.GetAsync($"/api/tasks/{id}")).StatusCode);
        using var info = JsonDocument.Parse(await phone.GetStringAsync("/api/account/manage/info"));
        Assert.Equal(Email, info.RootElement.GetProperty("email").GetString());
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<TaskDbContext>();
        Assert.Equal(userId, (await db.Tasks.SingleAsync(t => t.Id == id)).OwnerId);
    }

    [Fact]
    public async Task A_wrong_password_gives_no_token_and_five_lock_the_account()
    {
        var (factory, _) = await StartWithUserAsync();
        await using var __ = factory;

        Assert.Equal(HttpStatusCode.Unauthorized, (await SignInAsync(factory, Password, "nobody@device.test")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Client(factory).PostAsJsonAsync("/api/account/device", new { })).StatusCode);
        for (var i = 0; i < 5; i++)
            Assert.Equal(HttpStatusCode.Unauthorized, (await SignInAsync(factory, "not the password")).StatusCode);

        Assert.Equal(HttpStatusCode.Unauthorized, (await SignInAsync(factory, Password)).StatusCode);
    }

    [Fact]
    public async Task Sign_in_is_rate_limited_like_the_browsers()
    {
        await using var factory = await StartAsync(new() { ["Auth:Accounts:Enabled"] = "true", ["Auth:LoginAttemptsPerMinute"] = "2" });
        for (var i = 0; i < 2; i++)
            await SignInAsync(factory, "not the password");

        Assert.Equal(HttpStatusCode.TooManyRequests, (await SignInAsync(factory, "not the password")).StatusCode);
    }

    [Fact]
    public async Task Signing_out_ends_only_that_token()
    {
        var (factory, _) = await StartWithUserAsync();
        await using var __ = factory;
        var phone = await TokenAsync(factory);
        var tablet = await TokenAsync(factory);

        var response = await Client(factory, phone).DeleteAsync("/api/account/device");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, await StatusAsync(factory, phone));
        Assert.Equal(HttpStatusCode.OK, await StatusAsync(factory, tablet));
        Assert.Equal(HttpStatusCode.Unauthorized, (await Client(factory).DeleteAsync("/api/account/device")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, await StatusAsync(factory, "made-up"));
    }

    [Fact]
    public async Task A_token_lasts_until_it_is_unused_for_90_days()
    {
        var clock = new TestClock(new DateTime(2026, 1, 1, 12, 0, 0));
        await using var factory = new HardenedApiFactory(AccountsOn, clock);
        await factory.InitializeAsync();
        await CreateUserAsync(factory, Email);
        var used = await TokenAsync(factory);
        var unused = await TokenAsync(factory);

        clock.Now = clock.Now.AddDays(89);
        Assert.Equal(HttpStatusCode.OK, await StatusAsync(factory, used));
        clock.Now = clock.Now.AddDays(2); // 91 days after the sign-in
        Assert.Equal(HttpStatusCode.Unauthorized, await StatusAsync(factory, unused));
        clock.Now = clock.Now.AddDays(87); // 178 days after the sign-in, 89 after the last use
        Assert.Equal(HttpStatusCode.OK, await StatusAsync(factory, used));
    }

    private static async Task<int> RunAsync(HardenedApiFactory factory, string input, params string[] args) =>
        await AccountTool.RunAsync(args, new StringReader(input), new StringWriter(), factory.Services);

    [Theory]
    [InlineData("disable-user", "")]
    [InlineData("reset-password", "another long password\n")]
    public async Task Disabling_or_changing_the_password_ends_the_token(string command, string input)
    {
        var (factory, _) = await StartWithUserAsync();
        await using var __ = factory;
        var token = await TokenAsync(factory);
        Assert.Equal(HttpStatusCode.OK, await StatusAsync(factory, token));

        Assert.Equal(0, await RunAsync(factory, input, command, Email));

        Assert.Equal(HttpStatusCode.Unauthorized, await StatusAsync(factory, token));
    }

    [Fact]
    public async Task The_token_is_stored_only_as_a_hash()
    {
        var (factory, userId) = await StartWithUserAsync();
        await using var _ = factory;

        var token = await TokenAsync(factory);

        using var scope = factory.Services.CreateScope();
        var row = Assert.Single(await scope.ServiceProvider.GetRequiredService<TaskDbContext>().DeviceTokens.ToListAsync());
        Assert.Equal(userId, row.UserId);
        Assert.Equal(SHA256.HashData(Encoding.UTF8.GetBytes(token)), row.TokenHash);
        Assert.True(token.Length >= 43, "32 random bytes");
    }

    [Fact]
    public async Task A_preflight_from_https_localhost_allows_Authorization()
    {
        await using var factory = await StartAsync(new(AccountsOn) { ["Cors:AllowedOrigins:0"] = "https://localhost" });
        using var request = new HttpRequestMessage(HttpMethod.Options, "/api/tasks");
        request.Headers.Add("Origin", "https://localhost");
        request.Headers.Add("Access-Control-Request-Method", "POST");
        request.Headers.Add("Access-Control-Request-Headers", "authorization,content-type");

        var response = await Client(factory).SendAsync(request);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Contains("authorization", string.Join(",", response.Headers.GetValues("Access-Control-Allow-Headers")), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task With_a_keys_path_the_signing_keys_are_written_there()
    {
        var folder = Directory.CreateTempSubdirectory("tt-keys-");
        try
        {
            await using var factory = await StartAsync(new(AccountsOn) { ["DataProtection:KeysPath"] = folder.FullName });
            await CreateUserAsync(factory, Email);

            await SignedInAsync(factory, Email); // the cookie is protected with a key

            Assert.NotEmpty(folder.GetFiles("key-*.xml"));
        }
        finally
        {
            folder.Delete(recursive: true);
        }
    }
}
