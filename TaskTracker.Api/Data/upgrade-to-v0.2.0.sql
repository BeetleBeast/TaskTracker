/*
    Upgrades an existing TaskTracker database (made with schema.sql from V0.1.0) to V0.2.0:
    adds the tables for sign-in accounts and the OwnerId column on groups, milestones and tasks. A new database doesn't need it: schema.sql already creates everything.

        sqlcmd -S . -E -i TaskTracker.Api\Data\upgrade-to-v0.2.0.sql

    Safe to run more than once: each table, column, key and index is only created when it is missing.
    Back up the database first.

    The database name below is TaskTracker, as in schema.sql. If yours is named differently, edit the
    USE line before running the script.
*/

USE [TaskTracker];
GO

-- The filtered index on AspNetUsers needs QUOTED_IDENTIFIER ON, and sqlcmd starts with it OFF.
SET QUOTED_IDENTIFIER ON;
GO

IF OBJECT_ID(N'dbo.AspNetUsers', N'U') IS NULL
BEGIN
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

        CONSTRAINT [PK_AspNetUsers] PRIMARY KEY ([Id])
    );
END
GO

-- Checked on their own, so a run that stopped after creating the table still gets them.
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'EmailIndex' AND object_id = OBJECT_ID(N'dbo.AspNetUsers'))
    CREATE INDEX [EmailIndex] ON [dbo].[AspNetUsers] ([NormalizedEmail]);
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UserNameIndex' AND object_id = OBJECT_ID(N'dbo.AspNetUsers'))
    CREATE UNIQUE INDEX [UserNameIndex] ON [dbo].[AspNetUsers] ([NormalizedUserName]) WHERE [NormalizedUserName] IS NOT NULL;
GO

IF OBJECT_ID(N'dbo.AspNetUserClaims', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[AspNetUserClaims] (
        [Id]         INT            IDENTITY(1, 1) NOT NULL,
        [UserId]     NVARCHAR(450)  NOT NULL,
        [ClaimType]  NVARCHAR(MAX)  NULL,
        [ClaimValue] NVARCHAR(MAX)  NULL,

        CONSTRAINT [PK_AspNetUserClaims] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_AspNetUserClaims_AspNetUsers_UserId] FOREIGN KEY ([UserId])
            REFERENCES [dbo].[AspNetUsers] ([Id]) ON DELETE CASCADE
    );

    CREATE INDEX [IX_AspNetUserClaims_UserId] ON [dbo].[AspNetUserClaims] ([UserId]);
END
GO

IF OBJECT_ID(N'dbo.AspNetUserLogins', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[AspNetUserLogins] (
        [LoginProvider]       NVARCHAR(450) NOT NULL,
        [ProviderKey]         NVARCHAR(450) NOT NULL,
        [ProviderDisplayName] NVARCHAR(MAX) NULL,
        [UserId]              NVARCHAR(450) NOT NULL,

        CONSTRAINT [PK_AspNetUserLogins] PRIMARY KEY ([LoginProvider], [ProviderKey]),
        CONSTRAINT [FK_AspNetUserLogins_AspNetUsers_UserId] FOREIGN KEY ([UserId])
            REFERENCES [dbo].[AspNetUsers] ([Id]) ON DELETE CASCADE
    );

    CREATE INDEX [IX_AspNetUserLogins_UserId] ON [dbo].[AspNetUserLogins] ([UserId]);
END
GO

IF OBJECT_ID(N'dbo.AspNetUserTokens', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[AspNetUserTokens] (
        [UserId]        NVARCHAR(450) NOT NULL,
        [LoginProvider] NVARCHAR(450) NOT NULL,
        [Name]          NVARCHAR(450) NOT NULL,
        [Value]         NVARCHAR(MAX) NULL,

        CONSTRAINT [PK_AspNetUserTokens] PRIMARY KEY ([UserId], [LoginProvider], [Name]),
        CONSTRAINT [FK_AspNetUserTokens_AspNetUsers_UserId] FOREIGN KEY ([UserId])
            REFERENCES [dbo].[AspNetUsers] ([Id]) ON DELETE CASCADE
    );
END
GO

-- Who created each group, milestone and task. Nothing filters by it yet; no cascade from accounts.
IF COL_LENGTH(N'dbo.Groups', N'OwnerId') IS NULL
    ALTER TABLE [dbo].[Groups] ADD [OwnerId] NVARCHAR(450) NULL;
GO

IF OBJECT_ID(N'dbo.FK_Groups_AspNetUsers_OwnerId', N'F') IS NULL
    ALTER TABLE [dbo].[Groups] ADD CONSTRAINT [FK_Groups_AspNetUsers_OwnerId] FOREIGN KEY ([OwnerId])
        REFERENCES [dbo].[AspNetUsers] ([Id]) ON DELETE NO ACTION;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Groups_OwnerId' AND object_id = OBJECT_ID(N'dbo.Groups'))
    CREATE INDEX [IX_Groups_OwnerId] ON [dbo].[Groups] ([OwnerId]);
GO

IF COL_LENGTH(N'dbo.Milestones', N'OwnerId') IS NULL
    ALTER TABLE [dbo].[Milestones] ADD [OwnerId] NVARCHAR(450) NULL;
GO

IF OBJECT_ID(N'dbo.FK_Milestones_AspNetUsers_OwnerId', N'F') IS NULL
    ALTER TABLE [dbo].[Milestones] ADD CONSTRAINT [FK_Milestones_AspNetUsers_OwnerId] FOREIGN KEY ([OwnerId])
        REFERENCES [dbo].[AspNetUsers] ([Id]) ON DELETE NO ACTION;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Milestones_OwnerId' AND object_id = OBJECT_ID(N'dbo.Milestones'))
    CREATE INDEX [IX_Milestones_OwnerId] ON [dbo].[Milestones] ([OwnerId]);
GO

IF COL_LENGTH(N'dbo.Tasks', N'OwnerId') IS NULL
    ALTER TABLE [dbo].[Tasks] ADD [OwnerId] NVARCHAR(450) NULL;
GO

IF OBJECT_ID(N'dbo.FK_Tasks_AspNetUsers_OwnerId', N'F') IS NULL
    ALTER TABLE [dbo].[Tasks] ADD CONSTRAINT [FK_Tasks_AspNetUsers_OwnerId] FOREIGN KEY ([OwnerId])
        REFERENCES [dbo].[AspNetUsers] ([Id]) ON DELETE NO ACTION;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Tasks_OwnerId' AND object_id = OBJECT_ID(N'dbo.Tasks'))
    CREATE INDEX [IX_Tasks_OwnerId] ON [dbo].[Tasks] ([OwnerId]);
GO
