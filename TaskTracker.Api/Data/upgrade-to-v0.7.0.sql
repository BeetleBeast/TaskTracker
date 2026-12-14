/*
    Upgrades an existing TaskTracker database (V0.6.0) to V0.7.0, for shared projects: who a group is shared with
    (GroupMembers), private filings of shared tasks (TaskFilings) and an account's username (AspNetUsers.Handle).
    A new database doesn't need it: schema.sql already has it all.

        sqlcmd -S . -E -b -i TaskTracker.Api\Data\upgrade-to-v0.7.0.sql

    Safe to run more than once: everything is only added when it is missing. No existing row is changed.
    Back up the database first.

    The database name below is TaskTracker, as in schema.sql. If yours is named differently, edit the
    USE line before running the script.
*/

USE [TaskTracker];
GO

-- A filtered index needs QUOTED_IDENTIFIER ON, which sqlcmd leaves off unless it is started with -I.
SET QUOTED_IDENTIFIER ON;
GO

IF COL_LENGTH(N'dbo.AspNetUsers', N'Handle') IS NULL
    ALTER TABLE [dbo].[AspNetUsers] ADD [Handle] NVARCHAR(30) NULL;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_AspNetUsers_Handle' AND object_id = OBJECT_ID(N'dbo.AspNetUsers'))
    CREATE UNIQUE INDEX [IX_AspNetUsers_Handle] ON [dbo].[AspNetUsers] ([Handle]) WHERE [Handle] IS NOT NULL;
GO

IF OBJECT_ID(N'dbo.GroupMembers', N'U') IS NULL
BEGIN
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
    CREATE INDEX [IX_GroupMembers_UserId] ON [dbo].[GroupMembers] ([UserId]);
END
GO

IF OBJECT_ID(N'dbo.TaskFilings', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[TaskFilings] (
        [TaskId]  INT NOT NULL,
        [GroupId] INT NOT NULL,

        CONSTRAINT [PK_TaskFilings] PRIMARY KEY ([TaskId], [GroupId]),
        CONSTRAINT [FK_TaskFilings_Tasks_TaskId] FOREIGN KEY ([TaskId])
            REFERENCES [dbo].[Tasks] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_TaskFilings_Groups_GroupId] FOREIGN KEY ([GroupId])
            REFERENCES [dbo].[Groups] ([Id]) ON DELETE CASCADE
    );
    CREATE INDEX [IX_TaskFilings_GroupId] ON [dbo].[TaskFilings] ([GroupId]);
END
GO
