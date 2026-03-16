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
GO

CREATE TABLE [AccessLogs] (
    [Id] int NOT NULL IDENTITY,
    [PlateNumber] nvarchar(450) NOT NULL,
    [OwnerName] nvarchar(max) NOT NULL,
    [EventType] nvarchar(max) NOT NULL,
    [EventTime] datetime2 NOT NULL,
    [CameraLocation] nvarchar(max) NOT NULL,
    [VehicleType] nvarchar(max) NOT NULL,
    [VehicleColor] nvarchar(max) NOT NULL,
    [PlateImagePath] nvarchar(max) NOT NULL,
    [VehicleImagePath] nvarchar(max) NOT NULL,
    [IsSubscriber] bit NOT NULL,
    CONSTRAINT [PK_AccessLogs] PRIMARY KEY ([Id])
);
GO

CREATE TABLE [Cameras] (
    [Id] int NOT NULL IDENTITY,
    [Name] nvarchar(max) NOT NULL,
    [IpAddress] nvarchar(max) NOT NULL,
    [Port] int NOT NULL,
    [Location] nvarchar(max) NOT NULL,
    [Type] nvarchar(max) NOT NULL,
    [Channel] int NOT NULL,
    [IsActive] bit NOT NULL,
    [HlsUrl] nvarchar(max) NOT NULL,
    CONSTRAINT [PK_Cameras] PRIMARY KEY ([Id])
);
GO

CREATE TABLE [Subscribers] (
    [Id] int NOT NULL IDENTITY,
    [PlateNumber] nvarchar(450) NOT NULL,
    [OwnerName] nvarchar(max) NOT NULL,
    [OwnerSurname] nvarchar(max) NOT NULL,
    [PhoneNumber] nvarchar(max) NOT NULL,
    [VehicleBrand] nvarchar(max) NOT NULL,
    [VehicleModel] nvarchar(max) NOT NULL,
    [VehicleColor] nvarchar(max) NOT NULL,
    [Block] nvarchar(max) NOT NULL,
    [Apartment] nvarchar(max) NOT NULL,
    [Gender] nvarchar(max) NOT NULL,
    [Notes] nvarchar(max) NOT NULL,
    [IsActive] bit NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    [UpdatedAt] datetime2 NULL,
    [CreatedBy] nvarchar(max) NOT NULL,
    CONSTRAINT [PK_Subscribers] PRIMARY KEY ([Id])
);
GO

CREATE TABLE [Users] (
    [Id] int NOT NULL IDENTITY,
    [Username] nvarchar(450) NOT NULL,
    [Password] nvarchar(max) NOT NULL,
    [FullName] nvarchar(max) NOT NULL,
    [Email] nvarchar(max) NOT NULL,
    [Role] nvarchar(max) NOT NULL,
    [IsActive] bit NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    [LastLoginAt] datetime2 NULL,
    CONSTRAINT [PK_Users] PRIMARY KEY ([Id])
);
GO

CREATE TABLE [Quotas] (
    [Id] int NOT NULL IDENTITY,
    [SubscriberId] int NOT NULL,
    [PlateNumber] nvarchar(max) NOT NULL,
    [MonthlyEntries] int NOT NULL,
    [CurrentEntries] int NOT NULL,
    [QuotaResetDate] datetime2 NOT NULL,
    [IsUnlimited] bit NOT NULL,
    CONSTRAINT [PK_Quotas] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_Quotas_Subscribers_SubscriberId] FOREIGN KEY ([SubscriberId]) REFERENCES [Subscribers] ([Id]) ON DELETE CASCADE
);
GO

CREATE INDEX [IX_AccessLogs_EventTime] ON [AccessLogs] ([EventTime]);
GO

CREATE INDEX [IX_AccessLogs_PlateNumber] ON [AccessLogs] ([PlateNumber]);
GO

CREATE INDEX [IX_Quotas_SubscriberId] ON [Quotas] ([SubscriberId]);
GO

CREATE UNIQUE INDEX [IX_Subscribers_PlateNumber] ON [Subscribers] ([PlateNumber]);
GO

CREATE UNIQUE INDEX [IX_Users_Username] ON [Users] ([Username]);
GO

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20251231093341_InitialCreate', N'7.0.14');
GO

COMMIT;
GO

