/*
    TaskTracker database: everything needed to set it up from nothing.

    Run it once against your SQL Server, in SSMS / Azure Data Studio, or from a terminal:

        sqlcmd -S . -E -i TaskTracker.Api\Data\schema.sql

    (-S is the server, "." being the default local instance; -E is Windows authentication.)

    It creates the TaskTracker database if it is missing, then its tables. Run it on a database
    that is new or empty: it does not upgrade an existing one. The connection string the API
    uses is ConnectionStrings:TaskTracker in appsettings.json.

    When the model in TaskTracker.Api changes, change this file to match.
    The tests apply everything after the USE line below to a throwaway database and then
    exercise the API on it, so a script that has drifted from the model fails them.
*/

IF DB_ID(N'TaskTracker') IS NULL
    CREATE DATABASE [TaskTracker];
GO

USE [TaskTracker];
GO

-- Groups: projects or areas ("TaskTracker", "coding", "home"). They nest through ParentId.
CREATE TABLE [dbo].[Groups] (
    [Id]          INT            IDENTITY(1, 1) NOT NULL,
    [Name]        NVARCHAR(100)  NOT NULL,
    [Description] NVARCHAR(500)  NULL,
    [Color]       NVARCHAR(7)    NULL,          -- "#rrggbb"
    [Archived]    BIT            NOT NULL,
    [ParentId]    INT            NULL,
    [Links]       NVARCHAR(MAX)  NOT NULL,      -- JSON array of objects with url, label, thumbnailUrl
    [RowVersion]  ROWVERSION     NOT NULL,      -- changes on every write; the API's ETag

    CONSTRAINT [PK_Groups] PRIMARY KEY ([Id]),

    -- No cascade: deleting a group never silently deletes its subgroups.
    CONSTRAINT [FK_Groups_Groups_ParentId] FOREIGN KEY ([ParentId])
        REFERENCES [dbo].[Groups] ([Id]) ON DELETE NO ACTION
);
GO

-- Sibling names are unique, top level included (SQL Server treats NULL parents as equal in a
-- unique index, and its default collation ignores upper/lower case). Also serves lookups by ParentId.
CREATE UNIQUE INDEX [IX_Groups_ParentId_Name] ON [dbo].[Groups] ([ParentId], [Name]);
GO

-- Tasks: anything someone intends to get done. They nest (ParentId) and can follow up on an earlier task (LinkedTaskId).
CREATE TABLE [dbo].[Tasks] (
    [Id]                  INT            IDENTITY(1, 1) NOT NULL,
    [Title]               NVARCHAR(200)  NOT NULL,
    [Description]         NVARCHAR(4000) NULL,
    [Status]              NVARCHAR(20)   NOT NULL,   -- Backlog, ToDo, InProgress, Done, Cancelled
    [Priority]            INT            NULL,       -- 1 to 10
    [Tags]                NVARCHAR(MAX)  NOT NULL,   -- JSON array of strings
    [Links]               NVARCHAR(MAX)  NOT NULL,   -- JSON array of objects with url, label, thumbnailUrl
    [ParentId]            INT            NULL,
    [LinkedTaskId]        INT            NULL,
    [DueDate]             DATETIME2      NULL,
    [ScheduledDate]       DATETIME2      NULL,
    [Recurrence]          NVARCHAR(500)  NULL,       -- iCalendar RRULE
    [RepeatFrom]          NVARCHAR(20)   NOT NULL,   -- Schedule, Completion
    [CompletionCount]     INT            NOT NULL,
    [History_CreatedAt]   DATETIME2      NOT NULL,
    [History_UpdatedAt]   DATETIME2      NOT NULL,
    [History_CompletedAt] DATETIME2      NULL,
    [RowVersion]          ROWVERSION     NOT NULL,   -- changes on every write; the API's ETag

    CONSTRAINT [PK_Tasks] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_Tasks_Priority] CHECK ([Priority] IS NULL OR [Priority] BETWEEN 1 AND 10),

    -- No cascade on either: SQL Server forbids cascade cycles on a self reference, and
    -- deleting a task never silently touches other tasks.
    CONSTRAINT [FK_Tasks_Tasks_ParentId] FOREIGN KEY ([ParentId])
        REFERENCES [dbo].[Tasks] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_Tasks_Tasks_LinkedTaskId] FOREIGN KEY ([LinkedTaskId])
        REFERENCES [dbo].[Tasks] ([Id]) ON DELETE NO ACTION
);
GO

CREATE INDEX [IX_Tasks_Status]        ON [dbo].[Tasks] ([Status]);
CREATE INDEX [IX_Tasks_DueDate]       ON [dbo].[Tasks] ([DueDate]);
CREATE INDEX [IX_Tasks_ScheduledDate] ON [dbo].[Tasks] ([ScheduledDate]);
CREATE INDEX [IX_Tasks_ParentId]      ON [dbo].[Tasks] ([ParentId]);
CREATE INDEX [IX_Tasks_LinkedTaskId]  ON [dbo].[Tasks] ([LinkedTaskId]);
GO

-- Which tasks are directly in which groups.
-- The rows go when the task goes; a group that still has tasks cannot be deleted.
CREATE TABLE [dbo].[TaskGroups] (
    [TaskId]  INT NOT NULL,
    [GroupId] INT NOT NULL,

    CONSTRAINT [PK_TaskGroups] PRIMARY KEY ([TaskId], [GroupId]),
    CONSTRAINT [FK_TaskGroups_Tasks_TaskId] FOREIGN KEY ([TaskId])
        REFERENCES [dbo].[Tasks] ([Id]) ON DELETE CASCADE,
    CONSTRAINT [FK_TaskGroups_Groups_GroupId] FOREIGN KEY ([GroupId])
        REFERENCES [dbo].[Groups] ([Id]) ON DELETE NO ACTION
);
GO

CREATE INDEX [IX_TaskGroups_GroupId] ON [dbo].[TaskGroups] ([GroupId]);
GO

-- Notes on a task: append-only (added and read, never edited or deleted on their own).
-- They live apart from the task row, so adding one doesn't move the task's RowVersion.
-- The rows go when the task goes.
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
GO

CREATE INDEX [IX_TaskNotes_TaskId_CreatedAt] ON [dbo].[TaskNotes] ([TaskId], [CreatedAt]);
GO

-- The completion log: one row per complete or skip of a task, written in the same save as the task.
-- DueDate and ScheduledDate are the occurrence it was for (the task's dates just before it moved on).
-- The rows go when the task goes.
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
GO

CREATE INDEX [IX_TaskCompletions_TaskId_CompletedAt] ON [dbo].[TaskCompletions] ([TaskId], [CompletedAt]);
GO
