/*
    Upgrades an existing TaskTracker database (V0.2.0) to V0.3.0: adds a task's location and coordinates and
    the table for the calendar feed. A new database doesn't need it: schema.sql already creates everything.

        sqlcmd -S . -E -b -i TaskTracker.Api\Data\upgrade-to-v0.3.0.sql

    Safe to run more than once: each column, constraint and table is only created when it is missing.
    Back up the database first.

    The database name below is TaskTracker, as in schema.sql. If yours is named differently, edit the
    USE line before running the script.
*/

USE [TaskTracker];
GO

IF COL_LENGTH(N'dbo.Tasks', N'Location') IS NULL
    ALTER TABLE [dbo].[Tasks] ADD [Location] NVARCHAR(200) NULL;
GO

IF COL_LENGTH(N'dbo.Tasks', N'Latitude') IS NULL
    ALTER TABLE [dbo].[Tasks] ADD [Latitude] DECIMAL(9, 6) NULL;
GO

IF COL_LENGTH(N'dbo.Tasks', N'Longitude') IS NULL
    ALTER TABLE [dbo].[Tasks] ADD [Longitude] DECIMAL(9, 6) NULL;
GO

IF OBJECT_ID(N'dbo.CK_Tasks_Latitude', N'C') IS NULL
    ALTER TABLE [dbo].[Tasks] ADD CONSTRAINT [CK_Tasks_Latitude] CHECK ([Latitude] IS NULL OR [Latitude] BETWEEN -90 AND 90);
GO

IF OBJECT_ID(N'dbo.CK_Tasks_Longitude', N'C') IS NULL
    ALTER TABLE [dbo].[Tasks] ADD CONSTRAINT [CK_Tasks_Longitude] CHECK ([Longitude] IS NULL OR [Longitude] BETWEEN -180 AND 180);
GO

IF OBJECT_ID(N'dbo.CK_Tasks_Coordinates', N'C') IS NULL
    ALTER TABLE [dbo].[Tasks] ADD CONSTRAINT [CK_Tasks_Coordinates]
        CHECK (([Latitude] IS NULL AND [Longitude] IS NULL) OR ([Latitude] IS NOT NULL AND [Longitude] IS NOT NULL));
GO

-- The calendar feed's secret address, at most one. Only the SHA-256 of the secret is kept.
IF OBJECT_ID(N'dbo.CalendarFeeds', N'U') IS NULL
    CREATE TABLE [dbo].[CalendarFeeds] (
        [Id]        INT        NOT NULL,
        [TokenHash] BINARY(32) NOT NULL,
        [CreatedAt] DATETIME2  NOT NULL,

        CONSTRAINT [PK_CalendarFeeds] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_CalendarFeeds_Single] CHECK ([Id] = 1)
    );
GO
