IF OBJECT_ID(N'[__EFMigrationsHistory]') IS NULL
BEGIN
    CREATE TABLE [__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
CREATE TABLE [Projects] (
    [Id] int NOT NULL IDENTITY,
    [Name] nvarchar(100) NOT NULL,
    [Description] nvarchar(1000) NULL,
    [ProjectType] tinyint NOT NULL,
    [IsDefault] bit NOT NULL DEFAULT CAST(0 AS bit),
    [CreatedDate] datetime2(3) NOT NULL DEFAULT (SYSUTCDATETIME()),
    [ModifiedDate] datetime2(3) NOT NULL DEFAULT (SYSUTCDATETIME()),
    [IsDeleted] bit NOT NULL DEFAULT CAST(0 AS bit),
    CONSTRAINT [PK_Projects] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_Projects_Default_NotDeleted] CHECK (NOT ([IsDefault] = 1 AND [IsDeleted] = 1)),
    CONSTRAINT [CK_Projects_ProjectType] CHECK ([ProjectType] IN (1,2))
);

CREATE TABLE [Users] (
    [Id] int NOT NULL IDENTITY,
    [FullName] nvarchar(100) NOT NULL,
    [Email] nvarchar(256) NOT NULL,
    [PasswordHash] nvarchar(512) NOT NULL,
    [Role] tinyint NOT NULL DEFAULT CAST(1 AS tinyint),
    [IsActive] bit NOT NULL DEFAULT CAST(1 AS bit),
    [CreatedDate] datetime2(3) NOT NULL DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_Users] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_Users_Role] CHECK ([Role] IN (1,2))
);

CREATE TABLE [Tasks] (
    [Id] int NOT NULL IDENTITY,
    [ProjectId] int NOT NULL,
    [Title] nvarchar(200) NOT NULL,
    [Description] nvarchar(4000) NULL,
    [Status] tinyint NOT NULL,
    [Priority] tinyint NOT NULL,
    [AssignedToUserId] int NOT NULL,
    [CreatedByUserId] int NOT NULL,
    [CreatedDate] datetime2(3) NOT NULL DEFAULT (SYSUTCDATETIME()),
    [ModifiedDate] datetime2(3) NOT NULL DEFAULT (SYSUTCDATETIME()),
    [IsDeleted] bit NOT NULL DEFAULT CAST(0 AS bit),
    CONSTRAINT [PK_Tasks] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_Tasks_Priority] CHECK ([Priority] IN (1,2,3,4)),
    CONSTRAINT [CK_Tasks_Status] CHECK ([Status] IN (1,2,3,4)),
    CONSTRAINT [CK_Tasks_Title_NotBlank] CHECK (LEN(LTRIM(RTRIM([Title]))) > 0),
    CONSTRAINT [FK_Tasks_Projects] FOREIGN KEY ([ProjectId]) REFERENCES [Projects] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_Tasks_Users_AssignedTo] FOREIGN KEY ([AssignedToUserId]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_Tasks_Users_CreatedBy] FOREIGN KEY ([CreatedByUserId]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION
);

CREATE UNIQUE INDEX [UX_Projects_IsDefault] ON [Projects] ([IsDefault]) WHERE [IsDefault] = 1;

CREATE UNIQUE INDEX [UX_Projects_Name] ON [Projects] ([Name]) WHERE [IsDeleted] = 0;

CREATE INDEX [IX_Tasks_Active_AssignedTo] ON [Tasks] ([AssignedToUserId], [Status]) WHERE [IsDeleted] = 0;

CREATE INDEX [IX_Tasks_Active_CreatedDate] ON [Tasks] ([CreatedDate] DESC, [Id] DESC) INCLUDE ([Status], [Priority], [AssignedToUserId], [ProjectId]) WHERE [IsDeleted] = 0;

CREATE INDEX [IX_Tasks_Active_Priority] ON [Tasks] ([Priority], [CreatedDate]) WHERE [IsDeleted] = 0;

CREATE INDEX [IX_Tasks_Active_Status] ON [Tasks] ([Status], [CreatedDate]) WHERE [IsDeleted] = 0;

CREATE INDEX [IX_Tasks_CreatedByUserId] ON [Tasks] ([CreatedByUserId]);

CREATE INDEX [IX_Tasks_ProjectId] ON [Tasks] ([ProjectId]);

CREATE UNIQUE INDEX [UX_Users_Email] ON [Users] ([Email]);

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20261212113647_InitialCreate', N'10.0.16');

COMMIT;
GO

