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

namespace TaskTracker.Tests;

/// <summary>
/// Rows record the account that created them. What an account can see is in <see cref="AccountsIsolationTests"/>.
/// </summary>
public class OwnerSeamTests
{
    internal const string Password = "a long enough password";
    internal const string ApiKey = "owner-seam-key";

    internal static readonly Dictionary<string, string?> AccountsOn = new()
    {
        ["Auth:Accounts:Enabled"] = "true",
        ["Auth:LoginAttemptsPerMinute"] = "1000", // the test clients all share one address
    };

    internal static async Task<HardenedApiFactory> StartAsync(Dictionary<string, string?>? settings)
    {
        var factory = new HardenedApiFactory(settings);
        await factory.InitializeAsync();
        return factory;
    }

    internal static async Task<string> CreateUserAsync(HardenedApiFactory factory, string email)
    {
        using var scope = factory.Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        var user = new AppUser { UserName = email, Email = email };
        Assert.True((await users.CreateAsync(user, Password)).Succeeded);
        return user.Id;
    }

    /// <summary>Puts an account in the state a sign-up leaves it in: switched off, with the date it asked.</summary>
    internal static async Task MakeWaitingAsync(HardenedApiFactory factory, string email)
    {
        using var scope = factory.Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>();
        var user = (await users.FindByEmailAsync(email))!;
        user.RequestedAt = new DateTime(2026, 12, 14, 12, 0, 0);
        Assert.True((await users.SetLockoutEndDateAsync(user, DateTimeOffset.MaxValue)).Succeeded);
    }

    internal static async Task<HttpClient> SignedInAsync(HardenedApiFactory factory, string email)
    {
        var http = factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
        var login = await http.PostAsJsonAsync("/api/account/login?useCookies=true", new { email, password = Password });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        return http;
    }

    internal static HttpClient KeyClient(HardenedApiFactory factory)
    {
        var http = factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
        http.DefaultRequestHeaders.Add("X-Api-Key", ApiKey);
        return http;
    }

    internal static async Task<int> CreateAsync(HttpClient http, string path, object body)
    {
        var response = await http.PostAsJsonAsync(path, body);
        var text = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == HttpStatusCode.Created, text);
        using var document = JsonDocument.Parse(text);
        return document.RootElement.GetProperty("id").GetInt32();
    }

    private static async Task<(int Task, int Group, int Milestone)> CreateAllAsync(HttpClient http) =>
        (await CreateAsync(http, "/api/tasks", new { title = "t" }),
         await CreateAsync(http, "/api/groups", new { name = $"g-{Guid.NewGuid():N}" }),
         await CreateAsync(http, "/api/milestones", new { name = $"m-{Guid.NewGuid():N}" }));

    private static async Task<(string? Task, string? Group, string? Milestone)> OwnersAsync(
        HardenedApiFactory factory, (int Task, int Group, int Milestone) ids)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<TaskDbContext>();
        return (await db.Tasks.AsNoTracking().Where(t => t.Id == ids.Task).Select(t => t.OwnerId).SingleAsync(),
                await db.Groups.AsNoTracking().Where(g => g.Id == ids.Group).Select(g => g.OwnerId).SingleAsync(),
                await db.Milestones.AsNoTracking().Where(m => m.Id == ids.Milestone).Select(m => m.OwnerId).SingleAsync());
    }

    // Rows as they are left from before accounts were switched on.
    private static async Task<(int Task, int Group, int Milestone)> SeedUnownedAsync(HardenedApiFactory factory)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<TaskDbContext>();
        var task = new TaskItem { Title = "t", Status = StatusType.ToDo };
        var group = new Group { Name = "unowned" };
        var milestone = new Milestone { Name = "unowned", Status = MilestoneStatus.Planned };
        db.AddRange(task, group, milestone);
        await db.SaveChangesAsync();
        return (task.Id, group.Id, milestone.Id);
    }

    private static async Task<List<string?>> TaskOwnersAsync(HardenedApiFactory factory, IEnumerable<int> ids)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<TaskDbContext>();
        var list = ids.ToList();
        return await db.Tasks.AsNoTracking().Where(t => list.Contains(t.Id)).Select(t => t.OwnerId).ToListAsync();
    }

    [Fact]
    public async Task A_signed_in_user_owns_what_they_create()
    {
        await using var factory = await StartAsync(AccountsOn);
        var userId = await CreateUserAsync(factory, "a@owner.test");
        var http = await SignedInAsync(factory, "a@owner.test");

        var owners = await OwnersAsync(factory, await CreateAllAsync(http));

        Assert.Equal((userId, userId, userId), owners);
    }

    [Fact]
    public async Task An_api_key_call_is_owned_by_the_keys_account()
    {
        await using var factory = await StartAsync(new(AccountsOn) { ["Auth:ApiKeys"] = $"a@owner.test={ApiKey}" });
        var userId = await CreateUserAsync(factory, "a@owner.test");

        var owners = await OwnersAsync(factory, await CreateAllAsync(KeyClient(factory)));

        Assert.Equal((userId, userId, userId), owners);
    }

    [Fact]
    public async Task With_accounts_off_the_owner_is_null()
    {
        await using var factory = await StartAsync(null);

        var owners = await OwnersAsync(factory, await CreateAllAsync(factory.CreateClient()));

        Assert.Equal(((string?)null, (string?)null, (string?)null), owners);
    }

    [Fact]
    public async Task Import_and_copy_stamp_the_current_user()
    {
        await using var factory = await StartAsync(AccountsOn);
        var userId = await CreateUserAsync(factory, "a@owner.test");
        var http = await SignedInAsync(factory, "a@owner.test");

        var import = await http.PostAsJsonAsync("/api/tasks/import", new
        {
            createMissing = true,
            tasks = new object[]
            {
                new { title = "root", groups = new[] { "area/leaf" }, subtasks = new object[] { new { title = "child" } } },
            },
        });
        var importText = await import.Content.ReadAsStringAsync();
        Assert.True(import.StatusCode == HttpStatusCode.Created, importText);
        using (var document = JsonDocument.Parse(importText))
        {
            var ids = document.RootElement.GetProperty("items").EnumerateArray().Select(i => i.GetProperty("id").GetInt32()).ToList();
            Assert.Equal(2, ids.Count);
            Assert.All(await TaskOwnersAsync(factory, ids), owner => Assert.Equal(userId, owner));
        }
        using (var scope = factory.Services.CreateScope())
        {
            var groups = await scope.ServiceProvider.GetRequiredService<TaskDbContext>().Groups.AsNoTracking().ToListAsync();
            Assert.Equal(2, groups.Count);
            Assert.All(groups, g => Assert.Equal(userId, g.OwnerId));
        }

        var original = await CreateAsync(http, "/api/tasks", new { title = "template" });
        await CreateAsync(http, "/api/tasks", new { title = "template step", parentId = original });
        var copy = await http.PostAsync($"/api/tasks/{original}/copy", null);
        var copyText = await copy.Content.ReadAsStringAsync();
        Assert.True(copy.StatusCode == HttpStatusCode.Created, copyText);
        using var copyDocument = JsonDocument.Parse(copyText);
        var copyIds = copyDocument.RootElement.GetProperty("items").EnumerateArray().Select(i => i.GetProperty("id").GetInt32()).ToList();
        Assert.Equal(2, copyIds.Count);
        Assert.All(await TaskOwnersAsync(factory, copyIds), owner => Assert.Equal(userId, owner));
    }

    [Fact]
    public async Task OwnerId_is_never_in_a_response()
    {
        await using var factory = await StartAsync(AccountsOn);
        await CreateUserAsync(factory, "a@owner.test");
        var http = await SignedInAsync(factory, "a@owner.test");
        var ids = await CreateAllAsync(http);

        foreach (var path in new[] { $"/api/tasks/{ids.Task}", "/api/tasks", $"/api/groups/{ids.Group}", "/api/groups", $"/api/milestones/{ids.Milestone}", "/api/milestones" })
        {
            var response = await http.GetAsync(path);
            var text = await response.Content.ReadAsStringAsync();
            Assert.True(response.StatusCode == HttpStatusCode.OK, $"{path}: {text}");
            Assert.DoesNotContain("ownerid", text, StringComparison.OrdinalIgnoreCase);
        }
    }

    [Fact]
    public async Task own_existing_adopts_unowned_rows()
    {
        await using var factory = await StartAsync(AccountsOn);
        var other = await CreateUserAsync(factory, "other@owner.test");
        var otherClient = await SignedInAsync(factory, "other@owner.test");
        var unowned = await SeedUnownedAsync(factory);
        var owned = await CreateAllAsync(otherClient);

        // Without the flag nothing changes.
        Assert.Equal(0, await AccountTool.RunAsync(["create-user", "plain@owner.test"], new StringReader(Password + "\n"), new StringWriter(), factory.Services));
        Assert.Equal(((string?)null, (string?)null, (string?)null), await OwnersAsync(factory, unowned));

        var output = new StringWriter();
        var code = await AccountTool.RunAsync(["create-user", "e@f.test", "--own-existing"], new StringReader(Password + "\n"), output, factory.Services);

        Assert.Equal(0, code);
        using var scope = factory.Services.CreateScope();
        var newId = (await scope.ServiceProvider.GetRequiredService<UserManager<AppUser>>().FindByEmailAsync("e@f.test"))!.Id;
        Assert.Equal((newId, newId, newId), await OwnersAsync(factory, unowned));
        Assert.Equal((other, other, other), await OwnersAsync(factory, owned));
    }
}
