-- SystemActivityLog Table Creation/Migration
-- This script creates or updates the SystemActivityLog table with proper schema

-- Check if table exists and create it if not
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'[dbo].[SystemActivityLog]') AND type in (N'U'))
BEGIN
    CREATE TABLE [dbo].[SystemActivityLog]
    (
        [Id] INT PRIMARY KEY IDENTITY(1,1),
        [EventTime] DATETIME NOT NULL DEFAULT GETDATE(),
        [EventType] NVARCHAR(50) NOT NULL,
        [Severity] INT NOT NULL DEFAULT 0,
        [Username] NVARCHAR(100),
        [UserId] INT,
        [Action] NVARCHAR(MAX) NOT NULL,
        [Details] NVARCHAR(MAX),
        [IpAddress] NVARCHAR(50),
        [MachineName] NVARCHAR(255),
        [CameraId] INT,
        [CameraName] NVARCHAR(255),
        [PlateNumber] NVARCHAR(50),
        [TargetUserId] INT,
        [TargetUsername] NVARCHAR(100),
        [BeforeValue] NVARCHAR(MAX),
        [AfterValue] NVARCHAR(MAX),
        [AdditionalData] NVARCHAR(MAX),
        CONSTRAINT [FK_SystemActivityLog_Users] FOREIGN KEY ([UserId]) REFERENCES [dbo].[Users]([Id]) ON DELETE SET NULL,
        CONSTRAINT [FK_SystemActivityLog_TargetUsers] FOREIGN KEY ([TargetUserId]) REFERENCES [dbo].[Users]([Id]) ON DELETE SET NULL,
        CONSTRAINT [FK_SystemActivityLog_Cameras] FOREIGN KEY ([CameraId]) REFERENCES [dbo].[Cameras]([Id]) ON DELETE SET NULL
    )
    
    PRINT 'SystemActivityLog table created successfully.'
END
ELSE
BEGIN
    PRINT 'SystemActivityLog table already exists.'
    
    -- Add missing columns if they don't exist
    IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'SystemActivityLog' AND COLUMN_NAME = 'Severity')
    BEGIN
        ALTER TABLE [dbo].[SystemActivityLog] ADD [Severity] INT DEFAULT 0
        PRINT 'Added Severity column.'
    END
    
    IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'SystemActivityLog' AND COLUMN_NAME = 'IpAddress')
    BEGIN
        ALTER TABLE [dbo].[SystemActivityLog] ADD [IpAddress] NVARCHAR(50)
        PRINT 'Added IpAddress column.'
    END
    
    IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'SystemActivityLog' AND COLUMN_NAME = 'MachineName')
    BEGIN
        ALTER TABLE [dbo].[SystemActivityLog] ADD [MachineName] NVARCHAR(255)
        PRINT 'Added MachineName column.'
    END
    
    IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'SystemActivityLog' AND COLUMN_NAME = 'CameraName')
    BEGIN
        ALTER TABLE [dbo].[SystemActivityLog] ADD [CameraName] NVARCHAR(255)
        PRINT 'Added CameraName column.'
    END
    
    IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'SystemActivityLog' AND COLUMN_NAME = 'TargetUserId')
    BEGIN
        ALTER TABLE [dbo].[SystemActivityLog] ADD [TargetUserId] INT
        PRINT 'Added TargetUserId column.'
    END
    
    IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'SystemActivityLog' AND COLUMN_NAME = 'TargetUsername')
    BEGIN
        ALTER TABLE [dbo].[SystemActivityLog] ADD [TargetUsername] NVARCHAR(100)
        PRINT 'Added TargetUsername column.'
    END
    
    IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'SystemActivityLog' AND COLUMN_NAME = 'BeforeValue')
    BEGIN
        ALTER TABLE [dbo].[SystemActivityLog] ADD [BeforeValue] NVARCHAR(MAX)
        PRINT 'Added BeforeValue column.'
    END
    
    IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'SystemActivityLog' AND COLUMN_NAME = 'AfterValue')
    BEGIN
        ALTER TABLE [dbo].[SystemActivityLog] ADD [AfterValue] NVARCHAR(MAX)
        PRINT 'Added AfterValue column.'
    END
    
    IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = 'SystemActivityLog' AND COLUMN_NAME = 'AdditionalData')
    BEGIN
        ALTER TABLE [dbo].[SystemActivityLog] ADD [AdditionalData] NVARCHAR(MAX)
        PRINT 'Added AdditionalData column.'
    END
END

-- Create indexes for better query performance
IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_SystemActivityLog_EventTime' AND object_id = OBJECT_ID(N'[dbo].[SystemActivityLog]'))
BEGIN
    CREATE NONCLUSTERED INDEX [IX_SystemActivityLog_EventTime] ON [dbo].[SystemActivityLog]([EventTime] DESC)
    PRINT 'Created index on EventTime.'
END

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_SystemActivityLog_UserId' AND object_id = OBJECT_ID(N'[dbo].[SystemActivityLog]'))
BEGIN
    CREATE NONCLUSTERED INDEX [IX_SystemActivityLog_UserId] ON [dbo].[SystemActivityLog]([UserId])
    PRINT 'Created index on UserId.'
END

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_SystemActivityLog_EventType' AND object_id = OBJECT_ID(N'[dbo].[SystemActivityLog]'))
BEGIN
    CREATE NONCLUSTERED INDEX [IX_SystemActivityLog_EventType] ON [dbo].[SystemActivityLog]([EventType])
    PRINT 'Created index on EventType.'
END

IF NOT EXISTS (SELECT * FROM sys.indexes WHERE name = 'IX_SystemActivityLog_Severity' AND object_id = OBJECT_ID(N'[dbo].[SystemActivityLog]'))
BEGIN
    CREATE NONCLUSTERED INDEX [IX_SystemActivityLog_Severity] ON [dbo].[SystemActivityLog]([Severity])
    PRINT 'Created index on Severity.'
END

PRINT 'SystemActivityLog migration completed successfully.'
