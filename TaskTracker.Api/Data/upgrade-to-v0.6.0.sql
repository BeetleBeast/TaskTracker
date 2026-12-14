/*
    Upgrades an existing TaskTracker database (V0.5.0) to V0.6.0, for separate lists per account: names and
    Idempotency-Keys are unique per owner instead of across the whole list, every account can have its own calendar
    feed, and a phone can stay signed in (DeviceTokens). A new database doesn't need it: schema.sql already has it all.

        sqlcmd -S . -E -b -i TaskTracker.Api\Data\upgrade-to-v0.6.0.sql

    Safe to run more than once: everything is only changed when it is still in its old shape. No task, group or
    milestone row is touched. Back up the database first.

    The database name below is TaskTracker, as in schema.sql. If yours is named differently, edit the
    USE line before running the script.
*/

USE [TaskTracker];
GO

-- A filtered index needs QUOTED_IDENTIFIER ON, which sqlcmd leaves off unless it is started with -I.
SET QUOTED_IDENTIFIER ON;
GO

-- Each new index is made before the old one goes, so a lookup by parent or group always has one.
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Groups_OwnerId_ParentId_Name' AND object_id = OBJECT_ID(N'dbo.Groups'))
    CREATE UNIQUE INDEX [IX_Groups_OwnerId_ParentId_Name] ON [dbo].[Groups] ([OwnerId], [ParentId], [Name]);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Groups_ParentId' AND object_id = OBJECT_ID(N'dbo.Groups'))
    CREATE INDEX [IX_Groups_ParentId] ON [dbo].[Groups] ([ParentId]);
IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Groups_ParentId_Name' AND object_id = OBJECT_ID(N'dbo.Groups'))
    DROP INDEX [IX_Groups_ParentId_Name] ON [dbo].[Groups];
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Milestones_OwnerId_GroupId_Name' AND object_id = OBJECT_ID(N'dbo.Milestones'))
    CREATE UNIQUE INDEX [IX_Milestones_OwnerId_GroupId_Name] ON [dbo].[Milestones] ([OwnerId], [GroupId], [Name]);
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Milestones_GroupId' AND object_id = OBJECT_ID(N'dbo.Milestones'))
    CREATE INDEX [IX_Milestones_GroupId] ON [dbo].[Milestones] ([GroupId]);
IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Milestones_GroupId_Name' AND object_id = OBJECT_ID(N'dbo.Milestones'))
    DROP INDEX [IX_Milestones_GroupId_Name] ON [dbo].[Milestones];
GO

-- One task per owner and Idempotency-Key. The index keeps its name, so V0.5.0's script leaves it alone.
IF NOT EXISTS (SELECT 1 FROM sys.indexes i
               JOIN sys.index_columns ic ON ic.object_id = i.object_id AND ic.index_id = i.index_id
               WHERE i.name = N'IX_Tasks_ClientKey' AND i.object_id = OBJECT_ID(N'dbo.Tasks')
                 AND COL_NAME(ic.object_id, ic.column_id) = N'OwnerId')
    CREATE UNIQUE INDEX [IX_Tasks_ClientKey] ON [dbo].[Tasks] ([OwnerId], [ClientKey]) WHERE [ClientKey] IS NOT NULL
        WITH (DROP_EXISTING = ON);
GO

-- One calendar feed per account. The old table allowed exactly one row with a fixed Id, so it is rebuilt; the
-- secret is kept, so a calendar that already subscribed goes on working.
IF COL_LENGTH(N'dbo.CalendarFeeds', N'OwnerId') IS NULL
BEGIN
    SET XACT_ABORT ON;
    BEGIN TRANSACTION;

    EXEC sys.sp_rename N'dbo.PK_CalendarFeeds', N'PK_CalendarFeeds_Old', N'OBJECT';

    CREATE TABLE [dbo].[CalendarFeeds_New] (
        [Id]        INT           IDENTITY(1, 1) NOT NULL,
        [OwnerId]   NVARCHAR(450) NULL,
        [TokenHash] BINARY(32)    NOT NULL,
        [CreatedAt] DATETIME2     NOT NULL,

        CONSTRAINT [PK_CalendarFeeds] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_CalendarFeeds_AspNetUsers_OwnerId] FOREIGN KEY ([OwnerId]) REFERENCES [dbo].[AspNetUsers] ([Id])
    );
    CREATE UNIQUE INDEX [IX_CalendarFeeds_OwnerId]   ON [dbo].[CalendarFeeds_New] ([OwnerId]);
    CREATE UNIQUE INDEX [IX_CalendarFeeds_TokenHash] ON [dbo].[CalendarFeeds_New] ([TokenHash]);

    INSERT INTO [dbo].[CalendarFeeds_New] ([TokenHash], [CreatedAt]) SELECT [TokenHash], [CreatedAt] FROM [dbo].[CalendarFeeds];

    DROP TABLE [dbo].[CalendarFeeds];
    EXEC sys.sp_rename N'dbo.CalendarFeeds_New', N'CalendarFeeds';

    COMMIT;
END
GO

-- The phones that are signed in. Only the SHA-256 of each token is kept; deleting an account signs its phones out.
IF OBJECT_ID(N'dbo.DeviceTokens', N'U') IS NULL
BEGIN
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
    CREATE UNIQUE INDEX [IX_DeviceTokens_TokenHash] ON [dbo].[DeviceTokens] ([TokenHash]);
    CREATE INDEX [IX_DeviceTokens_UserId] ON [dbo].[DeviceTokens] ([UserId]);
END
GO
