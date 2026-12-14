using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TaskTracker.Api.Data;
using TaskTracker.Api.Model;
using static TaskTracker.Tests.OwnerSeamTests;
using static TaskTracker.Tests.HiddenRefs;
using static TaskTracker.Tests.SharedSetup;

namespace TaskTracker.Tests;

/// <summary>What a member of a shared project reads, and what they still don't.</summary>
public class SharedReadTests
{
    [Fact]
    public async Task A_member_reads_the_project_its_subgroups_subtasks_and_milestones_and_nothing_else()
    {
        await using var s = await StartAsync();

        Assert.Equal(["in project", "in subgroup", "subtask"], await TitlesAsync(s.B));
        Assert.Equal(["Project", "Sub"], await NamesAsync(s.B, "/api/groups"));
        Assert.Equal(["project milestone"], await NamesAsync(s.B, "/api/milestones"));
        Assert.Equal(HttpStatusCode.OK, (await s.B.GetAsync($"/api/tasks/{s.InProject}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await s.B.GetAsync($"/api/tasks/{s.PrivateTask}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await s.B.GetAsync($"/api/groups/{s.PrivateGroup}")).StatusCode);
        // The owner reads what they always did.
        Assert.Equal(["in project", "in subgroup", "private", "subtask"], await TitlesAsync(s.A));
    }

    [Fact]
    public async Task A_task_says_which_shared_projects_it_is_in_also_through_its_parent()
    {
        await using var s = await StartAsync();
        var other = await CreateAsync(s.A, "/api/groups", new { name = "Other" });
        await ShareAsync(s.Factory, other, s.BId);
        await s.A.PutAsJsonAsync($"/api/tasks/{s.InSub}/groups", new { groupIds = new[] { s.Sub, other } });

        async Task<List<int>> Projects(HttpClient who, int task) => Ints(await JsonAsync(who, $"/api/tasks/{task}"), "projectIds");

        Assert.Equal([s.Project], await Projects(s.B, s.InProject));
        // The subtask is in no group of its own.
        Assert.Equal([s.Project], await Projects(s.B, s.Subtask));
        Assert.Equal([s.Project, other], await Projects(s.B, s.InSub));
        Assert.Equal([s.Project], await Projects(s.A, s.InProject));
        Assert.Empty(await Projects(s.A, s.PrivateTask));

        // Someone in only one of the two is told of that one.
        await s.RemoveMemberAsync(other, s.BId);
        Assert.Equal([s.Project], await Projects(s.B, s.InSub));
    }

    [Fact]
    public async Task A_member_sees_only_the_memberships_of_a_shared_task_that_are_in_the_project()
    {
        await using var s = await StartAsync();
        await s.A.PutAsJsonAsync($"/api/tasks/{s.InProject}/groups", new { groupIds = new[] { s.Project, s.PrivateGroup } });

        Assert.Equal([s.Project], await GroupIdsAsync(s.B, s.InProject));
        Assert.Equal([s.Project, s.PrivateGroup], await GroupIdsAsync(s.A, s.InProject));
    }

    [Fact]
    public async Task A_filing_is_listed_and_counted_for_the_person_who_filed_it_only()
    {
        await using var s = await StartAsync();
        var mine = await CreateAsync(s.B, "/api/groups", new { name = "Friday plans" });
        await s.FileAsync(s.InProject, mine);

        // The subtask comes along.
        Assert.Equal(["in project", "subtask"], await TitlesAsync(s.B, $"?groupId={mine}"));
        var group = await JsonAsync(s.B, $"/api/groups/{mine}");
        Assert.Equal((1, 2), (group.GetProperty("taskCount").GetInt32(), group.GetProperty("totalTaskCount").GetInt32()));
        Assert.Equal(HttpStatusCode.NotFound, (await s.A.GetAsync($"/api/groups/{mine}")).StatusCode);
        Assert.Empty(await TitlesAsync(s.A, $"?groupId={mine}"));
        Assert.Equal([s.Project, mine], await GroupIdsAsync(s.B, s.InProject));
        Assert.Equal([s.Project], await GroupIdsAsync(s.A, s.InProject));
    }

    [Fact]
    public async Task Hidden_parent_blocker_link_milestone_and_finish_task_are_blanked_and_counted()
    {
        await using var s = await StartAsync();
        var h = await HiddenRefs.AddAsync(s);

        var listed = (await JsonAsync(s.B, "/api/tasks")).GetProperty("items").EnumerateArray()
            .Single(t => t.GetProperty("id").GetInt32() == h.Task);
        foreach (var task in new[] { listed, await JsonAsync(s.B, $"/api/tasks/{h.Task}") })
        {
            Assert.Equal("member", task.GetProperty("access").GetString());
            Assert.Equal(JsonValueKind.Null, task.GetProperty("parentId").ValueKind);
            Assert.Equal(JsonValueKind.Null, task.GetProperty("linkedTaskId").ValueKind);
            Assert.Equal(JsonValueKind.Null, task.GetProperty("milestoneId").ValueKind);
            Assert.Equal([s.InSub], Ints(task, "blockedBy"));
            Assert.Equal(1, task.GetProperty("hiddenBlockers").GetInt32());
            Assert.True(task.GetProperty("hiddenParent").GetBoolean());
            Assert.True(task.GetProperty("hiddenLink").GetBoolean());
            Assert.True(task.GetProperty("hiddenMilestone").GetBoolean());
            Assert.True(task.GetProperty("blocked").GetBoolean());
        }
        // A task of the owner's that this one blocks is not named either.
        Assert.Empty(Ints(await JsonAsync(s.B, $"/api/tasks/{s.InSub}"), "blocking").Except([h.Task]));
        Assert.Empty(Ints(await JsonAsync(s.B, $"/api/tasks/{h.Task}"), "blocking"));

        var milestones = (await JsonAsync(s.B, "/api/milestones")).EnumerateArray().ToList();
        foreach (var milestone in new[] { milestones.Single(), await JsonAsync(s.B, $"/api/milestones/{s.Milestone}") })
        {
            Assert.Equal(JsonValueKind.Null, milestone.GetProperty("finishTaskId").ValueKind);
            Assert.Equal(JsonValueKind.Null, milestone.GetProperty("finishTaskTitle").ValueKind);
            Assert.True(milestone.GetProperty("hiddenFinishTask").GetBoolean());
        }
    }

    [Fact]
    public async Task The_owner_sees_everything_unblanked()
    {
        await using var s = await StartAsync();
        var h = await HiddenRefs.AddAsync(s);

        var task = await JsonAsync(s.A, $"/api/tasks/{h.Task}");
        Assert.Equal("owner", task.GetProperty("access").GetString());
        Assert.Equal(h.Parent, task.GetProperty("parentId").GetInt32());
        Assert.Equal(s.PrivateTask, task.GetProperty("linkedTaskId").GetInt32());
        Assert.Equal(h.Milestone, task.GetProperty("milestoneId").GetInt32());
        Assert.Equal([s.InSub, s.PrivateTask], Ints(task, "blockedBy").Order());
        Assert.Equal(0, task.GetProperty("hiddenBlockers").GetInt32());
        Assert.False(task.GetProperty("hiddenParent").GetBoolean());
        Assert.False(task.GetProperty("hiddenLink").GetBoolean());
        Assert.False(task.GetProperty("hiddenMilestone").GetBoolean());
        var milestone = await JsonAsync(s.A, $"/api/milestones/{s.Milestone}");
        Assert.Equal(h.Finish, milestone.GetProperty("finishTaskId").GetInt32());
        Assert.False(milestone.GetProperty("hiddenFinishTask").GetBoolean());
        Assert.Equal(JsonValueKind.Null, (await JsonAsync(s.A, $"/api/tasks/{s.PrivateTask}")).GetProperty("access").ValueKind);
    }

    [Fact]
    public async Task Filtering_by_a_hidden_parent_or_milestone_finds_nothing()
    {
        await using var s = await StartAsync();
        var h = await HiddenRefs.AddAsync(s);

        foreach (var query in new[] { $"?parentId={h.Parent}", $"?milestoneId={h.Milestone}", $"?linkedTaskId={s.PrivateTask}" })
        {
            Assert.Empty(await TitlesAsync(s.B, query));
            Assert.Contains("hidden refs", await TitlesAsync(s.A, query));
        }
    }

    [Fact]
    public async Task The_blocked_filter_counts_a_blocker_the_reader_cannot_see()
    {
        await using var s = await StartAsync();
        await s.A.PutAsJsonAsync($"/api/tasks/{s.InProject}/blocked-by", new { blockedBy = new[] { s.PrivateTask } });

        Assert.Equal(["in project"], await TitlesAsync(s.B, "?blocked=true"));
        Assert.DoesNotContain("in project", await TitlesAsync(s.B, "?blocked=false"));

        // Once the hidden blocker is done it no longer counts.
        await s.A.PostAsync($"/api/tasks/{s.PrivateTask}/complete", null);

        Assert.Empty(await TitlesAsync(s.B, "?blocked=true"));
    }

    [Fact]
    public async Task A_shared_group_says_whose_it_is()
    {
        await using var s = await StartAsync();
        await WriteAsync(s.Factory, db => db.Users.Single(u => u.Id == s.AId).Handle = "anna");
        // The owner keeps the project inside a group of their own, which nobody else hears about.
        var moved = await s.A.PutAsJsonAsync($"/api/groups/{s.Project}", new { name = "Project", parentId = s.PrivateGroup });
        Assert.Equal(HttpStatusCode.OK, moved.StatusCode);
        var mine = await CreateAsync(s.B, "/api/groups", new { name = "Friday plans" });

        foreach (var id in new[] { s.Project, s.Sub })
        {
            var shared = (await JsonAsync(s.B, $"/api/groups/{id}")).GetProperty("shared");
            Assert.Equal(("member", "anna"), (shared.GetProperty("role").GetString(), shared.GetProperty("ownerName").GetString()));
        }
        var listed = (await JsonAsync(s.B, "/api/groups")).EnumerateArray().ToDictionary(g => g.GetProperty("id").GetInt32());
        Assert.Equal(JsonValueKind.Null, listed[s.Project].GetProperty("parentId").ValueKind);
        Assert.Equal(s.Project, listed[s.Sub].GetProperty("parentId").GetInt32());
        Assert.Equal(JsonValueKind.Null, listed[mine].GetProperty("shared").ValueKind);

        var ofOwner = await JsonAsync(s.A, $"/api/groups/{s.Project}");
        Assert.Equal(s.PrivateGroup, ofOwner.GetProperty("parentId").GetInt32());
        Assert.Equal("owner", ofOwner.GetProperty("shared").GetProperty("role").GetString());
        Assert.Equal(JsonValueKind.Null, (await JsonAsync(s.A, $"/api/groups/{s.PrivateGroup}")).GetProperty("shared").ValueKind);

        await WriteAsync(s.Factory, db => db.GroupMembers.Single(m => m.UserId == s.BId).CoOwner = true);

        Assert.Equal("coOwner", (await JsonAsync(s.B, $"/api/groups/{s.Project}")).GetProperty("shared").GetProperty("role").GetString());
    }

    [Fact]
    public async Task A_filing_disappears_when_access_does()
    {
        await using var s = await StartAsync();
        var mine = await CreateAsync(s.B, "/api/groups", new { name = "Friday plans" });
        await s.FileAsync(s.InProject, mine);

        await s.RemoveMemberAsync(s.Project, s.BId);

        Assert.Empty(await TitlesAsync(s.B, $"?groupId={mine}"));
        Assert.Equal(0, (await JsonAsync(s.B, $"/api/groups/{mine}")).GetProperty("totalTaskCount").GetInt32());
    }

    [Fact]
    public async Task Sharing_a_group_later_does_not_show_tasks_others_filed_in_it()
    {
        await using var s = await StartAsync();
        var mine = await CreateAsync(s.B, "/api/groups", new { name = "Friday plans" });
        await s.FileAsync(s.InProject, mine);
        var cId = await CreateUserAsync(s.Factory, "c@share.test");
        var c = await SignedInAsync(s.Factory, "c@share.test");

        await ShareAsync(s.Factory, mine, cId);

        Assert.Equal(["Friday plans"], await NamesAsync(c, "/api/groups"));
        Assert.Empty(await TitlesAsync(c));
    }

    [Fact]
    public async Task A_hidden_open_blocker_still_makes_the_task_blocked()
    {
        await using var s = await StartAsync();
        await s.A.PutAsJsonAsync($"/api/tasks/{s.InProject}/blocked-by", new { blockedBy = new[] { s.PrivateTask } });

        Assert.True((await JsonAsync(s.B, $"/api/tasks/{s.InProject}")).GetProperty("blocked").GetBoolean());
    }

    [Fact]
    public async Task The_calendar_feed_includes_shared_tasks()
    {
        await using var s = await StartAsync();
        foreach (var (title, group) in new[] { ("shared date", s.Project), ("private date", s.PrivateGroup) })
            await CreateAsync(s.A, "/api/tasks", new { title, groupIds = new[] { group }, dueDate = "2027-01-05T12:00:00" });
        var made = await s.B.PostAsync("/api/calendar/token", null);
        var token = JsonDocument.Parse(await made.Content.ReadAsStringAsync()).RootElement.GetProperty("token").GetString();
        var anonymous = s.Factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });

        var feed = await anonymous.GetStringAsync($"/api/calendar/feed/{token}.ics");

        Assert.Contains("shared date", feed);
        Assert.DoesNotContain("private date", feed);
    }

    [Fact]
    public async Task A_removed_member_reads_nothing_at_the_next_request()
    {
        await using var s = await StartAsync();

        await s.RemoveMemberAsync(s.Project, s.BId);

        Assert.Empty(await TitlesAsync(s.B));
        Assert.Equal(HttpStatusCode.NotFound, (await s.B.GetAsync($"/api/tasks/{s.InProject}")).StatusCode);
    }

    [Theory]
    [InlineData("device token")]
    [InlineData("API key")]
    public async Task A_shared_project_is_read_with_every_credential(string credential)
    {
        await using var s = await StartAsync();
        var client = s.Factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });
        if (credential == "API key")
        {
            client.DefaultRequestHeaders.Add("X-Api-Key", KeyOfB);
        }
        else
        {
            var signIn = await client.PostAsJsonAsync("/api/account/device", new { email = EmailB, password = Password });
            var token = (await signIn.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("token").GetString();
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        Assert.Equal(["in project", "in subgroup", "subtask"], await TitlesAsync(client));
    }
}

/// <summary>
/// A shared task whose parent, link, milestone and one of two blockers are the owner's alone, and a project milestone
/// finished by a task the member can't see.
/// </summary>
internal sealed record HiddenRefs(int Task, int Parent, int Milestone, int Finish)
{
    public static async Task<HiddenRefs> AddAsync(SharedSetup s)
    {
        var parent = await CreateAsync(s.A, "/api/tasks", new { title = "private parent", groupIds = new[] { s.PrivateGroup } });
        var milestone = await CreateAsync(s.A, "/api/milestones", new { name = "private milestone", groupId = s.PrivateGroup });
        var task = await CreateAsync(s.A, "/api/tasks", new
        {
            title = "hidden refs",
            groupIds = new[] { s.Project },
            parentId = parent,
            linkedTaskId = s.PrivateTask,
            milestoneId = milestone,
            blockedBy = new[] { s.PrivateTask, s.InSub },
        });
        var finish = await CreateAsync(s.A, "/api/tasks", new { title = "private finish", milestoneId = s.Milestone });
        var updated = await s.A.PutAsJsonAsync($"/api/milestones/{s.Milestone}",
            new { name = "project milestone", groupId = s.Sub, status = "Planned", finishTaskId = finish });
        Assert.True(updated.IsSuccessStatusCode, await updated.Content.ReadAsStringAsync());
        // The owner's own task waiting on the shared one.
        var blocked = await s.A.PutAsJsonAsync($"/api/tasks/{s.PrivateTask}/blocked-by", new { blockedBy = new[] { s.Subtask } });
        Assert.True(blocked.IsSuccessStatusCode, await blocked.Content.ReadAsStringAsync());
        return new HiddenRefs(task, parent, milestone, finish);
    }

    public static List<int> Ints(JsonElement element, string name) =>
        element.GetProperty(name).EnumerateArray().Select(x => x.GetInt32()).ToList();
}

/// <summary>
/// Two accounts: A owns a project (a group with a subgroup, a task in each, a subtask and a milestone) and keeps a
/// private group with a task in it. B is a member of the project.
/// </summary>
internal sealed class SharedSetup : IAsyncDisposable
{
    public const string EmailA = "a@share.test";
    public const string EmailB = "b@share.test";
    public const string KeyOfB = "the-key-of-b";

    public required HardenedApiFactory Factory { get; init; }
    public required HttpClient A { get; init; }
    public required HttpClient B { get; init; }
    public string AId { get; private init; } = "";
    public string BId { get; private init; } = "";
    public int Project { get; private set; }
    public int Sub { get; private set; }
    public int InProject { get; private set; }
    public int Subtask { get; private set; }
    public int InSub { get; private set; }
    public int Milestone { get; private set; }
    public int PrivateGroup { get; private set; }
    public int PrivateTask { get; private set; }

    public static async Task<SharedSetup> StartAsync()
    {
        var factory = await OwnerSeamTests.StartAsync(new(AccountsOn) { ["Auth:ApiKeys"] = $"{EmailB}={KeyOfB}" });
        var aId = await CreateUserAsync(factory, EmailA);
        var bId = await CreateUserAsync(factory, EmailB);
        var setup = new SharedSetup
        {
            Factory = factory,
            A = await SignedInAsync(factory, EmailA),
            B = await SignedInAsync(factory, EmailB),
            AId = aId,
            BId = bId,
        };
        var a = setup.A;
        setup.Project = await CreateAsync(a, "/api/groups", new { name = "Project" });
        setup.Sub = await CreateAsync(a, "/api/groups", new { name = "Sub", parentId = setup.Project });
        setup.InProject = await CreateAsync(a, "/api/tasks", new { title = "in project", groupIds = new[] { setup.Project } });
        setup.Subtask = await CreateAsync(a, "/api/tasks", new { title = "subtask", parentId = setup.InProject });
        setup.InSub = await CreateAsync(a, "/api/tasks", new { title = "in subgroup", groupIds = new[] { setup.Sub } });
        setup.Milestone = await CreateAsync(a, "/api/milestones", new { name = "project milestone", groupId = setup.Sub });
        setup.PrivateGroup = await CreateAsync(a, "/api/groups", new { name = "Private" });
        setup.PrivateTask = await CreateAsync(a, "/api/tasks", new { title = "private", groupIds = new[] { setup.PrivateGroup } });
        await ShareAsync(factory, setup.Project, bId);
        return setup;
    }

    public async ValueTask DisposeAsync() => await Factory.DisposeAsync();

    // Written directly: the endpoints for sharing have their own tests.
    public static Task ShareAsync(HardenedApiFactory factory, int groupId, string userId, bool coOwner = false) =>
        WriteAsync(factory, db => db.GroupMembers.Add(new GroupMember { GroupId = groupId, UserId = userId, CoOwner = coOwner }));

    public Task RemoveMemberAsync(int groupId, string userId) =>
        WriteAsync(Factory, db => db.GroupMembers.Remove(new GroupMember { GroupId = groupId, UserId = userId }));

    public Task FileAsync(int taskId, int groupId) =>
        WriteAsync(Factory, db => db.Filings.Add(new TaskFiling { TaskId = taskId, GroupId = groupId }));

    public static async Task WriteAsync(HardenedApiFactory factory, Action<TaskDbContext> change)
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<TaskDbContext>();
        change(db);
        await db.SaveChangesAsync();
    }

    public static async Task<JsonElement> JsonAsync(HttpClient http, string path)
    {
        var response = await http.GetAsync(path);
        var text = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == HttpStatusCode.OK, $"{path}: {response.StatusCode} {text}");
        return JsonDocument.Parse(text).RootElement.Clone();
    }

    public static async Task<List<string>> TitlesAsync(HttpClient http, string query = "") =>
        (await JsonAsync(http, "/api/tasks" + query)).GetProperty("items").EnumerateArray()
            .Select(t => t.GetProperty("title").GetString()!).Order(StringComparer.Ordinal).ToList();

    public static async Task<List<string>> NamesAsync(HttpClient http, string path) =>
        (await JsonAsync(http, path)).EnumerateArray()
            .Select(x => x.GetProperty("name").GetString()!).Order(StringComparer.Ordinal).ToList();

    public static async Task<List<int>> GroupIdsAsync(HttpClient http, int taskId) =>
        (await JsonAsync(http, $"/api/tasks/{taskId}")).GetProperty("groupIds").EnumerateArray().Select(x => x.GetInt32()).ToList();
}
