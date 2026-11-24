using Microsoft.EntityFrameworkCore;
using TaskTracker.Api.Data;
using TaskTracker.Api.Model;

namespace TaskTracker.Tests;

/// <summary>
/// Round-trips tasks through a real SQL Server. Needs SQL Express at .\SQLEXPRESS;
/// uses its own throwaway database, never the app's TaskTracker database.
/// </summary>
public class TaskPersistenceTests : IAsyncLifetime
{
    private const string ConnectionString =
        @"Server=.\SQLEXPRESS;Database=TaskTracker_Tests;Trusted_Connection=True;TrustServerCertificate=True";

    private static TaskDbContext NewContext() =>
        new(new DbContextOptionsBuilder<TaskDbContext>().UseSqlServer(ConnectionString).Options);

    public async Task InitializeAsync()
    {
        await using var db = NewContext();
        await db.Database.EnsureDeletedAsync();
        await db.Database.EnsureCreatedAsync();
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
}
