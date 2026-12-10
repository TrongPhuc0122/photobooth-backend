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
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114153647_Payemnt-1'
)
BEGIN
    CREATE TABLE [Branches] (
        [BranchId] int NOT NULL IDENTITY,
        [BranchName] nvarchar(max) NOT NULL,
        [BranchCode] nvarchar(max) NOT NULL,
        [Creator] nvarchar(max) NOT NULL,
        [ManagerName] nvarchar(max) NOT NULL,
        [Address] nvarchar(max) NOT NULL,
        [Status] int NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [PhoneNumber] nvarchar(max) NOT NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAt] datetime2 NULL,
        [UpdateAt] datetime2 NOT NULL,
        CONSTRAINT [PK_Branches] PRIMARY KEY ([BranchId])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114153647_Payemnt-1'
)
BEGIN
    CREATE TABLE [Settings] (
        [SettingId] int NOT NULL IDENTITY,
        [UpdateAt] datetime2 NOT NULL,
        [Camera] nvarchar(max) NOT NULL,
        [Printer] nvarchar(max) NOT NULL,
        [System] nvarchar(max) NOT NULL,
        CONSTRAINT [PK_Settings] PRIMARY KEY ([SettingId])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114153647_Payemnt-1'
)
BEGIN
    CREATE TABLE [StatusCodes] (
        [Code] nvarchar(450) NOT NULL,
        [Message] nvarchar(max) NOT NULL,
        [Type] int NOT NULL,
        [CreateAt] datetime2 NOT NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAt] datetime2 NULL,
        [UpdateAt] datetime2 NOT NULL,
        CONSTRAINT [PK_StatusCodes] PRIMARY KEY ([Code])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114153647_Payemnt-1'
)
BEGIN
    CREATE TABLE [Topics] (
        [TopicId] int NOT NULL IDENTITY,
        [TopicName] nvarchar(max) NOT NULL,
        [Avatar] nvarchar(max) NOT NULL,
        [Base64Avatar] nvarchar(max) NOT NULL,
        [layoutType] int NOT NULL,
        [BranchCode] nvarchar(max) NULL,
        [CreateAt] datetime2 NOT NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAt] datetime2 NULL,
        [UpdateAt] datetime2 NOT NULL,
        CONSTRAINT [PK_Topics] PRIMARY KEY ([TopicId])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114153647_Payemnt-1'
)
BEGIN
    CREATE TABLE [Vouchers] (
        [VoucherId] int NOT NULL IDENTITY,
        [BranchCode] nvarchar(max) NULL,
        [VoucherCode] nvarchar(max) NOT NULL,
        [Purpose] nvarchar(max) NOT NULL,
        [DiscountPercent] real NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [StartDate] datetime2 NOT NULL,
        [EndDate] datetime2 NULL,
        [UsageLimit] int NULL,
        [UsageCount] int NOT NULL,
        [Creator] nvarchar(max) NOT NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAt] datetime2 NULL,
        [UpdateAt] datetime2 NOT NULL,
        CONSTRAINT [PK_Vouchers] PRIMARY KEY ([VoucherId])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114153647_Payemnt-1'
)
BEGIN
    CREATE TABLE [Frames] (
        [FrameId] int NOT NULL IDENTITY,
        [BranchCode] nvarchar(max) NULL,
        [Branchname] nvarchar(max) NULL,
        [FrameName] nvarchar(max) NOT NULL,
        [Subject] nvarchar(max) NOT NULL,
        [Background] nvarchar(max) NOT NULL,
        [Overlay] nvarchar(max) NOT NULL,
        [Base64Subject] nvarchar(max) NOT NULL,
        [Base64Background] nvarchar(max) NOT NULL,
        [Base64Overlay] nvarchar(max) NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdateAt] datetime2 NOT NULL,
        [BranchId] int NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAt] datetime2 NULL,
        CONSTRAINT [PK_Frames] PRIMARY KEY ([FrameId]),
        CONSTRAINT [FK_Frames_Branches_BranchId] FOREIGN KEY ([BranchId]) REFERENCES [Branches] ([BranchId])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114153647_Payemnt-1'
)
BEGIN
    CREATE TABLE [Booths] (
        [BoothId] uniqueidentifier NOT NULL,
        [BoothIp] nvarchar(max) NOT NULL,
        [BoothName] nvarchar(max) NOT NULL,
        [Brand] nvarchar(max) NOT NULL,
        [BranchId] int NOT NULL,
        [SettingId] int NULL,
        [Creator] nvarchar(max) NULL,
        [CreatedAt] datetime2 NOT NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAt] datetime2 NULL,
        [UpdateAt] datetime2 NOT NULL,
        CONSTRAINT [PK_Booths] PRIMARY KEY ([BoothId]),
        CONSTRAINT [FK_Booths_Branches_BranchId] FOREIGN KEY ([BranchId]) REFERENCES [Branches] ([BranchId]) ON DELETE CASCADE,
        CONSTRAINT [FK_Booths_Settings_SettingId] FOREIGN KEY ([SettingId]) REFERENCES [Settings] ([SettingId]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114153647_Payemnt-1'
)
BEGIN
    CREATE TABLE [TopicsFrames] (
        [TopicId] int NOT NULL,
        [FrameId] int NOT NULL,
        CONSTRAINT [PK_TopicsFrames] PRIMARY KEY ([TopicId], [FrameId]),
        CONSTRAINT [FK_TopicsFrames_Frames_FrameId] FOREIGN KEY ([FrameId]) REFERENCES [Frames] ([FrameId]) ON DELETE CASCADE,
        CONSTRAINT [FK_TopicsFrames_Topics_TopicId] FOREIGN KEY ([TopicId]) REFERENCES [Topics] ([TopicId]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114153647_Payemnt-1'
)
BEGIN
    CREATE TABLE [BoothError] (
        [ErrorId] int NOT NULL IDENTITY,
        [BoothId] uniqueidentifier NOT NULL,
        [ErrorCode] nvarchar(max) NOT NULL,
        [Cause] nvarchar(max) NOT NULL,
        [Solution] nvarchar(max) NULL,
        [IsFixed] bit NOT NULL,
        [ResolvedBy] nvarchar(max) NULL,
        [CreatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_BoothError] PRIMARY KEY ([ErrorId]),
        CONSTRAINT [FK_BoothError_Booths_BoothId] FOREIGN KEY ([BoothId]) REFERENCES [Booths] ([BoothId]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114153647_Payemnt-1'
)
BEGIN
    CREATE TABLE [BoothHealth] (
        [BoothId] uniqueidentifier NOT NULL,
        [Status] int NOT NULL,
        [LastHeartbeat] datetime2 NOT NULL,
        CONSTRAINT [PK_BoothHealth] PRIMARY KEY ([BoothId]),
        CONSTRAINT [FK_BoothHealth_Booths_BoothId] FOREIGN KEY ([BoothId]) REFERENCES [Booths] ([BoothId]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114153647_Payemnt-1'
)
BEGIN
    CREATE TABLE [BoothResources] (
        [BoothId] uniqueidentifier NOT NULL,
        [PaperCount] int NOT NULL,
        [PaperMax] int NOT NULL,
        [RibbonCount] int NOT NULL,
        [RibbonMax] int NOT NULL,
        [LastUpdated] datetime2 NOT NULL,
        CONSTRAINT [PK_BoothResources] PRIMARY KEY ([BoothId]),
        CONSTRAINT [FK_BoothResources_Booths_BoothId] FOREIGN KEY ([BoothId]) REFERENCES [Booths] ([BoothId]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114153647_Payemnt-1'
)
BEGIN
    CREATE TABLE [Invoices] (
        [InvoiceId] int NOT NULL IDENTITY,
        [InvoiceCode] nvarchar(max) NOT NULL,
        [BoothId] uniqueidentifier NOT NULL,
        [VoucherId] int NULL,
        [Price] decimal(18,2) NOT NULL,
        [FinalPrice] decimal(18,2) NOT NULL,
        [FlowStatus] bit NOT NULL,
        [Quantity] int NOT NULL,
        [PaymentMethod] int NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_Invoices] PRIMARY KEY ([InvoiceId]),
        CONSTRAINT [FK_Invoices_Booths_BoothId] FOREIGN KEY ([BoothId]) REFERENCES [Booths] ([BoothId]) ON DELETE CASCADE,
        CONSTRAINT [FK_Invoices_Vouchers_VoucherId] FOREIGN KEY ([VoucherId]) REFERENCES [Vouchers] ([VoucherId])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114153647_Payemnt-1'
)
BEGIN
    CREATE TABLE [Payments] (
        [PaymentId] int NOT NULL IDENTITY,
        [BoothId] uniqueidentifier NOT NULL,
        [InvoiceCode] nvarchar(50) NOT NULL,
        [Amount] decimal(18,2) NOT NULL,
        [Status] int NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [map_id] nvarchar(50) NOT NULL,
        [account_no] nvarchar(50) NULL,
        [qr_rawdata] nvarchar(max) NULL,
        CONSTRAINT [PK_Payments] PRIMARY KEY ([PaymentId]),
        CONSTRAINT [FK_Payments_Booths_BoothId] FOREIGN KEY ([BoothId]) REFERENCES [Booths] ([BoothId]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114153647_Payemnt-1'
)
BEGIN
    CREATE TABLE [Photos] (
        [PhotoId] int NOT NULL IDENTITY,
        [BoothId] uniqueidentifier NOT NULL,
        [FrameId] int NULL,
        [ImageUrl] nvarchar(max) NOT NULL,
        [QRCode] nvarchar(max) NOT NULL,
        [PrintCount] int NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_Photos] PRIMARY KEY ([PhotoId]),
        CONSTRAINT [FK_Photos_Booths_BoothId] FOREIGN KEY ([BoothId]) REFERENCES [Booths] ([BoothId]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114153647_Payemnt-1'
)
BEGIN
    CREATE TABLE [SettingLog] (
        [SettingLogId] int NOT NULL IDENTITY,
        [BoothId] uniqueidentifier NOT NULL,
        [SettingId] int NOT NULL,
        [SettingTime] datetime2 NOT NULL,
        [SettingStatus] bit NOT NULL,
        [CreateAt] datetime2 NOT NULL,
        CONSTRAINT [PK_SettingLog] PRIMARY KEY ([SettingLogId]),
        CONSTRAINT [FK_SettingLog_Booths_BoothId] FOREIGN KEY ([BoothId]) REFERENCES [Booths] ([BoothId]) ON DELETE CASCADE,
        CONSTRAINT [FK_SettingLog_Settings_SettingId] FOREIGN KEY ([SettingId]) REFERENCES [Settings] ([SettingId]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114153647_Payemnt-1'
)
BEGIN
    CREATE TABLE [Videos] (
        [VideoId] int NOT NULL IDENTITY,
        [BoothId] uniqueidentifier NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [InvoiceCode] nvarchar(50) NOT NULL,
        [VideoPath] nvarchar(255) NOT NULL,
        CONSTRAINT [PK_Videos] PRIMARY KEY ([VideoId]),
        CONSTRAINT [FK_Videos_Booths_BoothId] FOREIGN KEY ([BoothId]) REFERENCES [Booths] ([BoothId]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114153647_Payemnt-1'
)
BEGIN
    CREATE TABLE [PaymentNotifications] (
        [NotificationId] int NOT NULL IDENTITY,
        [ReceivedAt] datetime2 NOT NULL,
        [PaymentId] int NULL,
        [RequestId] nvarchar(50) NOT NULL,
        [RequestTime] datetime2 NOT NULL,
        [BankTranTime] datetime2 NULL,
        [ReferenceId] nvarchar(50) NOT NULL,
        [MapId] nvarchar(50) NOT NULL,
        [Amount] decimal(18,2) NOT NULL,
        [Signature] nvarchar(200) NOT NULL,
        [MerchantCode] nvarchar(50) NOT NULL,
        [Fee] decimal(18,2) NOT NULL,
        [VaName] nvarchar(50) NOT NULL,
        [VaAcc] nvarchar(50) NOT NULL,
        [BankCode] nvarchar(50) NULL,
        [BankName] nvarchar(50) NULL,
        [Remark] nvarchar(500) NULL,
        CONSTRAINT [PK_PaymentNotifications] PRIMARY KEY ([NotificationId]),
        CONSTRAINT [FK_PaymentNotifications_Payments_PaymentId] FOREIGN KEY ([PaymentId]) REFERENCES [Payments] ([PaymentId])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114153647_Payemnt-1'
)
BEGIN
    CREATE INDEX [IX_BoothError_BoothId] ON [BoothError] ([BoothId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114153647_Payemnt-1'
)
BEGIN
    CREATE INDEX [IX_Booths_BranchId] ON [Booths] ([BranchId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114153647_Payemnt-1'
)
BEGIN
    CREATE INDEX [IX_Booths_SettingId] ON [Booths] ([SettingId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114153647_Payemnt-1'
)
BEGIN
    CREATE INDEX [IX_Frames_BranchId] ON [Frames] ([BranchId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114153647_Payemnt-1'
)
BEGIN
    CREATE INDEX [IX_Invoices_BoothId] ON [Invoices] ([BoothId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114153647_Payemnt-1'
)
BEGIN
    CREATE INDEX [IX_Invoices_VoucherId] ON [Invoices] ([VoucherId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114153647_Payemnt-1'
)
BEGIN
    CREATE INDEX [IX_PaymentNotifications_PaymentId] ON [PaymentNotifications] ([PaymentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114153647_Payemnt-1'
)
BEGIN
    CREATE INDEX [IX_Payments_BoothId] ON [Payments] ([BoothId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114153647_Payemnt-1'
)
BEGIN
    CREATE INDEX [IX_Photos_BoothId] ON [Photos] ([BoothId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114153647_Payemnt-1'
)
BEGIN
    CREATE INDEX [IX_SettingLog_BoothId] ON [SettingLog] ([BoothId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114153647_Payemnt-1'
)
BEGIN
    CREATE INDEX [IX_SettingLog_SettingId] ON [SettingLog] ([SettingId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114153647_Payemnt-1'
)
BEGIN
    CREATE INDEX [IX_TopicsFrames_FrameId] ON [TopicsFrames] ([FrameId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114153647_Payemnt-1'
)
BEGIN
    CREATE INDEX [IX_Videos_BoothId] ON [Videos] ([BoothId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114153647_Payemnt-1'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Videos_InvoiceCode] ON [Videos] ([InvoiceCode]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114153647_Payemnt-1'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261114153647_Payemnt-1', N'10.0.5');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261114153717_Payemnt-2'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261114153717_Payemnt-2', N'10.0.5');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119140720_BoothPaymentIdField'
)
BEGIN
    ALTER TABLE [Booths] ADD [BoothPaymentId] int NOT NULL IDENTITY;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119140720_BoothPaymentIdField'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Booths_BoothPaymentId] ON [Booths] ([BoothPaymentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119140720_BoothPaymentIdField'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261119140720_BoothPaymentIdField', N'10.0.5');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119141139_BoothPaymentIdField1'
)
BEGIN
    ALTER TABLE [Payments] DROP CONSTRAINT [FK_Payments_Booths_BoothId];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119141139_BoothPaymentIdField1'
)
BEGIN
    DECLARE @var nvarchar(max);
    SELECT @var = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Payments]') AND [c].[name] = N'BoothId');
    IF @var IS NOT NULL EXEC(N'ALTER TABLE [Payments] DROP CONSTRAINT ' + @var + ';');
    ALTER TABLE [Payments] ALTER COLUMN [BoothId] uniqueidentifier NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119141139_BoothPaymentIdField1'
)
BEGIN
    ALTER TABLE [Payments] ADD [BoothPaymentId] int NOT NULL DEFAULT 0;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119141139_BoothPaymentIdField1'
)
BEGIN
    ALTER TABLE [Payments] ADD CONSTRAINT [FK_Payments_Booths_BoothId] FOREIGN KEY ([BoothId]) REFERENCES [Booths] ([BoothId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261119141139_BoothPaymentIdField1'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261119141139_BoothPaymentIdField1', N'10.0.5');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261121103105_Payment3'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261121103105_Payment3', N'10.0.5');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123074704_Payment5'
)
BEGIN
    ALTER TABLE [Booths] ADD [PaymentId] int NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123074704_Payment5'
)
BEGIN
    CREATE INDEX [IX_Booths_PaymentId] ON [Booths] ([PaymentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123074704_Payment5'
)
BEGIN
    ALTER TABLE [Booths] ADD CONSTRAINT [FK_Booths_Payments_PaymentId] FOREIGN KEY ([PaymentId]) REFERENCES [Payments] ([PaymentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261123074704_Payment5'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261123074704_Payment5', N'10.0.5');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205035010_EWC'
)
BEGIN
    CREATE TABLE [BoothHardwares] (
        [BoothHardwareId] int NOT NULL IDENTITY,
        [BoothId] uniqueidentifier NOT NULL,
        [CameraCode] nvarchar(12) NOT NULL,
        [NetworkCode] nvarchar(13) NOT NULL,
        [ApiCode] nvarchar(9) NOT NULL,
        [PrinterCode] nvarchar(13) NOT NULL,
        [VoucherCode] nvarchar(13) NOT NULL,
        [PhotoCode] nvarchar(11) NOT NULL,
        [VideoCode] nvarchar(11) NOT NULL,
        [UploadCode] nvarchar(12) NOT NULL,
        [InvoiceCode] nvarchar(13) NOT NULL,
        [SystemCode] nvarchar(12) NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_BoothHardwares] PRIMARY KEY ([BoothHardwareId]),
        CONSTRAINT [FK_BoothHardwares_Booths_BoothId] FOREIGN KEY ([BoothId]) REFERENCES [Booths] ([BoothId]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205035010_EWC'
)
BEGIN
    CREATE UNIQUE INDEX [IX_BoothHardwares_BoothId] ON [BoothHardwares] ([BoothId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205035010_EWC'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261205035010_EWC', N'10.0.5');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205035241_Auth'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261205035241_Auth', N'10.0.5');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205040736_Auth_2'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261205040736_Auth_2', N'10.0.5');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205042517_Identity'
)
BEGIN
    CREATE TABLE [AspNetRoles] (
        [Id] nvarchar(450) NOT NULL,
        [Description] nvarchar(max) NOT NULL,
        [Name] nvarchar(256) NULL,
        [NormalizedName] nvarchar(256) NULL,
        [ConcurrencyStamp] nvarchar(max) NULL,
        CONSTRAINT [PK_AspNetRoles] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205042517_Identity'
)
BEGIN
    CREATE TABLE [AspNetUsers] (
        [Id] nvarchar(450) NOT NULL,
        [FullName] nvarchar(max) NOT NULL,
        [CreatedTime] datetime2 NOT NULL,
        [IsActive] bit NOT NULL,
        [UserName] nvarchar(256) NULL,
        [NormalizedUserName] nvarchar(256) NULL,
        [Email] nvarchar(256) NULL,
        [NormalizedEmail] nvarchar(256) NULL,
        [EmailConfirmed] bit NOT NULL,
        [PasswordHash] nvarchar(max) NULL,
        [SecurityStamp] nvarchar(max) NULL,
        [ConcurrencyStamp] nvarchar(max) NULL,
        [PhoneNumber] nvarchar(max) NULL,
        [PhoneNumberConfirmed] bit NOT NULL,
        [TwoFactorEnabled] bit NOT NULL,
        [LockoutEnd] datetimeoffset NULL,
        [LockoutEnabled] bit NOT NULL,
        [AccessFailedCount] int NOT NULL,
        CONSTRAINT [PK_AspNetUsers] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205042517_Identity'
)
BEGIN
    CREATE TABLE [Permission] (
        [Id] int NOT NULL IDENTITY,
        [Name] nvarchar(max) NOT NULL,
        [Resource] nvarchar(max) NOT NULL,
        [Module] nvarchar(max) NOT NULL,
        [Action] nvarchar(max) NOT NULL,
        [Description] nvarchar(max) NULL,
        CONSTRAINT [PK_Permission] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205042517_Identity'
)
BEGIN
    CREATE TABLE [AspNetRoleClaims] (
        [Id] int NOT NULL IDENTITY,
        [RoleId] nvarchar(450) NOT NULL,
        [ClaimType] nvarchar(max) NULL,
        [ClaimValue] nvarchar(max) NULL,
        CONSTRAINT [PK_AspNetRoleClaims] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_AspNetRoleClaims_AspNetRoles_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [AspNetRoles] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205042517_Identity'
)
BEGIN
    CREATE TABLE [AspNetUserClaims] (
        [Id] int NOT NULL IDENTITY,
        [UserId] nvarchar(450) NOT NULL,
        [ClaimType] nvarchar(max) NULL,
        [ClaimValue] nvarchar(max) NULL,
        CONSTRAINT [PK_AspNetUserClaims] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_AspNetUserClaims_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205042517_Identity'
)
BEGIN
    CREATE TABLE [AspNetUserLogins] (
        [LoginProvider] nvarchar(450) NOT NULL,
        [ProviderKey] nvarchar(450) NOT NULL,
        [ProviderDisplayName] nvarchar(max) NULL,
        [UserId] nvarchar(450) NOT NULL,
        CONSTRAINT [PK_AspNetUserLogins] PRIMARY KEY ([LoginProvider], [ProviderKey]),
        CONSTRAINT [FK_AspNetUserLogins_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205042517_Identity'
)
BEGIN
    CREATE TABLE [AspNetUserRoles] (
        [UserId] nvarchar(450) NOT NULL,
        [RoleId] nvarchar(450) NOT NULL,
        [AssignedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_AspNetUserRoles] PRIMARY KEY ([UserId], [RoleId]),
        CONSTRAINT [FK_AspNetUserRoles_AspNetRoles_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [AspNetRoles] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_AspNetUserRoles_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205042517_Identity'
)
BEGIN
    CREATE TABLE [AspNetUserTokens] (
        [UserId] nvarchar(450) NOT NULL,
        [LoginProvider] nvarchar(450) NOT NULL,
        [Name] nvarchar(450) NOT NULL,
        [Value] nvarchar(max) NULL,
        CONSTRAINT [PK_AspNetUserTokens] PRIMARY KEY ([UserId], [LoginProvider], [Name]),
        CONSTRAINT [FK_AspNetUserTokens_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205042517_Identity'
)
BEGIN
    CREATE TABLE [RefreshToken] (
        [Id] int NOT NULL IDENTITY,
        [Token] nvarchar(500) NOT NULL,
        [UserId] nvarchar(450) NOT NULL,
        [CreatedByIp] nvarchar(max) NULL,
        [ExpiryDate] datetime2 NOT NULL,
        [IsActive] bit NOT NULL,
        [CreatedDate] datetime2 NOT NULL,
        [RevokedDate] datetime2 NULL,
        [RevokedByIp] nvarchar(200) NULL,
        CONSTRAINT [PK_RefreshToken] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_RefreshToken_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205042517_Identity'
)
BEGIN
    CREATE TABLE [RolePermission] (
        [RoleId] nvarchar(450) NOT NULL,
        [PermissionId] int NOT NULL,
        [AssignedAt] datetime2 NULL,
        CONSTRAINT [PK_RolePermission] PRIMARY KEY ([RoleId], [PermissionId]),
        CONSTRAINT [FK_RolePermission_AspNetRoles_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [AspNetRoles] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_RolePermission_Permission_PermissionId] FOREIGN KEY ([PermissionId]) REFERENCES [Permission] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205042517_Identity'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'ConcurrencyStamp', N'Description', N'Name', N'NormalizedName') AND [object_id] = OBJECT_ID(N'[AspNetRoles]'))
        SET IDENTITY_INSERT [AspNetRoles] ON;
    EXEC(N'INSERT INTO [AspNetRoles] ([Id], [ConcurrencyStamp], [Description], [Name], [NormalizedName])
    VALUES (N''11111111-1111-1111-1111-111111111111'', N''70a23831-2e24-47fa-8177-bc4a2e204a3b'', N''Full system access'', N''Admin'', NULL)');
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'ConcurrencyStamp', N'Description', N'Name', N'NormalizedName') AND [object_id] = OBJECT_ID(N'[AspNetRoles]'))
        SET IDENTITY_INSERT [AspNetRoles] OFF;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205042517_Identity'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'Action', N'Description', N'Module', N'Name', N'Resource') AND [object_id] = OBJECT_ID(N'[Permission]'))
        SET IDENTITY_INSERT [Permission] ON;
    EXEC(N'INSERT INTO [Permission] ([Id], [Action], [Description], [Module], [Name], [Resource])
    VALUES (1, N''read'', N''Get user'', N''User'', N''user.read'', N''user''),
    (2, N''write'', N''Create/ update user'', N''User'', N''user.write'', N''user''),
    (3, N''delete'', N''Delete user'', N''User'', N''user.delete'', N''user'')');
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'Action', N'Description', N'Module', N'Name', N'Resource') AND [object_id] = OBJECT_ID(N'[Permission]'))
        SET IDENTITY_INSERT [Permission] OFF;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205042517_Identity'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'PermissionId', N'RoleId', N'AssignedAt') AND [object_id] = OBJECT_ID(N'[RolePermission]'))
        SET IDENTITY_INSERT [RolePermission] ON;
    EXEC(N'INSERT INTO [RolePermission] ([PermissionId], [RoleId], [AssignedAt])
    VALUES (1, N''11111111-1111-1111-1111-111111111111'', NULL),
    (2, N''11111111-1111-1111-1111-111111111111'', NULL),
    (3, N''11111111-1111-1111-1111-111111111111'', NULL)');
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'PermissionId', N'RoleId', N'AssignedAt') AND [object_id] = OBJECT_ID(N'[RolePermission]'))
        SET IDENTITY_INSERT [RolePermission] OFF;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205042517_Identity'
)
BEGIN
    CREATE INDEX [IX_AspNetRoleClaims_RoleId] ON [AspNetRoleClaims] ([RoleId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205042517_Identity'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [RoleNameIndex] ON [AspNetRoles] ([NormalizedName]) WHERE [NormalizedName] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205042517_Identity'
)
BEGIN
    CREATE INDEX [IX_AspNetUserClaims_UserId] ON [AspNetUserClaims] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205042517_Identity'
)
BEGIN
    CREATE INDEX [IX_AspNetUserLogins_UserId] ON [AspNetUserLogins] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205042517_Identity'
)
BEGIN
    CREATE INDEX [IX_AspNetUserRoles_RoleId] ON [AspNetUserRoles] ([RoleId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205042517_Identity'
)
BEGIN
    CREATE INDEX [EmailIndex] ON [AspNetUsers] ([NormalizedEmail]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205042517_Identity'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UserNameIndex] ON [AspNetUsers] ([NormalizedUserName]) WHERE [NormalizedUserName] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205042517_Identity'
)
BEGIN
    CREATE INDEX [IX_RefreshToken_UserId] ON [RefreshToken] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205042517_Identity'
)
BEGIN
    CREATE INDEX [IX_RolePermission_PermissionId] ON [RolePermission] ([PermissionId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205042517_Identity'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261205042517_Identity', N'10.0.5');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205043204_Auth_4'
)
BEGIN
    EXEC(N'UPDATE [AspNetRoles] SET [ConcurrencyStamp] = N''aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa'', [NormalizedName] = N''ADMIN''
    WHERE [Id] = N''11111111-1111-1111-1111-111111111111'';
    SELECT @@ROWCOUNT');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205043204_Auth_4'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261205043204_Auth_4', N'10.0.5');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209031544_RemoveStatusCode'
)
BEGIN
    DROP TABLE [StatusCodes];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209031544_RemoveStatusCode'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261209031544_RemoveStatusCode', N'10.0.5');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209071627_UniqueEpayReferenceId'
)
BEGIN
    CREATE UNIQUE INDEX [IX_PaymentNotifications_ReferenceId] ON [PaymentNotifications] ([ReferenceId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209071627_UniqueEpayReferenceId'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261209071627_UniqueEpayReferenceId', N'10.0.5');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209073047_FirstReview'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261209073047_FirstReview', N'10.0.5');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209084241_BoothSecret'
)
BEGIN
    ALTER TABLE [Booths] ADD [SecretCipher] nvarchar(200) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209084241_BoothSecret'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261209084241_BoothSecret', N'10.0.5');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209085028_WS'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261209085028_WS', N'10.0.5');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209100457_PhotoAccessToken'
)
BEGIN
    ALTER TABLE [Photos] ADD [AccessToken] varchar(16) COLLATE Latin1_General_BIN2 NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209100457_PhotoAccessToken'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Photos_AccessToken] ON [Photos] ([AccessToken]) WHERE [AccessToken] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209100457_PhotoAccessToken'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261209100457_PhotoAccessToken', N'10.0.5');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209100853_PhotoToken'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261209100853_PhotoToken', N'10.0.5');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209103336_VideoAccessToken'
)
BEGIN
    ALTER TABLE [Videos] ADD [AccessToken] varchar(16) COLLATE Latin1_General_BIN2 NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209103336_VideoAccessToken'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Videos_AccessToken] ON [Videos] ([AccessToken]) WHERE [AccessToken] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209103336_VideoAccessToken'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261209103336_VideoAccessToken', N'10.0.5');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209103505_VideoToken'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261209103505_VideoToken', N'10.0.5');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209104231_CaptureSession'
)
BEGIN
    ALTER TABLE [Photos] ADD [InvoiceCode] nvarchar(50) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209104231_CaptureSession'
)
BEGIN
    CREATE TABLE [CaptureSessions] (
        [SessionId] int NOT NULL IDENTITY,
        [BoothId] uniqueidentifier NOT NULL,
        [InvoiceCode] nvarchar(50) NOT NULL,
        [AccessToken] varchar(16) COLLATE Latin1_General_BIN2 NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_CaptureSessions] PRIMARY KEY ([SessionId]),
        CONSTRAINT [FK_CaptureSessions_Booths_BoothId] FOREIGN KEY ([BoothId]) REFERENCES [Booths] ([BoothId]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209104231_CaptureSession'
)
BEGIN
    CREATE TABLE [SessionFiles] (
        [SessionFileId] int NOT NULL IDENTITY,
        [SessionId] int NOT NULL,
        [StoredName] nvarchar(64) NOT NULL,
        [Order] int NOT NULL,
        [ContentType] nvarchar(100) NOT NULL,
        [Size] bigint NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_SessionFiles] PRIMARY KEY ([SessionFileId]),
        CONSTRAINT [FK_SessionFiles_CaptureSessions_SessionId] FOREIGN KEY ([SessionId]) REFERENCES [CaptureSessions] ([SessionId]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209104231_CaptureSession'
)
BEGIN
    CREATE INDEX [IX_Photos_InvoiceCode] ON [Photos] ([InvoiceCode]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209104231_CaptureSession'
)
BEGIN
    CREATE UNIQUE INDEX [IX_CaptureSessions_AccessToken] ON [CaptureSessions] ([AccessToken]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209104231_CaptureSession'
)
BEGIN
    CREATE INDEX [IX_CaptureSessions_BoothId] ON [CaptureSessions] ([BoothId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209104231_CaptureSession'
)
BEGIN
    CREATE INDEX [IX_CaptureSessions_CreatedAt] ON [CaptureSessions] ([CreatedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209104231_CaptureSession'
)
BEGIN
    CREATE UNIQUE INDEX [IX_CaptureSessions_InvoiceCode] ON [CaptureSessions] ([InvoiceCode]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209104231_CaptureSession'
)
BEGIN
    CREATE INDEX [IX_SessionFiles_SessionId] ON [SessionFiles] ([SessionId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209104231_CaptureSession'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261209104231_CaptureSession', N'10.0.5');
END;

COMMIT;
GO

