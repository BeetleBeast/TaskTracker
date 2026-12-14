/*
    Upgrades an existing TaskTracker database (V0.7.0) to V0.8.0, for sign-up with approval: when an account was
    asked for (AspNetUsers.RequestedAt). A new database doesn't need it: schema.sql already has it all.

        sqlcmd -S . -E -b -i TaskTracker.Api\Data\upgrade-to-v0.8.0.sql

    Safe to run more than once: the column is only added when it is missing. No existing row is changed.
    Back up the database first.

    The database name below is TaskTracker, as in schema.sql. If yours is named differently, edit the
    USE line before running the script.
*/

USE [TaskTracker];
GO

IF COL_LENGTH(N'dbo.AspNetUsers', N'RequestedAt') IS NULL
    ALTER TABLE [dbo].[AspNetUsers] ADD [RequestedAt] DATETIME2(7) NULL;
GO
