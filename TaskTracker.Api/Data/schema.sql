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
    [OwnerId]     NVARCHAR(450)  NULL,          -- the account that created it (AspNetUsers.Id); null for the API key or accounts off
    [RowVersion]  ROWVERSION     NOT NULL,      -- changes on every write; the API's ETag

    CONSTRAINT [PK_Groups] PRIMARY KEY ([Id]),

    -- No cascade: deleting a group never silently deletes its subgroups.
    CONSTRAINT [FK_Groups_Groups_ParentId] FOREIGN KEY ([ParentId])
        REFERENCES [dbo].[Groups] ([Id]) ON DELETE NO ACTION
);
GO

-- Sibling names are unique per owner, top level included (SQL Server treats NULL parents and owners as
-- equal in a unique index, and its default collation ignores upper/lower case).
CREATE UNIQUE INDEX [IX_Groups_OwnerId_ParentId_Name] ON [dbo].[Groups] ([OwnerId], [ParentId], [Name]);
CREATE INDEX [IX_Groups_ParentId] ON [dbo].[Groups] ([ParentId]);
GO

-- Milestones: targets that tasks are aimed at (a release, an event day, a design delivery, a deadline).
-- A milestone belongs to a group (the project) or to none. Created before Tasks, which point at it.
CREATE TABLE [dbo].[Milestones] (
    [Id]          INT            IDENTITY(1, 1) NOT NULL,
    [Name]        NVARCHAR(100)  NOT NULL,
    [Kind]        NVARCHAR(50)   NULL,          -- free text: release, event, delivery, deadline, anything
    [Description] NVARCHAR(500)  NULL,
    [TargetDate]  DATETIME2      NULL,          -- wall-clock time, no offset
    [Status]      NVARCHAR(20)   NOT NULL,      -- Planned, Active, Reached
    [ReachedAt]   DATETIME2      NULL,          -- set by the server when it is reached
    [GroupId]     INT            NULL,
    [ProgressOverride] TINYINT   NULL,          -- progress set by hand, 0 to 100; null: from its tasks
    [FinishTaskId] INT           NULL,          -- the task whose completion reaches it (foreign key added after Tasks)
    [TargetSetAt] DATETIME2      NULL,          -- when the target date was last set (server time)
    [OwnerId]     NVARCHAR(450)  NULL,          -- the account that created it (AspNetUsers.Id); null for the API key or accounts off
    [RowVersion]  ROWVERSION     NOT NULL,      -- changes on every write; the API's ETag

    CONSTRAINT [PK_Milestones] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_Milestones_ProgressOverride] CHECK ([ProgressOverride] IS NULL OR [ProgressOverride] BETWEEN 0 AND 100),

    -- No cascade: deleting a group never silently deletes its milestones.
    CONSTRAINT [FK_Milestones_Groups_GroupId] FOREIGN KEY ([GroupId])
        REFERENCES [dbo].[Groups] ([Id]) ON DELETE NO ACTION
);
GO

-- Names are unique per owner within a group, no group included (SQL Server treats NULL groups and owners
-- as equal in a unique index, and its default collation ignores upper/lower case).
CREATE UNIQUE INDEX [IX_Milestones_OwnerId_GroupId_Name] ON [dbo].[Milestones] ([OwnerId], [GroupId], [Name]);
CREATE INDEX [IX_Milestones_GroupId] ON [dbo].[Milestones] ([GroupId]);
GO

-- Tasks: anything someone intends to get done. They nest (ParentId) and can follow up on an earlier task (LinkedTaskId).
CREATE TABLE [dbo].[Tasks] (
    [Id]                  INT            IDENTITY(1, 1) NOT NULL,
    [Title]               NVARCHAR(200)  NOT NULL,
    [Description]         NVARCHAR(4000) NULL,
    [Status]              NVARCHAR(20)   NOT NULL,   -- Backlog, ToDo, InProgress, Waiting, InReview, Done, Cancelled
    [WaitingOn]           NVARCHAR(200)  NULL,       -- only while Waiting: who or what it waits on
    [FollowUpDate]        DATETIME2      NULL,       -- only while Waiting: when to chase it up
    [Priority]            INT            NULL,       -- 1 to 10
    [Tags]                NVARCHAR(MAX)  NOT NULL,   -- JSON array of strings
    [Links]               NVARCHAR(MAX)  NOT NULL,   -- JSON array of objects with url, label, thumbnailUrl
    [Reminders]           NVARCHAR(MAX)  NOT NULL,   -- JSON array of objects with MinutesBefore and Of (Due or Scheduled)
    [Progress]            DECIMAL(18, 4) NULL,       -- how far along, in ProgressUnit; a counter when there is no target
    [ProgressTarget]      DECIMAL(18, 4) NULL,       -- the measure to reach, above 0
    [ProgressUnit]        NVARCHAR(20)   NULL,       -- what Progress is counted in, e.g. words, pages, EUR
    [Assignee]            NVARCHAR(100)  NULL,       -- who the task is for, or who did it (free text)
    [Location]            NVARCHAR(200)  NULL,       -- where it happens: a place name or address
    [Latitude]            DECIMAL(9, 6)  NULL,       -- the place's coordinates, both or neither
    [Longitude]           DECIMAL(9, 6)  NULL,
    [ParentId]            INT            NULL,
    [LinkedTaskId]        INT            NULL,
    [Rank]                BIGINT         NOT NULL,   -- manual order among siblings (same ParentId, top level is one list); neighbours 1024 apart
    [MilestoneId]         INT            NULL,       -- the milestone the task is aimed at
    [MilestoneSetAt]      DATETIME2      NULL,       -- when MilestoneId was last set (server time)
    [DueDate]            DATETIME2      NULL,
    [ScheduledDate]       DATETIME2      NULL,
    [Recurrence]          NVARCHAR(500)  NULL,       -- iCalendar RRULE
    [RepeatFrom]          NVARCHAR(20)   NOT NULL,   -- Schedule, Completion
    [CompletionCount]     INT            NOT NULL,
    [OwnerId]             NVARCHAR(450)  NULL,       -- the account that created it (AspNetUsers.Id); null for the API key or accounts off
    [ClientKey]           UNIQUEIDENTIFIER NULL,     -- the Idempotency-Key it was created with, if any; never sent in a response
    [History_CreatedAt]   DATETIME2      NOT NULL,
    [History_UpdatedAt]   DATETIME2      NOT NULL,
    [History_CompletedAt] DATETIME2      NULL,
    [RowVersion]          ROWVERSION     NOT NULL,   -- changes on every write; the API's ETag

    CONSTRAINT [PK_Tasks] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_Tasks_Priority] CHECK ([Priority] IS NULL OR [Priority] BETWEEN 1 AND 10),
    CONSTRAINT [CK_Tasks_Progress] CHECK ([Progress] IS NULL OR [Progress] >= 0),
    CONSTRAINT [CK_Tasks_ProgressTarget] CHECK ([ProgressTarget] IS NULL OR [ProgressTarget] > 0),
    -- A unit measures a progress or a target, so it needs one of them.
    CONSTRAINT [CK_Tasks_ProgressUnit] CHECK ([ProgressUnit] IS NULL OR [Progress] IS NOT NULL OR [ProgressTarget] IS NOT NULL),
    CONSTRAINT [CK_Tasks_Latitude] CHECK ([Latitude] IS NULL OR [Latitude] BETWEEN -90 AND 90),
    CONSTRAINT [CK_Tasks_Longitude] CHECK ([Longitude] IS NULL OR [Longitude] BETWEEN -180 AND 180),
    CONSTRAINT [CK_Tasks_Coordinates] CHECK (([Latitude] IS NULL AND [Longitude] IS NULL) OR ([Latitude] IS NOT NULL AND [Longitude] IS NOT NULL)),

    -- No cascade on either: SQL Server forbids cascade cycles on a self reference, and
    -- deleting a task never silently touches other tasks.
    CONSTRAINT [FK_Tasks_Tasks_ParentId] FOREIGN KEY ([ParentId])
        REFERENCES [dbo].[Tasks] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_Tasks_Tasks_LinkedTaskId] FOREIGN KEY ([LinkedTaskId])
        REFERENCES [dbo].[Tasks] ([Id]) ON DELETE NO ACTION,

    -- No cascade: a milestone that tasks still point at cannot be deleted.
    CONSTRAINT [FK_Tasks_Milestones_MilestoneId] FOREIGN KEY ([MilestoneId])
        REFERENCES [dbo].[Milestones] ([Id]) ON DELETE NO ACTION
);
GO

CREATE INDEX [IX_Tasks_Status]        ON [dbo].[Tasks] ([Status]);
CREATE INDEX [IX_Tasks_DueDate]       ON [dbo].[Tasks] ([DueDate]);
CREATE INDEX [IX_Tasks_ScheduledDate] ON [dbo].[Tasks] ([ScheduledDate]);
CREATE INDEX [IX_Tasks_ParentId]      ON [dbo].[Tasks] ([ParentId]);
CREATE INDEX [IX_Tasks_ParentId_Rank] ON [dbo].[Tasks] ([ParentId], [Rank]);
CREATE INDEX [IX_Tasks_LinkedTaskId]  ON [dbo].[Tasks] ([LinkedTaskId]);
CREATE INDEX [IX_Tasks_MilestoneId]   ON [dbo].[Tasks] ([MilestoneId]);
GO

-- One task per owner and Idempotency-Key. A filtered index needs QUOTED_IDENTIFIER ON, which sqlcmd leaves off unless started with -I.
SET QUOTED_IDENTIFIER ON;
GO
CREATE UNIQUE INDEX [IX_Tasks_ClientKey] ON [dbo].[Tasks] ([OwnerId], [ClientKey]) WHERE [ClientKey] IS NOT NULL;
GO

-- A milestone's finish task. Deleting the task only clears the link.
ALTER TABLE [dbo].[Milestones] ADD CONSTRAINT [FK_Milestones_Tasks_FinishTaskId] FOREIGN KEY ([FinishTaskId])
    REFERENCES [dbo].[Tasks] ([Id]) ON DELETE SET NULL;
CREATE INDEX [IX_Milestones_FinishTaskId] ON [dbo].[Milestones] ([FinishTaskId]);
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

-- Which task is blocked by which: TaskId cannot start or complete while a task it is BlockedById is open.
-- NO ACTION on both keys, since SQL Server forbids two cascade paths from the same table: deleting a task
-- removes its rows in both directions in the same save (done by the API), so being a blocker never
-- stops a task being deleted.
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
GO

CREATE INDEX [IX_TaskDependencies_BlockedById] ON [dbo].[TaskDependencies] ([BlockedById]);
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

-- Sign-in accounts (ASP.NET Core Identity), used when Auth:Accounts:Enabled is true. Email is unique (checked by the app).

CREATE TABLE [dbo].[AspNetUsers] (
    [Id]                   NVARCHAR(450)  NOT NULL,
    [UserName]             NVARCHAR(256)  NULL,
    [NormalizedUserName]   NVARCHAR(256)  NULL,
    [Email]                NVARCHAR(256)  NULL,
    [NormalizedEmail]      NVARCHAR(256)  NULL,
    [EmailConfirmed]       BIT            NOT NULL,
    [PasswordHash]         NVARCHAR(MAX)  NULL,
    [SecurityStamp]        NVARCHAR(MAX)  NULL,
    [ConcurrencyStamp]     NVARCHAR(MAX)  NULL,
    [PhoneNumber]          NVARCHAR(MAX)  NULL,
    [PhoneNumberConfirmed] BIT            NOT NULL,
    [TwoFactorEnabled]     BIT            NOT NULL,
    [LockoutEnd]           DATETIMEOFFSET NULL,
    [LockoutEnabled]       BIT            NOT NULL,
    [AccessFailedCount]    INT            NOT NULL,
    [Handle]               NVARCHAR(30)   NULL,   -- the username other accounts see and share with
    [RequestedAt]          DATETIME2(7)   NULL,   -- set while a sign-up waits for approval

    CONSTRAINT [PK_AspNetUsers] PRIMARY KEY ([Id])
);
GO

CREATE UNIQUE INDEX [IX_AspNetUsers_Handle] ON [dbo].[AspNetUsers] ([Handle]) WHERE [Handle] IS NOT NULL;
CREATE INDEX [EmailIndex] ON [dbo].[AspNetUsers] ([NormalizedEmail]);
GO

CREATE UNIQUE INDEX [UserNameIndex] ON [dbo].[AspNetUsers] ([NormalizedUserName]) WHERE [NormalizedUserName] IS NOT NULL;
GO

CREATE TABLE [dbo].[AspNetUserClaims] (
    [Id]         INT            IDENTITY(1, 1) NOT NULL,
    [UserId]     NVARCHAR(450)  NOT NULL,
    [ClaimType]  NVARCHAR(MAX)  NULL,
    [ClaimValue] NVARCHAR(MAX)  NULL,

    CONSTRAINT [PK_AspNetUserClaims] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_AspNetUserClaims_AspNetUsers_UserId] FOREIGN KEY ([UserId])
        REFERENCES [dbo].[AspNetUsers] ([Id]) ON DELETE CASCADE
);
GO

CREATE INDEX [IX_AspNetUserClaims_UserId] ON [dbo].[AspNetUserClaims] ([UserId]);
GO

CREATE TABLE [dbo].[AspNetUserLogins] (
    [LoginProvider]       NVARCHAR(450) NOT NULL,
    [ProviderKey]         NVARCHAR(450) NOT NULL,
    [ProviderDisplayName] NVARCHAR(MAX) NULL,
    [UserId]              NVARCHAR(450) NOT NULL,

    CONSTRAINT [PK_AspNetUserLogins] PRIMARY KEY ([LoginProvider], [ProviderKey]),
    CONSTRAINT [FK_AspNetUserLogins_AspNetUsers_UserId] FOREIGN KEY ([UserId])
        REFERENCES [dbo].[AspNetUsers] ([Id]) ON DELETE CASCADE
);
GO

CREATE INDEX [IX_AspNetUserLogins_UserId] ON [dbo].[AspNetUserLogins] ([UserId]);
GO

CREATE TABLE [dbo].[AspNetUserTokens] (
    [UserId]        NVARCHAR(450) NOT NULL,
    [LoginProvider] NVARCHAR(450) NOT NULL,
    [Name]          NVARCHAR(450) NOT NULL,
    [Value]         NVARCHAR(MAX) NULL,

    CONSTRAINT [PK_AspNetUserTokens] PRIMARY KEY ([UserId], [LoginProvider], [Name]),
    CONSTRAINT [FK_AspNetUserTokens_AspNetUsers_UserId] FOREIGN KEY ([UserId])
        REFERENCES [dbo].[AspNetUsers] ([Id]) ON DELETE CASCADE
);
GO

-- Who created each group, milestone and task: with accounts on a request sees only its own. No cascade: deleting an account never deletes data.
-- Added after AspNetUsers, which these keys point at.
ALTER TABLE [dbo].[Groups]     ADD CONSTRAINT [FK_Groups_AspNetUsers_OwnerId]     FOREIGN KEY ([OwnerId]) REFERENCES [dbo].[AspNetUsers] ([Id]) ON DELETE NO ACTION;
ALTER TABLE [dbo].[Milestones] ADD CONSTRAINT [FK_Milestones_AspNetUsers_OwnerId] FOREIGN KEY ([OwnerId]) REFERENCES [dbo].[AspNetUsers] ([Id]) ON DELETE NO ACTION;
ALTER TABLE [dbo].[Tasks]      ADD CONSTRAINT [FK_Tasks_AspNetUsers_OwnerId]      FOREIGN KEY ([OwnerId]) REFERENCES [dbo].[AspNetUsers] ([Id]) ON DELETE NO ACTION;
GO

CREATE INDEX [IX_Groups_OwnerId]     ON [dbo].[Groups] ([OwnerId]);
CREATE INDEX [IX_Milestones_OwnerId] ON [dbo].[Milestones] ([OwnerId]);
CREATE INDEX [IX_Tasks_OwnerId]      ON [dbo].[Tasks] ([OwnerId]);
GO

-- A calendar feed's secret address, at most one per account. Only the SHA-256 of the secret is kept.
CREATE TABLE [dbo].[CalendarFeeds] (
    [Id]        INT           IDENTITY(1, 1) NOT NULL,
    [OwnerId]   NVARCHAR(450) NULL,          -- AspNetUsers.Id; null with accounts off
    [TokenHash] BINARY(32)    NOT NULL,
    [CreatedAt] DATETIME2     NOT NULL,

    CONSTRAINT [PK_CalendarFeeds] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_CalendarFeeds_AspNetUsers_OwnerId] FOREIGN KEY ([OwnerId]) REFERENCES [dbo].[AspNetUsers] ([Id])
);
GO

CREATE UNIQUE INDEX [IX_CalendarFeeds_OwnerId]   ON [dbo].[CalendarFeeds] ([OwnerId]);
CREATE UNIQUE INDEX [IX_CalendarFeeds_TokenHash] ON [dbo].[CalendarFeeds] ([TokenHash]);
GO

-- The phones that are signed in. Only the SHA-256 of each token is kept; deleting an account signs its phones out.
CREATE TABLE [dbo].[DeviceTokens] (
    [Id]            INT           IDENTITY(1, 1) NOT NULL,
    [UserId]        NVARCHAR(450) NOT NULL,
    [TokenHash]     BINARY(32)    NOT NULL,
    [SecurityStamp] NVARCHAR(256) NOT NULL,
    [CreatedAt]     DATETIME2     NOT NULL,
    [LastUsedAt]    DATETIME2     NOT NULL,

    CONSTRAINT [PK_DeviceTokens] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_DeviceTokens_AspNetUsers_UserId] FOREIGN KEY ([UserId])
        REFERENCES [dbo].[AspNetUsers] ([Id]) ON DELETE CASCADE
);
GO

CREATE UNIQUE INDEX [IX_DeviceTokens_TokenHash] ON [dbo].[DeviceTokens] ([TokenHash]);
CREATE INDEX [IX_DeviceTokens_UserId] ON [dbo].[DeviceTokens] ([UserId]);
GO

-- Who a group is shared with. The shared group and everything below it is one project.
CREATE TABLE [dbo].[GroupMembers] (
    [GroupId] INT           NOT NULL,
    [UserId]  NVARCHAR(450) NOT NULL,
    [CoOwner] BIT           NOT NULL,

    CONSTRAINT [PK_GroupMembers] PRIMARY KEY ([GroupId], [UserId]),
    CONSTRAINT [FK_GroupMembers_Groups_GroupId] FOREIGN KEY ([GroupId])
        REFERENCES [dbo].[Groups] ([Id]) ON DELETE CASCADE,
    CONSTRAINT [FK_GroupMembers_AspNetUsers_UserId] FOREIGN KEY ([UserId])
        REFERENCES [dbo].[AspNetUsers] ([Id]) ON DELETE CASCADE
);
GO

CREATE INDEX [IX_GroupMembers_UserId] ON [dbo].[GroupMembers] ([UserId]);
GO

-- A member's private filing of a shared task in a group of their own.
CREATE TABLE [dbo].[TaskFilings] (
    [TaskId]  INT NOT NULL,
    [GroupId] INT NOT NULL,

    CONSTRAINT [PK_TaskFilings] PRIMARY KEY ([TaskId], [GroupId]),
    CONSTRAINT [FK_TaskFilings_Tasks_TaskId] FOREIGN KEY ([TaskId])
        REFERENCES [dbo].[Tasks] ([Id]) ON DELETE CASCADE,
    CONSTRAINT [FK_TaskFilings_Groups_GroupId] FOREIGN KEY ([GroupId])
        REFERENCES [dbo].[Groups] ([Id]) ON DELETE CASCADE
);
GO

CREATE INDEX [IX_TaskFilings_GroupId] ON [dbo].[TaskFilings] ([GroupId]);
GO
