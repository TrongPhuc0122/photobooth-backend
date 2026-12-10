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

CREATE TABLE [Settings] (
    [SettingId] int NOT NULL IDENTITY,
    [UpdateAt] datetime2 NOT NULL,
    [Camera] nvarchar(max) NOT NULL,
    [Printer] nvarchar(max) NOT NULL,
    [System] nvarchar(max) NOT NULL,
    CONSTRAINT [PK_Settings] PRIMARY KEY ([SettingId])
);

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

CREATE TABLE [TopicsFrames] (
    [TopicId] int NOT NULL,
    [FrameId] int NOT NULL,
    CONSTRAINT [PK_TopicsFrames] PRIMARY KEY ([TopicId], [FrameId]),
    CONSTRAINT [FK_TopicsFrames_Frames_FrameId] FOREIGN KEY ([FrameId]) REFERENCES [Frames] ([FrameId]) ON DELETE CASCADE,
    CONSTRAINT [FK_TopicsFrames_Topics_TopicId] FOREIGN KEY ([TopicId]) REFERENCES [Topics] ([TopicId]) ON DELETE CASCADE
);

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

CREATE TABLE [BoothHealth] (
    [BoothId] uniqueidentifier NOT NULL,
    [Status] int NOT NULL,
    [LastHeartbeat] datetime2 NOT NULL,
    CONSTRAINT [PK_BoothHealth] PRIMARY KEY ([BoothId]),
    CONSTRAINT [FK_BoothHealth_Booths_BoothId] FOREIGN KEY ([BoothId]) REFERENCES [Booths] ([BoothId]) ON DELETE CASCADE
);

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

CREATE TABLE [Videos] (
    [VideoId] int NOT NULL IDENTITY,
    [BoothId] uniqueidentifier NOT NULL,
    [CreatedAt] datetime2 NOT NULL,
    [InvoiceCode] nvarchar(50) NOT NULL,
    [VideoPath] nvarchar(255) NOT NULL,
    CONSTRAINT [PK_Videos] PRIMARY KEY ([VideoId]),
    CONSTRAINT [FK_Videos_Booths_BoothId] FOREIGN KEY ([BoothId]) REFERENCES [Booths] ([BoothId]) ON DELETE CASCADE
);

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

CREATE INDEX [IX_BoothError_BoothId] ON [BoothError] ([BoothId]);

CREATE INDEX [IX_Booths_BranchId] ON [Booths] ([BranchId]);

CREATE INDEX [IX_Booths_SettingId] ON [Booths] ([SettingId]);

CREATE INDEX [IX_Frames_BranchId] ON [Frames] ([BranchId]);

CREATE INDEX [IX_Invoices_BoothId] ON [Invoices] ([BoothId]);

CREATE INDEX [IX_Invoices_VoucherId] ON [Invoices] ([VoucherId]);

CREATE INDEX [IX_PaymentNotifications_PaymentId] ON [PaymentNotifications] ([PaymentId]);

CREATE INDEX [IX_Payments_BoothId] ON [Payments] ([BoothId]);

CREATE INDEX [IX_Photos_BoothId] ON [Photos] ([BoothId]);

CREATE INDEX [IX_SettingLog_BoothId] ON [SettingLog] ([BoothId]);

CREATE INDEX [IX_SettingLog_SettingId] ON [SettingLog] ([SettingId]);

CREATE INDEX [IX_TopicsFrames_FrameId] ON [TopicsFrames] ([FrameId]);

CREATE INDEX [IX_Videos_BoothId] ON [Videos] ([BoothId]);

CREATE UNIQUE INDEX [IX_Videos_InvoiceCode] ON [Videos] ([InvoiceCode]);

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20261114153647_Payemnt-1', N'10.0.5');

COMMIT;
GO

BEGIN TRANSACTION;
INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20261114153717_Payemnt-2', N'10.0.5');

COMMIT;
GO

BEGIN TRANSACTION;
ALTER TABLE [Booths] ADD [BoothPaymentId] int NOT NULL IDENTITY;

CREATE UNIQUE INDEX [IX_Booths_BoothPaymentId] ON [Booths] ([BoothPaymentId]);

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20261119140720_BoothPaymentIdField', N'10.0.5');

COMMIT;
GO

BEGIN TRANSACTION;
ALTER TABLE [Payments] DROP CONSTRAINT [FK_Payments_Booths_BoothId];

DECLARE @var nvarchar(max);
SELECT @var = QUOTENAME([d].[name])
FROM [sys].[default_constraints] [d]
INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
WHERE ([d].[parent_object_id] = OBJECT_ID(N'[Payments]') AND [c].[name] = N'BoothId');
IF @var IS NOT NULL EXEC(N'ALTER TABLE [Payments] DROP CONSTRAINT ' + @var + ';');
ALTER TABLE [Payments] ALTER COLUMN [BoothId] uniqueidentifier NULL;

ALTER TABLE [Payments] ADD [BoothPaymentId] int NOT NULL DEFAULT 0;

ALTER TABLE [Payments] ADD CONSTRAINT [FK_Payments_Booths_BoothId] FOREIGN KEY ([BoothId]) REFERENCES [Booths] ([BoothId]);

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20261119141139_BoothPaymentIdField1', N'10.0.5');

COMMIT;
GO

BEGIN TRANSACTION;
INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20261121103105_Payment3', N'10.0.5');

COMMIT;
GO

BEGIN TRANSACTION;
ALTER TABLE [Booths] ADD [PaymentId] int NULL;

CREATE INDEX [IX_Booths_PaymentId] ON [Booths] ([PaymentId]);

ALTER TABLE [Booths] ADD CONSTRAINT [FK_Booths_Payments_PaymentId] FOREIGN KEY ([PaymentId]) REFERENCES [Payments] ([PaymentId]);

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20261123074704_Payment5', N'10.0.5');

COMMIT;
GO

BEGIN TRANSACTION;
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

CREATE UNIQUE INDEX [IX_BoothHardwares_BoothId] ON [BoothHardwares] ([BoothId]);

INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20261205035010_EWC', N'10.0.5');

COMMIT;
GO

BEGIN TRANSACTION;
INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20261205035241_Auth', N'10.0.5');

COMMIT;
GO

BEGIN TRANSACTION;
INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20261205040736_Auth_2', N'10.0.5');

COMMIT;
GO

