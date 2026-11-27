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
