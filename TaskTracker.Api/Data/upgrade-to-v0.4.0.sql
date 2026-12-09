/*
    Upgrades an existing TaskTracker database (V0.3.0) to V0.4.0: milestones get progress set by hand, a finish
    task and the time their target date was set, tasks get the time they were given their milestone, and the
    rule of one Active milestone per group goes. A new database doesn't need it: schema.sql already has it all.

        sqlcmd -S . -E -b -i TaskTracker.Api\Data\upgrade-to-v0.4.0.sql

    Safe to run more than once: each column, constraint and index is only created (or dropped) when needed.
    Back up the database first.

    The database name below is TaskTracker, as in schema.sql. If yours is named differently, edit the
    USE line before running the script.
*/

USE [TaskTracker];
GO

-- The Milestones table has a filtered index until the end of this script, and SQL Server only changes indexes on
-- such a table with QUOTED_IDENTIFIER ON, which sqlcmd leaves off unless it is started with -I.
SET QUOTED_IDENTIFIER ON;
GO

IF COL_LENGTH(N'dbo.Milestones', N'ProgressOverride') IS NULL
    ALTER TABLE [dbo].[Milestones] ADD [ProgressOverride] TINYINT NULL;
GO

IF OBJECT_ID(N'dbo.CK_Milestones_ProgressOverride', N'C') IS NULL
    ALTER TABLE [dbo].[Milestones] ADD CONSTRAINT [CK_Milestones_ProgressOverride]
        CHECK ([ProgressOverride] IS NULL OR [ProgressOverride] BETWEEN 0 AND 100);
GO

IF COL_LENGTH(N'dbo.Milestones', N'FinishTaskId') IS NULL
    ALTER TABLE [dbo].[Milestones] ADD [FinishTaskId] INT NULL;
GO

IF OBJECT_ID(N'dbo.FK_Milestones_Tasks_FinishTaskId', N'F') IS NULL
    ALTER TABLE [dbo].[Milestones] ADD CONSTRAINT [FK_Milestones_Tasks_FinishTaskId] FOREIGN KEY ([FinishTaskId])
        REFERENCES [dbo].[Tasks] ([Id]) ON DELETE SET NULL;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Milestones_FinishTaskId' AND object_id = OBJECT_ID(N'dbo.Milestones'))
    CREATE INDEX [IX_Milestones_FinishTaskId] ON [dbo].[Milestones] ([FinishTaskId]);
GO

-- When the target date was set. Not known for existing milestones: their pace line starts at the upgrade.
IF COL_LENGTH(N'dbo.Milestones', N'TargetSetAt') IS NULL
BEGIN
    ALTER TABLE [dbo].[Milestones] ADD [TargetSetAt] DATETIME2 NULL;
    EXEC (N'UPDATE [dbo].[Milestones] SET [TargetSetAt] = SYSDATETIME() WHERE [TargetDate] IS NOT NULL;');
END
GO

-- Not known for tasks given their milestone before this: they never count as added after the target was set.
IF COL_LENGTH(N'dbo.Tasks', N'MilestoneSetAt') IS NULL
    ALTER TABLE [dbo].[Tasks] ADD [MilestoneSetAt] DATETIME2 NULL;
GO

-- A group may now have any number of open milestones.
IF EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Milestones_GroupId_Active' AND object_id = OBJECT_ID(N'dbo.Milestones'))
    DROP INDEX [IX_Milestones_GroupId_Active] ON [dbo].[Milestones];
GO
