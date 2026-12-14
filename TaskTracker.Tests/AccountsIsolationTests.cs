using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TaskTracker.Api.Data;
using TaskTracker.Api.Infrastructure;
using TaskTracker.Api.Model;
using static TaskTracker.Tests.OwnerSeamTests;

namespace TaskTracker.Tests;

/// <summary>With accounts on, every account has a list of its own that no other account can see.</summary>
public class AccountsIsolationTests
{
    private const string UserA = "a@isolation.test";
    private const string UserB = "b@isolation.test";

    private sealed record Two(HardenedApiFactory Factory, string AId, string BId, HttpClient A, HttpClient B) : IAsyncDisposable
    {
        public async ValueTask DisposeAsync() => await Factory.DisposeAsync();
    }

    private static async Task<Two> StartTwoAsync()
    {
        var factory = await StartAsync(AccountsOn);
        var a = await CreateUserAsync(factory, UserA);
        var b = await CreateUserAsync(factory, UserB);
        return new Two(factory, a, b, await SignedInAsync(factory, UserA), await SignedInAsync(factory, UserB));
    }

    private static async Task<JsonElement> JsonAsync(HttpClient http, string path)
    {
        var response = await http.GetAsync(path);
        var text = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == HttpStatusCode.OK, $"{path}: {text}");
        using var document = JsonDocument.Parse(text);
        return document.RootElement.Clone();
    }

    private static int Count(JsonElement answer) =>
        (answer.ValueKind == JsonValueKind.Array ? answer : answer.GetProperty("items")).GetArrayLength();

    private static async Task<T> WithDbAsync<T>(HardenedApiFactory factory, Func<TaskDbContext, Task<T>> work)
    {
        using var scope = factory.Services.CreateScope();
        return await work(scope.ServiceProvider.GetRequiredService<TaskDbContext>());
    }

    [Fact]
    public async Task Another_account_sees_nothing()
    {
        await using var two = await StartTwoAsync();
        var group = await CreateAsync(two.A, "/api/groups", new { name = "Home" });
        await CreateAsync(two.A, "/api/milestones", new { name = "Release" });
        var task = await CreateAsync(two.A, "/api/tasks",
            new { title = "a's task", tags = new[] { "secret" }, groupIds = new[] { group }, dueDate = "2026-12-20T10:00:00" });
        await CreateAsync(two.A, $"/api/tasks/{task}/notes", new { body = "a's note" });

        foreach (var path in new[] { "/api/tasks", "/api/groups", "/api/milestones", "/api/tags" })
            Assert.Equal(0, Count(await JsonAsync(two.B, path)));

        foreach (var path in new[] { "", "/notes", "/completions", "/calendar.ics" })
        {
            Assert.Equal(HttpStatusCode.NotFound, (await two.B.GetAsync($"/api/tasks/{task}{path}")).StatusCode);
            Assert.Equal(HttpStatusCode.OK, (await two.A.GetAsync($"/api/tasks/{task}{path}")).StatusCode);
        }
    }

    [Fact]
    public async Task Rows_without_an_owner_are_invisible_when_accounts_are_on()
    {
        await using var two = await StartTwoAsync();
        var id = await WithDbAsync(two.Factory, async db =>
        {
            var task = new TaskItem { Title = "nobody's", Status = StatusType.ToDo };
            db.Tasks.Add(task);
            db.Groups.Add(new Group { Name = "nobody's" });
            await db.SaveChangesAsync();
            return task.Id;
        });

        Assert.Equal(0, Count(await JsonAsync(two.A, "/api/tasks")));
        Assert.Equal(0, Count(await JsonAsync(two.A, "/api/groups")));
        Assert.Equal(HttpStatusCode.NotFound, (await two.A.GetAsync($"/api/tasks/{id}")).StatusCode);
    }

    [Fact]
    public async Task A_context_without_a_request_sees_everything()
    {
        await using var two = await StartTwoAsync();
        await CreateAsync(two.A, "/api/tasks", new { title = "a's task" });
        await CreateAsync(two.B, "/api/tasks", new { title = "b's task" });

        Assert.Equal(2, await WithDbAsync(two.Factory, db => db.Tasks.CountAsync()));
    }

    private sealed class SignedInAs(string id) : ICurrentUser
    {
        public string? Id => id;
        public bool Restricted => true;
        public void ActAs(string? ownerId) { }
    }

    [Fact]
    public async Task Child_rows_are_filtered_too()
    {
        await using var two = await StartTwoAsync();
        await WithDbAsync(two.Factory, async db =>
        {
            var group = new Group { Name = "Home", OwnerId = two.AId };
            var blocker = new TaskItem { Title = "first", Status = StatusType.ToDo, OwnerId = two.AId };
            var task = new TaskItem { Title = "then", Status = StatusType.ToDo, OwnerId = two.AId };
            db.AddRange(group, blocker, task);
            await db.SaveChangesAsync();
            db.Add(new TaskGroup { TaskId = task.Id, GroupId = group.Id });
            db.Add(new TaskDependency { TaskId = task.Id, BlockedById = blocker.Id });
            db.Add(new TaskNote { TaskId = task.Id, Body = "note", CreatedAt = DateTime.Now });
            db.Add(new TaskCompletion { TaskId = task.Id, CompletedAt = DateTime.Now });
            return await db.SaveChangesAsync();
        });

        using var scope = two.Factory.Services.CreateScope();
        var options = scope.ServiceProvider.GetRequiredService<DbContextOptions<TaskDbContext>>();
        foreach (var (userId, expected) in new[] { (two.AId, 1), (two.BId, 0) })
        {
            await using var db = new TaskDbContext(options, currentUser: new SignedInAs(userId));
            Assert.Equal(expected, await db.Notes.CountAsync());
            Assert.Equal(expected, await db.Completions.CountAsync());
            Assert.Equal(expected, await db.TaskGroups.CountAsync());
            Assert.Equal(expected, await db.Dependencies.CountAsync());
        }
    }

    private static HttpClient Anonymous(HardenedApiFactory factory) =>
        factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });

    private static async Task<string> NewFeedAsync(HttpClient http)
    {
        var response = await http.PostAsync("/api/calendar/token", null);
        var text = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == HttpStatusCode.OK, text);
        using var document = JsonDocument.Parse(text);
        return $"/api/calendar/feed/{document.RootElement.GetProperty("token").GetString()}.ics";
    }

    [Fact]
    public async Task Each_account_has_its_own_calendar_feed()
    {
        await using var two = await StartTwoAsync();
        await CreateAsync(two.A, "/api/tasks", new { title = "dentist", dueDate = "2026-12-20T10:00:00" });
        await CreateAsync(two.B, "/api/tasks", new { title = "plumber", dueDate = "2026-12-21T10:00:00" });

        var feedA = await NewFeedAsync(two.A);
        var feedB = await NewFeedAsync(two.B);

        Assert.NotEqual(feedA, feedB);
        var anonymous = Anonymous(two.Factory);
        var a = await anonymous.GetStringAsync(feedA);
        var b = await anonymous.GetStringAsync(feedB);
        Assert.Contains("dentist", a);
        Assert.DoesNotContain("plumber", a);
        Assert.Contains("plumber", b);
        Assert.DoesNotContain("dentist", b);
        // Whose feed it is comes from the address, not from whoever happens to be signed in.
        Assert.Equal(a.Contains("dentist"), (await two.B.GetStringAsync(feedA)).Contains("dentist"));

        Assert.Equal(HttpStatusCode.NoContent, (await two.B.DeleteAsync("/api/calendar/token")).StatusCode);

        Assert.Equal(HttpStatusCode.NotFound, (await anonymous.GetAsync(feedB)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await anonymous.GetAsync(feedA)).StatusCode);
        Assert.True((await JsonAsync(two.A, "/api/calendar")).GetProperty("enabled").GetBoolean());
        Assert.False((await JsonAsync(two.B, "/api/calendar")).GetProperty("enabled").GetBoolean());
    }

    [Fact]
    public async Task A_feed_without_an_owner_is_404_when_accounts_are_on()
    {
        await using var two = await StartTwoAsync();
        const string token = "left-over-from-before-accounts";
        await WithDbAsync(two.Factory, db =>
        {
            db.CalendarFeeds.Add(new CalendarFeed
            {
                TokenHash = System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(token)),
                CreatedAt = DateTime.Now,
            });
            return db.SaveChangesAsync();
        });

        Assert.Equal(HttpStatusCode.NotFound, (await Anonymous(two.Factory).GetAsync($"/api/calendar/feed/{token}.ics")).StatusCode);
    }
}
