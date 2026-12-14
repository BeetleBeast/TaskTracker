using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using TaskTracker.Api.Model;
using static TaskTracker.Tests.OwnerSeamTests;

namespace TaskTracker.Tests;

/// <summary>With accounts on, an API key works for the account named in front of it: <c>email=key</c>.</summary>
public class ApiKeyAccountTests
{
    private const string Email = "a@keys.test";
    private const string Key = "a-key-for-a";

    private static Dictionary<string, string?> With(string keys) => new(AccountsOn) { ["Auth:ApiKeys"] = keys };

    private static HttpClient Client(HardenedApiFactory factory, string key)
    {
        var http = factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
        http.DefaultRequestHeaders.Add("X-Api-Key", key);
        return http;
    }

    private static async Task LockAsync(HardenedApiFactory factory, DateTimeOffset until)
    {
        using var scope = factory.Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        var user = (await users.FindByEmailAsync(Email))!;
        Assert.True((await users.SetLockoutEndDateAsync(user, until)).Succeeded);
    }

    [Fact]
    public async Task A_key_acts_as_its_account()
    {
        await using var factory = await StartAsync(With($"{Email}={Key}"));
        await CreateUserAsync(factory, Email);
        await CreateUserAsync(factory, "b@keys.test");
        var a = await SignedInAsync(factory, Email);
        var b = await SignedInAsync(factory, "b@keys.test");

        var id = await CreateAsync(Client(factory, Key), "/api/tasks", new { title = "added by key" });

        Assert.Equal(HttpStatusCode.OK, (await a.GetAsync($"/api/tasks/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await b.GetAsync($"/api/tasks/{id}")).StatusCode);
        Assert.Contains("added by key", await Client(factory, Key).GetStringAsync("/api/tasks"));
    }

    [Fact]
    public async Task A_key_without_an_account_is_401()
    {
        await using var factory = await StartAsync(With(Key));
        await CreateUserAsync(factory, Email);

        var response = await Client(factory, Key).GetAsync("/api/tasks");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task A_key_for_an_unknown_or_disabled_account_is_401()
    {
        await using var factory = await StartAsync(With($"{Email}={Key},nobody@keys.test=a-key-for-nobody"));
        await CreateUserAsync(factory, Email);
        await LockAsync(factory, DateTimeOffset.MaxValue);

        Assert.Equal(HttpStatusCode.Unauthorized, (await Client(factory, "a-key-for-nobody").GetAsync("/api/tasks")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Client(factory, Key).GetAsync("/api/tasks")).StatusCode);
    }

    [Fact]
    public async Task A_key_of_a_temporarily_locked_account_still_works()
    {
        await using var factory = await StartAsync(With($"{Email}={Key}"));
        await CreateUserAsync(factory, Email);
        await LockAsync(factory, DateTimeOffset.UtcNow.AddMinutes(5)); // too many wrong passwords

        Assert.Equal(HttpStatusCode.OK, (await Client(factory, Key).GetAsync("/api/tasks")).StatusCode);
    }

    [Theory]
    [InlineData("a@keys.test=a-key-for-a", "a-key-for-a")]
    [InlineData("c2VjcmV0LWtleQ==", "c2VjcmV0LWtleQ==")]
    public async Task With_accounts_off_only_an_email_is_split_off_a_key(string configured, string sent)
    {
        await using var factory = await StartAsync(new() { ["Auth:ApiKeys"] = configured });

        Assert.Equal(HttpStatusCode.OK, (await Client(factory, sent).GetAsync("/api/tasks")).StatusCode);
    }
}
