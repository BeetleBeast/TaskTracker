using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TaskTracker.Api.Infrastructure;
using TaskTracker.Api.Model;

namespace TaskTracker.Api.Data
{
    public class TaskDbContext(DbContextOptions<TaskDbContext> options, TimeProvider? time = null, ICurrentUser? currentUser = null)
        : IdentityUserContext<AppUser>(options)
    {
        private readonly TimeProvider time = time ?? TimeProvider.System;

        // Read by the query filters, on the context that runs the query.
        private bool Unrestricted => currentUser is not { Restricted: true };
        private string? CurrentId => currentUser?.Id;

        /// <summary>What is shared with the current account, once <see cref="LoadAccessAsync"/> has read it.</summary>
        public AccessScope? Access { get; private set; }

        // Only ever for the account it was read for: after ActAs it counts for nothing until it is read again.
        private int[] SharedGroupIds => Access is { } access && access.UserId == CurrentId ? access.GroupIds : [];
        private int[] SharedTaskIds => Access is { } access && access.UserId == CurrentId ? access.TaskIds : [];

        /// <summary>Reads what is shared with the current account. Without one, or with accounts off, there is nothing to read.</summary>
        public async Task LoadAccessAsync(CancellationToken ct = default)
        {
            Access = null;
            if (!Unrestricted && CurrentId is { } id)
                Access = await AccessScope.LoadAsync(this, id, ct);
        }

        /// <summary>From here on only the current account's own rows are seen.</summary>
        public void ClearAccess() => Access = null;

        public DbSet<TaskItem> Tasks => Set<TaskItem>();
        public DbSet<Group> Groups => Set<Group>();
        public DbSet<TaskGroup> TaskGroups => Set<TaskGroup>();
        public DbSet<TaskNote> Notes => Set<TaskNote>();
        public DbSet<TaskCompletion> Completions => Set<TaskCompletion>();
        public DbSet<Milestone> Milestones => Set<Milestone>();
        public DbSet<TaskDependency> Dependencies => Set<TaskDependency>();
        public DbSet<CalendarFeed> CalendarFeeds => Set<CalendarFeed>();
        public DbSet<DeviceToken> DeviceTokens => Set<DeviceToken>();
        public DbSet<GroupMember> GroupMembers => Set<GroupMember>();
        public DbSet<TaskFiling> Filings => Set<TaskFiling>();

        // Reminders are written with the anchor as its name ("Due"), so the database can read it (see TaskRepository).
        private static readonly JsonSerializerOptions ReminderJson = new() { Converters = { new JsonStringEnumConverter() } };

        // Links and reminders are stored in the row as a JSON array. The comparer looks at the serialized form so
        // EF notices an edited list.
        private static void HasJsonListColumn<TItem>(PropertyBuilder<List<TItem>> property, JsonSerializerOptions? options) =>
            property
                .HasConversion(
                    items => JsonSerializer.Serialize(items, options),
                    json => JsonSerializer.Deserialize<List<TItem>>(json, options) ?? new List<TItem>(),
                    new ValueComparer<List<TItem>>(
                        (a, b) => JsonSerializer.Serialize(a, options) == JsonSerializer.Serialize(b, options),
                        items => JsonSerializer.Serialize(items, options).GetHashCode(),
                        items => JsonSerializer.Deserialize<List<TItem>>(JsonSerializer.Serialize(items, options), options)!))
                .HasColumnType("nvarchar(max)")
                .IsRequired();

        // With accounts on, a request reads its own account's rows and those of the projects shared with it: any other
        // row is as absent as one that was never there. Child rows follow the task they belong to. Raw SQL is not
        // filtered, so it may only be used as part of a query over one of these sets.
        private void FilterByAccount(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<TaskItem>().HasQueryFilter(t =>
                Unrestricted || (CurrentId != null && (t.OwnerId == CurrentId || SharedTaskIds.Contains(t.Id))));
            modelBuilder.Entity<Group>().HasQueryFilter(g =>
                Unrestricted || (CurrentId != null && (g.OwnerId == CurrentId || SharedGroupIds.Contains(g.Id))));
            modelBuilder.Entity<Milestone>().HasQueryFilter(m => Unrestricted
                || (CurrentId != null && (m.OwnerId == CurrentId || (m.GroupId != null && SharedGroupIds.Contains(m.GroupId.Value)))));
            modelBuilder.Entity<CalendarFeed>().HasQueryFilter(f => Unrestricted || (CurrentId != null && f.OwnerId == CurrentId));

            modelBuilder.Entity<TaskNote>().HasQueryFilter(n => Unrestricted
                || Set<TaskItem>().Any(t => t.Id == n.TaskId && CurrentId != null && (t.OwnerId == CurrentId || SharedTaskIds.Contains(t.Id))));
            modelBuilder.Entity<TaskCompletion>().HasQueryFilter(c => Unrestricted
                || Set<TaskItem>().Any(t => t.Id == c.TaskId && CurrentId != null && (t.OwnerId == CurrentId || SharedTaskIds.Contains(t.Id))));
            modelBuilder.Entity<TaskDependency>().HasQueryFilter(d => Unrestricted
                || Set<TaskItem>().Any(t => t.Id == d.TaskId && CurrentId != null && (t.OwnerId == CurrentId || SharedTaskIds.Contains(t.Id))));

            // A membership is seen only with both ends in sight: the owner may have put a shared task in a private group.
            modelBuilder.Entity<TaskGroup>().HasQueryFilter(m => Unrestricted
                || (Set<TaskItem>().Any(t => t.Id == m.TaskId && CurrentId != null && (t.OwnerId == CurrentId || SharedTaskIds.Contains(t.Id)))
                    && Set<Group>().Any(g => g.Id == m.GroupId && (g.OwnerId == CurrentId || SharedGroupIds.Contains(g.Id)))));
            // A filing is its filer's alone, and lasts only while they can see the task.
            modelBuilder.Entity<TaskFiling>().HasQueryFilter(f => Unrestricted
                || (Set<Group>().Any(g => g.Id == f.GroupId && CurrentId != null && g.OwnerId == CurrentId)
                    && Set<TaskItem>().Any(t => t.Id == f.TaskId && (t.OwnerId == CurrentId || SharedTaskIds.Contains(t.Id)))));
            // Who a project is shared with, for the people in it.
            modelBuilder.Entity<GroupMember>().HasQueryFilter(m => Unrestricted
                || (CurrentId != null && (m.UserId == CurrentId
                    || Set<Group>().Any(g => g.Id == m.GroupId && (g.OwnerId == CurrentId || SharedGroupIds.Contains(g.Id))))));
        }

        private static void MapSharing(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<AppUser>(user =>
            {
                user.Property(u => u.Handle).HasMaxLength(30);
                user.HasIndex(u => u.Handle).IsUnique().HasDatabaseName("IX_AspNetUsers_Handle").HasFilter("[Handle] IS NOT NULL");
            });

            modelBuilder.Entity<GroupMember>(member =>
            {
                member.ToTable("GroupMembers");
                member.HasKey(m => new { m.GroupId, m.UserId });
                member.Property(m => m.UserId).HasMaxLength(450);
                member.HasOne<Group>().WithMany().HasForeignKey(m => m.GroupId).OnDelete(DeleteBehavior.Cascade);
                member.HasOne<AppUser>().WithMany().HasForeignKey(m => m.UserId).OnDelete(DeleteBehavior.Cascade);
                member.HasIndex(m => m.UserId);
            });

            modelBuilder.Entity<TaskFiling>(filing =>
            {
                filing.ToTable("TaskFilings");
                filing.HasKey(f => new { f.TaskId, f.GroupId });
                filing.HasOne<TaskItem>().WithMany().HasForeignKey(f => f.TaskId).OnDelete(DeleteBehavior.Cascade);
                filing.HasOne<Group>().WithMany().HasForeignKey(f => f.GroupId).OnDelete(DeleteBehavior.Cascade);
                filing.HasIndex(f => f.GroupId);
            });
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            FilterByAccount(modelBuilder);
            MapSharing(modelBuilder);

            // The secret address of a calendar feed: at most one per account (the filter is off, so accounts off has one too).
            modelBuilder.Entity<CalendarFeed>(feed =>
            {
                feed.ToTable("CalendarFeeds");
                feed.HasKey(f => f.Id);
                feed.Property(f => f.Id).ValueGeneratedOnAdd();
                feed.Property(f => f.TokenHash).HasMaxLength(32).IsFixedLength().IsRequired();
                feed.HasIndex(f => f.TokenHash).IsUnique();

                feed.Property(f => f.OwnerId).HasMaxLength(450);
                feed.HasOne<AppUser>()
                    .WithMany()
                    .HasForeignKey(f => f.OwnerId)
                    .OnDelete(DeleteBehavior.Restrict);
                feed.HasIndex(f => f.OwnerId).IsUnique().HasFilter(null);
            });

            // The phones that are signed in. Deleting an account signs them out.
            modelBuilder.Entity<DeviceToken>(token =>
            {
                token.ToTable("DeviceTokens");
                token.HasKey(t => t.Id);
                token.Property(t => t.Id).ValueGeneratedOnAdd();
                token.Property(t => t.UserId).HasMaxLength(450);
                token.Property(t => t.TokenHash).HasMaxLength(32).IsFixedLength().IsRequired();
                token.Property(t => t.SecurityStamp).HasMaxLength(256);
                token.HasIndex(t => t.TokenHash).IsUnique();
                token.HasOne<AppUser>()
                    .WithMany()
                    .HasForeignKey(t => t.UserId)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<TaskItem>(task =>
            {
                task.ToTable("Tasks", t =>
                {
                    t.HasCheckConstraint("CK_Tasks_Priority", "[Priority] IS NULL OR [Priority] BETWEEN 1 AND 10");
                    t.HasCheckConstraint("CK_Tasks_Progress", "[Progress] IS NULL OR [Progress] >= 0");
                    t.HasCheckConstraint("CK_Tasks_ProgressTarget", "[ProgressTarget] IS NULL OR [ProgressTarget] > 0");
                    // A unit measures a progress or a target, so it needs one of them.
                    t.HasCheckConstraint("CK_Tasks_ProgressUnit", "[ProgressUnit] IS NULL OR [Progress] IS NOT NULL OR [ProgressTarget] IS NOT NULL");
                    t.HasCheckConstraint("CK_Tasks_Latitude", "[Latitude] IS NULL OR [Latitude] BETWEEN -90 AND 90");
                    t.HasCheckConstraint("CK_Tasks_Longitude", "[Longitude] IS NULL OR [Longitude] BETWEEN -180 AND 180");
                    t.HasCheckConstraint("CK_Tasks_Coordinates",
                        "([Latitude] IS NULL AND [Longitude] IS NULL) OR ([Latitude] IS NOT NULL AND [Longitude] IS NOT NULL)");
                });

                task.HasKey(t => t.Id);
                task.Property(t => t.Id).ValueGeneratedOnAdd();

                task.Property(t => t.Title).HasMaxLength(200).IsRequired();
                task.Property(t => t.Description).HasMaxLength(4000);

                // Enums as text so the table is readable and survives reordering the enum.
                task.Property(t => t.Status).HasConversion<string>().HasMaxLength(20);

                // Only set while the task is Waiting (the workflow clears them when it leaves).
                task.Property(t => t.WaitingOn).HasMaxLength(TaskItem.MaxWaitingOnLength);
                task.Property(t => t.RepeatFrom).HasConversion<string>().HasMaxLength(20);

                // Stored in the row as a JSON array (EF Core primitive collection).
                task.Property(t => t.Tags);

                // Also JSON arrays in the row.
                HasJsonListColumn(task.Property(t => t.Links), null);
                HasJsonListColumn(task.Property(t => t.Reminders), ReminderJson);

                // Progress is a decimal(18,4) measure; its unit and the assignee are short text.
                task.Property(t => t.Progress).HasPrecision(18, 4);
                task.Property(t => t.ProgressTarget).HasPrecision(18, 4);
                task.Property(t => t.ProgressUnit).HasMaxLength(TaskItem.MaxProgressUnitLength);
                task.Property(t => t.Assignee).HasMaxLength(TaskItem.MaxAssigneeLength);
                task.Property(t => t.Location).HasMaxLength(TaskItem.MaxLocationLength);
                task.Property(t => t.Latitude).HasPrecision(9, 6);
                task.Property(t => t.Longitude).HasPrecision(9, 6);

                // RRULE strings are short.
                task.Property(t => t.Recurrence).HasMaxLength(500);

                // CreatedAt / UpdatedAt / CompletedAt become columns of the Tasks table.
                task.ComplexProperty(t => t.History);

                // rowversion: every UPDATE/DELETE checks it, so a write based on a stale read fails
                // with DbUpdateConcurrencyException instead of silently overwriting.
                task.Property(t => t.RowVersion).IsRowVersion();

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

                // Checked against 200,000 tasks for the list filters and sorts (priority range, overdue,
                // scheduled range, sort by any field) and for the tag counts and group totals:
                //   - ScheduledDate and DueDate ranges seek on the indexes below (a week of 773 tasks: 13 ms).
                //   - Priority, Title, CreatedAt and UpdatedAt are deliberately NOT indexed. Filtering or sorting
                //     on them is one pass over the table (about 4,200 pages, 30 to 420 ms at that size, which
                //     is far beyond a real task list), a Priority range matches too many rows for a seek to
                //     win, and an UpdatedAt index would be rewritten on every edit.
                //   - Sorting by due date puts undated tasks last (a CASE sort key), which no index can serve.
                // Revisit if lists of tens of thousands of tasks become normal.
                // The milestone the task is aimed at. Restrict: a milestone that tasks still point at cannot be deleted.
                task.HasOne<Milestone>()
                    .WithMany()
                    .HasForeignKey(t => t.MilestoneId)
                    .OnDelete(DeleteBehavior.Restrict);

                task.HasIndex(t => t.Status);
                task.HasIndex(t => t.DueDate);
                task.HasIndex(t => t.ScheduledDate);
                task.HasIndex(t => t.ParentId);

                // The manual order among siblings (Rank is a BIGINT, neighbours RankGap apart). This index
                // serves "the siblings of X in order", which every move, create and reparent reads.
                task.HasIndex(t => new { t.ParentId, t.Rank });
                task.HasIndex(t => t.LinkedTaskId);
                task.HasIndex(t => t.MilestoneId);
                // One task per owner and Idempotency-Key: two racing creates with one key can't both save.
                task.HasIndex(t => new { t.OwnerId, t.ClientKey })
                    .IsUnique()
                    .HasFilter("[ClientKey] IS NOT NULL")
                    .HasDatabaseName("IX_Tasks_ClientKey");

                // The creating account. No cascade: deleting an account never deletes data.
                task.Property(x => x.OwnerId).HasMaxLength(450);
                task.HasOne<AppUser>()
                    .WithMany()
                    .HasForeignKey(x => x.OwnerId)
                    .OnDelete(DeleteBehavior.Restrict);
                task.HasIndex(x => x.OwnerId);
            });

            modelBuilder.Entity<Group>(group =>
            {
                group.ToTable("Groups");

                group.HasKey(g => g.Id);
                group.Property(g => g.Id).ValueGeneratedOnAdd();

                group.Property(g => g.Name).HasMaxLength(100).IsRequired();
                group.Property(g => g.Description).HasMaxLength(500);
                group.Property(g => g.Color).HasMaxLength(7); // "#rrggbb"
                HasJsonListColumn(group.Property(g => g.Links), null);

                group.Property(g => g.RowVersion).IsRowVersion();

                // Nesting. Restrict for the same reason as tasks: SQL Server forbids cascade
                // cycles on a self reference, and deleting a group never silently deletes others.
                group.HasOne<Group>()
                    .WithMany()
                    .HasForeignKey(g => g.ParentId)
                    .OnDelete(DeleteBehavior.Restrict);

                // Sibling names are unique per owner. The default filter on a unique index over a
                // nullable column leaves NULLs unchecked, which would let two top-level groups share
                // a name, so the filter is switched off. SQL Server then treats NULL parents (and
                // NULL owners) as equal, and its default collation ignores upper/lower case.
                group.HasIndex(g => new { g.OwnerId, g.ParentId, g.Name })
                    .IsUnique()
                    .HasFilter(null);
                group.HasIndex(g => g.ParentId);

                // The creating account. No cascade: deleting an account never deletes data.
                group.Property(x => x.OwnerId).HasMaxLength(450);
                group.HasOne<AppUser>()
                    .WithMany()
                    .HasForeignKey(x => x.OwnerId)
                    .OnDelete(DeleteBehavior.Restrict);
                group.HasIndex(x => x.OwnerId);
            });

            // Milestones: targets that tasks are aimed at, in a group (project) or in none.
            modelBuilder.Entity<Milestone>(milestone =>
            {
                milestone.ToTable("Milestones", t => t.HasCheckConstraint("CK_Milestones_ProgressOverride", "[ProgressOverride] IS NULL OR [ProgressOverride] BETWEEN 0 AND 100"));

                milestone.HasKey(m => m.Id);
                milestone.Property(m => m.Id).ValueGeneratedOnAdd();

                milestone.Property(m => m.Name).HasMaxLength(Milestone.MaxNameLength).IsRequired();
                milestone.Property(m => m.Kind).HasMaxLength(Milestone.MaxKindLength);
                milestone.Property(m => m.Description).HasMaxLength(Milestone.MaxDescriptionLength);
                milestone.Property(m => m.Status).HasConversion<string>().HasMaxLength(20);

                milestone.Property(m => m.RowVersion).IsRowVersion();

                // No cascade: deleting a group never silently deletes its milestones.
                milestone.HasOne<Group>()
                    .WithMany()
                    .HasForeignKey(m => m.GroupId)
                    .OnDelete(DeleteBehavior.Restrict);

                // Names are unique per owner within a group, ignoring case, null group included (the
                // filter is switched off for the same reason as on the group names).
                milestone.HasIndex(m => new { m.OwnerId, m.GroupId, m.Name })
                    .IsUnique()
                    .HasFilter(null);
                milestone.HasIndex(m => m.GroupId);

                milestone.Property(m => m.ProgressOverride).HasColumnType("tinyint");

                // The finish task. Deleting the task only clears the link.
                milestone.HasOne<TaskItem>()
                    .WithMany()
                    .HasForeignKey(m => m.FinishTaskId)
                    .OnDelete(DeleteBehavior.SetNull);

                // The creating account. No cascade: deleting an account never deletes data.
                milestone.Property(x => x.OwnerId).HasMaxLength(450);
                milestone.HasOne<AppUser>()
                    .WithMany()
                    .HasForeignKey(x => x.OwnerId)
                    .OnDelete(DeleteBehavior.Restrict);
                milestone.HasIndex(x => x.OwnerId);
            });

            // Which tasks are directly in which groups. The rows go when the task goes; a group
            // that still has tasks cannot be deleted.
            modelBuilder.Entity<TaskGroup>(link =>
            {
                link.ToTable("TaskGroups");

                link.HasKey(m => new { m.TaskId, m.GroupId });

                link.HasOne<TaskItem>()
                    .WithMany(t => t.Memberships)
                    .HasForeignKey(m => m.TaskId)
                    .OnDelete(DeleteBehavior.Cascade);

                link.HasOne<Group>()
                    .WithMany()
                    .HasForeignKey(m => m.GroupId)
                    .OnDelete(DeleteBehavior.Restrict);

                link.HasIndex(m => m.GroupId);
            });

            // Which task is blocked by which. NO ACTION on both keys: SQL Server forbids two cascade
            // paths from the same table, so deleting a task removes its rows (both directions) in code,
            // in the same save as the delete. Being a blocker never stops a task being deleted.
            modelBuilder.Entity<TaskDependency>(link =>
            {
                link.ToTable("TaskDependencies", t => t.HasCheckConstraint("CK_TaskDependencies_NotSelf", "[TaskId] <> [BlockedById]"));

                link.HasKey(d => new { d.TaskId, d.BlockedById });

                link.HasOne<TaskItem>()
                    .WithMany(t => t.Dependencies)
                    .HasForeignKey(d => d.TaskId)
                    .OnDelete(DeleteBehavior.Restrict);

                link.HasOne<TaskItem>()
                    .WithMany()
                    .HasForeignKey(d => d.BlockedById)
                    .OnDelete(DeleteBehavior.Restrict);

                // The key serves "what blocks this task"; this serves "what does this task block".
                link.HasIndex(d => d.BlockedById);
            });

            // Append-only notes on a task. They live in their own table with no navigation from the
            // task, so adding one never writes (or moves the rowversion of) the task row. They go
            // when the task goes.
            modelBuilder.Entity<TaskNote>(note =>
            {
                note.ToTable("TaskNotes");

                note.HasKey(n => n.Id);
                note.Property(n => n.Id).ValueGeneratedOnAdd();

                note.Property(n => n.Body).HasMaxLength(4000).IsRequired();
                note.Property(n => n.Kind).HasConversion<string>().HasMaxLength(20);

                note.HasOne<TaskItem>()
                    .WithMany()
                    .HasForeignKey(n => n.TaskId)
                    .OnDelete(DeleteBehavior.Cascade);

                // Notes are listed per task, oldest first: this index is that filter and sort.
                note.HasIndex(n => new { n.TaskId, n.CreatedAt });
            });

            // The completion log: one row per complete or skip. Like notes, no navigation from the
            // task, so a row is written in the same save as the task change but never by itself
            // writes the task row. The rows go when the task goes.
            modelBuilder.Entity<TaskCompletion>(completion =>
            {
                completion.ToTable("TaskCompletions");

                completion.HasKey(c => c.Id);
                completion.Property(c => c.Id).ValueGeneratedOnAdd();

                completion.Property(c => c.Note).HasMaxLength(TaskCompletion.MaxNoteLength);

                completion.HasOne<TaskItem>()
                    .WithMany()
                    .HasForeignKey(c => c.TaskId)
                    .OnDelete(DeleteBehavior.Cascade);

                // Listed per task, newest first: this index is that filter and sort.
                completion.HasIndex(c => new { c.TaskId, c.CompletedAt });
            });
        }

        public override int SaveChanges(bool acceptAllChangesOnSuccess)
        {
            var clear = StampMilestoneChanges();
            if (clear.Count > 0)
                ClearFinishLinks(Milestones.Where(m => m.FinishTaskId != null && clear.Keys.Contains(m.FinishTaskId.Value)).ToList(), clear);
            RefuseOthersRows();
            return base.SaveChanges(acceptAllChangesOnSuccess);
        }

        public override async Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
        {
            var clear = StampMilestoneChanges();
            if (clear.Count > 0)
                ClearFinishLinks(await Milestones.Where(m => m.FinishTaskId != null && clear.Keys.Contains(m.FinishTaskId.Value)).ToListAsync(cancellationToken), clear);
            RefuseOthersRows();
            return await base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
        }

        // A request only ever writes rows of the account it is working as. A write into a shared project goes through
        // SharedAccess, which works as the owner; anything that gets here another way is a mistake, not a permission.
        private void RefuseOthersRows()
        {
            if (Unrestricted) return;

            var others = ChangeTracker.Entries()
                .Where(e => e.State is EntityState.Added or EntityState.Modified or EntityState.Deleted
                    && e.Entity is TaskItem or Group or Milestone or CalendarFeed)
                .Any(e => (string?)e.Property("OwnerId").CurrentValue != CurrentId
                    || (e.State != EntityState.Added && (string?)e.Property("OwnerId").OriginalValue != CurrentId));
            if (others)
                throw new InvalidOperationException("A request may only write rows of the account it is working as.");
        }

        // Keeps TaskItem.MilestoneSetAt, and works out which tasks stop being a finish task: one that moves to another
        // milestone (or none), is cancelled or starts repeating. Returns those task ids, each with the milestone it may
        // still finish (its own, when only the milestone changed) or null for none.
        private Dictionary<int, int?> StampMilestoneChanges()
        {
            ChangeTracker.DetectChanges();
            var now = time.GetLocalNow().DateTime;
            var clear = new Dictionary<int, int?>();

            foreach (var entry in ChangeTracker.Entries<TaskItem>())
            {
                var task = entry.Entity;
                if (entry.State == EntityState.Added)
                {
                    task.MilestoneSetAt = task.MilestoneId is null ? null : now;
                    continue;
                }
                if (entry.State != EntityState.Modified)
                    continue;

                var milestone = entry.Property(t => t.MilestoneId);
                var movedMilestone = !Equals(milestone.OriginalValue, milestone.CurrentValue);
                if (movedMilestone)
                    task.MilestoneSetAt = task.MilestoneId is null ? null : now;

                var status = entry.Property(t => t.Status);
                var cancelled = task.Status == StatusType.Cancelled && status.OriginalValue != StatusType.Cancelled;
                var repeats = !string.IsNullOrWhiteSpace(task.Recurrence) && string.IsNullOrWhiteSpace(entry.Property(t => t.Recurrence).OriginalValue);

                if (cancelled || repeats)
                    clear[task.Id] = null;
                else if (movedMilestone)
                    clear[task.Id] = task.MilestoneId;
            }

            return clear;
        }

        private static void ClearFinishLinks(List<Milestone> milestones, Dictionary<int, int?> clear)
        {
            foreach (var milestone in milestones)
            {
                // A task whose milestone changed still finishes the one it now points at (never the case today, as
                // a milestone's finish task must point at it, but cheap to keep right).
                if (clear[milestone.FinishTaskId!.Value] != milestone.Id)
                    milestone.FinishTaskId = null;
            }
        }
    }
}
