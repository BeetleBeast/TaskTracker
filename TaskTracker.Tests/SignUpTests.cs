using System.Net;
using System.Net.Http.Json;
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

/// <summary>Asking for an account on the sign-in screen, and what the admin does with the request.</summary>
public class SignUpTests
{
    internal const string Admin = "admin@signup.test";
    private const string NewEmail = "new@signup.test";
    private const string AdminKey = "a-key-for-the-admin";

    internal static Dictionary<string, string?> Open(string? admin = Admin) => new(AccountsOn)
    {
        ["Auth:Accounts:AdminEmail"] = admin,
        ["Auth:SignUpAttemptsPerMinute"] = "1000",
    };

    private static async Task<HardenedApiFactory> StartOpenAsync(Dictionary<string, string?>? settings = null)
    {
        var factory = await StartAsync(settings ?? Open());
        await CreateUserAsync(factory, Admin);
        return factory;
    }

    internal static HttpClient Anonymous(HardenedApiFactory factory) =>
        factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });

    internal static Task<HttpResponseMessage> AskAsync(
        HardenedApiFactory factory, string email = NewEmail, string username = "newcomer", string password = Password) =>
        Anonymous(factory).PostAsJsonAsync("/api/account/signup", new { email, username, password });

    private static async Task<T> WithDbAsync<T>(HardenedApiFactory factory, Func<TaskDbContext, Task<T>> work)
    {
        using var scope = factory.Services.CreateScope();
        return await work(scope.ServiceProvider.GetRequiredService<TaskDbContext>());
    }

    private static Task<List<AppUser>> UsersAsync(HardenedApiFactory factory) =>
        WithDbAsync(factory, db => db.Users.AsNoTracking().OrderBy(u => u.Email).ToListAsync());

    private static async Task<string?> DetailAsync(HttpResponseMessage response)
    {
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return body.RootElement.GetProperty("detail").GetString();
    }

    private static async Task FillAsync(HardenedApiFactory factory, int waiting)
    {
        for (var i = 0; i < waiting; i++)
        {
            await CreateUserAsync(factory, $"waiting{i}@signup.test");
            await MakeWaitingAsync(factory, $"waiting{i}@signup.test");
        }
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("nobody@signup.test")]
    public async Task Sign_up_is_closed_without_an_admin(string? admin)
    {
        await using var factory = await StartOpenAsync(Open(admin));

        Assert.Equal(HttpStatusCode.NotFound, (await Anonymous(factory).GetAsync("/api/account/signup")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await AskAsync(factory)).StatusCode);
        Assert.Single(await UsersAsync(factory));
    }

    [Fact]
    public async Task Sign_up_is_closed_when_the_admin_is_disabled_or_accounts_are_off()
    {
        await using var factory = await StartOpenAsync();
        Assert.Equal(HttpStatusCode.NoContent, (await Anonymous(factory).GetAsync("/api/account/signup")).StatusCode);
        Assert.Equal(0, await AccountTool.RunAsync(["disable-user", Admin], new StringReader(""), new StringWriter(), factory.Services));

        Assert.Equal(HttpStatusCode.NotFound, (await Anonymous(factory).GetAsync("/api/account/signup")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await AskAsync(factory)).StatusCode);

        await using var off = await StartAsync(new() { ["Auth:Accounts:AdminEmail"] = Admin });
        Assert.NotEqual(HttpStatusCode.NoContent, (await Anonymous(off).GetAsync("/api/account/signup")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await AskAsync(off)).StatusCode);
    }

    [Fact]
    public async Task A_request_is_stored_waiting()
    {
        await using var factory = await StartOpenAsync();

        Assert.Equal(HttpStatusCode.Accepted, (await AskAsync(factory)).StatusCode);

        var user = (await UsersAsync(factory)).Single(u => u.Email == NewEmail);
        Assert.Equal("newcomer", user.Handle);
        Assert.NotNull(user.RequestedAt);
        Assert.True(AccountStatus.IsDisabled(user));
    }

    [Theory]
    [InlineData("not an email", "newcomer", Password)]
    [InlineData("", "newcomer", Password)]
    [InlineData(NewEmail, "ab", Password)]
    [InlineData(NewEmail, "has space", Password)]
    [InlineData(NewEmail, "newcomer", "eleven char")]
    public async Task Bad_fields_are_400(string email, string username, string password)
    {
        await using var factory = await StartOpenAsync();

        var response = await AskAsync(factory, email, username, password);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.False(string.IsNullOrEmpty(await DetailAsync(response)));
        Assert.Single(await UsersAsync(factory));
    }

    [Fact]
    public async Task A_refused_password_is_explained_in_the_asked_language()
    {
        await using var factory = await StartOpenAsync();
        var client = Anonymous(factory);
        client.DefaultRequestHeaders.Add("Accept-Language", "nl");

        var response = await client.PostAsJsonAsync(
            "/api/account/signup", new { email = NewEmail, username = "newcomer", password = "eleven char" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.StartsWith("Een wachtwoord", await DetailAsync(response));
    }

    [Fact]
    public async Task A_taken_username_is_409()
    {
        await using var factory = await StartOpenAsync();
        await AskAsync(factory, username: "Taken");

        var response = await AskAsync(factory, "other@signup.test", "taken");

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("The username taken is taken.", await DetailAsync(response));
        Assert.Equal(2, (await UsersAsync(factory)).Count);
    }

    [Theory]
    [InlineData(Admin)]
    [InlineData("ADMIN@SignUp.test")]
    public async Task An_existing_email_gets_the_same_answer_and_changes_nothing(string email)
    {
        await using var factory = await StartOpenAsync();
        var before = (await UsersAsync(factory)).Single();

        var existing = await AskAsync(factory, email, "someone", "a different long password");
        var fresh = await AskAsync(factory);

        Assert.Equal(HttpStatusCode.Accepted, existing.StatusCode);
        Assert.Equal(fresh.StatusCode, existing.StatusCode);
        Assert.Equal(await fresh.Content.ReadAsStringAsync(), await existing.Content.ReadAsStringAsync());
        var after = (await UsersAsync(factory)).Single(u => u.Id == before.Id);
        Assert.Equal((before.PasswordHash, before.Handle, before.RequestedAt), (after.PasswordHash, after.Handle, after.RequestedAt));
        Assert.Equal(2, (await UsersAsync(factory)).Count);
    }

    [Fact]
    public async Task Asking_again_while_waiting_is_202()
    {
        await using var factory = await StartOpenAsync();
        await AskAsync(factory);

        Assert.Equal(HttpStatusCode.Accepted, (await AskAsync(factory, "NEW@signup.test")).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await AskAsync(factory, password: "a different long password")).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await AskAsync(factory, "other@signup.test")).StatusCode);
        Assert.Equal(2, (await UsersAsync(factory)).Count);
    }

    [Fact]
    public async Task The_eleventh_request_is_refused()
    {
        await using var factory = await StartOpenAsync();
        await FillAsync(factory, 10);

        var response = await AskAsync(factory);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("No more requests can be taken for now. Try again later.", await DetailAsync(response));
        // The same whether or not the email is known.
        Assert.Equal(HttpStatusCode.Conflict, (await AskAsync(factory, Admin)).StatusCode);
    }

    [Fact]
    public async Task Requests_at_once_stay_within_the_limits()
    {
        await using var factory = await StartOpenAsync();
        var same = await Task.WhenAll(Enumerable.Range(0, 2).Select(i => AskAsync(factory, $"same{i}@signup.test", "samename")));
        Assert.Equal([HttpStatusCode.Accepted, HttpStatusCode.Conflict], same.Select(r => r.StatusCode).Order());

        await FillAsync(factory, 8);
        var last = await Task.WhenAll(Enumerable.Range(0, 5).Select(i => AskAsync(factory, $"last{i}@signup.test", $"last{i}")));

        Assert.Equal(1, last.Count(r => r.StatusCode == HttpStatusCode.Accepted));
        Assert.Equal(4, last.Count(r => r.StatusCode == HttpStatusCode.Conflict));
        Assert.Equal(10, (await UsersAsync(factory)).Count(u => u.RequestedAt is not null));
    }

    [Fact]
    public async Task Sign_up_attempts_do_not_use_up_sign_in_attempts()
    {
        var settings = Open();
        settings["Auth:SignUpAttemptsPerMinute"] = "2";
        settings["Auth:LoginAttemptsPerMinute"] = "2";
        await using var factory = await StartOpenAsync(settings);
        await AskAsync(factory, username: "ab");
        await AskAsync(factory, username: "ab");

        Assert.Equal(HttpStatusCode.TooManyRequests, (await AskAsync(factory)).StatusCode);

        await SignedInAsync(factory, Admin);
    }

    [Fact]
    public async Task A_waiting_account_gets_nothing()
    {
        var settings = Open();
        settings["Auth:ApiKeys"] = $"{NewEmail}={AdminKey}";
        await using var factory = await StartOpenAsync(settings);
        await AskAsync(factory);
        const string login = "/api/account/login?useCookies=true";
        const string device = "/api/account/device";

        foreach (var path in new[] { login, device })
        {
            var right = await Anonymous(factory).PostAsJsonAsync(path, new { email = NewEmail, password = Password });
            Assert.Equal(HttpStatusCode.Forbidden, right.StatusCode);
            Assert.Equal("Waiting for approval.", await DetailAsync(right));
            Assert.False(right.Headers.Contains("Set-Cookie"));
            Assert.DoesNotContain("token", await right.Content.ReadAsStringAsync());

            var wrong = await Anonymous(factory).PostAsJsonAsync(path, new { email = NewEmail, password = "not the password" });
            Assert.Equal(HttpStatusCode.Unauthorized, wrong.StatusCode);
        }

        var keyed = Anonymous(factory);
        keyed.DefaultRequestHeaders.Add("X-Api-Key", AdminKey);
        Assert.Equal(HttpStatusCode.Unauthorized, (await keyed.GetAsync("/api/tasks")).StatusCode);
        Assert.Equal(0, await WithDbAsync(factory, db => db.DeviceTokens.CountAsync()));
    }

    private const string Requests = "/api/account/requests";

    private static async Task<List<JsonElement>> ListAsync(HttpClient http)
    {
        var response = await http.GetAsync(Requests);
        var text = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == HttpStatusCode.OK, $"{(int)response.StatusCode}: {text}");
        using var body = JsonDocument.Parse(text);
        return body.RootElement.EnumerateArray().Select(e => e.Clone()).ToList();
    }

    private static async Task<HttpClient> PhoneAsync(HardenedApiFactory factory, string email)
    {
        var response = await Anonymous(factory).PostAsJsonAsync("/api/account/device", new { email, password = Password });
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var http = Anonymous(factory);
        http.DefaultRequestHeaders.Authorization = new("Bearer", body.RootElement.GetProperty("token").GetString());
        return http;
    }

    [Theory]
    [InlineData(Admin)]
    [InlineData(" Admin@SIGNUP.test ")]
    public async Task The_admin_sees_who_is_waiting(string setting)
    {
        await using var factory = await StartOpenAsync(Open(setting));
        await CreateUserAsync(factory, "active@signup.test");
        await CreateUserAsync(factory, "off@signup.test");
        Assert.Equal(0, await AccountTool.RunAsync(["disable-user", "off@signup.test"], new StringReader(""), new StringWriter(), factory.Services));
        await AskAsync(factory, "first@signup.test", "first");
        await AskAsync(factory, "second@signup.test", "second");

        foreach (var http in new[] { await SignedInAsync(factory, Admin), await PhoneAsync(factory, Admin) })
        {
            var list = await ListAsync(http);

            Assert.Equal(["first", "second"], list.Select(r => r.GetProperty("username").GetString()));
            Assert.Equal("first@signup.test", list[0].GetProperty("email").GetString());
            Assert.False(string.IsNullOrEmpty(list[0].GetProperty("id").GetString()));
            Assert.True(list[0].GetProperty("requestedAt").GetDateTime() > DateTime.Now.AddHours(-24));
        }
    }

    [Fact]
    public async Task Only_the_admin_may()
    {
        var settings = Open();
        settings["Auth:ApiKeys"] = $"{Admin}={AdminKey}";
        await using var factory = await StartOpenAsync(settings);
        await CreateUserAsync(factory, "other@signup.test");
        await AskAsync(factory);
        var id = (await ListAsync(await SignedInAsync(factory, Admin)))[0].GetProperty("id").GetString();
        var other = await SignedInAsync(factory, "other@signup.test");
        var keyed = Anonymous(factory);
        keyed.DefaultRequestHeaders.Add("X-Api-Key", AdminKey);
        Assert.Equal(HttpStatusCode.OK, (await keyed.GetAsync("/api/tasks")).StatusCode);

        foreach (var (http, expected) in new[]
        {
            (other, HttpStatusCode.NotFound), (keyed, HttpStatusCode.Unauthorized), (Anonymous(factory), HttpStatusCode.Unauthorized),
        })
        {
            Assert.Equal(expected, (await http.GetAsync(Requests)).StatusCode);
            Assert.Equal(expected, (await http.PostAsync($"{Requests}/{id}/approve", null)).StatusCode);
            Assert.Equal(expected, (await http.DeleteAsync($"{Requests}/{id}")).StatusCode);
        }

        var waiting = (await UsersAsync(factory)).Single(u => u.Id == id);
        Assert.NotNull(waiting.RequestedAt);
        Assert.True(AccountStatus.IsDisabled(waiting));
    }

    [Fact]
    public async Task Approve_lets_them_in()
    {
        await using var factory = await StartOpenAsync();
        var admin = await SignedInAsync(factory, Admin);
        await CreateAsync(admin, "/api/tasks", new { title = "the admins own" });
        await AskAsync(factory);
        var id = (await ListAsync(admin))[0].GetProperty("id").GetString();

        var response = await admin.PostAsync($"{Requests}/{id}/approve", null);

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Empty(await ListAsync(admin));
        var newcomer = await SignedInAsync(factory, NewEmail);
        Assert.Contains("\"total\":0", await newcomer.GetStringAsync("/api/tasks"));
        Assert.Contains("\"username\":\"newcomer\"", await newcomer.GetStringAsync("/api/account/username"));
    }

    [Fact]
    public async Task Decline_frees_the_email_and_username()
    {
        await using var factory = await StartOpenAsync();
        var admin = await SignedInAsync(factory, Admin);
        await AskAsync(factory);
        var id = (await ListAsync(admin))[0].GetProperty("id").GetString();

        Assert.Equal(HttpStatusCode.NoContent, (await admin.DeleteAsync($"{Requests}/{id}")).StatusCode);

        Assert.Single(await UsersAsync(factory));
        Assert.Equal(HttpStatusCode.Accepted, (await AskAsync(factory, password: "a different long password")).StatusCode);
        Assert.NotEqual(id, (await ListAsync(admin))[0].GetProperty("id").GetString());
    }

    [Fact]
    public async Task An_active_account_cannot_be_approved_or_declined()
    {
        await using var factory = await StartOpenAsync();
        var activeId = await CreateUserAsync(factory, "active@signup.test");
        var offId = await CreateUserAsync(factory, "off@signup.test");
        Assert.Equal(0, await AccountTool.RunAsync(["disable-user", "off@signup.test"], new StringReader(""), new StringWriter(), factory.Services));
        var admin = await SignedInAsync(factory, Admin);

        foreach (var id in new[] { activeId, offId, "no-such-id" })
        {
            Assert.Equal(HttpStatusCode.NotFound, (await admin.PostAsync($"{Requests}/{id}/approve", null)).StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await admin.DeleteAsync($"{Requests}/{id}")).StatusCode);
        }

        var users = await UsersAsync(factory);
        Assert.Equal(3, users.Count);
        Assert.True(AccountStatus.IsDisabled(users.Single(u => u.Id == offId)));
    }
}
