using Microsoft.EntityFrameworkCore;
using TaskTracker.Api.Data;
using TaskTracker.Api.Model;

namespace TaskTracker.Tests;

/// <summary>
/// Round-trips tasks through a real SQL Server. Needs a local SQL Server (default instance, see TestSqlServer);
/// uses its own throwaway database, never the app's TaskTracker database.
/// </summary>
public class TaskPersistenceTests : IAsyncLifetime
{
    private static readonly string ConnectionString = TestSqlServer.ConnectionString("TaskTracker_Tests");

    private static TaskDbContext NewContext() =>
        new(new DbContextOptionsBuilder<TaskDbContext>().UseSqlServer(ConnectionString).Options);

    public async Task InitializeAsync()
    {
        await using var db = NewContext();
        await db.Database.EnsureDeletedAsync();
        await TestSqlServer.CreateDatabaseAsync(db);
    }

    public async Task DisposeAsync()
    {
        await using var db = NewContext();
        await db.Database.EnsureDeletedAsync();
    }

    [Fact]
    public async Task A_task_survives_a_round_trip_with_every_field()
    {
        var created = new DateTime(2026, 11, 24, 8, 0, 0);
        int id;

        await using (var db = NewContext())
        {
            var task = new TaskItem
            {
                Id = 0,
                Title = "Water the plants",
                Description = "Balcony first",
                Status = StatusType.InProgress,
                Priority = 3,
                Tags = ["home", "weekly"],
                DueDate = new DateTime(2026, 11, 27, 17, 0, 0),
                ScheduledDate = new DateTime(2026, 11, 25),
                Recurrence = "FREQ=WEEKLY;BYDAY=FR",
                RepeatFrom = RepeatFrom.Completion,
                CompletionCount = 4,
                History = new HistoryModel { CreatedAt = created, UpdatedAt = created, CompletedAt = created.AddDays(-7) },
            };
            db.Tasks.Add(task);
            await db.SaveChangesAsync();
            id = task.Id;
        }

        await using (var db = NewContext())
        {
            var loaded = await db.Tasks.SingleAsync(t => t.Id == id);

            Assert.Equal("Water the plants", loaded.Title);
            Assert.Equal("Balcony first", loaded.Description);
            Assert.Equal(StatusType.InProgress, loaded.Status);
            Assert.Equal(3, loaded.Priority);
            Assert.Equal(["home", "weekly"], loaded.Tags);
            Assert.Equal(new DateTime(2026, 11, 27, 17, 0, 0), loaded.DueDate);
            Assert.Equal(new DateTime(2026, 11, 25), loaded.ScheduledDate);
            Assert.Equal("FREQ=WEEKLY;BYDAY=FR", loaded.Recurrence);
            Assert.Equal(RepeatFrom.Completion, loaded.RepeatFrom);
            Assert.Equal(4, loaded.CompletionCount);
            Assert.Equal(created, loaded.History.CreatedAt);
            Assert.Equal(created.AddDays(-7), loaded.History.CompletedAt);
        }
    }

    [Fact]
    public async Task Optional_fields_come_back_null_and_tags_default_to_empty()
    {
        int id;
        await using (var db = NewContext())
        {
            var task = new TaskItem { Id = 0, Title = "Minimal" };
            db.Tasks.Add(task);
            await db.SaveChangesAsync();
            id = task.Id;
        }

        await using (var db = NewContext())
        {
            var loaded = await db.Tasks.SingleAsync(t => t.Id == id);

            Assert.Equal(StatusType.ToDo, loaded.Status);
            Assert.Null(loaded.DueDate);
            Assert.Null(loaded.Recurrence);
            Assert.Null(loaded.ParentId);
            Assert.Null(loaded.History.CompletedAt);
            Assert.Empty(loaded.Tags);
        }
    }

    [Fact]
    public async Task Subtasks_reference_their_parent_and_a_parent_with_children_cannot_be_deleted()
    {
        int parentId;
        await using (var db = NewContext())
        {
            var parent = new TaskItem { Id = 0, Title = "Plan the trip" };
            db.Tasks.Add(parent);
            await db.SaveChangesAsync();
            parentId = parent.Id;

            db.Tasks.Add(new TaskItem { Id = 0, Title = "Book flights", ParentId = parentId });
            await db.SaveChangesAsync();
        }

        // A fresh context, like a real request: only the parent is loaded, so it is the
        // database constraint (not EF's change tracking) that has to stop the delete.
        await using (var db = NewContext())
        {
            var parent = await db.Tasks.SingleAsync(t => t.Id == parentId);
            db.Tasks.Remove(parent);
            await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        }
    }

    [Fact]
    public async Task Priority_outside_1_to_10_is_rejected_by_the_database()
    {
        await using var db = NewContext();
        db.Tasks.Add(new TaskItem { Id = 0, Title = "Too important", Priority = 11 });

        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }

    // ---- groups --------------------------------------------------------------------

    [Fact]
    public async Task A_task_keeps_its_group_memberships_across_a_round_trip()
    {
        int taskId, firstId, secondId;
        await using (var db = NewContext())
        {
            var first = new Group { Name = "coding" };
            var second = new Group { Name = "TaskTracker" };
            db.Groups.AddRange(first, second);
            await db.SaveChangesAsync();
            (firstId, secondId) = (first.Id, second.Id);

            var task = new TaskItem { Id = 0, Title = "TaskTracker API", Memberships = [new TaskGroup { GroupId = firstId }, new TaskGroup { GroupId = secondId }] };
            db.Tasks.Add(task);
            await db.SaveChangesAsync();
            taskId = task.Id;
        }

        await using (var db = NewContext())
        {
            var loaded = await db.Tasks.Include(t => t.Memberships).SingleAsync(t => t.Id == taskId);

            Assert.Equal([firstId, secondId], loaded.Memberships.Select(m => m.GroupId).Order());
            Assert.All(loaded.Memberships, m => Assert.Equal(taskId, m.TaskId));
        }
    }

    [Fact]
    public async Task Sibling_group_names_are_unique_in_the_database_including_top_level_and_ignoring_case()
    {
        await using var db = NewContext();
        var parent = new Group { Name = "coding" };
        db.Groups.AddRange(parent, new Group { Name = "Home" });
        await db.SaveChangesAsync();

        // Same name, other parents: fine.
        db.Groups.AddRange(new Group { Name = "Home", ParentId = parent.Id }, new Group { Name = "Other", ParentId = parent.Id });
        await db.SaveChangesAsync();

        // A second top-level "home" (a NULL parent) and a second "other" under the same parent are not.
        await using var topLevel = NewContext();
        topLevel.Groups.Add(new Group { Name = "HOME" });
        await Assert.ThrowsAsync<DbUpdateException>(() => topLevel.SaveChangesAsync());

        await using var sibling = NewContext();
        sibling.Groups.Add(new Group { Name = "other", ParentId = parent.Id });
        await Assert.ThrowsAsync<DbUpdateException>(() => sibling.SaveChangesAsync());
    }

    [Fact]
    public async Task Deleting_a_task_removes_its_memberships_but_a_group_in_use_cannot_be_deleted()
    {
        int taskId, groupId;
        await using (var db = NewContext())
        {
            var group = new Group { Name = "coding" };
            db.Groups.Add(group);
            await db.SaveChangesAsync();
            groupId = group.Id;

            var task = new TaskItem { Id = 0, Title = "member", Memberships = [new TaskGroup { GroupId = groupId }] };
            db.Tasks.Add(task);
            await db.SaveChangesAsync();
            taskId = task.Id;
        }

        // Fresh contexts, like real requests: the database constraints (not EF's change tracking) decide.
        await using (var db = NewContext())
        {
            db.Groups.Remove(await db.Groups.SingleAsync(g => g.Id == groupId));
            await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        }

        await using (var db = NewContext())
        {
            db.Tasks.Remove(await db.Tasks.SingleAsync(t => t.Id == taskId));
            await db.SaveChangesAsync();
        }

        await using (var db = NewContext())
        {
            Assert.False(await db.TaskGroups.AnyAsync(m => m.GroupId == groupId));
            db.Groups.Remove(await db.Groups.SingleAsync(g => g.Id == groupId));
            await db.SaveChangesAsync();
        }
    }

    [Fact]
    public async Task A_group_with_subgroups_cannot_be_deleted()
    {
        int parentId;
        await using (var db = NewContext())
        {
            var parent = new Group { Name = "coding" };
            db.Groups.Add(parent);
            await db.SaveChangesAsync();
            parentId = parent.Id;

            db.Groups.Add(new Group { Name = "TaskTracker", ParentId = parentId });
            await db.SaveChangesAsync();
        }

        await using (var db = NewContext())
        {
            db.Groups.Remove(await db.Groups.SingleAsync(g => g.Id == parentId));
            await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        }
    }

    [Fact]
    public async Task Every_write_changes_the_row_version_and_a_write_based_on_an_old_one_fails()
    {
        int taskId, groupId;
        byte[] taskVersion, groupVersion;
        await using (var db = NewContext())
        {
            var group = new Group { Name = "coding" };
            var task = new TaskItem { Id = 0, Title = "versioned" };
            db.AddRange(group, task);
            await db.SaveChangesAsync();
            (taskId, groupId) = (task.Id, group.Id);
            (taskVersion, groupVersion) = (task.RowVersion, group.RowVersion);

            // The database fills it in on insert, and EF reads it back.
            Assert.Equal(8, taskVersion.Length);
            Assert.Equal(8, groupVersion.Length);
        }

        // Two "requests" read the same rows; the first one to save wins.
        await using var first = NewContext();
        await using var second = NewContext();
        var firstTask = await first.Tasks.SingleAsync(t => t.Id == taskId);
        var firstGroup = await first.Groups.SingleAsync(g => g.Id == groupId);
        var secondTask = await second.Tasks.SingleAsync(t => t.Id == taskId);
        var secondGroup = await second.Groups.SingleAsync(g => g.Id == groupId);

        firstTask.CompletionCount++;
        firstGroup.Archived = true;
        await first.SaveChangesAsync();

        Assert.NotEqual(taskVersion, firstTask.RowVersion);
        Assert.NotEqual(groupVersion, firstGroup.RowVersion);

        secondTask.CompletionCount++;
        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => second.SaveChangesAsync());

        second.ChangeTracker.Clear();
        second.Groups.Remove(secondGroup);
        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => second.SaveChangesAsync());

        await using var check = NewContext();
        Assert.Equal(1, (await check.Tasks.SingleAsync(t => t.Id == taskId)).CompletionCount);
        Assert.True(await check.Groups.AnyAsync(g => g.Id == groupId));
    }
}
