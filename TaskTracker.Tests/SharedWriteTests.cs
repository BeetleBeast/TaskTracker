using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TaskTracker.Api.Data;
using TaskTracker.Api.Hardening;
using static TaskTracker.Tests.OwnerSeamTests;
using static TaskTracker.Tests.SharedSetup;

namespace TaskTracker.Tests;

/// <summary>What a member of a shared project may write, and everything they may not.</summary>
public class SharedWriteTests
{
    [Fact]
    public async Task A_member_adds_edits_completes_cancels_and_comments_and_the_rows_belong_to_the_owner()
    {
        await using var s = await StartAsync();

        var added = await CreateAsync(s.B, "/api/tasks", new { title = "from b", groupIds = new[] { s.Project } });
        var under = await CreateAsync(s.B, "/api/tasks", new { title = "under it", parentId = added });
        Assert.Equal("member", (await JsonAsync(s.B, $"/api/tasks/{added}")).GetProperty("access").GetString());

        await Ok(s.B.PutAsJsonAsync($"/api/tasks/{added}", new { title = "renamed", status = "ToDo", groupIds = new[] { s.Sub } }));
        await Ok(s.B.PatchAsJsonAsync($"/api/tasks/{added}", new { priority = 5 }));
        await Ok(s.B.PutAsJsonAsync($"/api/tasks/{added}/links", new { links = new[] { new { url = "https://example.test" } } }));
        await Ok(s.B.PutAsJsonAsync($"/api/tasks/{added}/assignee", new { assignee = "Sam" }));
        await Ok(s.B.PutAsJsonAsync($"/api/tasks/{added}/milestone", new { milestoneId = s.Milestone }));
        await Ok(s.B.PutAsJsonAsync($"/api/tasks/{added}/blocked-by", new { blockedBy = new[] { s.InSub } }));
        await Ok(s.B.PutAsJsonAsync($"/api/tasks/{added}/blocked-by", new { blockedBy = Array.Empty<int>() }));
        await Ok(s.B.PostAsJsonAsync($"/api/tasks/{added}/move", new { position = "First" }));
        await Ok(s.B.PostAsync($"/api/tasks/{added}/start", null));
        await Ok(s.B.PostAsync($"/api/tasks/{under}/cancel", null));
        await Ok(s.B.PostAsync($"/api/tasks/{added}/complete", null));
        await Ok(s.B.PostAsync($"/api/tasks/{added}/reopen", null));
        Assert.Equal(HttpStatusCode.Created, (await s.B.PostAsJsonAsync($"/api/tasks/{added}/notes", new { body = "hello" })).StatusCode);

        Assert.Contains("hello", await s.A.GetStringAsync($"/api/tasks/{added}/notes"));
        Assert.Equal("renamed", (await JsonAsync(s.A, $"/api/tasks/{added}")).GetProperty("title").GetString());
        Assert.Equal([s.AId, s.AId], await OwnersAsync(s, added, under));
    }

    [Fact]
    public async Task A_repeating_task_completed_by_a_member_moves_on_in_the_owners_list()
    {
        await using var s = await StartAsync();
        var repeating = await CreateAsync(s.A, "/api/tasks",
            new { title = "water the plants", groupIds = new[] { s.Project }, dueDate = "2027-01-05T12:00:00", recurrence = "FREQ=DAILY" });

        await Ok(s.B.PostAsync($"/api/tasks/{repeating}/complete", null));

        var task = await JsonAsync(s.A, $"/api/tasks/{repeating}");
        Assert.Equal(("ToDo", "2027-01-06T12:00:00", 1),
            (task.GetProperty("status").GetString(), task.GetProperty("dueDate").GetString(), task.GetProperty("completionCount").GetInt32()));
        Assert.Equal(1, (await JsonAsync(s.B, $"/api/tasks/{repeating}/completions")).GetProperty("total").GetInt32());
    }

    [Fact]
    public async Task A_member_cannot_delete_a_task_a_co_owner_can()
    {
        await using var s = await StartAsync();

        Assert.Equal(HttpStatusCode.Forbidden, (await s.B.DeleteAsync($"/api/tasks/{s.InSub}")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await s.A.GetAsync($"/api/tasks/{s.InSub}")).StatusCode);

        await WriteAsync(s.Factory, db => db.GroupMembers.Single(m => m.UserId == s.BId).CoOwner = true);

        Assert.Equal(HttpStatusCode.NoContent, (await s.B.DeleteAsync($"/api/tasks/{s.InSub}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await s.A.GetAsync($"/api/tasks/{s.InSub}")).StatusCode);
    }

    [Fact]
    public async Task No_field_of_any_task_write_accepts_an_id_the_caller_cannot_see()
    {
        await using var s = await StartAsync();
        var milestone = await CreateAsync(s.A, "/api/milestones", new { name = "private milestone", groupId = s.PrivateGroup });
        int[] project = [s.Project];
        var before = await s.A.GetStringAsync($"/api/tasks/{s.InProject}");

        var hidden = new Dictionary<string, object>
        {
            ["parentId"] = s.PrivateTask,
            ["linkedTaskId"] = s.PrivateTask,
            ["milestoneId"] = milestone,
            ["groupIds"] = new[] { s.Project, s.PrivateGroup },
            ["blockedBy"] = new[] { s.PrivateTask },
        };
        foreach (var (field, value) in hidden)
        {
            var create = new Dictionary<string, object> { ["title"] = "sneaky", ["groupIds"] = project, [field] = value };
            await Refused(s.B.PostAsJsonAsync("/api/tasks", create), "create " + field);
            var put = new Dictionary<string, object> { ["title"] = "sneaky", ["status"] = "ToDo", ["groupIds"] = project, [field] = value };
            await Refused(s.B.PutAsJsonAsync($"/api/tasks/{s.InProject}", put), "put " + field);
            await Refused(s.B.PatchAsJsonAsync($"/api/tasks/{s.InProject}", new Dictionary<string, object> { [field] = value }), "patch " + field);
        }

        await Refused(s.B.PutAsJsonAsync($"/api/tasks/{s.InProject}/groups", new { groupIds = new[] { s.Project, s.PrivateGroup } }), "groups");
        await Refused(s.B.PutAsJsonAsync($"/api/tasks/{s.InProject}/milestone", new { milestoneId = milestone }), "milestone");
        await Refused(s.B.PutAsJsonAsync($"/api/tasks/{s.InProject}/blocked-by", new { blockedBy = new[] { s.PrivateTask } }), "blocked-by");
        await Refused(s.B.PostAsJsonAsync($"/api/tasks/{s.InProject}/move", new { before = s.PrivateTask }), "before");
        await Refused(s.B.PostAsJsonAsync($"/api/tasks/{s.InProject}/move", new { after = s.PrivateTask }), "after");
        await Refused(s.B.PostAsJsonAsync($"/api/tasks/{s.InSub}/complete", new { moveOpenTasksTo = milestone }), "moveOpenTasksTo");
        await Refused(s.B.PostAsJsonAsync($"/api/tasks/{s.InProject}/copy", new { parentId = s.PrivateTask }), "copy parentId");
        await Refused(s.B.PostAsJsonAsync($"/api/tasks/{s.InProject}/copy", new { milestoneId = milestone }), "copy milestoneId");
        await Refused(s.B.PostAsJsonAsync($"/api/tasks/{s.InProject}/copy", new { groupIds = new[] { s.PrivateGroup } }), "copy groupIds");
        await Refused(s.B.PostAsJsonAsync("/api/tasks/bulk/complete", new { ids = new[] { s.InSub, s.PrivateTask } }), "bulk ids");

        Assert.Equal(before, await s.A.GetStringAsync($"/api/tasks/{s.InProject}"));
        Assert.DoesNotContain("sneaky", await TitlesAsync(s.A));
        Assert.Equal("ToDo", (await JsonAsync(s.A, $"/api/tasks/{s.InSub}")).GetProperty("status").GetString());
    }

    [Fact]
    public async Task Own_and_shared_things_cannot_be_joined_either_way()
    {
        await using var s = await StartAsync();
        var group = await CreateAsync(s.B, "/api/groups", new { name = "mine" });
        var task = await CreateAsync(s.B, "/api/tasks", new { title = "my own", groupIds = new[] { group } });
        var milestone = await CreateAsync(s.B, "/api/milestones", new { name = "my milestone", groupId = group });

        await Refused(s.B.PatchAsJsonAsync($"/api/tasks/{task}", new { parentId = s.InProject }), "own parent");
        await Refused(s.B.PatchAsJsonAsync($"/api/tasks/{task}", new { linkedTaskId = s.InProject }), "own link");
        await Refused(s.B.PatchAsJsonAsync($"/api/tasks/{task}", new { milestoneId = s.Milestone }), "own milestone");
        await Refused(s.B.PatchAsJsonAsync($"/api/tasks/{task}", new { blockedBy = new[] { s.InProject } }), "own blocker");
        await Refused(s.B.PutAsJsonAsync($"/api/tasks/{task}/groups", new { groupIds = new[] { s.Project } }), "own group");
        await Refused(s.B.PostAsJsonAsync($"/api/tasks/{task}/move", new { before = s.InProject }), "own move");
        await Refused(s.B.PostAsJsonAsync($"/api/tasks/{task}/copy", new { parentId = s.InProject }), "own copy");

        await Refused(s.B.PatchAsJsonAsync($"/api/tasks/{s.InProject}", new { parentId = task }), "shared parent");
        await Refused(s.B.PatchAsJsonAsync($"/api/tasks/{s.InProject}", new { linkedTaskId = task }), "shared link");
        await Refused(s.B.PatchAsJsonAsync($"/api/tasks/{s.InProject}", new { milestoneId = milestone }), "shared milestone");
        await Refused(s.B.PatchAsJsonAsync($"/api/tasks/{s.InProject}", new { blockedBy = new[] { task } }), "shared blocker");
        await Refused(s.B.PostAsJsonAsync($"/api/tasks/{s.InProject}/move", new { after = task }), "shared move");
        await Refused(s.B.PostAsJsonAsync("/api/tasks", new { title = "joined", parentId = s.InProject, linkedTaskId = task }), "create");

        Assert.Equal([s.AId, s.BId], await OwnersAsync(s, s.InProject, task));
        Assert.Equal(JsonValueKind.Null, (await JsonAsync(s.B, $"/api/tasks/{task}")).GetProperty("parentId").ValueKind);
    }

    [Fact]
    public async Task A_refusal_never_names_a_hidden_task()
    {
        await using var s = await StartAsync();
        var secretMilestone = await CreateAsync(s.A, "/api/milestones", new { name = "Secret launch", groupId = s.PrivateGroup });
        var blocker = await CreateAsync(s.A, "/api/tasks", new { title = "Secret errand" });
        await Ok(s.A.PutAsJsonAsync($"/api/tasks/{s.InSub}/blocked-by", new { blockedBy = new[] { blocker } }));
        var finish = await CreateAsync(s.A, "/api/tasks", new { title = "ship it", groupIds = new[] { s.Project }, milestoneId = secretMilestone });
        var sibling = await CreateAsync(s.A, "/api/tasks", new { title = "Secret prep", milestoneId = secretMilestone });
        await Ok(s.A.PutAsJsonAsync($"/api/milestones/{secretMilestone}",
            new { name = "Secret launch", groupId = s.PrivateGroup, status = "Planned", finishTaskId = finish }));

        var refusals = new[]
        {
            await Detail(s.B.PostAsync($"/api/tasks/{s.InSub}/start", null)),
            await Detail(s.B.PostAsync($"/api/tasks/{s.InSub}/complete", null)),
            await Detail(s.B.PostAsJsonAsync("/api/tasks/bulk/complete", new { ids = new[] { s.InSub, finish } })),
            await Detail(s.B.PostAsync($"/api/tasks/{finish}/complete", null)),
            await Detail(s.B.PostAsJsonAsync($"/api/tasks/{finish}/complete", new { moveOpenTasksTo = s.Milestone })),
        };

        foreach (var refusal in refusals)
        {
            Assert.DoesNotContain("Secret", refusal);
            Assert.DoesNotContain($"tasks: {blocker}", refusal);
            Assert.DoesNotContain($"tasks: {sibling}", refusal);
            Assert.DoesNotContain($"({secretMilestone})", refusal);
        }
        Assert.Contains("a private task", refusals[0]);
        Assert.Contains("a private task", refusals[1]);
        Assert.Contains("a private milestone", refusals[3]);
        // A member does not move the owner's private tasks around.
        Assert.Equal(secretMilestone, (await JsonAsync(s.A, $"/api/tasks/{sibling}")).GetProperty("milestoneId").GetInt32());
        // The owner is told which.
        Assert.Contains($"tasks: {blocker}", await Detail(s.A.PostAsync($"/api/tasks/{s.InSub}/complete", null)));
    }

    [Fact]
    public async Task A_new_task_needs_a_project_group_or_parent_to_land_in_the_project()
    {
        await using var s = await StartAsync();

        await Refused(s.B.PostAsJsonAsync("/api/tasks", new { title = "x", milestoneId = s.Milestone }), "milestone only");
        await Refused(s.B.PostAsJsonAsync("/api/tasks", new { title = "x", linkedTaskId = s.InProject }), "link only");
        await Refused(s.B.PostAsJsonAsync("/api/tasks", new { title = "x", blockedBy = new[] { s.InProject } }), "blocker only");

        var own = await CreateAsync(s.B, "/api/tasks", new { title = "just mine" });
        var grouped = await CreateAsync(s.B, "/api/tasks", new { title = "in sub", groupIds = new[] { s.Sub } });
        var child = await CreateAsync(s.B, "/api/tasks", new { title = "child", parentId = s.Subtask });
        Assert.Equal([s.BId, s.AId, s.AId], await OwnersAsync(s, own, grouped, child));

        // A copy of a shared task stays in the project, whether the task is there by group or by parent.
        foreach (var template in new[] { s.InProject, s.Subtask })
        {
            var response = await s.B.PostAsync($"/api/tasks/{template}/copy", null);
            var text = await response.Content.ReadAsStringAsync();
            Assert.True(response.StatusCode == HttpStatusCode.Created, text);
            var copy = JsonDocument.Parse(text).RootElement.GetProperty("root").GetProperty("id").GetInt32();
            Assert.Equal("member", (await JsonAsync(s.B, $"/api/tasks/{copy}")).GetProperty("access").GetString());
        }
        await Refused(s.B.PostAsJsonAsync($"/api/tasks/{s.InProject}/copy", new { groupIds = Array.Empty<int>() }), "copy out", "stays in its project");
    }

    [Fact]
    public async Task A_task_queued_for_a_project_you_were_removed_from_is_refused_not_moved()
    {
        await using var s = await StartAsync();
        await s.RemoveMemberAsync(s.Project, s.BId);
        var before = await TitlesAsync(s.A);

        foreach (var body in new object[] { new { title = "queued", groupIds = new[] { s.Project } }, new { title = "queued", parentId = s.InProject } })
        {
            var request = new HttpRequestMessage(HttpMethod.Post, "/api/tasks") { Content = JsonContent.Create(body) };
            request.Headers.Add("Idempotency-Key", Guid.NewGuid().ToString());
            await Refused(s.B.SendAsync(request), "queued");
        }

        Assert.Empty(await TitlesAsync(s.B));
        Assert.Equal(before, await TitlesAsync(s.A));
    }

    [Fact]
    public async Task Writing_anothers_row_outside_the_gate_throws()
    {
        await using var s = await StartAsync();
        using var scope = s.Factory.Services.CreateScope();
        var accessor = scope.ServiceProvider.GetRequiredService<IHttpContextAccessor>();
        accessor.HttpContext = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(AccountDefaults.AccountIdClaim, s.BId)], "test")),
        };
        try
        {
            var db = scope.ServiceProvider.GetRequiredService<TaskDbContext>();
            await db.LoadAccessAsync();
            var task = await db.Tasks.SingleAsync(t => t.Id == s.InProject);
            task.Title = "changed behind the gate";

            await Assert.ThrowsAsync<InvalidOperationException>(() => db.SaveChangesAsync());
        }
        finally
        {
            accessor.HttpContext = null;
        }
    }

    [Fact]
    public async Task Bulk_complete_over_two_owners_saves_all_or_nothing()
    {
        await using var s = await StartAsync();
        var first = await CreateAsync(s.B, "/api/tasks", new { title = "mine 1" });
        var second = await CreateAsync(s.B, "/api/tasks", new { title = "mine 2" });

        var done = await s.B.PostAsJsonAsync("/api/tasks/bulk/complete", new { ids = new[] { first, s.InSub } });

        Assert.Equal(HttpStatusCode.OK, done.StatusCode);
        var items = JsonDocument.Parse(await done.Content.ReadAsStringAsync()).RootElement.GetProperty("items").EnumerateArray().ToList();
        Assert.Equal([first, s.InSub], items.Select(t => t.GetProperty("id").GetInt32()));
        Assert.All(items, t => Assert.Equal("Done", t.GetProperty("status").GetString()));

        // The shared one has an open subtask, so the own one, completed first, must not stay completed.
        var refused = await s.B.PostAsJsonAsync("/api/tasks/bulk/complete", new { ids = new[] { second, s.InProject } });

        Assert.Equal(HttpStatusCode.Conflict, refused.StatusCode);
        Assert.Equal("ToDo", (await JsonAsync(s.B, $"/api/tasks/{second}")).GetProperty("status").GetString());
        Assert.Equal(0, (await JsonAsync(s.B, $"/api/tasks/{second}/completions")).GetProperty("total").GetInt32());
    }

    [Fact]
    public async Task A_members_full_save_keeps_every_hidden_reference_and_group()
    {
        await using var s = await StartAsync();
        var h = await HiddenRefs.AddAsync(s);
        await Ok(s.A.PutAsJsonAsync($"/api/tasks/{h.Task}/groups", new { groupIds = new[] { s.Project, s.PrivateGroup } }));
        var task = $"/api/tasks/{h.Task}";

        // Everything a client sends back after reading what the member sees.
        var saves = new (string What, Func<Task<HttpResponseMessage>> Send)[]
        {
            ("put", () => s.B.PutAsJsonAsync(task, new { title = "renamed", status = "ToDo", groupIds = new[] { s.Project }, blockedBy = new[] { s.InSub } })),
            ("patch", () => s.B.PatchAsJsonAsync(task, new { parentId = (int?)null, linkedTaskId = (int?)null, milestoneId = (int?)null, blockedBy = new[] { s.InSub }, groupIds = new[] { s.Project } })),
            ("groups", () => s.B.PutAsJsonAsync($"{task}/groups", new { groupIds = new[] { s.Project } })),
            ("milestone", () => s.B.PutAsJsonAsync($"{task}/milestone", new { milestoneId = (int?)null })),
            ("blocked-by", () => s.B.PutAsJsonAsync($"{task}/blocked-by", new { blockedBy = Array.Empty<int>() })),
        };
        foreach (var (what, send) in saves)
        {
            var response = await send();
            var answer = await response.Content.ReadAsStringAsync();
            Assert.True(response.StatusCode == HttpStatusCode.OK, $"{what}: {(int)response.StatusCode} {answer}");
            Assert.Equal([s.Project], HiddenRefs.Ints(JsonDocument.Parse(answer).RootElement, "groupIds"));

            var kept = await JsonAsync(s.A, task);
            Assert.Equal(h.Parent, kept.GetProperty("parentId").GetInt32());
            Assert.Equal(s.PrivateTask, kept.GetProperty("linkedTaskId").GetInt32());
            Assert.Equal(h.Milestone, kept.GetProperty("milestoneId").GetInt32());
            Assert.Contains(s.PrivateTask, HiddenRefs.Ints(kept, "blockedBy"));
            Assert.Equal([s.Project, s.PrivateGroup], HiddenRefs.Ints(kept, "groupIds"));
        }
        // What the member did see, they could take off.
        Assert.Equal([s.PrivateTask], HiddenRefs.Ints(await JsonAsync(s.A, task), "blockedBy"));
    }

    [Fact]
    public async Task A_members_own_group_on_a_shared_task_is_a_filing_only_they_see()
    {
        await using var s = await StartAsync();
        var mine = await CreateAsync(s.B, "/api/groups", new { name = "Friday plans" });

        await Ok(s.B.PutAsJsonAsync($"/api/tasks/{s.InProject}/groups", new { groupIds = new[] { s.Project, mine } }));
        var added = await CreateAsync(s.B, "/api/tasks", new { title = "new and filed", groupIds = new[] { s.Project, mine } });
        await Ok(s.B.PatchAsJsonAsync($"/api/tasks/{s.InSub}", new { groupIds = new[] { s.Sub, mine } }));

        foreach (var (id, project) in new[] { (s.InProject, s.Project), (added, s.Project), (s.InSub, s.Sub) })
        {
            Assert.Equal([project, mine], await GroupIdsAsync(s.B, id));
            Assert.Equal([project], await GroupIdsAsync(s.A, id));
        }
        Assert.Equal(["in project", "in subgroup", "new and filed", "subtask"], await TitlesAsync(s.B, $"?groupId={mine}"));

        await Ok(s.B.PutAsJsonAsync($"/api/tasks/{s.InProject}/groups", new { groupIds = new[] { s.Project } }));

        Assert.Equal([s.Project], await GroupIdsAsync(s.B, s.InProject));
    }

    [Fact]
    public async Task Filing_is_refused_into_a_group_that_is_shared()
    {
        await using var s = await StartAsync();
        var mine = await CreateAsync(s.B, "/api/groups", new { name = "Friday plans" });
        await ShareAsync(s.Factory, mine, await CreateUserAsync(s.Factory, "c@share.test"));

        await Refused(s.B.PutAsJsonAsync($"/api/tasks/{s.InProject}/groups", new { groupIds = new[] { s.Project, mine } }),
            "shared filing", "share with nobody");

        Assert.Equal([s.Project], await GroupIdsAsync(s.B, s.InProject));
    }

    [Fact]
    public async Task A_member_cannot_take_a_task_out_of_the_project()
    {
        await using var s = await StartAsync();
        var mine = await CreateAsync(s.B, "/api/groups", new { name = "Friday plans" });
        const string stays = "stays in its project";

        await Refused(s.B.PutAsJsonAsync($"/api/tasks/{s.InProject}/groups", new { groupIds = Array.Empty<int>() }), "no groups", stays);
        await Refused(s.B.PutAsJsonAsync($"/api/tasks/{s.InProject}/groups", new { groupIds = new[] { mine } }), "own group only", stays);
        await Refused(s.B.PatchAsJsonAsync($"/api/tasks/{s.InProject}", new { groupIds = Array.Empty<int>() }), "patch groups", stays);
        await Refused(s.B.PutAsJsonAsync($"/api/tasks/{s.InProject}", new { title = "out", status = "ToDo" }), "put", stays);
        await Refused(s.B.PatchAsJsonAsync($"/api/tasks/{s.Subtask}", new { parentId = (int?)null }), "unparent", stays);

        // Moving it from the parent's place to a group of the project is fine, and the owner may take it out.
        await Ok(s.B.PatchAsJsonAsync($"/api/tasks/{s.Subtask}", new { parentId = (int?)null, groupIds = new[] { s.Sub } }));
        await Ok(s.A.PutAsJsonAsync($"/api/tasks/{s.InSub}/groups", new { groupIds = Array.Empty<int>() }));
        Assert.Equal(["in project", "subtask"], await TitlesAsync(s.B));
    }

    [Fact]
    public async Task Only_the_owner_adds_a_task_from_their_own_list_to_the_project()
    {
        await using var s = await StartAsync();
        await ShareAsync(s.Factory, s.Sub, s.BId, coOwner: true);
        var mine = await CreateAsync(s.B, "/api/tasks", new { title = "just mine" });

        await Refused(s.B.PutAsJsonAsync($"/api/tasks/{mine}/groups", new { groupIds = new[] { s.Sub } }), "co-owner's own task");
        await Ok(s.A.PutAsJsonAsync($"/api/tasks/{s.PrivateTask}/groups", new { groupIds = new[] { s.Sub } }));

        Assert.Contains("private", await TitlesAsync(s.B));
        Assert.Equal([s.BId, s.AId], await OwnersAsync(s, mine, s.PrivateTask));
    }

    [Fact]
    public async Task Subtasks_come_along_with_a_filing()
    {
        await using var s = await StartAsync();
        var mine = await CreateAsync(s.B, "/api/groups", new { name = "Friday plans" });

        await Ok(s.B.PutAsJsonAsync($"/api/tasks/{s.InProject}/groups", new { groupIds = new[] { s.Project, mine } }));

        Assert.Equal(["in project", "subtask"], await TitlesAsync(s.B, $"?groupId={mine}"));
        Assert.Equal(2, (await JsonAsync(s.B, $"/api/groups/{mine}")).GetProperty("totalTaskCount").GetInt32());
        var renamed = await Sent(s.B.PutAsJsonAsync($"/api/groups/{mine}", new { name = "Saturday plans" }), HttpStatusCode.OK);
        Assert.Equal((1, 2), (renamed.GetProperty("taskCount").GetInt32(), renamed.GetProperty("totalTaskCount").GetInt32()));
    }

    [Fact]
    public async Task A_co_owner_creates_edits_and_deletes_groups_and_milestones_inside_and_they_belong_to_the_owner()
    {
        await using var s = await StartAsync();
        await MakeCoOwnerAsync(s);
        // The owner keeps the project inside a group of their own, and finishes its milestone with a private task.
        await Ok(s.A.PutAsJsonAsync($"/api/groups/{s.Project}", new { name = "Project", parentId = s.PrivateGroup }));
        var finish = await CreateAsync(s.A, "/api/tasks", new { title = "private finish", milestoneId = s.Milestone });
        await Ok(s.A.PutAsJsonAsync($"/api/milestones/{s.Milestone}", new { name = "project milestone", groupId = s.Sub, finishTaskId = finish }));

        var group = await Sent(s.B.PostAsJsonAsync("/api/groups", new { name = "from b", parentId = s.Project }), HttpStatusCode.Created);
        var groupId = group.GetProperty("id").GetInt32();
        Assert.Equal("coOwner", group.GetProperty("shared").GetProperty("role").GetString());
        await Ok(s.B.PutAsJsonAsync($"/api/groups/{groupId}", new { name = "renamed", parentId = s.Sub, color = "#112233" }));
        var milestone = await CreateAsync(s.B, "/api/milestones", new { name = "b milestone", groupId });
        await Ok(s.B.PutAsJsonAsync($"/api/milestones/{milestone}", new { name = "b milestone 2", groupId = s.Project }));
        Assert.Equal((s.AId, s.AId), await GroupAndMilestoneOwnersAsync(s, groupId, milestone));
        await Ok(s.B.PostAsync($"/api/milestones/{milestone}/reach", null));
        await Ok(s.B.DeleteAsync($"/api/milestones/{milestone}"));
        await Ok(s.B.DeleteAsync($"/api/groups/{groupId}"));

        // What they can't see of the project's root and milestone stays when they save them.
        await Ok(s.B.PutAsJsonAsync($"/api/groups/{s.Project}", new { name = "Project!" }));
        await Ok(s.B.PutAsJsonAsync($"/api/milestones/{s.Milestone}", new { name = "project milestone", groupId = s.Sub }));
        Assert.Equal(s.PrivateGroup, (await JsonAsync(s.A, $"/api/groups/{s.Project}")).GetProperty("parentId").GetInt32());
        Assert.Equal(finish, (await JsonAsync(s.A, $"/api/milestones/{s.Milestone}")).GetProperty("finishTaskId").GetInt32());

        // Reaching would move the owner's private task, so that is left to the owner.
        var second = await CreateAsync(s.B, "/api/milestones", new { name = "later", groupId = s.Project });
        var third = await CreateAsync(s.B, "/api/milestones", new { name = "much later", groupId = s.Project });
        var hidden = await CreateAsync(s.A, "/api/tasks", new { title = "private prep", milestoneId = second });
        var refused = await s.B.PostAsJsonAsync($"/api/milestones/{second}/reach", new { moveOpenTasksTo = third });
        Assert.Equal(HttpStatusCode.Conflict, refused.StatusCode);
        Assert.Equal(second, (await JsonAsync(s.A, $"/api/tasks/{hidden}")).GetProperty("milestoneId").GetInt32());
    }

    [Fact]
    public async Task A_member_gets_403_on_every_group_and_milestone_write()
    {
        await using var s = await StartAsync();
        var groups = await s.A.GetStringAsync("/api/groups");
        var milestones = await s.A.GetStringAsync("/api/milestones");

        var writes = new (string What, Task<HttpResponseMessage> Request)[]
        {
            ("new group", s.B.PostAsJsonAsync("/api/groups", new { name = "x", parentId = s.Project })),
            ("new subgroup", s.B.PostAsJsonAsync("/api/groups", new { name = "x", parentId = s.Sub })),
            ("rename root", s.B.PutAsJsonAsync($"/api/groups/{s.Project}", new { name = "x" })),
            ("rename sub", s.B.PutAsJsonAsync($"/api/groups/{s.Sub}", new { name = "x", parentId = s.Project })),
            ("delete sub", s.B.DeleteAsync($"/api/groups/{s.Sub}")),
            ("delete root", s.B.DeleteAsync($"/api/groups/{s.Project}")),
            ("new milestone", s.B.PostAsJsonAsync("/api/milestones", new { name = "x", groupId = s.Sub })),
            ("edit milestone", s.B.PutAsJsonAsync($"/api/milestones/{s.Milestone}", new { name = "x", groupId = s.Sub })),
            ("reach milestone", s.B.PostAsync($"/api/milestones/{s.Milestone}/reach", null)),
            ("delete milestone", s.B.DeleteAsync($"/api/milestones/{s.Milestone}")),
        };
        foreach (var (what, request) in writes)
        {
            var response = await request;
            Assert.True(response.StatusCode == HttpStatusCode.Forbidden, $"{what}: {(int)response.StatusCode} {await response.Content.ReadAsStringAsync()}");
        }

        Assert.Equal(groups, await s.A.GetStringAsync("/api/groups"));
        Assert.Equal(milestones, await s.A.GetStringAsync("/api/milestones"));
    }

    [Fact]
    public async Task Only_the_owner_moves_a_group_into_or_out_of_the_project()
    {
        await using var s = await StartAsync();
        await MakeCoOwnerAsync(s);
        var mine = await CreateAsync(s.B, "/api/groups", new { name = "mine" });

        await Forbidden(s.B.PutAsJsonAsync($"/api/groups/{s.Sub}", new { name = "Sub" }), "sub to the top");
        await Forbidden(s.B.PutAsJsonAsync($"/api/groups/{s.Project}", new { name = "Project", parentId = s.Sub }), "move the root");
        await Forbidden(s.B.PutAsJsonAsync($"/api/milestones/{s.Milestone}", new { name = "project milestone" }), "milestone out");
        await Refused(s.B.PutAsJsonAsync($"/api/groups/{mine}", new { name = "mine", parentId = s.Project }), "own group in");
        await Refused(s.B.PutAsJsonAsync($"/api/groups/{s.Sub}", new { name = "Sub", parentId = mine }), "shared group into own");

        await Ok(s.A.PutAsJsonAsync($"/api/groups/{s.PrivateGroup}", new { name = "Private", parentId = s.Project }));
        Assert.Contains("private", await TitlesAsync(s.B));
        await Ok(s.A.PutAsJsonAsync($"/api/groups/{s.PrivateGroup}", new { name = "Private" }));
        Assert.DoesNotContain("private", await TitlesAsync(s.B));
    }

    [Fact]
    public async Task Only_the_owner_deletes_the_shared_group_itself()
    {
        await using var s = await StartAsync();
        var empty = await CreateAsync(s.A, "/api/groups", new { name = "Empty" });
        await ShareAsync(s.Factory, empty, s.BId, coOwner: true);

        await Forbidden(s.B.DeleteAsync($"/api/groups/{empty}"), "co-owner");
        await Ok(s.A.DeleteAsync($"/api/groups/{empty}"));
    }

    [Fact]
    public async Task A_shared_group_cannot_be_moved_inside_another_shared_project()
    {
        await using var s = await StartAsync();
        var other = await CreateAsync(s.A, "/api/groups", new { name = "Other" });
        await ShareAsync(s.Factory, other, s.BId);
        var wrapper = await CreateAsync(s.A, "/api/groups", new { name = "Wrapper" });
        var inside = await CreateAsync(s.A, "/api/groups", new { name = "Inside", parentId = wrapper });
        await ShareAsync(s.Factory, inside, s.BId);
        const string says = "another shared project";

        await Refused(s.A.PutAsJsonAsync($"/api/groups/{other}", new { name = "Other", parentId = s.Sub }), "a shared group", says);
        await Refused(s.A.PutAsJsonAsync($"/api/groups/{wrapper}", new { name = "Wrapper", parentId = s.Project }), "around one", says);
        await Ok(s.A.PutAsJsonAsync($"/api/groups/{other}", new { name = "Other", parentId = s.PrivateGroup }));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Someone_in_two_projects_of_one_owner_cannot_move_a_task_between_them(bool coOwner)
    {
        await using var s = await StartAsync();
        var other = await CreateAsync(s.A, "/api/groups", new { name = "Other" });
        var there = await CreateAsync(s.A, "/api/tasks", new { title = "over there", groupIds = new[] { other } });
        var theirMilestone = await CreateAsync(s.A, "/api/milestones", new { name = "other milestone", groupId = other });
        await ShareAsync(s.Factory, other, s.BId, coOwner);
        if (coOwner)
            await WriteAsync(s.Factory, db => db.GroupMembers.Single(m => m.UserId == s.BId && m.GroupId == s.Project).CoOwner = true);
        // The task finishes its project's milestone, which still has another task open.
        await Ok(s.A.PutAsJsonAsync($"/api/tasks/{s.InSub}/milestone", new { milestoneId = s.Milestone }));
        await Ok(s.A.PutAsJsonAsync($"/api/tasks/{s.InProject}/milestone", new { milestoneId = s.Milestone }));
        await Ok(s.A.PutAsJsonAsync($"/api/milestones/{s.Milestone}",
            new { name = "project milestone", groupId = s.Sub, status = "Planned", finishTaskId = s.InSub }));
        var before = await s.A.GetStringAsync("/api/tasks");
        const string stays = "stays in its project";
        var task = $"/api/tasks/{s.InSub}";

        await Refused(s.B.PutAsJsonAsync(task + "/groups", new { groupIds = new[] { other } }), "groups", stays);
        await Refused(s.B.PutAsJsonAsync(task + "/groups", new { groupIds = new[] { s.Sub, other } }), "both groups", stays);
        await Refused(s.B.PatchAsJsonAsync(task, new { groupIds = new[] { other } }), "patch groups", stays);
        await Refused(s.B.PatchAsJsonAsync(task, new { parentId = there }), "patch parent", stays);
        await Refused(s.B.PatchAsJsonAsync(task, new { parentId = there, groupIds = Array.Empty<int>() }), "under there", stays);
        await Refused(s.B.PutAsJsonAsync(task, new { title = "out", status = "ToDo", groupIds = new[] { other } }), "put", stays);
        await Refused(s.B.PutAsJsonAsync(task + "/milestone", new { milestoneId = theirMilestone }), "milestone", stays);
        await Refused(s.B.PatchAsJsonAsync(task, new { milestoneId = theirMilestone }), "patch milestone", stays);
        await Refused(s.B.PostAsJsonAsync(task + "/complete", new { moveOpenTasksTo = theirMilestone }), "complete", stays);
        await Refused(s.B.PostAsJsonAsync(task + "/copy", new { groupIds = new[] { other } }), "copy groups", stays);
        await Refused(s.B.PostAsJsonAsync(task + "/copy", new { parentId = there }), "copy parent", stays);
        await Refused(s.B.PostAsJsonAsync(task + "/copy", new { milestoneId = theirMilestone }), "copy milestone", stays);
        if (coOwner)
            await Refused(s.B.PostAsJsonAsync($"/api/milestones/{s.Milestone}/reach", new { moveOpenTasksTo = theirMilestone }), "reach", stays);

        await Refused(s.B.PostAsJsonAsync("/api/tasks", new { title = "two", groupIds = new[] { s.Project, other } }), "create in both", stays);
        await Refused(s.B.PostAsJsonAsync("/api/tasks", new { title = "two", parentId = s.InSub, groupIds = new[] { other } }), "create under", stays);
        await Refused(s.B.PostAsJsonAsync("/api/tasks", new { title = "two", groupIds = new[] { s.Project }, milestoneId = theirMilestone }), "create aimed", stays);

        Assert.Equal(before, await s.A.GetStringAsync("/api/tasks"));
    }

    [Fact]
    public async Task A_task_the_owner_put_in_two_projects_can_still_be_edited_where_it_is()
    {
        await using var s = await StartAsync();
        var other = await CreateAsync(s.A, "/api/groups", new { name = "Other" });
        await ShareAsync(s.Factory, other, s.BId);
        await Ok(s.A.PutAsJsonAsync($"/api/tasks/{s.InSub}/groups", new { groupIds = new[] { s.Sub, other } }));

        await Ok(s.B.PatchAsJsonAsync($"/api/tasks/{s.InSub}", new { priority = 5 }));
        await Ok(s.B.PutAsJsonAsync($"/api/tasks/{s.InSub}", new { title = "renamed", status = "ToDo", groupIds = new[] { s.Sub, other } }));
        await CreateAsync(s.B, "/api/tasks", new { title = "under it", parentId = s.InSub });
        await CreateAsync(s.B, "/api/tasks", new { title = "in other", groupIds = new[] { other } });

        await Refused(s.B.PutAsJsonAsync($"/api/tasks/{s.InSub}/groups", new { groupIds = new[] { s.Sub } }), "out of one", "stays in its project");
        Assert.Equal([s.Sub, other], await GroupIdsAsync(s.A, s.InSub));
    }

    [Fact]
    public async Task A_hidden_id_the_task_holds_in_one_field_is_not_accepted_in_another()
    {
        await using var s = await StartAsync();
        var h = await HiddenRefs.AddAsync(s);
        var task = $"/api/tasks/{h.Task}";
        var before = await s.A.GetStringAsync(task);

        // PrivateTask is its link and one of its blockers; h.Parent is its parent.
        await Refused(s.B.PatchAsJsonAsync(task, new { parentId = s.PrivateTask }), "link as parent");
        await Refused(s.B.PatchAsJsonAsync(task, new { linkedTaskId = h.Parent }), "parent as link");
        await Refused(s.B.PatchAsJsonAsync(task, new { blockedBy = new[] { h.Parent } }), "parent as blocker");
        await Refused(s.B.PutAsJsonAsync(task + "/blocked-by", new { blockedBy = new[] { h.Parent } }), "parent as blocker, put");
        await Refused(s.B.PostAsJsonAsync(task + "/move", new { before = s.PrivateTask }), "blocker as sibling");

        Assert.Equal(before, await s.A.GetStringAsync(task));
    }

    [Fact]
    public async Task A_refusal_never_numbers_a_hidden_task()
    {
        await using var s = await StartAsync();
        var above = await CreateAsync(s.A, "/api/tasks", new { title = "private above" });
        var shared = await CreateAsync(s.A, "/api/tasks", new { title = "shared below", parentId = above });
        await Ok(s.A.PutAsJsonAsync($"/api/tasks/{shared}/groups", new { groupIds = new[] { s.Project } }));
        await Ok(s.A.PostAsync($"/api/tasks/{shared}/cancel", null));
        await Ok(s.A.PostAsync($"/api/tasks/{above}/complete", null));

        var answer = await s.B.PostAsJsonAsync("/api/tasks", new { title = "new work", parentId = shared });
        var text = await answer.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.BadRequest, answer.StatusCode);
        Assert.Contains("A private task, above this task, is Done", text);
        Assert.DoesNotContain($"Task {above}", text);
    }

    private static Task MakeCoOwnerAsync(SharedSetup s) =>
        WriteAsync(s.Factory, db => db.GroupMembers.Single(m => m.UserId == s.BId).CoOwner = true);

    private static async Task Forbidden(Task<HttpResponseMessage> request, string what)
    {
        var response = await request;
        Assert.True(response.StatusCode == HttpStatusCode.Forbidden, $"{what}: {(int)response.StatusCode} {await response.Content.ReadAsStringAsync()}");
    }

    private static async Task<JsonElement> Sent(Task<HttpResponseMessage> request, HttpStatusCode expected)
    {
        var response = await request;
        var text = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == expected, $"{(int)response.StatusCode} {text}");
        return JsonDocument.Parse(text).RootElement.Clone();
    }

    private static async Task<(string?, string?)> GroupAndMilestoneOwnersAsync(SharedSetup s, int groupId, int milestoneId)
    {
        using var scope = s.Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<TaskDbContext>();
        return (await db.Groups.Where(g => g.Id == groupId).Select(g => g.OwnerId).SingleAsync(),
            await db.Milestones.Where(m => m.Id == milestoneId).Select(m => m.OwnerId).SingleAsync());
    }

    private static async Task Ok(Task<HttpResponseMessage> request)
    {
        var response = await request;
        Assert.True(response.IsSuccessStatusCode,
            $"{response.RequestMessage!.Method} {response.RequestMessage.RequestUri}: {(int)response.StatusCode} {await response.Content.ReadAsStringAsync()}");
    }

    private static async Task Refused(Task<HttpResponseMessage> request, string what, string says = "does not exist")
    {
        var response = await request;
        var text = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == HttpStatusCode.BadRequest && text.Contains(says), $"{what}: {(int)response.StatusCode} {text}");
    }

    private static async Task<string> Detail(Task<HttpResponseMessage> request)
    {
        var response = await request;
        var text = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == HttpStatusCode.Conflict, $"{(int)response.StatusCode} {text}");
        return text;
    }

    private static async Task<List<string?>> OwnersAsync(SharedSetup s, params int[] ids)
    {
        using var scope = s.Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<TaskDbContext>();
        var owners = await db.Tasks.Where(t => ids.Contains(t.Id)).ToDictionaryAsync(t => t.Id, t => t.OwnerId);
        return ids.Select(id => owners[id]).ToList();
    }
}
