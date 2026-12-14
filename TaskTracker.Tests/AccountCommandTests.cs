using System.Net;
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

/// <summary>Managing accounts from the command line, and what it does to sessions, keys, feeds and rows.</summary>
public class AccountCommandTests
{
    private const string Email = "a@accounts.test";
    private const string Key = "a-key-for-a";
    private const string NewPassword = "another long password";

    private static Dictionary<string, string?> WithKey => new(AccountsOn) { ["Auth:ApiKeys"] = $"{Email}={Key}" };

    private static async Task<string> RunAsync(HardenedApiFactory factory, string input, params string[] args)
    {
        var output = new StringWriter();
        var code = await AccountTool.RunAsync(args, new StringReader(input), output, factory.Services);
        Assert.True(code == 0, output.ToString());
        return output.ToString();
    }

    private static HttpClient Anonymous(HardenedApiFactory factory) =>
        factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });

    private static HttpClient WithKeyClient(HardenedApiFactory factory)
    {
        var http = Anonymous(factory);
        http.DefaultRequestHeaders.Add("X-Api-Key", Key);
        return http;
    }

    private static async Task<HttpStatusCode> LoginAsync(HardenedApiFactory factory, string password) =>
        (await Anonymous(factory).PostAsJsonAsync("/api/account/login?useCookies=true", new { email = Email, password })).StatusCode;

    private static async Task<HttpStatusCode> StatusAsync(HttpClient http, string path = "/api/tasks") =>
        (await http.GetAsync(path)).StatusCode;

    private static async Task<T> WithDbAsync<T>(HardenedApiFactory factory, Func<TaskDbContext, Task<T>> work)
    {
        using var scope = factory.Services.CreateScope();
        return await work(scope.ServiceProvider.GetRequiredService<TaskDbContext>());
    }

    private static async Task<string> NewFeedAsync(HttpClient http)
    {
        var response = await http.PostAsync("/api/calendar/token", null);
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return $"/api/calendar/feed/{document.RootElement.GetProperty("token").GetString()}.ics";
    }

    // Program hands these to the tool, which does one and exits, or prints the usage text.
    [Theory]
    [InlineData("create-user")]
    [InlineData("hand-over")]
    [InlineData("creat-user")]
    [InlineData("help")]
    [InlineData("a@accounts.test")]
    [InlineData("--help")]
    [InlineData("-h")]
    [InlineData("-?")]
    [InlineData("/?")]
    public void A_first_word_that_is_no_setting_is_a_command(string word) => Assert.True(AccountTool.IsCommand(word));

    // And these go to the server, which starts.
    [Theory]
    [InlineData("--urls")]
    [InlineData("--environment=Development")]
    [InlineData("--contentRoot=C:\\app")]
    [InlineData("urls=http://localhost:5199")]
    [InlineData("/urls")]
    public void A_setting_of_the_server_is_not_a_command(string word) => Assert.False(AccountTool.IsCommand(word));

    [Fact]
    public async Task An_unknown_command_prints_the_usage_text_and_changes_nothing()
    {
        await using var factory = await StartAsync(AccountsOn);
        var output = new StringWriter();

        var code = await AccountTool.RunAsync(["creat-user", Email], new StringReader(Password + "\n"), output, factory.Services);

        Assert.Equal(1, code);
        Assert.StartsWith("Usage:", output.ToString());
        Assert.Equal(0, await WithDbAsync(factory, db => db.Users.CountAsync()));
    }

    [Fact]
    public async Task create_user_can_set_the_username_at_once()
    {
        await using var factory = await StartAsync(AccountsOn);

        var output = await RunAsync(factory, Password + "\n", "create-user", Email, "--username", "anna");

        Assert.Contains("anna", output);
        var cookie = await SignedInAsync(factory, Email);
        Assert.Contains("\"username\":\"anna\"", await cookie.GetStringAsync("/api/account/username"));
    }

    [Theory]
    [InlineData("--own-existing", "--username", "anna")]
    [InlineData("--username", "anna", "--own-existing")]
    public async Task create_user_takes_its_options_in_either_order(string first, string second, string third)
    {
        await using var factory = await StartAsync(AccountsOn);
        await WithDbAsync(factory, db =>
        {
            db.Tasks.Add(new TaskItem { Title = "from before", Status = StatusType.ToDo });
            return db.SaveChangesAsync();
        });

        await RunAsync(factory, Password + "\n", "create-user", Email, first, second, third);

        var cookie = await SignedInAsync(factory, Email);
        Assert.Contains("from before", await cookie.GetStringAsync("/api/tasks"));
        Assert.Contains("\"username\":\"anna\"", await cookie.GetStringAsync("/api/account/username"));
    }

    [Theory]
    [InlineData("ab")]
    [InlineData("anna@accounts.test")]
    [InlineData("anna smith")]
    [InlineData("TAKEN")]
    public async Task create_user_with_a_bad_or_taken_username_creates_no_account(string username)
    {
        await using var factory = await StartAsync(AccountsOn);
        await RunAsync(factory, Password + "\n", "create-user", "first@accounts.test", "--username", "taken");
        var output = new StringWriter();

        var code = await AccountTool.RunAsync(["create-user", Email, "--username", username],
            new StringReader(Password + "\n"), output, factory.Services);

        Assert.Equal(1, code);
        Assert.Contains("username", output.ToString());
        Assert.DoesNotContain("Usage:", output.ToString());
        Assert.Equal(1, await WithDbAsync(factory, db => db.Users.CountAsync()));
    }

    [Fact]
    public async Task own_existing_adopts_the_calendar_feed()
    {
        await using var factory = await StartAsync(AccountsOn);
        const string token = "made-before-accounts";
        await WithDbAsync(factory, db =>
        {
            db.CalendarFeeds.Add(new CalendarFeed { TokenHash = SHA256.HashData(Encoding.UTF8.GetBytes(token)), CreatedAt = DateTime.Now });
            return db.SaveChangesAsync();
        });

        await RunAsync(factory, Password + "\n", "create-user", Email, "--own-existing");

        Assert.Equal(HttpStatusCode.OK, await StatusAsync(Anonymous(factory), $"/api/calendar/feed/{token}.ics"));
    }

    [Fact]
    public async Task adopt_rows_gives_rows_without_an_owner_to_an_account_that_already_exists()
    {
        await using var factory = await StartAsync(AccountsOn);
        await CreateUserAsync(factory, Email);
        var cookie = await SignedInAsync(factory, Email);
        await CreateAsync(cookie, "/api/tasks", new { title = "made while on" });
        const string token = "made-while-off";
        await WithDbAsync(factory, db =>
        {
            db.Tasks.Add(new TaskItem { Title = "made while off", Status = StatusType.ToDo });
            db.Groups.Add(new Group { Name = "also made while off" });
            db.CalendarFeeds.Add(new CalendarFeed { TokenHash = SHA256.HashData(Encoding.UTF8.GetBytes(token)), CreatedAt = DateTime.Now });
            return db.SaveChangesAsync();
        });

        var output = await RunAsync(factory, "", "adopt-rows", Email);

        Assert.Contains("now owns 3 more rows", output);
        Assert.Contains("made while off", await cookie.GetStringAsync("/api/tasks"));
        Assert.Contains("also made while off", await cookie.GetStringAsync("/api/groups"));
        Assert.Equal(HttpStatusCode.OK, await StatusAsync(Anonymous(factory), $"/api/calendar/feed/{token}.ics"));
    }

    private static Task<AppUser> UserAsync(HardenedApiFactory factory) =>
        WithDbAsync(factory, db => db.Users.AsNoTracking().SingleAsync(u => u.Email == Email));

    [Fact]
    public async Task enable_user_approves_a_waiting_account()
    {
        await using var factory = await StartAsync(AccountsOn);
        await CreateUserAsync(factory, Email);
        await MakeWaitingAsync(factory, Email);

        var output = await RunAsync(factory, "", "enable-user", Email);

        Assert.StartsWith("Approved", output);
        var user = await UserAsync(factory);
        Assert.Null(user.RequestedAt);
        Assert.Null(user.LockoutEnd);
        Assert.Equal(HttpStatusCode.OK, await LoginAsync(factory, Password));
    }

    [Fact]
    public async Task disable_user_takes_a_waiting_account_off_the_list()
    {
        await using var factory = await StartAsync(AccountsOn);
        await CreateUserAsync(factory, Email);
        await MakeWaitingAsync(factory, Email);

        await RunAsync(factory, "", "disable-user", Email);

        var user = await UserAsync(factory);
        Assert.Null(user.RequestedAt);
        Assert.True(AccountStatus.IsDisabled(user));
    }

    [Fact]
    public async Task delete_user_removes_a_waiting_account()
    {
        await using var factory = await StartAsync(AccountsOn);
        await CreateUserAsync(factory, Email);
        await MakeWaitingAsync(factory, Email);

        await RunAsync(factory, "", "delete-user", Email, "--yes");

        Assert.Equal(0, await WithDbAsync(factory, db => db.Users.CountAsync()));
    }

    [Fact]
    public async Task disable_user_stops_cookie_key_and_calendar_feed_at_once()
    {
        await using var factory = await StartAsync(WithKey);
        await CreateUserAsync(factory, Email);
        var cookie = await SignedInAsync(factory, Email);
        await CreateAsync(cookie, "/api/tasks", new { title = "kept" });
        var feed = await NewFeedAsync(cookie);
        Assert.Equal(HttpStatusCode.OK, await StatusAsync(WithKeyClient(factory)));

        await RunAsync(factory, "", "disable-user", Email);

        Assert.Equal(HttpStatusCode.Unauthorized, await StatusAsync(cookie));
        Assert.Equal(HttpStatusCode.Unauthorized, await StatusAsync(WithKeyClient(factory)));
        Assert.Equal(HttpStatusCode.NotFound, await StatusAsync(Anonymous(factory), feed));
        Assert.Equal(HttpStatusCode.Unauthorized, await LoginAsync(factory, Password));
        Assert.Equal(1, await WithDbAsync(factory, db => db.Tasks.CountAsync()));

        // enable_user_restores_sign_in: what was signed in stays signed out, the key and the feed work again.
        await RunAsync(factory, "", "enable-user", Email);

        Assert.Equal(HttpStatusCode.OK, await LoginAsync(factory, Password));
        Assert.Equal(HttpStatusCode.Unauthorized, await StatusAsync(cookie));
        Assert.Equal(HttpStatusCode.OK, await StatusAsync(WithKeyClient(factory)));
        Assert.Equal(HttpStatusCode.OK, await StatusAsync(Anonymous(factory), feed));
    }

    [Fact]
    public async Task reset_password_ends_existing_sessions()
    {
        await using var factory = await StartAsync(AccountsOn);
        await CreateUserAsync(factory, Email);
        var cookie = await SignedInAsync(factory, Email);
        for (var i = 0; i < 5; i++) await LoginAsync(factory, "not the password"); // locked too

        await RunAsync(factory, NewPassword + "\n", "reset-password", Email);

        Assert.Equal(HttpStatusCode.Unauthorized, await StatusAsync(cookie));
        Assert.Equal(HttpStatusCode.Unauthorized, await LoginAsync(factory, Password));
        Assert.Equal(HttpStatusCode.OK, await LoginAsync(factory, NewPassword));
    }

    [Fact]
    public async Task A_refused_password_or_an_unknown_email_changes_nothing()
    {
        await using var factory = await StartAsync(AccountsOn);
        await CreateUserAsync(factory, Email);

        foreach (var (input, args) in new (string, string[])[]
        {
            ("short\n", ["reset-password", Email]),
            ("", ["reset-password", Email]),
            (NewPassword + "\n", ["reset-password", "nobody@accounts.test"]),
            ("", ["disable-user", "nobody@accounts.test"]),
            ("", ["enable-user", "nobody@accounts.test"]),
            ("", ["delete-user", "nobody@accounts.test", "--yes"]),
            ("", ["delete-user", Email, "--force"]),
            ("", ["adopt-rows", "nobody@accounts.test"]),
        })
        {
            var output = new StringWriter();
            Assert.Equal(1, await AccountTool.RunAsync(args, new StringReader(input), output, factory.Services));
            Assert.NotEmpty(output.ToString());
        }
        Assert.Equal(HttpStatusCode.OK, await LoginAsync(factory, Password));
    }

    private sealed record Counts(int Tasks, int Groups, int Milestones, int Feeds, int Tokens, int Users, int Dependencies, int Notes);

    [Fact]
    public async Task delete_user_is_refused_while_they_own_a_project_others_are_in()
    {
        await using var s = await SharedSetup.StartAsync();

        foreach (var args in new[] { new[] { "delete-user", SharedSetup.EmailA }, ["delete-user", SharedSetup.EmailA, "--yes"] })
        {
            var output = new StringWriter();
            Assert.Equal(1, await AccountTool.RunAsync(args, new StringReader(""), output, s.Factory.Services));
            Assert.Contains("Project", output.ToString());
            Assert.Contains("hand-over", output.ToString());
        }

        Assert.Equal(["in project", "in subgroup", "private", "subtask"], await SharedSetup.TitlesAsync(s.A));
    }

    [Fact]
    public async Task delete_user_of_a_member_leaves_the_project_whole()
    {
        await using var s = await SharedSetup.StartAsync();
        await CreateAsync(s.B, "/api/tasks", new { title = "by the member", groupIds = new[] { s.Project } });
        var mine = await CreateAsync(s.B, "/api/groups", new { name = "Friday plans" });
        await s.FileAsync(s.InProject, mine);

        await RunAsync(s.Factory, "", "delete-user", SharedSetup.EmailB, "--yes");

        Assert.Equal(["by the member", "in project", "in subgroup", "private", "subtask"], await SharedSetup.TitlesAsync(s.A));
        Assert.Equal(0, await WithDbAsync(s.Factory, async db => await db.GroupMembers.CountAsync() + await db.Filings.CountAsync()));
    }

    [Fact]
    public async Task hand_over_works_for_a_disabled_owner()
    {
        await using var s = await SharedSetup.StartAsync();
        var listed = await RunAsync(s.Factory, "", "list-projects", SharedSetup.EmailA);
        Assert.Contains($"{s.Project}  Project", listed);
        await RunAsync(s.Factory, "", "disable-user", SharedSetup.EmailA);

        await RunAsync(s.Factory, "", "hand-over", SharedSetup.EmailA, s.Project.ToString(), SharedSetup.EmailB);

        Assert.Equal(s.BId, await WithDbAsync(s.Factory, db => db.Groups.Where(g => g.Id == s.Project).Select(g => g.OwnerId).SingleAsync()));
        Assert.Equal(["in project", "in subgroup", "subtask"], await SharedSetup.TitlesAsync(s.B));
    }

    private static Task<Counts> CountAsync(HardenedApiFactory factory) => WithDbAsync(factory, async db => new Counts(
        await db.Tasks.CountAsync(), await db.Groups.CountAsync(), await db.Milestones.CountAsync(),
        await db.CalendarFeeds.CountAsync(), await db.DeviceTokens.CountAsync(), await db.Users.CountAsync(),
        await db.Dependencies.CountAsync(), await db.Notes.CountAsync()));

    [Fact]
    public async Task delete_user_without_yes_only_counts_and_with_yes_removes_one_account_only()
    {
        await using var factory = await StartAsync(AccountsOn);
        var id = await CreateUserAsync(factory, Email);
        await CreateUserAsync(factory, "b@accounts.test");
        var a = await SignedInAsync(factory, Email);
        var b = await SignedInAsync(factory, "b@accounts.test");
        foreach (var http in new[] { a, b })
        {
            var group = await CreateAsync(http, "/api/groups", new { name = "Home" });
            await CreateAsync(http, "/api/groups", new { name = "Attic", parentId = group });
            var milestone = await CreateAsync(http, "/api/milestones", new { name = "Move", groupId = group });
            var first = await CreateAsync(http, "/api/tasks", new { title = "first", groupIds = new[] { group }, milestoneId = milestone });
            await CreateAsync(http, "/api/tasks", new { title = "sub", parentId = first });
            await CreateAsync(http, "/api/tasks", new { title = "then", blockedBy = new[] { first }, linkedTaskId = first });
            await CreateAsync(http, $"/api/tasks/{first}/notes", new { body = "note" });
            Assert.Equal(HttpStatusCode.OK,
                (await http.PutAsJsonAsync($"/api/milestones/{milestone}", new { name = "Move", status = "Planned", groupId = group, finishTaskId = first })).StatusCode);
            await NewFeedAsync(http);
        }
        await WithDbAsync(factory, db =>
        {
            db.DeviceTokens.Add(new DeviceToken { UserId = id, TokenHash = new byte[32], SecurityStamp = "s", CreatedAt = DateTime.Now, LastUsedAt = DateTime.Now });
            return db.SaveChangesAsync();
        });
        var both = await CountAsync(factory);
        var theirs = await b.GetStringAsync("/api/tasks");

        var counted = await RunAsync(factory, "", "delete-user", Email);

        Assert.Contains("3 tasks", counted);
        Assert.Contains("2 groups", counted);
        Assert.Contains("1 milestone", counted);
        Assert.Contains("--yes", counted);
        Assert.Equal(both, await CountAsync(factory));

        await RunAsync(factory, "", "delete-user", Email, "--yes");

        Assert.Equal(new Counts(3, 2, 1, 1, 0, 1, 1, 1), await CountAsync(factory));
        Assert.Equal(theirs, await b.GetStringAsync("/api/tasks"));
        Assert.Equal(HttpStatusCode.Unauthorized, await StatusAsync(a));
    }

    [Fact]
    public async Task Five_wrong_passwords_lock_the_account_for_five_minutes()
    {
        await using var factory = await StartAsync(AccountsOn);
        await CreateUserAsync(factory, Email);
        for (var i = 0; i < 5; i++)
            Assert.Equal(HttpStatusCode.Unauthorized, await LoginAsync(factory, "not the password"));

        Assert.Equal(HttpStatusCode.Unauthorized, await LoginAsync(factory, Password));

        using var scope = factory.Services.CreateScope();
        var user = await scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>().FindByEmailAsync(Email);
        Assert.InRange(user!.LockoutEnd!.Value - DateTimeOffset.UtcNow, TimeSpan.FromMinutes(4), TimeSpan.FromMinutes(5));
    }

    [Fact]
    public async Task Changing_the_password_keeps_this_browser_and_ends_other_sessions()
    {
        await using var factory = await StartAsync(AccountsOn);
        await CreateUserAsync(factory, Email);
        var here = await SignedInAsync(factory, Email);
        var elsewhere = await SignedInAsync(factory, Email);

        var change = await here.PostAsJsonAsync("/api/account/manage/info", new { oldPassword = Password, newPassword = NewPassword });

        Assert.Equal(HttpStatusCode.OK, change.StatusCode);
        Assert.Equal(HttpStatusCode.OK, await StatusAsync(here));
        Assert.Equal(HttpStatusCode.Unauthorized, await StatusAsync(elsewhere));
    }

    [Fact]
    public async Task Startup_warns_about_rows_without_an_owner()
    {
        var connectionString = TestSqlServer.ConnectionString($"TaskTracker_OwnerlessTests_{Guid.NewGuid():N}");
        var options = new DbContextOptionsBuilder<TaskDbContext>().UseSqlServer(connectionString).Options;
        await using var db = new TaskDbContext(options);
        await TestSqlServer.CreateDatabaseAsync(db);
        db.Tasks.Add(new TaskItem { Title = "one", Status = StatusType.ToDo });
        db.Tasks.Add(new TaskItem { Title = "two", Status = StatusType.ToDo });
        db.Groups.Add(new Group { Name = "nobody's" });
        await db.SaveChangesAsync();

        // Disposing the factory deletes the database.
        await using var factory = new HardenedApiFactory(new(AccountsOn) { ["ConnectionStrings:TaskTracker"] = connectionString });
        factory.CreateClient();

        string? warning = null;
        for (var tries = 0; tries < 100 && warning is null; tries++)
        {
            await Task.Delay(100);
            warning = factory.Logs.ToArray().FirstOrDefault(l => l.StartsWith("Warning:") && l.Contains("no owner"));
        }

        Assert.NotNull(warning);
        Assert.Contains("2 tasks, 1 groups and 0 milestones", warning);
        Assert.Contains("adopt-rows", warning);
    }
}
