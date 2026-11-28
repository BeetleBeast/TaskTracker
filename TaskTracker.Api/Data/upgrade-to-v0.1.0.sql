/*
    Upgrades an existing TaskTracker database (made with schema.sql from V0.0.4) to V0.1.0.
    A new database doesn't need it: schema.sql already creates everything.

        sqlcmd -S . -E -i TaskTracker.Api\Data\upgrade-to-v0.1.0.sql

    Safe to run more than once: each step checks whether it has already been done.
    Back up the database first.
*/

USE [TaskTracker];
GO

-- Links on tasks and groups: a JSON array, empty for the rows that are already there.
IF COL_LENGTH(N'dbo.Tasks', N'Links') IS NULL
BEGIN
    ALTER TABLE [dbo].[Tasks] ADD [Links] NVARCHAR(MAX) NOT NULL
        CONSTRAINT [DF_Tasks_Links_Upgrade] DEFAULT N'[]';
    ALTER TABLE [dbo].[Tasks] DROP CONSTRAINT [DF_Tasks_Links_Upgrade];
END
GO

IF COL_LENGTH(N'dbo.Groups', N'Links') IS NULL
BEGIN
    ALTER TABLE [dbo].[Groups] ADD [Links] NVARCHAR(MAX) NOT NULL
        CONSTRAINT [DF_Groups_Links_Upgrade] DEFAULT N'[]';
    ALTER TABLE [dbo].[Groups] DROP CONSTRAINT [DF_Groups_Links_Upgrade];
END
GO

-- Notes on tasks (same definition as in schema.sql).
IF OBJECT_ID(N'dbo.TaskNotes', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[TaskNotes] (
        [Id]        INT            IDENTITY(1, 1) NOT NULL,
        [TaskId]    INT            NOT NULL,
        [Body]      NVARCHAR(4000) NOT NULL,
        [Kind]      NVARCHAR(20)   NULL,       -- Feedback, Decision, Log
        [CreatedAt] DATETIME2      NOT NULL,

        CONSTRAINT [PK_TaskNotes] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_TaskNotes_Tasks_TaskId] FOREIGN KEY ([TaskId])
            REFERENCES [dbo].[Tasks] ([Id]) ON DELETE CASCADE
    );

    CREATE INDEX [IX_TaskNotes_TaskId_CreatedAt] ON [dbo].[TaskNotes] ([TaskId], [CreatedAt]);
END
GO

-- The completion log (same definition as in schema.sql). It starts empty: tasks completed before the
-- upgrade keep their CompletionCount and CompletedAt, but have no rows, since that history was never kept.
IF OBJECT_ID(N'dbo.TaskCompletions', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[TaskCompletions] (
        [Id]            INT            IDENTITY(1, 1) NOT NULL,
        [TaskId]        INT            NOT NULL,
        [CompletedAt]   DATETIME2      NOT NULL,
        [Skipped]       BIT            NOT NULL,   -- 1 when the occurrence was skipped, not done
        [Note]          NVARCHAR(4000) NULL,
        [DueDate]       DATETIME2      NULL,
        [ScheduledDate] DATETIME2      NULL,

        CONSTRAINT [PK_TaskCompletions] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_TaskCompletions_Tasks_TaskId] FOREIGN KEY ([TaskId])
            REFERENCES [dbo].[Tasks] ([Id]) ON DELETE CASCADE
    );

    CREATE INDEX [IX_TaskCompletions_TaskId_CompletedAt] ON [dbo].[TaskCompletions] ([TaskId], [CompletedAt]);
END
GO

-- Milestones: targets that tasks are aimed at (same definition as in schema.sql). The table starts empty.
IF OBJECT_ID(N'dbo.Milestones', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[Milestones] (
        [Id]          INT            IDENTITY(1, 1) NOT NULL,
        [Name]        NVARCHAR(100)  NOT NULL,
        [Kind]        NVARCHAR(50)   NULL,          -- free text: release, event, delivery, deadline, anything
        [Description] NVARCHAR(500)  NULL,
        [TargetDate]  DATETIME2      NULL,          -- wall-clock time, no offset
        [Status]      NVARCHAR(20)   NOT NULL,      -- Planned, Active, Reached
        [ReachedAt]   DATETIME2      NULL,          -- set by the server when it is reached
        [GroupId]     INT            NULL,
        [RowVersion]  ROWVERSION     NOT NULL,      -- changes on every write; the API's ETag

        CONSTRAINT [PK_Milestones] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Milestones_Groups_GroupId] FOREIGN KEY ([GroupId])
            REFERENCES [dbo].[Groups] ([Id]) ON DELETE NO ACTION
    );

    CREATE UNIQUE INDEX [IX_Milestones_GroupId_Name] ON [dbo].[Milestones] ([GroupId], [Name]);
END
GO

-- At most one Active milestone per group. A filtered index needs QUOTED_IDENTIFIER ON, which sqlcmd
-- leaves off unless it is started with -I.
SET QUOTED_IDENTIFIER ON;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Milestones_GroupId_Active' AND object_id = OBJECT_ID(N'dbo.Milestones'))
    CREATE UNIQUE INDEX [IX_Milestones_GroupId_Active] ON [dbo].[Milestones] ([GroupId]) WHERE [Status] = N'Active';
GO

-- The milestone a task is aimed at: empty for the rows that are already there.
IF COL_LENGTH(N'dbo.Tasks', N'MilestoneId') IS NULL
    ALTER TABLE [dbo].[Tasks] ADD [MilestoneId] INT NULL;
GO

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Tasks_Milestones_MilestoneId' AND parent_object_id = OBJECT_ID(N'dbo.Tasks'))
    ALTER TABLE [dbo].[Tasks] ADD CONSTRAINT [FK_Tasks_Milestones_MilestoneId] FOREIGN KEY ([MilestoneId])
        REFERENCES [dbo].[Milestones] ([Id]) ON DELETE NO ACTION;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Tasks_MilestoneId' AND object_id = OBJECT_ID(N'dbo.Tasks'))
    CREATE INDEX [IX_Tasks_MilestoneId] ON [dbo].[Tasks] ([MilestoneId]);
GO

-- The Waiting status: who or what a Waiting task waits on, and when to chase it up. Both are empty
-- for the rows that are already there, since none of them is Waiting yet. (Status is text, so the
-- new Waiting and InReview values need no change to that column.)
IF COL_LENGTH(N'dbo.Tasks', N'WaitingOn') IS NULL
    ALTER TABLE [dbo].[Tasks] ADD [WaitingOn] NVARCHAR(200) NULL;
GO

IF COL_LENGTH(N'dbo.Tasks', N'FollowUpDate') IS NULL
    ALTER TABLE [dbo].[Tasks] ADD [FollowUpDate] DATETIME2 NULL;
GO

-- Manual order among siblings. Every existing task gets a rank: each sibling list (the tasks with the
-- same ParentId; the top-level tasks are one list) is numbered 1024, 2048, ... in the order the list
-- had until now, which was by Id, leaving room between neighbours so one move only writes the moved task.
-- The default is only there to fill the existing rows: the API always sets the rank itself.
IF COL_LENGTH(N'dbo.Tasks', N'Rank') IS NULL
BEGIN
    ALTER TABLE [dbo].[Tasks] ADD [Rank] BIGINT NOT NULL
        CONSTRAINT [DF_Tasks_Rank_Upgrade] DEFAULT 0;
END
GO

-- A separate batch, so the column exists when it is compiled. A new database from schema.sql never gets here.
IF EXISTS (SELECT 1 FROM sys.default_constraints WHERE name = N'DF_Tasks_Rank_Upgrade' AND parent_object_id = OBJECT_ID(N'dbo.Tasks'))
BEGIN
    UPDATE t
    SET [Rank] = n.[Number] * 1024
    FROM [dbo].[Tasks] AS t
    JOIN (
        SELECT [Id], ROW_NUMBER() OVER (PARTITION BY [ParentId] ORDER BY [Id]) AS [Number]
        FROM [dbo].[Tasks]
    ) AS n ON n.[Id] = t.[Id];

    ALTER TABLE [dbo].[Tasks] DROP CONSTRAINT [DF_Tasks_Rank_Upgrade];
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Tasks_ParentId_Rank' AND object_id = OBJECT_ID(N'dbo.Tasks'))
    CREATE INDEX [IX_Tasks_ParentId_Rank] ON [dbo].[Tasks] ([ParentId], [Rank]);
GO

-- Blocked-by dependencies (same definition as in schema.sql). The table starts empty. NO ACTION on both
-- keys: deleting a task removes its rows in both directions in the same save (done by the API).
IF OBJECT_ID(N'dbo.TaskDependencies', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[TaskDependencies] (
        [TaskId]      INT NOT NULL,
        [BlockedById] INT NOT NULL,

        CONSTRAINT [PK_TaskDependencies] PRIMARY KEY ([TaskId], [BlockedById]),
        CONSTRAINT [CK_TaskDependencies_NotSelf] CHECK ([TaskId] <> [BlockedById]),
        CONSTRAINT [FK_TaskDependencies_Tasks_TaskId] FOREIGN KEY ([TaskId])
            REFERENCES [dbo].[Tasks] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_TaskDependencies_Tasks_BlockedById] FOREIGN KEY ([BlockedById])
            REFERENCES [dbo].[Tasks] ([Id]) ON DELETE NO ACTION
    );
END
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_TaskDependencies_BlockedById' AND object_id = OBJECT_ID(N'dbo.TaskDependencies'))
    CREATE INDEX [IX_TaskDependencies_BlockedById] ON [dbo].[TaskDependencies] ([BlockedById]);
GO

-- Reminders on tasks: a JSON array, empty for the rows that are already there. The default only fills those rows
-- (the API always writes the list itself), so it is dropped again straight after.
IF COL_LENGTH(N'dbo.Tasks', N'Reminders') IS NULL
BEGIN
    ALTER TABLE [dbo].[Tasks] ADD [Reminders] NVARCHAR(MAX) NOT NULL
        CONSTRAINT [DF_Tasks_Reminders_Upgrade] DEFAULT N'[]';
    ALTER TABLE [dbo].[Tasks] DROP CONSTRAINT [DF_Tasks_Reminders_Upgrade];
END
GO

-- Progress, its target and unit, and the assignee: empty for the rows that are already there.
IF COL_LENGTH(N'dbo.Tasks', N'Progress') IS NULL
    ALTER TABLE [dbo].[Tasks] ADD [Progress] DECIMAL(18, 4) NULL;
GO

IF COL_LENGTH(N'dbo.Tasks', N'ProgressTarget') IS NULL
    ALTER TABLE [dbo].[Tasks] ADD [ProgressTarget] DECIMAL(18, 4) NULL;
GO

IF COL_LENGTH(N'dbo.Tasks', N'ProgressUnit') IS NULL
    ALTER TABLE [dbo].[Tasks] ADD [ProgressUnit] NVARCHAR(20) NULL;
GO

IF COL_LENGTH(N'dbo.Tasks', N'Assignee') IS NULL
    ALTER TABLE [dbo].[Tasks] ADD [Assignee] NVARCHAR(100) NULL;
GO

-- The checks on the new columns (same definitions as in schema.sql).
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_Tasks_Progress' AND parent_object_id = OBJECT_ID(N'dbo.Tasks'))
    ALTER TABLE [dbo].[Tasks] ADD CONSTRAINT [CK_Tasks_Progress] CHECK ([Progress] IS NULL OR [Progress] >= 0);
GO

IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_Tasks_ProgressTarget' AND parent_object_id = OBJECT_ID(N'dbo.Tasks'))
    ALTER TABLE [dbo].[Tasks] ADD CONSTRAINT [CK_Tasks_ProgressTarget] CHECK ([ProgressTarget] IS NULL OR [ProgressTarget] > 0);
GO

IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_Tasks_ProgressUnit' AND parent_object_id = OBJECT_ID(N'dbo.Tasks'))
    ALTER TABLE [dbo].[Tasks] ADD CONSTRAINT [CK_Tasks_ProgressUnit] CHECK ([ProgressUnit] IS NULL OR [Progress] IS NOT NULL OR [ProgressTarget] IS NOT NULL);
GO
