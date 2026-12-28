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
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE TABLE [ApiRequestLogs] (
        [Id] bigint NOT NULL IDENTITY,
        [CorrelationId] nvarchar(64) NOT NULL,
        [Method] nvarchar(10) NOT NULL,
        [Path] nvarchar(500) NOT NULL,
        [QueryString] nvarchar(2000) NULL,
        [StatusCode] int NOT NULL,
        [DurationMs] bigint NOT NULL,
        [UserId] uniqueidentifier NULL,
        [IpAddress] nvarchar(64) NULL,
        [UserAgent] nvarchar(512) NULL,
        [IsActiveStatus] bit NOT NULL DEFAULT CAST(1 AS bit),
        [CreatedAtUtc] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT [PK_ApiRequestLogs] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE TABLE [AuditLogs] (
        [Id] bigint NOT NULL IDENTITY,
        [UserId] uniqueidentifier NULL,
        [UserEmail] nvarchar(256) NULL,
        [Action] nvarchar(40) NOT NULL,
        [EntityName] nvarchar(100) NOT NULL,
        [EntityId] nvarchar(64) NOT NULL,
        [OldValues] nvarchar(max) NULL,
        [NewValues] nvarchar(max) NULL,
        [ChangedColumns] nvarchar(max) NULL,
        [IpAddress] nvarchar(64) NULL,
        [CorrelationId] nvarchar(64) NULL,
        [IsActiveStatus] bit NOT NULL DEFAULT CAST(1 AS bit),
        [CreatedAtUtc] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT [PK_AuditLogs] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE TABLE [Badges] (
        [Id] uniqueidentifier NOT NULL,
        [Audience] nvarchar(40) NOT NULL,
        [Name] nvarchar(500) NOT NULL,
        [Description] nvarchar(max) NULL,
        [Icon] nvarchar(500) NULL,
        [CriteriaKind] nvarchar(40) NOT NULL,
        [CriteriaAction] nvarchar(500) NULL,
        [CriteriaCount] int NOT NULL,
        [IsActiveStatus] bit NOT NULL DEFAULT CAST(1 AS bit),
        [CreatedAtUtc] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        [CreatedBy] uniqueidentifier NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [UpdatedBy] uniqueidentifier NULL,
        [DeactivatedAtUtc] datetime2 NULL,
        [DeactivatedBy] uniqueidentifier NULL,
        [DeactivationReason] nvarchar(500) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_Badges] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE TABLE [Challenges] (
        [Id] uniqueidentifier NOT NULL,
        [Audience] nvarchar(40) NOT NULL,
        [Period] nvarchar(40) NOT NULL,
        [Title] nvarchar(500) NOT NULL,
        [Description] nvarchar(max) NULL,
        [Action] nvarchar(500) NOT NULL,
        [Target] int NOT NULL,
        [Points] int NOT NULL,
        [IsEnabled] bit NOT NULL,
        [IsActiveStatus] bit NOT NULL DEFAULT CAST(1 AS bit),
        [CreatedAtUtc] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        [CreatedBy] uniqueidentifier NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [UpdatedBy] uniqueidentifier NULL,
        [DeactivatedAtUtc] datetime2 NULL,
        [DeactivatedBy] uniqueidentifier NULL,
        [DeactivationReason] nvarchar(500) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_Challenges] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE TABLE [ErrorLogs] (
        [Id] bigint NOT NULL IDENTITY,
        [CorrelationId] nvarchar(64) NOT NULL,
        [Message] nvarchar(max) NOT NULL,
        [ExceptionType] nvarchar(300) NULL,
        [StackTrace] nvarchar(max) NULL,
        [Path] nvarchar(500) NULL,
        [Method] nvarchar(10) NULL,
        [UserId] uniqueidentifier NULL,
        [IpAddress] nvarchar(64) NULL,
        [IsActiveStatus] bit NOT NULL DEFAULT CAST(1 AS bit),
        [CreatedAtUtc] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT [PK_ErrorLogs] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE TABLE [EventCategories] (
        [Id] uniqueidentifier NOT NULL,
        [Slug] nvarchar(120) NOT NULL,
        [Name] nvarchar(100) NOT NULL,
        [Description] nvarchar(max) NULL,
        [ImageUrl] nvarchar(1000) NULL,
        [SortOrder] int NOT NULL,
        [IsActiveStatus] bit NOT NULL DEFAULT CAST(1 AS bit),
        [CreatedAtUtc] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        [CreatedBy] uniqueidentifier NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [UpdatedBy] uniqueidentifier NULL,
        [DeactivatedAtUtc] datetime2 NULL,
        [DeactivatedBy] uniqueidentifier NULL,
        [DeactivationReason] nvarchar(500) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_EventCategories] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE TABLE [Faqs] (
        [Id] uniqueidentifier NOT NULL,
        [Question] nvarchar(300) NOT NULL,
        [Answer] nvarchar(max) NOT NULL,
        [GroupName] nvarchar(60) NOT NULL,
        [SortOrder] int NOT NULL,
        [IsActiveStatus] bit NOT NULL DEFAULT CAST(1 AS bit),
        [CreatedAtUtc] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        [CreatedBy] uniqueidentifier NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [UpdatedBy] uniqueidentifier NULL,
        [DeactivatedAtUtc] datetime2 NULL,
        [DeactivatedBy] uniqueidentifier NULL,
        [DeactivationReason] nvarchar(500) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_Faqs] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE TABLE [Levels] (
        [Id] uniqueidentifier NOT NULL,
        [Audience] nvarchar(40) NOT NULL,
        [Name] nvarchar(500) NOT NULL,
        [MinPoints] int NOT NULL,
        [Perk] nvarchar(500) NULL,
        [SortOrder] int NOT NULL,
        [IsActiveStatus] bit NOT NULL DEFAULT CAST(1 AS bit),
        [CreatedAtUtc] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        [CreatedBy] uniqueidentifier NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [UpdatedBy] uniqueidentifier NULL,
        [DeactivatedAtUtc] datetime2 NULL,
        [DeactivatedBy] uniqueidentifier NULL,
        [DeactivationReason] nvarchar(500) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_Levels] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE TABLE [LoginHistory] (
        [Id] bigint NOT NULL IDENTITY,
        [UserId] uniqueidentifier NULL,
        [Email] nvarchar(256) NOT NULL,
        [IsSuccess] bit NOT NULL,
        [FailureReason] nvarchar(200) NULL,
        [IpAddress] nvarchar(64) NULL,
        [UserAgent] nvarchar(512) NULL,
        [IsActiveStatus] bit NOT NULL DEFAULT CAST(1 AS bit),
        [CreatedAtUtc] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT [PK_LoginHistory] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE TABLE [PointRules] (
        [Id] uniqueidentifier NOT NULL,
        [Key] nvarchar(60) NOT NULL,
        [Audience] nvarchar(40) NOT NULL,
        [Label] nvarchar(120) NOT NULL,
        [Points] int NOT NULL,
        [DailyCap] int NOT NULL,
        [IsEnabled] bit NOT NULL,
        [IsActiveStatus] bit NOT NULL DEFAULT CAST(1 AS bit),
        [CreatedAtUtc] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        [CreatedBy] uniqueidentifier NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [UpdatedBy] uniqueidentifier NULL,
        [DeactivatedAtUtc] datetime2 NULL,
        [DeactivatedBy] uniqueidentifier NULL,
        [DeactivationReason] nvarchar(500) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_PointRules] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE TABLE [Rewards] (
        [Id] uniqueidentifier NOT NULL,
        [Audience] nvarchar(40) NOT NULL,
        [Title] nvarchar(120) NOT NULL,
        [Description] nvarchar(max) NULL,
        [Cost] int NOT NULL,
        [Kind] nvarchar(40) NOT NULL,
        [Value] nvarchar(max) NULL,
        [Stock] int NOT NULL,
        [IsEnabled] bit NOT NULL,
        [IsActiveStatus] bit NOT NULL DEFAULT CAST(1 AS bit),
        [CreatedAtUtc] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        [CreatedBy] uniqueidentifier NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [UpdatedBy] uniqueidentifier NULL,
        [DeactivatedAtUtc] datetime2 NULL,
        [DeactivatedBy] uniqueidentifier NULL,
        [DeactivationReason] nvarchar(500) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_Rewards] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_Rewards_Stock] CHECK ([Stock] >= 0)
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE TABLE [Roles] (
        [Id] uniqueidentifier NOT NULL,
        [Name] nvarchar(50) NOT NULL,
        [NormalizedName] nvarchar(50) NOT NULL,
        [Description] nvarchar(max) NULL,
        [IsActiveStatus] bit NOT NULL DEFAULT CAST(1 AS bit),
        [CreatedAtUtc] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        [CreatedBy] uniqueidentifier NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [UpdatedBy] uniqueidentifier NULL,
        [DeactivatedAtUtc] datetime2 NULL,
        [DeactivatedBy] uniqueidentifier NULL,
        [DeactivationReason] nvarchar(500) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_Roles] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE TABLE [ServiceTypes] (
        [Id] uniqueidentifier NOT NULL,
        [Slug] nvarchar(120) NOT NULL,
        [Name] nvarchar(100) NOT NULL,
        [ShortDescription] nvarchar(300) NULL,
        [Description] nvarchar(max) NULL,
        [ImageUrl] nvarchar(1000) NULL,
        [Icon] nvarchar(60) NULL,
        [Features] nvarchar(max) NOT NULL,
        [Specialities] nvarchar(max) NOT NULL,
        [StartingPrice] decimal(18,2) NOT NULL,
        [SortOrder] int NOT NULL,
        [IsActiveStatus] bit NOT NULL DEFAULT CAST(1 AS bit),
        [CreatedAtUtc] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        [CreatedBy] uniqueidentifier NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [UpdatedBy] uniqueidentifier NULL,
        [DeactivatedAtUtc] datetime2 NULL,
        [DeactivatedBy] uniqueidentifier NULL,
        [DeactivationReason] nvarchar(500) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_ServiceTypes] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE TABLE [SiteSettings] (
        [Id] uniqueidentifier NOT NULL,
        [Key] nvarchar(100) NOT NULL,
        [Value] nvarchar(max) NULL,
        [Description] nvarchar(max) NULL,
        [IsPublic] bit NOT NULL,
        [IsActiveStatus] bit NOT NULL DEFAULT CAST(1 AS bit),
        [CreatedAtUtc] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        [CreatedBy] uniqueidentifier NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [UpdatedBy] uniqueidentifier NULL,
        [DeactivatedAtUtc] datetime2 NULL,
        [DeactivatedBy] uniqueidentifier NULL,
        [DeactivationReason] nvarchar(500) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_SiteSettings] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE TABLE [SystemLogs] (
        [Id] bigint NOT NULL IDENTITY,
        [Message] nvarchar(max) NULL,
        [MessageTemplate] nvarchar(max) NULL,
        [Level] nvarchar(16) NULL,
        [TimeStamp] datetime2 NOT NULL,
        [Exception] nvarchar(max) NULL,
        [Properties] nvarchar(max) NULL,
        [IsActiveStatus] bit NOT NULL DEFAULT CAST(1 AS bit),
        [CreatedAtUtc] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT [PK_SystemLogs] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE TABLE [Users] (
        [Id] uniqueidentifier NOT NULL,
        [Name] nvarchar(100) NOT NULL,
        [Email] nvarchar(256) NOT NULL,
        [NormalizedEmail] nvarchar(256) NOT NULL,
        [PhoneNumber] nvarchar(20) NULL,
        [PasswordHash] nvarchar(256) NOT NULL,
        [AvatarUrl] nvarchar(1000) NULL,
        [Location] nvarchar(100) NULL,
        [Bio] nvarchar(300) NULL,
        [Interests] nvarchar(max) NOT NULL,
        [EmailConfirmed] bit NOT NULL,
        [Status] nvarchar(40) NOT NULL,
        [FailedLoginCount] int NOT NULL,
        [LockoutEndUtc] datetime2 NULL,
        [LastLoginAtUtc] datetime2 NULL,
        [SecurityStamp] nvarchar(64) NOT NULL,
        [ReferralCode] nvarchar(20) NOT NULL,
        [ReferredByUserId] uniqueidentifier NULL,
        [NotifyEmail] bit NOT NULL DEFAULT CAST(1 AS bit),
        [NotifySms] bit NOT NULL DEFAULT CAST(0 AS bit),
        [NotifyPush] bit NOT NULL DEFAULT CAST(1 AS bit),
        [NotifyOffers] bit NOT NULL DEFAULT CAST(1 AS bit),
        [NotifyReminders] bit NOT NULL DEFAULT CAST(1 AS bit),
        [PrivacyPublicProfile] bit NOT NULL DEFAULT CAST(1 AS bit),
        [PrivacyShowReviewName] bit NOT NULL DEFAULT CAST(1 AS bit),
        [PrivacyShareActivity] bit NOT NULL DEFAULT CAST(0 AS bit),
        [IsActiveStatus] bit NOT NULL DEFAULT CAST(1 AS bit),
        [CreatedAtUtc] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        [CreatedBy] uniqueidentifier NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [UpdatedBy] uniqueidentifier NULL,
        [DeactivatedAtUtc] datetime2 NULL,
        [DeactivatedBy] uniqueidentifier NULL,
        [DeactivationReason] nvarchar(500) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_Users] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Users_Users_ReferredByUserId] FOREIGN KEY ([ReferredByUserId]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE TABLE [ContactEnquiries] (
        [Id] uniqueidentifier NOT NULL,
        [Name] nvarchar(100) NOT NULL,
        [Email] nvarchar(256) NOT NULL,
        [Phone] nvarchar(20) NULL,
        [Subject] nvarchar(150) NOT NULL,
        [Message] nvarchar(max) NOT NULL,
        [Status] nvarchar(40) NOT NULL,
        [ReplyNote] nvarchar(500) NULL,
        [RepliedAtUtc] datetime2 NULL,
        [UserId] uniqueidentifier NULL,
        [IsActiveStatus] bit NOT NULL DEFAULT CAST(1 AS bit),
        [CreatedAtUtc] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        [CreatedBy] uniqueidentifier NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [UpdatedBy] uniqueidentifier NULL,
        [DeactivatedAtUtc] datetime2 NULL,
        [DeactivatedBy] uniqueidentifier NULL,
        [DeactivationReason] nvarchar(500) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_ContactEnquiries] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_ContactEnquiries_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE TABLE [CustomerEvents] (
        [Id] uniqueidentifier NOT NULL,
        [CustomerId] uniqueidentifier NOT NULL,
        [Name] nvarchar(120) NOT NULL,
        [CategoryId] uniqueidentifier NOT NULL,
        [EventDate] date NOT NULL,
        [Location] nvarchar(150) NULL,
        [Budget] decimal(18,2) NOT NULL,
        [Description] nvarchar(max) NULL,
        [GuestCount] int NOT NULL,
        [Notes] nvarchar(max) NULL,
        [IsActiveStatus] bit NOT NULL DEFAULT CAST(1 AS bit),
        [CreatedAtUtc] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        [CreatedBy] uniqueidentifier NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [UpdatedBy] uniqueidentifier NULL,
        [DeactivatedAtUtc] datetime2 NULL,
        [DeactivatedBy] uniqueidentifier NULL,
        [DeactivationReason] nvarchar(500) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_CustomerEvents] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_CustomerEvents_EventCategories_CategoryId] FOREIGN KEY ([CategoryId]) REFERENCES [EventCategories] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_CustomerEvents_Users_CustomerId] FOREIGN KEY ([CustomerId]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE TABLE [Notifications] (
        [Id] uniqueidentifier NOT NULL,
        [RecipientUserId] uniqueidentifier NOT NULL,
        [Type] nvarchar(40) NOT NULL,
        [Title] nvarchar(200) NOT NULL,
        [Body] nvarchar(max) NULL,
        [Link] nvarchar(300) NULL,
        [IsRead] bit NOT NULL,
        [ReadAtUtc] datetime2 NULL,
        [IsActiveStatus] bit NOT NULL DEFAULT CAST(1 AS bit),
        [CreatedAtUtc] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        [CreatedBy] uniqueidentifier NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [UpdatedBy] uniqueidentifier NULL,
        [DeactivatedAtUtc] datetime2 NULL,
        [DeactivatedBy] uniqueidentifier NULL,
        [DeactivationReason] nvarchar(500) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_Notifications] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Notifications_Users_RecipientUserId] FOREIGN KEY ([RecipientUserId]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE TABLE [PointsTransactions] (
        [Id] uniqueidentifier NOT NULL,
        [UserId] uniqueidentifier NOT NULL,
        [Action] nvarchar(60) NOT NULL,
        [Reference] nvarchar(200) NOT NULL,
        [Points] int NOT NULL,
        [Label] nvarchar(150) NOT NULL,
        [IsActiveStatus] bit NOT NULL DEFAULT CAST(1 AS bit),
        [CreatedAtUtc] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        [CreatedBy] uniqueidentifier NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [UpdatedBy] uniqueidentifier NULL,
        [DeactivatedAtUtc] datetime2 NULL,
        [DeactivatedBy] uniqueidentifier NULL,
        [DeactivationReason] nvarchar(500) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_PointsTransactions] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_PointsTransactions_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE TABLE [Redemptions] (
        [Id] uniqueidentifier NOT NULL,
        [UserId] uniqueidentifier NOT NULL,
        [RewardId] uniqueidentifier NOT NULL,
        [Code] nvarchar(30) NOT NULL,
        [Cost] int NOT NULL,
        [IsUsed] bit NOT NULL,
        [UsedAtUtc] datetime2 NULL,
        [IsActiveStatus] bit NOT NULL DEFAULT CAST(1 AS bit),
        [CreatedAtUtc] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        [CreatedBy] uniqueidentifier NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [UpdatedBy] uniqueidentifier NULL,
        [DeactivatedAtUtc] datetime2 NULL,
        [DeactivatedBy] uniqueidentifier NULL,
        [DeactivationReason] nvarchar(500) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_Redemptions] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Redemptions_Rewards_RewardId] FOREIGN KEY ([RewardId]) REFERENCES [Rewards] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Redemptions_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE TABLE [RefreshTokens] (
        [Id] uniqueidentifier NOT NULL,
        [UserId] uniqueidentifier NOT NULL,
        [TokenHash] nvarchar(128) NOT NULL,
        [FamilyId] uniqueidentifier NOT NULL,
        [ExpiresAtUtc] datetime2 NOT NULL,
        [CreatedByIp] nvarchar(64) NULL,
        [UserAgent] nvarchar(512) NULL,
        [RevokedAtUtc] datetime2 NULL,
        [RevokedByIp] nvarchar(64) NULL,
        [RevokeReason] nvarchar(200) NULL,
        [ReplacedByTokenHash] nvarchar(128) NULL,
        [IsActiveStatus] bit NOT NULL DEFAULT CAST(1 AS bit),
        [CreatedAtUtc] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        [CreatedBy] uniqueidentifier NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [UpdatedBy] uniqueidentifier NULL,
        [DeactivatedAtUtc] datetime2 NULL,
        [DeactivatedBy] uniqueidentifier NULL,
        [DeactivationReason] nvarchar(500) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_RefreshTokens] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_RefreshTokens_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE TABLE [SavedComparisons] (
        [Id] uniqueidentifier NOT NULL,
        [UserId] uniqueidentifier NOT NULL,
        [Name] nvarchar(60) NOT NULL,
        [IsActiveStatus] bit NOT NULL DEFAULT CAST(1 AS bit),
        [CreatedAtUtc] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        [CreatedBy] uniqueidentifier NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [UpdatedBy] uniqueidentifier NULL,
        [DeactivatedAtUtc] datetime2 NULL,
        [DeactivatedBy] uniqueidentifier NULL,
        [DeactivationReason] nvarchar(500) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_SavedComparisons] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_SavedComparisons_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE TABLE [UserBadges] (
        [Id] uniqueidentifier NOT NULL,
        [UserId] uniqueidentifier NOT NULL,
        [BadgeId] uniqueidentifier NOT NULL,
        [IsActiveStatus] bit NOT NULL DEFAULT CAST(1 AS bit),
        [CreatedAtUtc] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        [CreatedBy] uniqueidentifier NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [UpdatedBy] uniqueidentifier NULL,
        [DeactivatedAtUtc] datetime2 NULL,
        [DeactivatedBy] uniqueidentifier NULL,
        [DeactivationReason] nvarchar(500) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_UserBadges] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_UserBadges_Badges_BadgeId] FOREIGN KEY ([BadgeId]) REFERENCES [Badges] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_UserBadges_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE TABLE [UserPreferredCategories] (
        [Id] uniqueidentifier NOT NULL,
        [UserId] uniqueidentifier NOT NULL,
        [CategoryId] uniqueidentifier NOT NULL,
        [IsActiveStatus] bit NOT NULL DEFAULT CAST(1 AS bit),
        [CreatedAtUtc] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        [CreatedBy] uniqueidentifier NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [UpdatedBy] uniqueidentifier NULL,
        [DeactivatedAtUtc] datetime2 NULL,
        [DeactivatedBy] uniqueidentifier NULL,
        [DeactivationReason] nvarchar(500) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_UserPreferredCategories] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_UserPreferredCategories_EventCategories_CategoryId] FOREIGN KEY ([CategoryId]) REFERENCES [EventCategories] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_UserPreferredCategories_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE TABLE [UserRoles] (
        [Id] uniqueidentifier NOT NULL,
        [UserId] uniqueidentifier NOT NULL,
        [RoleId] uniqueidentifier NOT NULL,
        [IsActiveStatus] bit NOT NULL DEFAULT CAST(1 AS bit),
        [CreatedAtUtc] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        [CreatedBy] uniqueidentifier NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [UpdatedBy] uniqueidentifier NULL,
        [DeactivatedAtUtc] datetime2 NULL,
        [DeactivatedBy] uniqueidentifier NULL,
        [DeactivationReason] nvarchar(500) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_UserRoles] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_UserRoles_Roles_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [Roles] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_UserRoles_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE TABLE [UserTokens] (
        [Id] uniqueidentifier NOT NULL,
        [UserId] uniqueidentifier NOT NULL,
        [Purpose] nvarchar(40) NOT NULL,
        [TokenHash] nvarchar(128) NOT NULL,
        [ExpiresAtUtc] datetime2 NOT NULL,
        [UsedAtUtc] datetime2 NULL,
        [IsActiveStatus] bit NOT NULL DEFAULT CAST(1 AS bit),
        [CreatedAtUtc] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        [CreatedBy] uniqueidentifier NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [UpdatedBy] uniqueidentifier NULL,
        [DeactivatedAtUtc] datetime2 NULL,
        [DeactivatedBy] uniqueidentifier NULL,
        [DeactivationReason] nvarchar(500) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_UserTokens] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_UserTokens_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE TABLE [Vendors] (
        [Id] uniqueidentifier NOT NULL,
        [OwnerUserId] uniqueidentifier NOT NULL,
        [Slug] nvarchar(140) NOT NULL,
        [Name] nvarchar(120) NOT NULL,
        [Tagline] nvarchar(160) NULL,
        [Description] nvarchar(max) NULL,
        [LogoUrl] nvarchar(1000) NULL,
        [CoverUrl] nvarchar(1000) NULL,
        [ServiceTypeId] uniqueidentifier NOT NULL,
        [Specialities] nvarchar(max) NOT NULL,
        [District] nvarchar(60) NOT NULL,
        [Address] nvarchar(500) NULL,
        [Phone] nvarchar(20) NULL,
        [Email] nvarchar(256) NULL,
        [Website] nvarchar(300) NULL,
        [InstagramUrl] nvarchar(1000) NULL,
        [FacebookUrl] nvarchar(1000) NULL,
        [YoutubeUrl] nvarchar(1000) NULL,
        [YearsExperience] int NOT NULL,
        [RegistrationNo] nvarchar(60) NULL,
        [OpeningHours] nvarchar(200) NULL,
        [ServiceAreas] nvarchar(max) NOT NULL,
        [Verification] nvarchar(40) NOT NULL,
        [VerificationNote] nvarchar(500) NULL,
        [Membership] nvarchar(40) NOT NULL,
        [IsFeatured] bit NOT NULL,
        [ResponseHours] int NOT NULL,
        [ProfileViews] int NOT NULL,
        [Status] nvarchar(40) NOT NULL,
        [IsActiveStatus] bit NOT NULL DEFAULT CAST(1 AS bit),
        [CreatedAtUtc] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        [CreatedBy] uniqueidentifier NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [UpdatedBy] uniqueidentifier NULL,
        [DeactivatedAtUtc] datetime2 NULL,
        [DeactivatedBy] uniqueidentifier NULL,
        [DeactivationReason] nvarchar(500) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_Vendors] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Vendors_ServiceTypes_ServiceTypeId] FOREIGN KEY ([ServiceTypeId]) REFERENCES [ServiceTypes] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Vendors_Users_OwnerUserId] FOREIGN KEY ([OwnerUserId]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE TABLE [EventBudgetItems] (
        [Id] uniqueidentifier NOT NULL,
        [CustomerEventId] uniqueidentifier NOT NULL,
        [Label] nvarchar(500) NOT NULL,
        [Estimated] decimal(18,2) NOT NULL,
        [Actual] decimal(18,2) NOT NULL,
        [IsActiveStatus] bit NOT NULL DEFAULT CAST(1 AS bit),
        [CreatedAtUtc] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        [CreatedBy] uniqueidentifier NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [UpdatedBy] uniqueidentifier NULL,
        [DeactivatedAtUtc] datetime2 NULL,
        [DeactivatedBy] uniqueidentifier NULL,
        [DeactivationReason] nvarchar(500) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_EventBudgetItems] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_EventBudgetItems_CustomerEvents_CustomerEventId] FOREIGN KEY ([CustomerEventId]) REFERENCES [CustomerEvents] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE TABLE [EventGuests] (
        [Id] uniqueidentifier NOT NULL,
        [CustomerEventId] uniqueidentifier NOT NULL,
        [Name] nvarchar(500) NOT NULL,
        [Phone] nvarchar(500) NULL,
        [GroupName] nvarchar(500) NULL,
        [Rsvp] nvarchar(40) NOT NULL,
        [IsActiveStatus] bit NOT NULL DEFAULT CAST(1 AS bit),
        [CreatedAtUtc] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        [CreatedBy] uniqueidentifier NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [UpdatedBy] uniqueidentifier NULL,
        [DeactivatedAtUtc] datetime2 NULL,
        [DeactivatedBy] uniqueidentifier NULL,
        [DeactivationReason] nvarchar(500) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_EventGuests] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_EventGuests_CustomerEvents_CustomerEventId] FOREIGN KEY ([CustomerEventId]) REFERENCES [CustomerEvents] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE TABLE [EventTasks] (
        [Id] uniqueidentifier NOT NULL,
        [CustomerEventId] uniqueidentifier NOT NULL,
        [Title] nvarchar(200) NOT NULL,
        [IsDone] bit NOT NULL,
        [DueDate] date NULL,
        [ServiceTypeId] uniqueidentifier NULL,
        [SortOrder] int NOT NULL,
        [IsActiveStatus] bit NOT NULL DEFAULT CAST(1 AS bit),
        [CreatedAtUtc] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        [CreatedBy] uniqueidentifier NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [UpdatedBy] uniqueidentifier NULL,
        [DeactivatedAtUtc] datetime2 NULL,
        [DeactivatedBy] uniqueidentifier NULL,
        [DeactivationReason] nvarchar(500) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_EventTasks] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_EventTasks_CustomerEvents_CustomerEventId] FOREIGN KEY ([CustomerEventId]) REFERENCES [CustomerEvents] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_EventTasks_ServiceTypes_ServiceTypeId] FOREIGN KEY ([ServiceTypeId]) REFERENCES [ServiceTypes] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE TABLE [Advertisements] (
        [Id] uniqueidentifier NOT NULL,
        [Title] nvarchar(120) NOT NULL,
        [Subtitle] nvarchar(200) NULL,
        [ImageUrl] nvarchar(1000) NULL,
        [Placement] nvarchar(40) NOT NULL,
        [VendorId] uniqueidentifier NULL,
        [Link] nvarchar(1000) NULL,
        [CallToAction] nvarchar(40) NULL,
        [StartsAtUtc] datetime2 NOT NULL,
        [EndsAtUtc] datetime2 NOT NULL,
        [Status] nvarchar(40) NOT NULL,
        [Impressions] int NOT NULL,
        [Clicks] int NOT NULL,
        [IsActiveStatus] bit NOT NULL DEFAULT CAST(1 AS bit),
        [CreatedAtUtc] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        [CreatedBy] uniqueidentifier NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [UpdatedBy] uniqueidentifier NULL,
        [DeactivatedAtUtc] datetime2 NULL,
        [DeactivatedBy] uniqueidentifier NULL,
        [DeactivationReason] nvarchar(500) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_Advertisements] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Advertisements_Vendors_VendorId] FOREIGN KEY ([VendorId]) REFERENCES [Vendors] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE TABLE [Conversations] (
        [Id] uniqueidentifier NOT NULL,
        [CustomerId] uniqueidentifier NOT NULL,
        [VendorId] uniqueidentifier NOT NULL,
        [Subject] nvarchar(150) NOT NULL,
        [LastMessageAtUtc] datetime2 NOT NULL,
        [IsActiveStatus] bit NOT NULL DEFAULT CAST(1 AS bit),
        [CreatedAtUtc] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        [CreatedBy] uniqueidentifier NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [UpdatedBy] uniqueidentifier NULL,
        [DeactivatedAtUtc] datetime2 NULL,
        [DeactivatedBy] uniqueidentifier NULL,
        [DeactivationReason] nvarchar(500) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_Conversations] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Conversations_Users_CustomerId] FOREIGN KEY ([CustomerId]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Conversations_Vendors_VendorId] FOREIGN KEY ([VendorId]) REFERENCES [Vendors] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE TABLE [EventShortlistedVendors] (
        [Id] uniqueidentifier NOT NULL,
        [CustomerEventId] uniqueidentifier NOT NULL,
        [VendorId] uniqueidentifier NOT NULL,
        [IsActiveStatus] bit NOT NULL DEFAULT CAST(1 AS bit),
        [CreatedAtUtc] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        [CreatedBy] uniqueidentifier NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [UpdatedBy] uniqueidentifier NULL,
        [DeactivatedAtUtc] datetime2 NULL,
        [DeactivatedBy] uniqueidentifier NULL,
        [DeactivationReason] nvarchar(500) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_EventShortlistedVendors] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_EventShortlistedVendors_CustomerEvents_CustomerEventId] FOREIGN KEY ([CustomerEventId]) REFERENCES [CustomerEvents] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_EventShortlistedVendors_Vendors_VendorId] FOREIGN KEY ([VendorId]) REFERENCES [Vendors] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE TABLE [Invoices] (
        [Id] uniqueidentifier NOT NULL,
        [Number] nvarchar(30) NOT NULL,
        [VendorId] uniqueidentifier NOT NULL,
        [Kind] nvarchar(40) NOT NULL,
        [Description] nvarchar(300) NOT NULL,
        [BillingCycle] nvarchar(40) NOT NULL,
        [PeriodStart] date NOT NULL,
        [PeriodEnd] date NOT NULL,
        [Amount] decimal(18,2) NOT NULL,
        [Status] nvarchar(40) NOT NULL,
        [DueDate] date NOT NULL,
        [PaidAtUtc] datetime2 NULL,
        [PaymentNote] nvarchar(300) NULL,
        [VoidReason] nvarchar(300) NULL,
        [ReferenceId] uniqueidentifier NULL,
        [IsActiveStatus] bit NOT NULL DEFAULT CAST(1 AS bit),
        [CreatedAtUtc] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        [CreatedBy] uniqueidentifier NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [UpdatedBy] uniqueidentifier NULL,
        [DeactivatedAtUtc] datetime2 NULL,
        [DeactivatedBy] uniqueidentifier NULL,
        [DeactivationReason] nvarchar(500) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_Invoices] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Invoices_Vendors_VendorId] FOREIGN KEY ([VendorId]) REFERENCES [Vendors] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE TABLE [Listings] (
        [Id] uniqueidentifier NOT NULL,
        [VendorId] uniqueidentifier NOT NULL,
        [Slug] nvarchar(170) NOT NULL,
        [Title] nvarchar(150) NOT NULL,
        [ServiceTypeId] uniqueidentifier NOT NULL,
        [Description] nvarchar(max) NULL,
        [ImageUrl] nvarchar(1000) NULL,
        [Gallery] nvarchar(max) NOT NULL,
        [DiscountPercent] int NULL,
        [OfferEndsAtUtc] datetime2 NULL,
        [Status] nvarchar(40) NOT NULL,
        [ModerationNote] nvarchar(1000) NULL,
        [AdminNotes] nvarchar(2000) NULL,
        [SubmittedAtUtc] datetime2 NULL,
        [ReviewedAtUtc] datetime2 NULL,
        [Views] int NOT NULL,
        [BookingCount] int NOT NULL,
        [IsActiveStatus] bit NOT NULL DEFAULT CAST(1 AS bit),
        [CreatedAtUtc] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        [CreatedBy] uniqueidentifier NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [UpdatedBy] uniqueidentifier NULL,
        [DeactivatedAtUtc] datetime2 NULL,
        [DeactivatedBy] uniqueidentifier NULL,
        [DeactivationReason] nvarchar(500) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_Listings] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Listings_ServiceTypes_ServiceTypeId] FOREIGN KEY ([ServiceTypeId]) REFERENCES [ServiceTypes] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Listings_Vendors_VendorId] FOREIGN KEY ([VendorId]) REFERENCES [Vendors] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE TABLE [SavedComparisonVendors] (
        [Id] uniqueidentifier NOT NULL,
        [SavedComparisonId] uniqueidentifier NOT NULL,
        [VendorId] uniqueidentifier NOT NULL,
        [SortOrder] int NOT NULL,
        [IsActiveStatus] bit NOT NULL DEFAULT CAST(1 AS bit),
        [CreatedAtUtc] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        [CreatedBy] uniqueidentifier NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [UpdatedBy] uniqueidentifier NULL,
        [DeactivatedAtUtc] datetime2 NULL,
        [DeactivatedBy] uniqueidentifier NULL,
        [DeactivationReason] nvarchar(500) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_SavedComparisonVendors] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_SavedComparisonVendors_SavedComparisons_SavedComparisonId] FOREIGN KEY ([SavedComparisonId]) REFERENCES [SavedComparisons] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_SavedComparisonVendors_Vendors_VendorId] FOREIGN KEY ([VendorId]) REFERENCES [Vendors] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE TABLE [VendorCategories] (
        [Id] uniqueidentifier NOT NULL,
        [VendorId] uniqueidentifier NOT NULL,
        [CategoryId] uniqueidentifier NOT NULL,
        [IsActiveStatus] bit NOT NULL DEFAULT CAST(1 AS bit),
        [CreatedAtUtc] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        [CreatedBy] uniqueidentifier NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [UpdatedBy] uniqueidentifier NULL,
        [DeactivatedAtUtc] datetime2 NULL,
        [DeactivatedBy] uniqueidentifier NULL,
        [DeactivationReason] nvarchar(500) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_VendorCategories] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_VendorCategories_EventCategories_CategoryId] FOREIGN KEY ([CategoryId]) REFERENCES [EventCategories] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_VendorCategories_Vendors_VendorId] FOREIGN KEY ([VendorId]) REFERENCES [Vendors] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE TABLE [VendorFaqs] (
        [Id] uniqueidentifier NOT NULL,
        [VendorId] uniqueidentifier NOT NULL,
        [Question] nvarchar(500) NOT NULL,
        [Answer] nvarchar(max) NOT NULL,
        [SortOrder] int NOT NULL,
        [IsActiveStatus] bit NOT NULL DEFAULT CAST(1 AS bit),
        [CreatedAtUtc] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        [CreatedBy] uniqueidentifier NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [UpdatedBy] uniqueidentifier NULL,
        [DeactivatedAtUtc] datetime2 NULL,
        [DeactivatedBy] uniqueidentifier NULL,
        [DeactivationReason] nvarchar(500) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_VendorFaqs] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_VendorFaqs_Vendors_VendorId] FOREIGN KEY ([VendorId]) REFERENCES [Vendors] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE TABLE [VendorMedia] (
        [Id] uniqueidentifier NOT NULL,
        [VendorId] uniqueidentifier NOT NULL,
        [MediaType] nvarchar(40) NOT NULL,
        [Url] nvarchar(1000) NOT NULL,
        [ThumbnailUrl] nvarchar(1000) NULL,
        [Title] nvarchar(500) NULL,
        [DurationSeconds] int NULL,
        [SortOrder] int NOT NULL,
        [IsActiveStatus] bit NOT NULL DEFAULT CAST(1 AS bit),
        [CreatedAtUtc] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        [CreatedBy] uniqueidentifier NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [UpdatedBy] uniqueidentifier NULL,
        [DeactivatedAtUtc] datetime2 NULL,
        [DeactivatedBy] uniqueidentifier NULL,
        [DeactivationReason] nvarchar(500) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_VendorMedia] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_VendorMedia_Vendors_VendorId] FOREIGN KEY ([VendorId]) REFERENCES [Vendors] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE TABLE [VendorUnavailableDates] (
        [Id] uniqueidentifier NOT NULL,
        [VendorId] uniqueidentifier NOT NULL,
        [Date] date NOT NULL,
        [Note] nvarchar(500) NULL,
        [IsActiveStatus] bit NOT NULL DEFAULT CAST(1 AS bit),
        [CreatedAtUtc] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        [CreatedBy] uniqueidentifier NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [UpdatedBy] uniqueidentifier NULL,
        [DeactivatedAtUtc] datetime2 NULL,
        [DeactivatedBy] uniqueidentifier NULL,
        [DeactivationReason] nvarchar(500) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_VendorUnavailableDates] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_VendorUnavailableDates_Vendors_VendorId] FOREIGN KEY ([VendorId]) REFERENCES [Vendors] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE TABLE [WishlistItems] (
        [Id] uniqueidentifier NOT NULL,
        [UserId] uniqueidentifier NOT NULL,
        [VendorId] uniqueidentifier NOT NULL,
        [IsActiveStatus] bit NOT NULL DEFAULT CAST(1 AS bit),
        [CreatedAtUtc] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        [CreatedBy] uniqueidentifier NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [UpdatedBy] uniqueidentifier NULL,
        [DeactivatedAtUtc] datetime2 NULL,
        [DeactivatedBy] uniqueidentifier NULL,
        [DeactivationReason] nvarchar(500) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_WishlistItems] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_WishlistItems_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_WishlistItems_Vendors_VendorId] FOREIGN KEY ([VendorId]) REFERENCES [Vendors] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE TABLE [Messages] (
        [Id] uniqueidentifier NOT NULL,
        [ConversationId] uniqueidentifier NOT NULL,
        [SenderUserId] uniqueidentifier NOT NULL,
        [SenderType] nvarchar(40) NOT NULL,
        [Body] nvarchar(max) NOT NULL,
        [IsRead] bit NOT NULL,
        [ReadAtUtc] datetime2 NULL,
        [IsActiveStatus] bit NOT NULL DEFAULT CAST(1 AS bit),
        [CreatedAtUtc] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        [CreatedBy] uniqueidentifier NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [UpdatedBy] uniqueidentifier NULL,
        [DeactivatedAtUtc] datetime2 NULL,
        [DeactivatedBy] uniqueidentifier NULL,
        [DeactivationReason] nvarchar(500) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_Messages] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Messages_Conversations_ConversationId] FOREIGN KEY ([ConversationId]) REFERENCES [Conversations] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Messages_Users_SenderUserId] FOREIGN KEY ([SenderUserId]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE TABLE [Bookings] (
        [Id] uniqueidentifier NOT NULL,
        [Reference] nvarchar(30) NOT NULL,
        [CustomerId] uniqueidentifier NOT NULL,
        [VendorId] uniqueidentifier NOT NULL,
        [ListingId] uniqueidentifier NULL,
        [Tier] nvarchar(40) NULL,
        [CustomerEventId] uniqueidentifier NULL,
        [CategoryId] uniqueidentifier NOT NULL,
        [EventDate] date NOT NULL,
        [Location] nvarchar(150) NOT NULL,
        [Guests] int NOT NULL,
        [Requirements] nvarchar(max) NULL,
        [Status] nvarchar(40) NOT NULL,
        [QuoteAmount] decimal(18,2) NULL,
        [QuoteMessage] nvarchar(3000) NULL,
        [QuoteValidUntil] date NULL,
        [QuotedAtUtc] datetime2 NULL,
        [CancelReason] nvarchar(500) NULL,
        [IsActiveStatus] bit NOT NULL DEFAULT CAST(1 AS bit),
        [CreatedAtUtc] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        [CreatedBy] uniqueidentifier NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [UpdatedBy] uniqueidentifier NULL,
        [DeactivatedAtUtc] datetime2 NULL,
        [DeactivatedBy] uniqueidentifier NULL,
        [DeactivationReason] nvarchar(500) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_Bookings] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Bookings_CustomerEvents_CustomerEventId] FOREIGN KEY ([CustomerEventId]) REFERENCES [CustomerEvents] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Bookings_EventCategories_CategoryId] FOREIGN KEY ([CategoryId]) REFERENCES [EventCategories] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Bookings_Listings_ListingId] FOREIGN KEY ([ListingId]) REFERENCES [Listings] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Bookings_Users_CustomerId] FOREIGN KEY ([CustomerId]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Bookings_Vendors_VendorId] FOREIGN KEY ([VendorId]) REFERENCES [Vendors] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE TABLE [ListingCategories] (
        [Id] uniqueidentifier NOT NULL,
        [ListingId] uniqueidentifier NOT NULL,
        [CategoryId] uniqueidentifier NOT NULL,
        [IsActiveStatus] bit NOT NULL DEFAULT CAST(1 AS bit),
        [CreatedAtUtc] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        [CreatedBy] uniqueidentifier NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [UpdatedBy] uniqueidentifier NULL,
        [DeactivatedAtUtc] datetime2 NULL,
        [DeactivatedBy] uniqueidentifier NULL,
        [DeactivationReason] nvarchar(500) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_ListingCategories] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_ListingCategories_EventCategories_CategoryId] FOREIGN KEY ([CategoryId]) REFERENCES [EventCategories] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_ListingCategories_Listings_ListingId] FOREIGN KEY ([ListingId]) REFERENCES [Listings] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE TABLE [ListingModerationLogs] (
        [Id] uniqueidentifier NOT NULL,
        [ListingId] uniqueidentifier NOT NULL,
        [Action] nvarchar(40) NOT NULL,
        [Note] nvarchar(1000) NULL,
        [ActorUserId] uniqueidentifier NULL,
        [ActorName] nvarchar(120) NOT NULL,
        [IsActiveStatus] bit NOT NULL DEFAULT CAST(1 AS bit),
        [CreatedAtUtc] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        [CreatedBy] uniqueidentifier NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [UpdatedBy] uniqueidentifier NULL,
        [DeactivatedAtUtc] datetime2 NULL,
        [DeactivatedBy] uniqueidentifier NULL,
        [DeactivationReason] nvarchar(500) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_ListingModerationLogs] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_ListingModerationLogs_Listings_ListingId] FOREIGN KEY ([ListingId]) REFERENCES [Listings] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_ListingModerationLogs_Users_ActorUserId] FOREIGN KEY ([ActorUserId]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE TABLE [ListingPackages] (
        [Id] uniqueidentifier NOT NULL,
        [ListingId] uniqueidentifier NOT NULL,
        [Tier] nvarchar(40) NOT NULL,
        [Name] nvarchar(100) NOT NULL,
        [Price] decimal(18,2) NOT NULL,
        [Description] nvarchar(max) NULL,
        [Features] nvarchar(max) NOT NULL,
        [IsActiveStatus] bit NOT NULL DEFAULT CAST(1 AS bit),
        [CreatedAtUtc] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        [CreatedBy] uniqueidentifier NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [UpdatedBy] uniqueidentifier NULL,
        [DeactivatedAtUtc] datetime2 NULL,
        [DeactivatedBy] uniqueidentifier NULL,
        [DeactivationReason] nvarchar(500) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_ListingPackages] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_ListingPackages_Listings_ListingId] FOREIGN KEY ([ListingId]) REFERENCES [Listings] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE TABLE [Offers] (
        [Id] uniqueidentifier NOT NULL,
        [Title] nvarchar(150) NOT NULL,
        [Description] nvarchar(max) NULL,
        [VendorId] uniqueidentifier NULL,
        [ListingId] uniqueidentifier NULL,
        [DiscountPercent] int NOT NULL,
        [Code] nvarchar(30) NULL,
        [ImageUrl] nvarchar(1000) NULL,
        [StartsAtUtc] datetime2 NOT NULL,
        [EndsAtUtc] datetime2 NOT NULL,
        [IsSeasonal] bit NOT NULL,
        [IsActiveStatus] bit NOT NULL DEFAULT CAST(1 AS bit),
        [CreatedAtUtc] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        [CreatedBy] uniqueidentifier NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [UpdatedBy] uniqueidentifier NULL,
        [DeactivatedAtUtc] datetime2 NULL,
        [DeactivatedBy] uniqueidentifier NULL,
        [DeactivationReason] nvarchar(500) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_Offers] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_Offers_Dates] CHECK ([EndsAtUtc] > [StartsAtUtc]),
        CONSTRAINT [FK_Offers_Listings_ListingId] FOREIGN KEY ([ListingId]) REFERENCES [Listings] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Offers_Vendors_VendorId] FOREIGN KEY ([VendorId]) REFERENCES [Vendors] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE TABLE [MessageAttachments] (
        [Id] uniqueidentifier NOT NULL,
        [MessageId] uniqueidentifier NOT NULL,
        [FileName] nvarchar(500) NOT NULL,
        [Url] nvarchar(1000) NOT NULL,
        [ContentType] nvarchar(500) NULL,
        [SizeBytes] bigint NOT NULL,
        [IsActiveStatus] bit NOT NULL DEFAULT CAST(1 AS bit),
        [CreatedAtUtc] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        [CreatedBy] uniqueidentifier NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [UpdatedBy] uniqueidentifier NULL,
        [DeactivatedAtUtc] datetime2 NULL,
        [DeactivatedBy] uniqueidentifier NULL,
        [DeactivationReason] nvarchar(500) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_MessageAttachments] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_MessageAttachments_Messages_MessageId] FOREIGN KEY ([MessageId]) REFERENCES [Messages] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE TABLE [BookingStatusHistory] (
        [Id] uniqueidentifier NOT NULL,
        [BookingId] uniqueidentifier NOT NULL,
        [Status] nvarchar(40) NOT NULL,
        [Actor] nvarchar(40) NOT NULL,
        [ActorUserId] uniqueidentifier NULL,
        [Note] nvarchar(500) NULL,
        [IsActiveStatus] bit NOT NULL DEFAULT CAST(1 AS bit),
        [CreatedAtUtc] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        [CreatedBy] uniqueidentifier NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [UpdatedBy] uniqueidentifier NULL,
        [DeactivatedAtUtc] datetime2 NULL,
        [DeactivatedBy] uniqueidentifier NULL,
        [DeactivationReason] nvarchar(500) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_BookingStatusHistory] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_BookingStatusHistory_Bookings_BookingId] FOREIGN KEY ([BookingId]) REFERENCES [Bookings] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_BookingStatusHistory_Users_ActorUserId] FOREIGN KEY ([ActorUserId]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE TABLE [Reviews] (
        [Id] uniqueidentifier NOT NULL,
        [VendorId] uniqueidentifier NOT NULL,
        [ListingId] uniqueidentifier NULL,
        [CustomerId] uniqueidentifier NOT NULL,
        [BookingId] uniqueidentifier NOT NULL,
        [Rating] int NOT NULL,
        [QualityRating] int NOT NULL,
        [CommunicationRating] int NOT NULL,
        [ValueRating] int NOT NULL,
        [ProfessionalismRating] int NOT NULL,
        [Title] nvarchar(120) NOT NULL,
        [Body] nvarchar(max) NOT NULL,
        [Photos] nvarchar(max) NOT NULL,
        [Recommend] bit NOT NULL,
        [EventDate] date NOT NULL,
        [Status] nvarchar(40) NOT NULL,
        [VendorReplyBody] nvarchar(2000) NULL,
        [VendorRepliedAtUtc] datetime2 NULL,
        [IsActiveStatus] bit NOT NULL DEFAULT CAST(1 AS bit),
        [CreatedAtUtc] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        [CreatedBy] uniqueidentifier NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [UpdatedBy] uniqueidentifier NULL,
        [DeactivatedAtUtc] datetime2 NULL,
        [DeactivatedBy] uniqueidentifier NULL,
        [DeactivationReason] nvarchar(500) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_Reviews] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_Reviews_Rating] CHECK ([Rating] BETWEEN 1 AND 5),
        CONSTRAINT [CK_Reviews_SubRatings] CHECK ([QualityRating] BETWEEN 1 AND 5 AND [CommunicationRating] BETWEEN 1 AND 5 AND [ValueRating] BETWEEN 1 AND 5 AND [ProfessionalismRating] BETWEEN 1 AND 5),
        CONSTRAINT [FK_Reviews_Bookings_BookingId] FOREIGN KEY ([BookingId]) REFERENCES [Bookings] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Reviews_Listings_ListingId] FOREIGN KEY ([ListingId]) REFERENCES [Listings] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Reviews_Users_CustomerId] FOREIGN KEY ([CustomerId]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Reviews_Vendors_VendorId] FOREIGN KEY ([VendorId]) REFERENCES [Vendors] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE TABLE [ReviewReports] (
        [Id] uniqueidentifier NOT NULL,
        [ReviewId] uniqueidentifier NOT NULL,
        [ReporterUserId] uniqueidentifier NOT NULL,
        [Reason] nvarchar(500) NOT NULL,
        [IsResolved] bit NOT NULL,
        [ResolutionNote] nvarchar(500) NULL,
        [IsActiveStatus] bit NOT NULL DEFAULT CAST(1 AS bit),
        [CreatedAtUtc] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        [CreatedBy] uniqueidentifier NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [UpdatedBy] uniqueidentifier NULL,
        [DeactivatedAtUtc] datetime2 NULL,
        [DeactivatedBy] uniqueidentifier NULL,
        [DeactivationReason] nvarchar(500) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_ReviewReports] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_ReviewReports_Reviews_ReviewId] FOREIGN KEY ([ReviewId]) REFERENCES [Reviews] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_ReviewReports_Users_ReporterUserId] FOREIGN KEY ([ReporterUserId]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE TABLE [ReviewVotes] (
        [Id] uniqueidentifier NOT NULL,
        [ReviewId] uniqueidentifier NOT NULL,
        [UserId] uniqueidentifier NOT NULL,
        [IsHelpful] bit NOT NULL,
        [IsActiveStatus] bit NOT NULL DEFAULT CAST(1 AS bit),
        [CreatedAtUtc] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME()),
        [CreatedBy] uniqueidentifier NULL,
        [UpdatedAtUtc] datetime2 NULL,
        [UpdatedBy] uniqueidentifier NULL,
        [DeactivatedAtUtc] datetime2 NULL,
        [DeactivatedBy] uniqueidentifier NULL,
        [DeactivationReason] nvarchar(500) NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_ReviewVotes] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_ReviewVotes_Reviews_ReviewId] FOREIGN KEY ([ReviewId]) REFERENCES [Reviews] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_ReviewVotes_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Advertisements_IsActiveStatus] ON [Advertisements] ([IsActiveStatus]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Advertisements_Placement_Status_StartsAtUtc_EndsAtUtc] ON [Advertisements] ([Placement], [Status], [StartsAtUtc], [EndsAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Advertisements_VendorId] ON [Advertisements] ([VendorId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_ApiRequestLogs_CorrelationId] ON [ApiRequestLogs] ([CorrelationId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_ApiRequestLogs_CreatedAtUtc] ON [ApiRequestLogs] ([CreatedAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_ApiRequestLogs_StatusCode] ON [ApiRequestLogs] ([StatusCode]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_AuditLogs_CreatedAtUtc] ON [AuditLogs] ([CreatedAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_AuditLogs_EntityName_EntityId] ON [AuditLogs] ([EntityName], [EntityId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_AuditLogs_UserId] ON [AuditLogs] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Badges_IsActiveStatus] ON [Badges] ([IsActiveStatus]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Bookings_CategoryId] ON [Bookings] ([CategoryId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Bookings_CustomerEventId] ON [Bookings] ([CustomerEventId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Bookings_CustomerId_Status] ON [Bookings] ([CustomerId], [Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Bookings_EventDate] ON [Bookings] ([EventDate]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Bookings_IsActiveStatus] ON [Bookings] ([IsActiveStatus]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Bookings_ListingId] ON [Bookings] ([ListingId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Bookings_Reference] ON [Bookings] ([Reference]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Bookings_VendorId_Status] ON [Bookings] ([VendorId], [Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_BookingStatusHistory_ActorUserId] ON [BookingStatusHistory] ([ActorUserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_BookingStatusHistory_BookingId] ON [BookingStatusHistory] ([BookingId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_BookingStatusHistory_IsActiveStatus] ON [BookingStatusHistory] ([IsActiveStatus]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Challenges_IsActiveStatus] ON [Challenges] ([IsActiveStatus]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_ContactEnquiries_IsActiveStatus] ON [ContactEnquiries] ([IsActiveStatus]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_ContactEnquiries_Status_CreatedAtUtc] ON [ContactEnquiries] ([Status], [CreatedAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_ContactEnquiries_UserId] ON [ContactEnquiries] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Conversations_CustomerId_VendorId] ON [Conversations] ([CustomerId], [VendorId]) WHERE [IsActiveStatus] = 1');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Conversations_IsActiveStatus] ON [Conversations] ([IsActiveStatus]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Conversations_LastMessageAtUtc] ON [Conversations] ([LastMessageAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Conversations_VendorId] ON [Conversations] ([VendorId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_CustomerEvents_CategoryId] ON [CustomerEvents] ([CategoryId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_CustomerEvents_CustomerId_EventDate] ON [CustomerEvents] ([CustomerId], [EventDate]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_CustomerEvents_IsActiveStatus] ON [CustomerEvents] ([IsActiveStatus]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_ErrorLogs_CorrelationId] ON [ErrorLogs] ([CorrelationId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_ErrorLogs_CreatedAtUtc] ON [ErrorLogs] ([CreatedAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_EventBudgetItems_CustomerEventId] ON [EventBudgetItems] ([CustomerEventId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_EventBudgetItems_IsActiveStatus] ON [EventBudgetItems] ([IsActiveStatus]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_EventCategories_IsActiveStatus] ON [EventCategories] ([IsActiveStatus]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_EventCategories_Slug] ON [EventCategories] ([Slug]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_EventGuests_CustomerEventId] ON [EventGuests] ([CustomerEventId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_EventGuests_IsActiveStatus] ON [EventGuests] ([IsActiveStatus]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_EventShortlistedVendors_CustomerEventId_VendorId] ON [EventShortlistedVendors] ([CustomerEventId], [VendorId]) WHERE [IsActiveStatus] = 1');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_EventShortlistedVendors_IsActiveStatus] ON [EventShortlistedVendors] ([IsActiveStatus]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_EventShortlistedVendors_VendorId] ON [EventShortlistedVendors] ([VendorId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_EventTasks_CustomerEventId] ON [EventTasks] ([CustomerEventId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_EventTasks_IsActiveStatus] ON [EventTasks] ([IsActiveStatus]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_EventTasks_ServiceTypeId] ON [EventTasks] ([ServiceTypeId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Faqs_IsActiveStatus] ON [Faqs] ([IsActiveStatus]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Invoices_IsActiveStatus] ON [Invoices] ([IsActiveStatus]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Invoices_Number] ON [Invoices] ([Number]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Invoices_VendorId_Status] ON [Invoices] ([VendorId], [Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Levels_IsActiveStatus] ON [Levels] ([IsActiveStatus]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_ListingCategories_CategoryId] ON [ListingCategories] ([CategoryId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_ListingCategories_IsActiveStatus] ON [ListingCategories] ([IsActiveStatus]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_ListingCategories_ListingId_CategoryId] ON [ListingCategories] ([ListingId], [CategoryId]) WHERE [IsActiveStatus] = 1');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_ListingModerationLogs_ActorUserId] ON [ListingModerationLogs] ([ActorUserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_ListingModerationLogs_IsActiveStatus] ON [ListingModerationLogs] ([IsActiveStatus]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_ListingModerationLogs_ListingId] ON [ListingModerationLogs] ([ListingId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_ListingPackages_IsActiveStatus] ON [ListingPackages] ([IsActiveStatus]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_ListingPackages_ListingId_Tier] ON [ListingPackages] ([ListingId], [Tier]) WHERE [IsActiveStatus] = 1');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Listings_IsActiveStatus] ON [Listings] ([IsActiveStatus]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Listings_ServiceTypeId] ON [Listings] ([ServiceTypeId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Listings_Slug] ON [Listings] ([Slug]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Listings_Status_SubmittedAtUtc] ON [Listings] ([Status], [SubmittedAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Listings_VendorId_Status] ON [Listings] ([VendorId], [Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_LoginHistory_CreatedAtUtc] ON [LoginHistory] ([CreatedAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_LoginHistory_Email_CreatedAtUtc] ON [LoginHistory] ([Email], [CreatedAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_LoginHistory_UserId] ON [LoginHistory] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_MessageAttachments_IsActiveStatus] ON [MessageAttachments] ([IsActiveStatus]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_MessageAttachments_MessageId] ON [MessageAttachments] ([MessageId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Messages_ConversationId_CreatedAtUtc] ON [Messages] ([ConversationId], [CreatedAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Messages_IsActiveStatus] ON [Messages] ([IsActiveStatus]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Messages_SenderUserId] ON [Messages] ([SenderUserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Notifications_IsActiveStatus] ON [Notifications] ([IsActiveStatus]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Notifications_RecipientUserId_IsRead_CreatedAtUtc] ON [Notifications] ([RecipientUserId], [IsRead], [CreatedAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Offers_IsActiveStatus] ON [Offers] ([IsActiveStatus]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Offers_ListingId] ON [Offers] ([ListingId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Offers_StartsAtUtc_EndsAtUtc] ON [Offers] ([StartsAtUtc], [EndsAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Offers_VendorId] ON [Offers] ([VendorId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_PointRules_IsActiveStatus] ON [PointRules] ([IsActiveStatus]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_PointRules_Key_Audience] ON [PointRules] ([Key], [Audience]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_PointsTransactions_IsActiveStatus] ON [PointsTransactions] ([IsActiveStatus]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_PointsTransactions_UserId_Action_Reference] ON [PointsTransactions] ([UserId], [Action], [Reference]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_PointsTransactions_UserId_CreatedAtUtc] ON [PointsTransactions] ([UserId], [CreatedAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Redemptions_Code] ON [Redemptions] ([Code]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Redemptions_IsActiveStatus] ON [Redemptions] ([IsActiveStatus]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Redemptions_RewardId] ON [Redemptions] ([RewardId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Redemptions_UserId] ON [Redemptions] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_RefreshTokens_FamilyId] ON [RefreshTokens] ([FamilyId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_RefreshTokens_IsActiveStatus] ON [RefreshTokens] ([IsActiveStatus]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_RefreshTokens_TokenHash] ON [RefreshTokens] ([TokenHash]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_RefreshTokens_UserId] ON [RefreshTokens] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_ReviewReports_IsActiveStatus] ON [ReviewReports] ([IsActiveStatus]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_ReviewReports_ReporterUserId] ON [ReviewReports] ([ReporterUserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_ReviewReports_ReviewId_ReporterUserId] ON [ReviewReports] ([ReviewId], [ReporterUserId]) WHERE [IsActiveStatus] = 1');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Reviews_BookingId] ON [Reviews] ([BookingId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Reviews_CustomerId] ON [Reviews] ([CustomerId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Reviews_IsActiveStatus] ON [Reviews] ([IsActiveStatus]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Reviews_ListingId] ON [Reviews] ([ListingId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Reviews_VendorId_Status] ON [Reviews] ([VendorId], [Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_ReviewVotes_IsActiveStatus] ON [ReviewVotes] ([IsActiveStatus]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_ReviewVotes_ReviewId_UserId] ON [ReviewVotes] ([ReviewId], [UserId]) WHERE [IsActiveStatus] = 1');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_ReviewVotes_UserId] ON [ReviewVotes] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Rewards_IsActiveStatus] ON [Rewards] ([IsActiveStatus]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Roles_IsActiveStatus] ON [Roles] ([IsActiveStatus]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Roles_NormalizedName] ON [Roles] ([NormalizedName]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_SavedComparisons_IsActiveStatus] ON [SavedComparisons] ([IsActiveStatus]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_SavedComparisons_UserId] ON [SavedComparisons] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_SavedComparisonVendors_IsActiveStatus] ON [SavedComparisonVendors] ([IsActiveStatus]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_SavedComparisonVendors_SavedComparisonId] ON [SavedComparisonVendors] ([SavedComparisonId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_SavedComparisonVendors_VendorId] ON [SavedComparisonVendors] ([VendorId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_ServiceTypes_IsActiveStatus] ON [ServiceTypes] ([IsActiveStatus]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_ServiceTypes_Slug] ON [ServiceTypes] ([Slug]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_SiteSettings_IsActiveStatus] ON [SiteSettings] ([IsActiveStatus]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_SiteSettings_Key] ON [SiteSettings] ([Key]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_SystemLogs_CreatedAtUtc] ON [SystemLogs] ([CreatedAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_SystemLogs_TimeStamp] ON [SystemLogs] ([TimeStamp]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_UserBadges_BadgeId] ON [UserBadges] ([BadgeId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_UserBadges_IsActiveStatus] ON [UserBadges] ([IsActiveStatus]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_UserBadges_UserId_BadgeId] ON [UserBadges] ([UserId], [BadgeId]) WHERE [IsActiveStatus] = 1');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_UserPreferredCategories_CategoryId] ON [UserPreferredCategories] ([CategoryId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_UserPreferredCategories_IsActiveStatus] ON [UserPreferredCategories] ([IsActiveStatus]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_UserPreferredCategories_UserId_CategoryId] ON [UserPreferredCategories] ([UserId], [CategoryId]) WHERE [IsActiveStatus] = 1');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_UserRoles_IsActiveStatus] ON [UserRoles] ([IsActiveStatus]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_UserRoles_RoleId] ON [UserRoles] ([RoleId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_UserRoles_UserId_RoleId] ON [UserRoles] ([UserId], [RoleId]) WHERE [IsActiveStatus] = 1');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Users_IsActiveStatus] ON [Users] ([IsActiveStatus]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Users_NormalizedEmail] ON [Users] ([NormalizedEmail]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Users_ReferralCode] ON [Users] ([ReferralCode]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Users_ReferredByUserId] ON [Users] ([ReferredByUserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_UserTokens_IsActiveStatus] ON [UserTokens] ([IsActiveStatus]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_UserTokens_UserId_Purpose_TokenHash] ON [UserTokens] ([UserId], [Purpose], [TokenHash]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_VendorCategories_CategoryId] ON [VendorCategories] ([CategoryId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_VendorCategories_IsActiveStatus] ON [VendorCategories] ([IsActiveStatus]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_VendorCategories_VendorId_CategoryId] ON [VendorCategories] ([VendorId], [CategoryId]) WHERE [IsActiveStatus] = 1');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_VendorFaqs_IsActiveStatus] ON [VendorFaqs] ([IsActiveStatus]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_VendorFaqs_VendorId] ON [VendorFaqs] ([VendorId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_VendorMedia_IsActiveStatus] ON [VendorMedia] ([IsActiveStatus]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_VendorMedia_VendorId] ON [VendorMedia] ([VendorId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Vendors_District] ON [Vendors] ([District]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Vendors_IsActiveStatus] ON [Vendors] ([IsActiveStatus]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Vendors_OwnerUserId] ON [Vendors] ([OwnerUserId]) WHERE [IsActiveStatus] = 1');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Vendors_ServiceTypeId_Status] ON [Vendors] ([ServiceTypeId], [Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Vendors_Slug] ON [Vendors] ([Slug]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_VendorUnavailableDates_IsActiveStatus] ON [VendorUnavailableDates] ([IsActiveStatus]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_VendorUnavailableDates_VendorId_Date] ON [VendorUnavailableDates] ([VendorId], [Date]) WHERE [IsActiveStatus] = 1');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_WishlistItems_IsActiveStatus] ON [WishlistItems] ([IsActiveStatus]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_WishlistItems_UserId_VendorId] ON [WishlistItems] ([UserId], [VendorId]) WHERE [IsActiveStatus] = 1');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_WishlistItems_VendorId] ON [WishlistItems] ([VendorId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261224040045_InitialCreate'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261224040045_InitialCreate', N'9.0.23');
END;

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

