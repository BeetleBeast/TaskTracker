/*
    Upgrades an existing TaskTracker database (V0.4.0) to V0.5.0: tasks remember the Idempotency-Key they were
    created with, so a client that sends the same new task twice (the phone app, after a dropped connection) gets
    one task. A new database doesn't need it: schema.sql already has it all.

        sqlcmd -S . -E -b -i TaskTracker.Api\Data\upgrade-to-v0.5.0.sql

    Safe to run more than once: the column and the index are only created when missing.
    Back up the database first.

    The database name below is TaskTracker, as in schema.sql. If yours is named differently, edit the
    USE line before running the script.
*/

USE [TaskTracker];
GO

-- A filtered index needs QUOTED_IDENTIFIER ON, which sqlcmd leaves off unless it is started with -I.
SET QUOTED_IDENTIFIER ON;
GO

IF COL_LENGTH(N'dbo.Tasks', N'ClientKey') IS NULL
    ALTER TABLE [dbo].[Tasks] ADD [ClientKey] UNIQUEIDENTIFIER NULL;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Tasks_ClientKey' AND object_id = OBJECT_ID(N'dbo.Tasks'))
    CREATE UNIQUE INDEX [IX_Tasks_ClientKey] ON [dbo].[Tasks] ([ClientKey]) WHERE [ClientKey] IS NOT NULL;
GO
