using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TaskTracker.Api.Data;
using static TaskTracker.Tests.OwnerSeamTests;
using static TaskTracker.Tests.SharedSetup;

namespace TaskTracker.Tests;

/// <summary>Usernames, adding people to a project, and leaving it.</summary>
public class SharingTests
{
    private const string EmailC = "c@share.test";

    [Fact]
    public async Task A_username_is_checked_and_unique_and_sign_in_still_uses_the_email()
    {
        await using var s = await StartAsync();
        Assert.Equal(JsonValueKind.Null, (await JsonAsync(s.A, "/api/account/username")).GetProperty("username").ValueKind);

        foreach (var bad in new[] { "", "ab", "anna smith", "anna@example.test", new string('a', 31), "änna" })
            Assert.Equal(HttpStatusCode.BadRequest, (await s.A.PutAsJsonAsync("/api/account/username", new { username = bad })).StatusCode);
        await Ok(s.A.PutAsJsonAsync("/api/account/username", new { username = "Anna.v-2_b" }));
        await Ok(s.A.PutAsJsonAsync("/api/account/username", new { username = "Anna" }));

        Assert.Equal("Anna", (await JsonAsync(s.A, "/api/account/username")).GetProperty("username").GetString());
        var taken = await s.B.PutAsJsonAsync("/api/account/username", new { username = "anna" });
        Assert.Equal(HttpStatusCode.Conflict, taken.StatusCode);
        await SignedInAsync(s.Factory, EmailA);
    }

    [Fact]
    public async Task Sharing_without_a_username_of_your_own_is_refused()
    {
        await using var s = await StartAsync();
        await CreateUserAsync(s.Factory, EmailC);
        var c = await SignedInAsync(s.Factory, EmailC);
        await NameAsync(c, "carol");

        var response = await s.A.PutAsJsonAsync($"/api/groups/{s.Project}/members", new { username = "carol", coOwner = false });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Contains("Choose a username first.", await response.Content.ReadAsStringAsync());
        Assert.Empty(await NamesAsync(c, "/api/groups"));
    }

    [Fact]
    public async Task A_waiting_account_cannot_be_added_by_its_exact_username()
    {
        await using var s = await StartAsync();
        await CreateUserAsync(s.Factory, EmailC);
        await NameAsync(await SignedInAsync(s.Factory, EmailC), "carol");
        await NameAsync(s.A, "anna");
        await MakeWaitingAsync(s.Factory, EmailC);

        var response = await s.A.PutAsJsonAsync($"/api/groups/{s.Project}/members", new { username = "carol", coOwner = false });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("Nobody has the username carol.", await response.Content.ReadAsStringAsync());
        Assert.DoesNotContain("carol", await Text(s.A.GetAsync($"/api/groups/{s.Project}/members")));
    }

    [Fact]
    public async Task No_sharing_response_holds_an_email()
    {
        await using var s = await StartAsync();
        var carol = await ThreeAsync(s);

        var answers = new[]
        {
            await Text(s.A.PutAsJsonAsync($"/api/groups/{s.Project}/members", new { username = "carol", coOwner = false })),
            await Text(s.A.GetAsync($"/api/groups/{s.Project}/members")),
            await Text(s.B.GetAsync($"/api/groups/{s.Sub}/members")),
            await Text(carol.GetAsync($"/api/groups/{s.Project}/members")),
            await Text(carol.GetAsync("/api/groups")),
            await Text(s.A.GetAsync("/api/account/username")),
        };

        Assert.All(answers, answer => Assert.DoesNotContain("@share.test", answer));
        var members = await JsonAsync(s.B, $"/api/groups/{s.Project}/members");
        Assert.Equal((s.AId, "anna"), (members.GetProperty("owner").GetProperty("id").GetString(), members.GetProperty("owner").GetProperty("username").GetString()));
        Assert.Equal(["bert", "carol"], members.GetProperty("members").EnumerateArray().Select(m => m.GetProperty("username").GetString()));
        Assert.Equal(HttpStatusCode.NotFound, (await s.B.GetAsync($"/api/groups/{s.PrivateGroup}/members")).StatusCode);
    }

    [Fact]
    public async Task The_owner_and_co_owners_add_and_remove_members()
    {
        await using var s = await StartAsync();
        var carol = await ThreeAsync(s);
        var carolId = await IdAsync(s, "carol");

        await Forbidden(s.B.PutAsJsonAsync($"/api/groups/{s.Project}/members", new { username = "carol", coOwner = false }));
        await Ok(s.A.PutAsJsonAsync($"/api/groups/{s.Project}/members", new { username = "CAROL", coOwner = false }));
        Assert.Equal(["Project", "Sub"], await NamesAsync(carol, "/api/groups"));
        await Forbidden(s.B.DeleteAsync($"/api/groups/{s.Project}/members/{carolId}"));
        await Ok(s.A.DeleteAsync($"/api/groups/{s.Project}/members/{carolId}"));
        Assert.Empty(await NamesAsync(carol, "/api/groups"));

        await Ok(s.A.PutAsJsonAsync($"/api/groups/{s.Project}/members", new { username = "bert", coOwner = true }));
        await Ok(s.B.PutAsJsonAsync($"/api/groups/{s.Project}/members", new { username = "carol", coOwner = false }));
        await Ok(s.B.DeleteAsync($"/api/groups/{s.Project}/members/{carolId}"));
        Assert.Equal(HttpStatusCode.NotFound, (await s.A.DeleteAsync($"/api/groups/{s.Project}/members/{carolId}")).StatusCode);
        // A stranger learns nothing.
        Assert.Equal(HttpStatusCode.NotFound, (await carol.PutAsJsonAsync($"/api/groups/{s.Project}/members", new { username = "carol", coOwner = false })).StatusCode);
    }

    [Fact]
    public async Task Only_the_owner_makes_or_unmakes_a_co_owner()
    {
        await using var s = await StartAsync();
        await ThreeAsync(s);
        var members = $"/api/groups/{s.Project}/members";
        await Ok(s.A.PutAsJsonAsync(members, new { username = "bert", coOwner = true }));

        await Forbidden(s.B.PutAsJsonAsync(members, new { username = "carol", coOwner = true }));
        await Ok(s.A.PutAsJsonAsync(members, new { username = "carol", coOwner = true }));
        await Forbidden(s.B.PutAsJsonAsync(members, new { username = "carol", coOwner = false }));
        await Forbidden(s.B.DeleteAsync($"{members}/{await IdAsync(s, "carol")}"));
        await Ok(s.A.PutAsJsonAsync(members, new { username = "carol", coOwner = false }));
    }

    [Fact]
    public async Task Anyone_but_the_owner_can_leave()
    {
        await using var s = await StartAsync();

        var refused = await s.A.DeleteAsync($"/api/groups/{s.Project}/members/{s.AId}");
        Assert.Equal(HttpStatusCode.Conflict, refused.StatusCode);
        Assert.Contains("Hand the project over first.", await refused.Content.ReadAsStringAsync());

        await Ok(s.B.DeleteAsync($"/api/groups/{s.Project}/members/{s.BId}"));

        Assert.Empty(await TitlesAsync(s.B));
        Assert.Equal(["in project", "in subgroup", "private", "subtask"], await TitlesAsync(s.A));
    }

    [Fact]
    public async Task Nested_sharing_is_refused()
    {
        await using var s = await StartAsync();
        await ThreeAsync(s);
        var wrapper = await CreateAsync(s.A, "/api/groups", new { name = "Wrapper" });
        var inner = await CreateAsync(s.A, "/api/groups", new { name = "Inner", parentId = wrapper });
        await Ok(s.A.PutAsJsonAsync($"/api/groups/{inner}/members", new { username = "carol", coOwner = false }));

        foreach (var group in new[] { s.Sub, wrapper })
        {
            var response = await s.A.PutAsJsonAsync($"/api/groups/{group}/members", new { username = "carol", coOwner = false });
            Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
            Assert.Contains("shared", await response.Content.ReadAsStringAsync());
        }
    }

    [Fact]
    public async Task An_unknown_username_and_yourself_are_refused()
    {
        await using var s = await StartAsync();
        await ThreeAsync(s);
        await Ok(s.A.PutAsJsonAsync($"/api/groups/{s.Project}/members", new { username = "bert", coOwner = true }));

        foreach (var (who, name) in new[] { (s.A, "nobody"), (s.A, "anna"), (s.B, "bert"), (s.B, "anna"), (s.A, "a@share.test") })
        {
            var response = await who.PutAsJsonAsync($"/api/groups/{s.Project}/members", new { username = name, coOwner = false });
            Assert.True(response.StatusCode == HttpStatusCode.BadRequest, $"{name}: {(int)response.StatusCode}");
        }
    }

    [Fact]
    public async Task Leaving_removes_your_filings_and_nothing_else()
    {
        await using var s = await StartAsync();
        var mine = await CreateAsync(s.B, "/api/groups", new { name = "Friday plans" });
        await CreateAsync(s.B, "/api/tasks", new { title = "my own", groupIds = new[] { mine } });
        await Ok(s.B.PutAsJsonAsync($"/api/tasks/{s.InProject}/groups", new { groupIds = new[] { s.Project, mine } }));
        var other = await CreateAsync(s.A, "/api/groups", new { name = "Other" });
        var elsewhere = await CreateAsync(s.A, "/api/tasks", new { title = "elsewhere", groupIds = new[] { other } });
        await ShareAsync(s.Factory, other, s.BId);
        await Ok(s.B.PutAsJsonAsync($"/api/tasks/{elsewhere}/groups", new { groupIds = new[] { other, mine } }));

        await Ok(s.B.DeleteAsync($"/api/groups/{s.Project}/members/{s.BId}"));

        Assert.Equal(["elsewhere", "my own"], await TitlesAsync(s.B, $"?groupId={mine}"));
        using var scope = s.Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<TaskDbContext>();
        Assert.Equal([elsewhere], await db.Filings.Select(f => f.TaskId).ToListAsync());
        Assert.Equal(["elsewhere", "in project", "in subgroup", "private", "subtask"], await TitlesAsync(s.A));
    }

    [Fact]
    public async Task Sharing_answers_404_with_accounts_off()
    {
        await using var factory = await OwnerSeamTests.StartAsync(null);
        var http = KeyClient(factory);
        var group = await CreateAsync(http, "/api/groups", new { name = "g" });

        foreach (var request in new[]
        {
            http.GetAsync("/api/account/username"),
            http.PutAsJsonAsync("/api/account/username", new { username = "anna" }),
            http.GetAsync($"/api/groups/{group}/members"),
            http.PutAsJsonAsync($"/api/groups/{group}/members", new { username = "anna", coOwner = false }),
            http.DeleteAsync($"/api/groups/{group}/members/x"),
        })
            Assert.Equal(HttpStatusCode.NotFound, (await request).StatusCode);
    }

    [Fact]
    public async Task Handover_moves_the_groups_tasks_and_milestones_and_keeps_the_old_owner_as_co_owner()
    {
        await using var s = await StartAsync();
        var carol = await ThreeAsync(s);
        var keyed = new HttpRequestMessage(HttpMethod.Post, "/api/tasks")
        {
            Content = JsonContent.Create(new { title = "queued", groupIds = new[] { s.Project } }),
        };
        keyed.Headers.Add("Idempotency-Key", Guid.NewGuid().ToString());
        await Ok(s.A.SendAsync(keyed));
        var first = await CreateAsync(s.B, "/api/tasks", new { title = "bert's own" });
        var owner = $"/api/groups/{s.Project}/owner";

        await Forbidden(s.B.PostAsJsonAsync(owner, new { memberId = s.BId }));
        Assert.Equal(HttpStatusCode.NotFound, (await carol.PostAsJsonAsync(owner, new { memberId = s.BId })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await s.A.PostAsJsonAsync(owner, new { memberId = await IdAsync(s, "carol") })).StatusCode);

        await Ok(s.A.PostAsJsonAsync(owner, new { memberId = s.BId }));

        using var scope = s.Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<TaskDbContext>();
        var moved = new[] { s.InProject, s.Subtask, s.InSub };
        Assert.All(await db.Tasks.Where(t => moved.Contains(t.Id) || t.Title == "queued").ToListAsync(), t =>
        {
            Assert.Equal(s.BId, t.OwnerId);
            Assert.Null(t.ClientKey);
        });
        Assert.Equal([s.BId, s.BId], await db.Groups.Where(g => g.Id == s.Project || g.Id == s.Sub).Select(g => g.OwnerId).ToListAsync());
        Assert.Equal(s.BId, (await db.Milestones.SingleAsync(m => m.Id == s.Milestone)).OwnerId);
        Assert.Equal(s.AId, (await db.Tasks.SingleAsync(t => t.Id == s.PrivateTask)).OwnerId);
        // They go after what the new owner already had, in the order they were in.
        var order = (await db.Tasks.Where(t => t.OwnerId == s.BId && t.ParentId == null).OrderBy(t => t.Rank).Select(t => t.Id).ToListAsync());
        Assert.Equal([first, s.InProject, s.InSub], order.Take(3));

        Assert.Equal("owner", (await JsonAsync(s.B, $"/api/groups/{s.Project}")).GetProperty("shared").GetProperty("role").GetString());
        Assert.Equal("coOwner", (await JsonAsync(s.A, $"/api/groups/{s.Project}")).GetProperty("shared").GetProperty("role").GetString());
        var members = await JsonAsync(s.A, $"/api/groups/{s.Project}/members");
        Assert.Equal("bert", members.GetProperty("owner").GetProperty("username").GetString());
        var only = Assert.Single(members.GetProperty("members").EnumerateArray());
        Assert.Equal(("anna", true), (only.GetProperty("username").GetString(), only.GetProperty("coOwner").GetBoolean()));
    }

    [Fact]
    public async Task Handover_cuts_every_connection_that_leaves_the_project()
    {
        await using var s = await StartAsync();
        var carol = await ThreeAsync(s);
        await Ok(s.A.PutAsJsonAsync($"/api/groups/{s.Project}/members", new { username = "carol", coOwner = false }));
        var carols = await CreateAsync(carol, "/api/groups", new { name = "carol's" });
        await Ok(carol.PutAsJsonAsync($"/api/tasks/{s.InProject}/groups", new { groupIds = new[] { s.Project, carols } }));

        var parent = await CreateAsync(s.A, "/api/tasks", new { title = "outer parent", groupIds = new[] { s.PrivateGroup } });
        var child = await CreateAsync(s.A, "/api/tasks", new { title = "child in project", parentId = parent, groupIds = new[] { s.Project } });
        var secret = await CreateAsync(s.A, "/api/milestones", new { name = "secret", groupId = s.PrivateGroup });
        await Ok(s.A.PutAsJsonAsync($"/api/tasks/{s.InProject}/groups", new { groupIds = new[] { s.Project, s.PrivateGroup } }));
        await Ok(s.A.PutAsJsonAsync($"/api/tasks/{s.InProject}/blocked-by", new { blockedBy = new[] { s.PrivateTask } }));
        await Ok(s.A.PutAsJsonAsync($"/api/tasks/{s.PrivateTask}/blocked-by", new { blockedBy = new[] { s.InSub } }));
        await Ok(s.A.PatchAsJsonAsync($"/api/tasks/{s.InSub}", new { linkedTaskId = s.PrivateTask, milestoneId = secret }));
        await Ok(s.A.PutAsJsonAsync($"/api/milestones/{secret}", new { name = "secret", groupId = s.PrivateGroup, finishTaskId = s.InSub }));
        var finish = await CreateAsync(s.A, "/api/tasks",
            new { title = "outer finish", milestoneId = s.Milestone, linkedTaskId = child });
        await Ok(s.A.PutAsJsonAsync($"/api/milestones/{s.Milestone}", new { name = "project milestone", groupId = s.Sub, finishTaskId = finish }));
        await Ok(s.A.PutAsJsonAsync($"/api/groups/{s.Project}", new { name = "Project", parentId = s.PrivateGroup }));
        var count = (await TitlesAsync(s.A)).Count;

        await Ok(s.A.PostAsJsonAsync($"/api/groups/{s.Project}/owner", new { memberId = s.BId }));

        Assert.Empty(await CrossingAsync(s));
        using var scope = s.Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<TaskDbContext>();
        Assert.Equal(count, await db.Tasks.CountAsync());
        Assert.Null((await db.Groups.SingleAsync(g => g.Id == s.Project)).ParentId);
        Assert.Null((await db.Tasks.SingleAsync(t => t.Id == child)).ParentId);
        // What another member filed is theirs, and stays.
        Assert.Equal([carols], await db.Filings.Select(f => f.GroupId).ToListAsync());
    }

    [Fact]
    public async Task Handover_drops_the_names_of_milestones_that_stay_behind_from_the_history()
    {
        await using var s = await StartAsync();
        await ThreeAsync(s);
        var old = await CreateAsync(s.A, "/api/milestones", new { name = "stays behind", groupId = s.PrivateGroup });
        var next = await CreateAsync(s.A, "/api/milestones", new { name = "also private", groupId = s.PrivateGroup });
        await Ok(s.A.PutAsJsonAsync($"/api/tasks/{s.InProject}/milestone", new { milestoneId = old }));
        await Ok(s.A.PostAsJsonAsync($"/api/milestones/{old}/reach", new { moveOpenTasksTo = next }));
        var along = await CreateAsync(s.A, "/api/milestones", new { name = "comes along", groupId = s.Sub });
        await Ok(s.A.PutAsJsonAsync($"/api/tasks/{s.InSub}/milestone", new { milestoneId = along }));
        await Ok(s.A.PostAsJsonAsync($"/api/milestones/{along}/reach", new { moveOpenTasksTo = s.Milestone }));

        await Ok(s.A.PostAsJsonAsync($"/api/groups/{s.Project}/owner", new { memberId = s.BId }));

        var history = await Text(s.B.GetAsync($"/api/tasks/{s.InProject}/notes"));
        Assert.DoesNotContain("stays behind", history);
        Assert.Contains("Moved from its milestone when it was reached.", history);
        Assert.Contains("comes along", await Text(s.B.GetAsync($"/api/tasks/{s.InSub}/notes")));
    }

    [Fact]
    public async Task Handover_turns_the_new_owners_filings_into_memberships()
    {
        await using var s = await StartAsync();
        await ThreeAsync(s);
        var mine = await CreateAsync(s.B, "/api/groups", new { name = "Friday plans" });
        await Ok(s.B.PutAsJsonAsync($"/api/tasks/{s.InProject}/groups", new { groupIds = new[] { s.Project, mine } }));

        await Ok(s.A.PostAsJsonAsync($"/api/groups/{s.Project}/owner", new { memberId = s.BId }));

        Assert.Equal([s.Project, mine], await GroupIdsAsync(s.B, s.InProject));
        Assert.Equal([s.Project], await GroupIdsAsync(s.A, s.InProject));
        using var scope = s.Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<TaskDbContext>();
        Assert.Empty(await db.Filings.ToListAsync());
        Assert.True(await db.TaskGroups.AnyAsync(m => m.TaskId == s.InProject && m.GroupId == mine));
        Assert.Empty(await CrossingAsync(s));
    }

    [Theory]
    [InlineData("a clashing group name")]
    [InlineData("a task in two shared projects")]
    public async Task Handover_is_refused_and_changes_nothing(string because)
    {
        await using var s = await StartAsync();
        await ThreeAsync(s);
        if (because == "a clashing group name")
        {
            await CreateAsync(s.B, "/api/groups", new { name = "project" });
        }
        else
        {
            var other = await CreateAsync(s.A, "/api/groups", new { name = "Other" });
            await Ok(s.A.PutAsJsonAsync($"/api/groups/{other}/members", new { username = "carol", coOwner = false }));
            await Ok(s.A.PutAsJsonAsync($"/api/tasks/{s.InProject}/groups", new { groupIds = new[] { s.Project, other } }));
        }
        var before = await Text(s.A.GetAsync("/api/tasks")) + await Text(s.A.GetAsync("/api/groups"));

        var response = await s.A.PostAsJsonAsync($"/api/groups/{s.Project}/owner", new { memberId = s.BId });

        var text = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == HttpStatusCode.Conflict, $"{(int)response.StatusCode} {text}");
        Assert.Equal(before, await Text(s.A.GetAsync("/api/tasks")) + await Text(s.A.GetAsync("/api/groups")));
    }

    // Every row that points at a row of another account. A filing may: it is the one thing that does.
    private static async Task<List<string>> CrossingAsync(SharedSetup s)
    {
        using var scope = s.Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<TaskDbContext>();
        var tasks = await db.Tasks.AsNoTracking().ToDictionaryAsync(t => t.Id);
        var groups = await db.Groups.AsNoTracking().ToDictionaryAsync(g => g.Id);
        var milestones = await db.Milestones.AsNoTracking().ToDictionaryAsync(m => m.Id);
        var crossing = new List<string>();
        void Check(string what, string? one, string? other)
        {
            if (one != other) crossing.Add(what);
        }

        foreach (var task in tasks.Values)
        {
            if (task.ParentId is { } parent) Check($"parent of {task.Title}", task.OwnerId, tasks[parent].OwnerId);
            if (task.LinkedTaskId is { } linked) Check($"link of {task.Title}", task.OwnerId, tasks[linked].OwnerId);
            if (task.MilestoneId is { } aimed) Check($"milestone of {task.Title}", task.OwnerId, milestones[aimed].OwnerId);
        }
        foreach (var d in await db.Dependencies.AsNoTracking().ToListAsync())
            Check($"blocker of {tasks[d.TaskId].Title}", tasks[d.TaskId].OwnerId, tasks[d.BlockedById].OwnerId);
        foreach (var m in await db.TaskGroups.AsNoTracking().ToListAsync())
            Check($"group of {tasks[m.TaskId].Title}", tasks[m.TaskId].OwnerId, groups[m.GroupId].OwnerId);
        foreach (var group in groups.Values)
            if (group.ParentId is { } above) Check($"parent of group {group.Name}", group.OwnerId, groups[above].OwnerId);
        foreach (var milestone in milestones.Values)
        {
            if (milestone.GroupId is { } home) Check($"group of milestone {milestone.Name}", milestone.OwnerId, groups[home].OwnerId);
            if (milestone.FinishTaskId is { } finish) Check($"finish of milestone {milestone.Name}", milestone.OwnerId, tasks[finish].OwnerId);
        }
        return crossing;
    }

    // anna (A, the owner), bert (B, a member) and a third account carol with no part in anything yet.
    // An account with a username, written directly: nothing here signs in as it.
    private static async Task NamedAsync(SharedSetup s, string username, DateTimeOffset? lockedUntil = null)
    {
        var id = await CreateUserAsync(s.Factory, $"{username.ToLowerInvariant()}@share.test");
        await WriteAsync(s.Factory, db =>
        {
            var user = db.Users.Single(u => u.Id == id);
            user.Handle = username;
            user.LockoutEnd = lockedUntil;
        });
    }

    private static async Task<IEnumerable<string>> FoundAsync(HttpClient http, int group, string? search) =>
        (await JsonAsync(http, $"/api/groups/{group}/members/candidates" + (search is null ? "" : $"?search={Uri.EscapeDataString(search)}")))
            .EnumerateArray().Select(name => name.GetString()!).ToList();

    [Fact]
    public async Task Searching_finds_who_can_be_added_by_a_part_of_their_username()
    {
        await using var s = await StartAsync();
        await NameAsync(s.A, "cara");
        await NameAsync(s.B, "carlos");
        await NamedAsync(s, "oscar");
        await NamedAsync(s, "carol");
        await NamedAsync(s, "Carl");
        await NamedAsync(s, "carmen", DateTimeOffset.MaxValue); // disabled
        await NamedAsync(s, "carin", DateTimeOffset.UtcNow.AddMinutes(5)); // locked by wrong passwords only
        await NamedAsync(s, "bert");

        // Not yourself (the owner), not the member, not a disabled account; those starting with it come first.
        Assert.Equal(["carin", "Carl", "carol", "oscar"], await FoundAsync(s.A, s.Project, " CAR "));
        Assert.Equal(["carin", "Carl", "carol", "oscar"], await FoundAsync(s.A, s.Sub, "car"));
        Assert.Empty(await FoundAsync(s.A, s.Project, "nobody"));
    }

    [Fact]
    public async Task People_can_be_searched_before_there_is_a_group()
    {
        await using var s = await StartAsync();
        await NameAsync(s.A, "cara");
        await NameAsync(s.B, "carlos");
        await NamedAsync(s, "oscar");
        await NamedAsync(s, "carol");
        await NamedAsync(s, "carmen", DateTimeOffset.MaxValue); // disabled
        await CreateUserAsync(s.Factory, EmailC);
        await NameAsync(await SignedInAsync(s.Factory, EmailC), "carwait");
        await MakeWaitingAsync(s.Factory, EmailC);

        // Not yourself, not a disabled or waiting account; those starting with it come first.
        var found = await JsonAsync(s.A, "/api/account/people?search=%20CAR%20");
        Assert.Equal(["carlos", "carol", "oscar"], found.EnumerateArray().Select(name => name.GetString()));
        foreach (var short_ in new[] { "", "?search=c", "?search=%20%20c%20" })
            Assert.Empty((await JsonAsync(s.A, "/api/account/people" + short_)).EnumerateArray());
        Assert.Empty((await JsonAsync(s.A, "/api/account/people?search=%40share.test")).EnumerateArray());
    }

    [Fact]
    public async Task A_search_needs_two_characters_and_takes_them_literally()
    {
        await using var s = await StartAsync();
        await NamedAsync(s, "carol");
        await NamedAsync(s, "c_rew");

        foreach (var short_ in new[] { null, "", "c", "  c  " })
            Assert.Empty(await FoundAsync(s.A, s.Project, short_));
        Assert.Equal(["c_rew"], await FoundAsync(s.A, s.Project, "c_"));
        Assert.Empty(await FoundAsync(s.A, s.Project, "c%"));
    }

    [Fact]
    public async Task A_search_shows_at_most_eight_and_never_an_email()
    {
        await using var s = await StartAsync();
        for (var i = 1; i <= 9; i++)
            await NamedAsync(s, $"dave{i}");

        Assert.Equal(8, (await FoundAsync(s.A, s.Project, "dave")).Count());
        Assert.Empty(await FoundAsync(s.A, s.Project, "@share.test"));
        Assert.DoesNotContain("@share.test", await Text(s.A.GetAsync($"/api/groups/{s.Project}/members/candidates?search=dave")));
    }

    private static async Task<HttpClient> ThreeAsync(SharedSetup s)
    {
        await CreateUserAsync(s.Factory, EmailC);
        var carol = await SignedInAsync(s.Factory, EmailC);
        await NameAsync(s.A, "anna");
        await NameAsync(s.B, "bert");
        await NameAsync(carol, "carol");
        return carol;
    }

    private static Task NameAsync(HttpClient http, string username) =>
        Ok(http.PutAsJsonAsync("/api/account/username", new { username }));

    private static async Task<string> IdAsync(SharedSetup s, string username)
    {
        using var scope = s.Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<TaskDbContext>();
        return await db.Users.Where(u => u.Handle == username).Select(u => u.Id).SingleAsync();
    }

    private static async Task<string> Text(Task<HttpResponseMessage> request) => await (await request).Content.ReadAsStringAsync();

    private static async Task Ok(Task<HttpResponseMessage> request)
    {
        var response = await request;
        Assert.True(response.IsSuccessStatusCode,
            $"{response.RequestMessage!.Method} {response.RequestMessage.RequestUri}: {(int)response.StatusCode} {await response.Content.ReadAsStringAsync()}");
    }

    private static async Task Forbidden(Task<HttpResponseMessage> request)
    {
        var response = await request;
        Assert.True(response.StatusCode == HttpStatusCode.Forbidden, $"{(int)response.StatusCode} {await response.Content.ReadAsStringAsync()}");
    }
}
