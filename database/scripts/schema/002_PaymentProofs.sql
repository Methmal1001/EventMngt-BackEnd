BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228110347_PaymentProofs'
)
BEGIN
    ALTER TABLE [Invoices] ADD [Plan] nvarchar(40) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228110347_PaymentProofs'
)
BEGIN
    CREATE TABLE [PaymentSubmissions] (
        [Id] uniqueidentifier NOT NULL,
        [Reference] nvarchar(30) NOT NULL,
        [VendorId] uniqueidentifier NOT NULL,
        [InvoiceId] uniqueidentifier NOT NULL,
        [Purpose] nvarchar(40) NOT NULL,
        [Plan] nvarchar(40) NULL,
        [BillingCycle] nvarchar(40) NOT NULL,
        [Amount] decimal(18,2) NOT NULL,
        [Method] nvarchar(40) NOT NULL,
        [PaidOn] date NOT NULL,
        [BankReference] nvarchar(100) NULL,
        [PayerName] nvarchar(150) NOT NULL,
        [PayerNote] nvarchar(500) NULL,
        [ProofStoragePath] nvarchar(400) NOT NULL,
        [ProofFileName] nvarchar(200) NOT NULL,
        [ProofContentType] nvarchar(60) NOT NULL,
        [ProofSizeBytes] bigint NOT NULL,
        [ProofSha256] nvarchar(64) NOT NULL,
        [Status] nvarchar(40) NOT NULL,
        [SubmittedAtUtc] datetime2 NOT NULL,
        [ReviewDueUtc] datetime2 NOT NULL,
        [ReviewedAtUtc] datetime2 NULL,
        [ReviewedByUserId] uniqueidentifier NULL,
        [ReviewerName] nvarchar(150) NULL,
        [ReviewNote] nvarchar(500) NULL,
        [IsActiveStatus] bit NOT NULL DEFAULT CAST(1 AS bit),
        [CreatedAtUtc] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        [CreatedBy] uniqueidentifier NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [UpdatedBy] uniqueidentifier NULL,
        [DeactivatedAtUtc] datetime2 NULL,
        [DeactivatedBy] uniqueidentifier NULL,
        [DeactivationReason] nvarchar(500) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_PaymentSubmissions] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_PaymentSubmissions_Invoices_InvoiceId] FOREIGN KEY ([InvoiceId]) REFERENCES [Invoices] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_PaymentSubmissions_Vendors_VendorId] FOREIGN KEY ([VendorId]) REFERENCES [Vendors] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228110347_PaymentProofs'
)
BEGIN
    CREATE INDEX [IX_PaymentSubmissions_InvoiceId] ON [PaymentSubmissions] ([InvoiceId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228110347_PaymentProofs'
)
BEGIN
    CREATE INDEX [IX_PaymentSubmissions_IsActiveStatus] ON [PaymentSubmissions] ([IsActiveStatus]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228110347_PaymentProofs'
)
BEGIN
    CREATE UNIQUE INDEX [IX_PaymentSubmissions_Reference] ON [PaymentSubmissions] ([Reference]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228110347_PaymentProofs'
)
BEGIN
    CREATE INDEX [IX_PaymentSubmissions_Status_ReviewDueUtc] ON [PaymentSubmissions] ([Status], [ReviewDueUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228110347_PaymentProofs'
)
BEGIN
    CREATE INDEX [IX_PaymentSubmissions_VendorId_Status] ON [PaymentSubmissions] ([VendorId], [Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228110347_PaymentProofs'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261228110347_PaymentProofs', N'9.0.23');
END;

COMMIT;
GO

