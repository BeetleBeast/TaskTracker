using Microsoft.EntityFrameworkCore;
using TaskTracker.Api.Model;

namespace TaskTracker.Api.Data
{
    public class TaskDbContext(DbContextOptions<TaskDbContext> options) : DbContext(options)
    {
        public DbSet<TaskItem> Tasks => Set<TaskItem>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<TaskItem>(task =>
            {
                task.ToTable("Tasks", t => t.HasCheckConstraint("CK_Tasks_Priority", "[Priority] IS NULL OR [Priority] BETWEEN 1 AND 10"));

                task.HasKey(t => t.Id);
                task.Property(t => t.Id).ValueGeneratedOnAdd();

                task.Property(t => t.Title).HasMaxLength(200).IsRequired();
                task.Property(t => t.Description).HasMaxLength(4000);

                // Enums as text so the table is readable and survives reordering the enum.
                task.Property(t => t.Status).HasConversion<string>().HasMaxLength(20);
                task.Property(t => t.RepeatFrom).HasConversion<string>().HasMaxLength(20);

                // Stored in the row as a JSON array (EF Core primitive collection).
                task.Property(t => t.Tags);

                // RRULE strings are short.
                task.Property(t => t.Recurrence).HasMaxLength(500);

                // CreatedAt / UpdatedAt / CompletedAt become columns of the Tasks table.
                task.ComplexProperty(t => t.History);

                // Parent/child. No cascade: SQL Server forbids cascade cycles on a self reference,
                // and deleting a parent shouldn't silently delete its subtasks.
                task.HasOne<TaskItem>()
                    .WithMany()
                    .HasForeignKey(t => t.ParentId)
                    .OnDelete(DeleteBehavior.Restrict);

                // Link to an earlier task (e.g. the Done task this one follows up on). Restrict
                // for the same reason as above: deleting a task never silently touches others.
                task.HasOne<TaskItem>()
                    .WithMany()
                    .HasForeignKey(t => t.LinkedTaskId)
                    .OnDelete(DeleteBehavior.Restrict);

                task.HasIndex(t => t.Status);
                task.HasIndex(t => t.DueDate);
                task.HasIndex(t => t.ScheduledDate);
                task.HasIndex(t => t.ParentId);
                task.HasIndex(t => t.LinkedTaskId);
            });
        }
    }
}
