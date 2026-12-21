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
    WHERE [MigrationId] = N'20261213174058_InitialSecurityCommerce'
)
BEGIN
    CREATE TABLE [AspNetRoles] (
        [Id] nvarchar(450) NOT NULL,
        [Name] nvarchar(256) NULL,
        [NormalizedName] nvarchar(256) NULL,
        [ConcurrencyStamp] nvarchar(max) NULL,
        CONSTRAINT [PK_AspNetRoles] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213174058_InitialSecurityCommerce'
)
BEGIN
    CREATE TABLE [AspNetUsers] (
        [Id] nvarchar(450) NOT NULL,
        [IsLocked] bit NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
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
    WHERE [MigrationId] = N'20261213174058_InitialSecurityCommerce'
)
BEGIN
    CREATE TABLE [Authors] (
        [Id] int NOT NULL IDENTITY,
        [FullName] nvarchar(200) NOT NULL,
        [Bio] nvarchar(2000) NULL,
        CONSTRAINT [PK_Authors] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213174058_InitialSecurityCommerce'
)
BEGIN
    CREATE TABLE [Categories] (
        [Id] int NOT NULL IDENTITY,
        [Name] nvarchar(100) NOT NULL,
        [ParentCategoryId] int NULL,
        CONSTRAINT [PK_Categories] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Categories_Categories_ParentCategoryId] FOREIGN KEY ([ParentCategoryId]) REFERENCES [Categories] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213174058_InitialSecurityCommerce'
)
BEGIN
    CREATE TABLE [Publishers] (
        [Id] int NOT NULL IDENTITY,
        [Name] nvarchar(200) NOT NULL,
        CONSTRAINT [PK_Publishers] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213174058_InitialSecurityCommerce'
)
BEGIN
    CREATE TABLE [AspNetRoleClaims] (
        [Id] int NOT NULL IDENTITY,
        [RoleId] nvarchar(450) NOT NULL,
        [ClaimType] nvarchar(max) NULL,
        [ClaimValue] nvarchar(max) NULL,
        CONSTRAINT [PK_AspNetRoleClaims] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_AspNetRoleClaims_AspNetRoles_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [AspNetRoles] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213174058_InitialSecurityCommerce'
)
BEGIN
    CREATE TABLE [AdminAuditLogs] (
        [Id] bigint NOT NULL IDENTITY,
        [ActorUserId] nvarchar(450) NOT NULL,
        [TargetUserId] nvarchar(450) NOT NULL,
        [Action] nvarchar(40) NOT NULL,
        [OldValueJson] nvarchar(2000) NULL,
        [NewValueJson] nvarchar(2000) NULL,
        [Reason] nvarchar(500) NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_AdminAuditLogs] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_AdminAuditLogs_AspNetUsers_ActorUserId] FOREIGN KEY ([ActorUserId]) REFERENCES [AspNetUsers] ([Id]),
        CONSTRAINT [FK_AdminAuditLogs_AspNetUsers_TargetUserId] FOREIGN KEY ([TargetUserId]) REFERENCES [AspNetUsers] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213174058_InitialSecurityCommerce'
)
BEGIN
    CREATE TABLE [AspNetUserClaims] (
        [Id] int NOT NULL IDENTITY,
        [UserId] nvarchar(450) NOT NULL,
        [ClaimType] nvarchar(max) NULL,
        [ClaimValue] nvarchar(max) NULL,
        CONSTRAINT [PK_AspNetUserClaims] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_AspNetUserClaims_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213174058_InitialSecurityCommerce'
)
BEGIN
    CREATE TABLE [AspNetUserLogins] (
        [LoginProvider] nvarchar(450) NOT NULL,
        [ProviderKey] nvarchar(450) NOT NULL,
        [ProviderDisplayName] nvarchar(max) NULL,
        [UserId] nvarchar(450) NOT NULL,
        CONSTRAINT [PK_AspNetUserLogins] PRIMARY KEY ([LoginProvider], [ProviderKey]),
        CONSTRAINT [FK_AspNetUserLogins_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213174058_InitialSecurityCommerce'
)
BEGIN
    CREATE TABLE [AspNetUserRoles] (
        [UserId] nvarchar(450) NOT NULL,
        [RoleId] nvarchar(450) NOT NULL,
        CONSTRAINT [PK_AspNetUserRoles] PRIMARY KEY ([UserId], [RoleId]),
        CONSTRAINT [FK_AspNetUserRoles_AspNetRoles_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [AspNetRoles] ([Id]),
        CONSTRAINT [FK_AspNetUserRoles_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213174058_InitialSecurityCommerce'
)
BEGIN
    CREATE TABLE [AspNetUserTokens] (
        [UserId] nvarchar(450) NOT NULL,
        [LoginProvider] nvarchar(450) NOT NULL,
        [Name] nvarchar(450) NOT NULL,
        [Value] nvarchar(max) NULL,
        CONSTRAINT [PK_AspNetUserTokens] PRIMARY KEY ([UserId], [LoginProvider], [Name]),
        CONSTRAINT [FK_AspNetUserTokens_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213174058_InitialSecurityCommerce'
)
BEGIN
    CREATE TABLE [Carts] (
        [Id] bigint NOT NULL IDENTITY,
        [UserId] nvarchar(450) NULL,
        [GuestTokenHash] nvarchar(64) NULL,
        [State] nvarchar(16) NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_Carts] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_Carts_Owner] CHECK (([UserId] IS NULL AND [GuestTokenHash] IS NOT NULL) OR ([UserId] IS NOT NULL AND [GuestTokenHash] IS NULL)),
        CONSTRAINT [FK_Carts_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213174058_InitialSecurityCommerce'
)
BEGIN
    CREATE TABLE [Orders] (
        [Id] bigint NOT NULL IDENTITY,
        [Code] nvarchar(32) NOT NULL,
        [UserId] nvarchar(450) NOT NULL,
        [ReceiverName] nvarchar(100) NOT NULL,
        [ReceiverPhone] nvarchar(30) NOT NULL,
        [ReceiverEmail] nvarchar(256) NULL,
        [AddressSnapshot] nvarchar(1000) NOT NULL,
        [Note] nvarchar(500) NULL,
        [OrderStatus] nvarchar(20) NOT NULL,
        [PaymentMethod] nvarchar(10) NOT NULL,
        [PaymentStatus] nvarchar(24) NOT NULL,
        [Subtotal] decimal(18,2) NOT NULL,
        [ShippingFee] decimal(18,2) NOT NULL,
        [UsedPoints] bigint NOT NULL,
        [PointValueVnd] int NOT NULL,
        [EarnVndPerPoint] int NOT NULL,
        [MaxPointDiscountPercent] int NOT NULL,
        [PointDiscountAmount] decimal(18,2) NOT NULL,
        [TotalAmount] decimal(18,2) NOT NULL,
        [Currency] nvarchar(3) NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        [Version] int NOT NULL,
        CONSTRAINT [PK_Orders] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_Orders_Amounts] CHECK ([Subtotal] >= 0 AND [ShippingFee] >= 0 AND [UsedPoints] >= 0 AND [PointDiscountAmount] >= 0 AND [TotalAmount] = [Subtotal] + [ShippingFee] - [PointDiscountAmount]),
        CONSTRAINT [FK_Orders_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213174058_InitialSecurityCommerce'
)
BEGIN
    CREATE TABLE [PointAccounts] (
        [UserId] nvarchar(450) NOT NULL,
        [Balance] bigint NOT NULL,
        [Version] int NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_PointAccounts] PRIMARY KEY ([UserId]),
        CONSTRAINT [CK_PointAccounts_Balance] CHECK ([Balance] >= 0),
        CONSTRAINT [FK_PointAccounts_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213174058_InitialSecurityCommerce'
)
BEGIN
    CREATE TABLE [Books] (
        [Id] int NOT NULL IDENTITY,
        [Title] nvarchar(500) NOT NULL,
        [ISBN] nvarchar(13) NULL,
        [SKU] nvarchar(50) NOT NULL,
        [IsForSale] bit NOT NULL,
        [Description] nvarchar(max) NULL,
        [CoverImageUrl] nvarchar(500) NULL,
        [OriginalPrice] decimal(18,2) NOT NULL,
        [SalePrice] decimal(18,2) NOT NULL,
        [StockQuantity] int NOT NULL,
        [Pages] int NULL,
        [PublishYear] int NULL,
        [AverageRating] decimal(3,2) NOT NULL,
        [ReviewCount] int NOT NULL,
        [IsDeleted] bit NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [PublisherId] int NULL,
        CONSTRAINT [PK_Books] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_Books_Amounts] CHECK ([StockQuantity] >= 0 AND [SalePrice] >= 0 AND [OriginalPrice] >= [SalePrice]),
        CONSTRAINT [FK_Books_Publishers_PublisherId] FOREIGN KEY ([PublisherId]) REFERENCES [Publishers] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213174058_InitialSecurityCommerce'
)
BEGIN
    CREATE TABLE [CancellationRequests] (
        [Id] bigint NOT NULL IDENTITY,
        [OrderId] bigint NOT NULL,
        [RequestedByUserId] nvarchar(450) NOT NULL,
        [RequestReason] nvarchar(500) NOT NULL,
        [Status] nvarchar(16) NOT NULL,
        [RequestedAt] datetime2 NOT NULL,
        [HandledByUserId] nvarchar(450) NULL,
        [HandledAt] datetime2 NULL,
        [HandlingReason] nvarchar(500) NULL,
        [Version] int NOT NULL,
        CONSTRAINT [PK_CancellationRequests] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_CancellationRequests_AspNetUsers_HandledByUserId] FOREIGN KEY ([HandledByUserId]) REFERENCES [AspNetUsers] ([Id]),
        CONSTRAINT [FK_CancellationRequests_AspNetUsers_RequestedByUserId] FOREIGN KEY ([RequestedByUserId]) REFERENCES [AspNetUsers] ([Id]),
        CONSTRAINT [FK_CancellationRequests_Orders_OrderId] FOREIGN KEY ([OrderId]) REFERENCES [Orders] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213174058_InitialSecurityCommerce'
)
BEGIN
    CREATE TABLE [OrderStatusHistories] (
        [Id] bigint NOT NULL IDENTITY,
        [OrderId] bigint NOT NULL,
        [ActorUserId] nvarchar(450) NOT NULL,
        [FromStatus] nvarchar(20) NULL,
        [ToStatus] nvarchar(20) NOT NULL,
        [Reason] nvarchar(500) NULL,
        [CreatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_OrderStatusHistories] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_OrderStatusHistories_AspNetUsers_ActorUserId] FOREIGN KEY ([ActorUserId]) REFERENCES [AspNetUsers] ([Id]),
        CONSTRAINT [FK_OrderStatusHistories_Orders_OrderId] FOREIGN KEY ([OrderId]) REFERENCES [Orders] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213174058_InitialSecurityCommerce'
)
BEGIN
    CREATE TABLE [PaymentTransactions] (
        [Id] bigint NOT NULL IDENTITY,
        [OrderId] bigint NOT NULL,
        [MerchantReference] nvarchar(64) NOT NULL,
        [Method] nvarchar(10) NOT NULL,
        [Amount] decimal(18,2) NOT NULL,
        [Currency] nvarchar(3) NOT NULL,
        [Status] nvarchar(16) NOT NULL,
        [ProviderTransactionNo] nvarchar(100) NULL,
        [ResponseCode] nvarchar(10) NULL,
        [CreatedAt] datetime2 NOT NULL,
        [VerifiedAt] datetime2 NULL,
        [ConfirmedByUserId] nvarchar(450) NULL,
        [Version] int NOT NULL,
        CONSTRAINT [PK_PaymentTransactions] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_PaymentTransactions_AspNetUsers_ConfirmedByUserId] FOREIGN KEY ([ConfirmedByUserId]) REFERENCES [AspNetUsers] ([Id]),
        CONSTRAINT [FK_PaymentTransactions_Orders_OrderId] FOREIGN KEY ([OrderId]) REFERENCES [Orders] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213174058_InitialSecurityCommerce'
)
BEGIN
    CREATE TABLE [PointTransactions] (
        [Id] bigint NOT NULL IDENTITY,
        [UserId] nvarchar(450) NOT NULL,
        [OrderId] bigint NOT NULL,
        [Kind] nvarchar(20) NOT NULL,
        [Delta] bigint NOT NULL,
        [BalanceAfter] bigint NOT NULL,
        [ActorUserId] nvarchar(450) NULL,
        [CreatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_PointTransactions] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_PointTransactions_AspNetUsers_ActorUserId] FOREIGN KEY ([ActorUserId]) REFERENCES [AspNetUsers] ([Id]),
        CONSTRAINT [FK_PointTransactions_Orders_OrderId] FOREIGN KEY ([OrderId]) REFERENCES [Orders] ([Id]),
        CONSTRAINT [FK_PointTransactions_PointAccounts_UserId] FOREIGN KEY ([UserId]) REFERENCES [PointAccounts] ([UserId])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213174058_InitialSecurityCommerce'
)
BEGIN
    CREATE TABLE [BookAuthors] (
        [BookId] int NOT NULL,
        [AuthorId] int NOT NULL,
        CONSTRAINT [PK_BookAuthors] PRIMARY KEY ([BookId], [AuthorId]),
        CONSTRAINT [FK_BookAuthors_Authors_AuthorId] FOREIGN KEY ([AuthorId]) REFERENCES [Authors] ([Id]),
        CONSTRAINT [FK_BookAuthors_Books_BookId] FOREIGN KEY ([BookId]) REFERENCES [Books] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213174058_InitialSecurityCommerce'
)
BEGIN
    CREATE TABLE [BookCategories] (
        [BookId] int NOT NULL,
        [CategoryId] int NOT NULL,
        CONSTRAINT [PK_BookCategories] PRIMARY KEY ([BookId], [CategoryId]),
        CONSTRAINT [FK_BookCategories_Books_BookId] FOREIGN KEY ([BookId]) REFERENCES [Books] ([Id]),
        CONSTRAINT [FK_BookCategories_Categories_CategoryId] FOREIGN KEY ([CategoryId]) REFERENCES [Categories] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213174058_InitialSecurityCommerce'
)
BEGIN
    CREATE TABLE [CartItems] (
        [Id] bigint NOT NULL IDENTITY,
        [CartId] bigint NOT NULL,
        [BookId] int NOT NULL,
        [Quantity] int NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_CartItems] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_CartItems_Quantity] CHECK ([Quantity] > 0),
        CONSTRAINT [FK_CartItems_Books_BookId] FOREIGN KEY ([BookId]) REFERENCES [Books] ([Id]),
        CONSTRAINT [FK_CartItems_Carts_CartId] FOREIGN KEY ([CartId]) REFERENCES [Carts] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213174058_InitialSecurityCommerce'
)
BEGIN
    CREATE TABLE [OrderItems] (
        [Id] bigint NOT NULL IDENTITY,
        [OrderId] bigint NOT NULL,
        [BookId] int NOT NULL,
        [TitleSnapshot] nvarchar(500) NOT NULL,
        [SkuSnapshot] nvarchar(50) NOT NULL,
        [UnitPriceSnapshot] decimal(18,2) NOT NULL,
        [Quantity] int NOT NULL,
        CONSTRAINT [PK_OrderItems] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_OrderItems_Quantity] CHECK ([Quantity] > 0 AND [UnitPriceSnapshot] >= 0),
        CONSTRAINT [FK_OrderItems_Books_BookId] FOREIGN KEY ([BookId]) REFERENCES [Books] ([Id]),
        CONSTRAINT [FK_OrderItems_Orders_OrderId] FOREIGN KEY ([OrderId]) REFERENCES [Orders] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213174058_InitialSecurityCommerce'
)
BEGIN
    CREATE TABLE [RefundCases] (
        [Id] bigint NOT NULL IDENTITY,
        [OrderId] bigint NOT NULL,
        [PaymentTransactionId] bigint NOT NULL,
        [CancellationRequestId] bigint NULL,
        [Amount] decimal(18,2) NOT NULL,
        [Reason] nvarchar(500) NOT NULL,
        [Status] nvarchar(24) NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [HandledByUserId] nvarchar(450) NULL,
        [HandledAt] datetime2 NULL,
        [ResolutionReference] nvarchar(200) NULL,
        [ResolutionNote] nvarchar(1000) NULL,
        CONSTRAINT [PK_RefundCases] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_RefundCases_AspNetUsers_HandledByUserId] FOREIGN KEY ([HandledByUserId]) REFERENCES [AspNetUsers] ([Id]),
        CONSTRAINT [FK_RefundCases_CancellationRequests_CancellationRequestId] FOREIGN KEY ([CancellationRequestId]) REFERENCES [CancellationRequests] ([Id]),
        CONSTRAINT [FK_RefundCases_Orders_OrderId] FOREIGN KEY ([OrderId]) REFERENCES [Orders] ([Id]),
        CONSTRAINT [FK_RefundCases_PaymentTransactions_PaymentTransactionId] FOREIGN KEY ([PaymentTransactionId]) REFERENCES [PaymentTransactions] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213174058_InitialSecurityCommerce'
)
BEGIN
    CREATE TABLE [BookReviews] (
        [Id] bigint NOT NULL IDENTITY,
        [UserId] nvarchar(450) NOT NULL,
        [BookId] int NOT NULL,
        [VerifiedOrderItemId] bigint NOT NULL,
        [Rating] int NOT NULL,
        [Content] nvarchar(max) NOT NULL,
        [IsHidden] bit NOT NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedByUserId] nvarchar(450) NULL,
        [DeletedAt] datetime2 NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_BookReviews] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_BookReviews_Rating] CHECK ([Rating] >= 1 AND [Rating] <= 5),
        CONSTRAINT [FK_BookReviews_AspNetUsers_DeletedByUserId] FOREIGN KEY ([DeletedByUserId]) REFERENCES [AspNetUsers] ([Id]),
        CONSTRAINT [FK_BookReviews_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]),
        CONSTRAINT [FK_BookReviews_Books_BookId] FOREIGN KEY ([BookId]) REFERENCES [Books] ([Id]),
        CONSTRAINT [FK_BookReviews_OrderItems_VerifiedOrderItemId] FOREIGN KEY ([VerifiedOrderItemId]) REFERENCES [OrderItems] ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213174058_InitialSecurityCommerce'
)
BEGIN
    CREATE INDEX [IX_AdminAuditLogs_ActorUserId] ON [AdminAuditLogs] ([ActorUserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213174058_InitialSecurityCommerce'
)
BEGIN
    CREATE INDEX [IX_AdminAuditLogs_TargetUserId] ON [AdminAuditLogs] ([TargetUserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213174058_InitialSecurityCommerce'
)
BEGIN
    CREATE INDEX [IX_AspNetRoleClaims_RoleId] ON [AspNetRoleClaims] ([RoleId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213174058_InitialSecurityCommerce'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [RoleNameIndex] ON [AspNetRoles] ([NormalizedName]) WHERE [NormalizedName] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213174058_InitialSecurityCommerce'
)
BEGIN
    CREATE INDEX [IX_AspNetUserClaims_UserId] ON [AspNetUserClaims] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213174058_InitialSecurityCommerce'
)
BEGIN
    CREATE INDEX [IX_AspNetUserLogins_UserId] ON [AspNetUserLogins] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213174058_InitialSecurityCommerce'
)
BEGIN
    CREATE INDEX [IX_AspNetUserRoles_RoleId] ON [AspNetUserRoles] ([RoleId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213174058_InitialSecurityCommerce'
)
BEGIN
    CREATE INDEX [EmailIndex] ON [AspNetUsers] ([NormalizedEmail]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213174058_InitialSecurityCommerce'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UserNameIndex] ON [AspNetUsers] ([NormalizedUserName]) WHERE [NormalizedUserName] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213174058_InitialSecurityCommerce'
)
BEGIN
    CREATE INDEX [IX_BookAuthors_AuthorId] ON [BookAuthors] ([AuthorId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213174058_InitialSecurityCommerce'
)
BEGIN
    CREATE INDEX [IX_BookCategories_CategoryId] ON [BookCategories] ([CategoryId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213174058_InitialSecurityCommerce'
)
BEGIN
    CREATE INDEX [IX_BookReviews_BookId] ON [BookReviews] ([BookId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213174058_InitialSecurityCommerce'
)
BEGIN
    CREATE INDEX [IX_BookReviews_DeletedByUserId] ON [BookReviews] ([DeletedByUserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213174058_InitialSecurityCommerce'
)
BEGIN
    CREATE UNIQUE INDEX [IX_BookReviews_UserId_BookId] ON [BookReviews] ([UserId], [BookId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213174058_InitialSecurityCommerce'
)
BEGIN
    CREATE INDEX [IX_BookReviews_VerifiedOrderItemId] ON [BookReviews] ([VerifiedOrderItemId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213174058_InitialSecurityCommerce'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Books_ISBN] ON [Books] ([ISBN]) WHERE [ISBN] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213174058_InitialSecurityCommerce'
)
BEGIN
    CREATE INDEX [IX_Books_PublisherId] ON [Books] ([PublisherId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213174058_InitialSecurityCommerce'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Books_SKU] ON [Books] ([SKU]) WHERE [SKU] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213174058_InitialSecurityCommerce'
)
BEGIN
    CREATE INDEX [IX_CancellationRequests_HandledByUserId] ON [CancellationRequests] ([HandledByUserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213174058_InitialSecurityCommerce'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_CancellationRequests_OrderId] ON [CancellationRequests] ([OrderId]) WHERE [Status] = ''Pending''');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213174058_InitialSecurityCommerce'
)
BEGIN
    CREATE INDEX [IX_CancellationRequests_RequestedByUserId] ON [CancellationRequests] ([RequestedByUserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213174058_InitialSecurityCommerce'
)
BEGIN
    CREATE INDEX [IX_CartItems_BookId] ON [CartItems] ([BookId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213174058_InitialSecurityCommerce'
)
BEGIN
    CREATE UNIQUE INDEX [IX_CartItems_CartId_BookId] ON [CartItems] ([CartId], [BookId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213174058_InitialSecurityCommerce'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Carts_GuestTokenHash] ON [Carts] ([GuestTokenHash]) WHERE [GuestTokenHash] IS NOT NULL AND [State] = ''Active''');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213174058_InitialSecurityCommerce'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Carts_UserId] ON [Carts] ([UserId]) WHERE [UserId] IS NOT NULL AND [State] = ''Active''');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213174058_InitialSecurityCommerce'
)
BEGIN
    CREATE INDEX [IX_Categories_ParentCategoryId] ON [Categories] ([ParentCategoryId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213174058_InitialSecurityCommerce'
)
BEGIN
    CREATE INDEX [IX_OrderItems_BookId] ON [OrderItems] ([BookId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213174058_InitialSecurityCommerce'
)
BEGIN
    CREATE UNIQUE INDEX [IX_OrderItems_OrderId_BookId] ON [OrderItems] ([OrderId], [BookId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213174058_InitialSecurityCommerce'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Orders_Code] ON [Orders] ([Code]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213174058_InitialSecurityCommerce'
)
BEGIN
    CREATE INDEX [IX_Orders_UserId] ON [Orders] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213174058_InitialSecurityCommerce'
)
BEGIN
    CREATE INDEX [IX_OrderStatusHistories_ActorUserId] ON [OrderStatusHistories] ([ActorUserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213174058_InitialSecurityCommerce'
)
BEGIN
    CREATE INDEX [IX_OrderStatusHistories_OrderId] ON [OrderStatusHistories] ([OrderId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213174058_InitialSecurityCommerce'
)
BEGIN
    CREATE INDEX [IX_PaymentTransactions_ConfirmedByUserId] ON [PaymentTransactions] ([ConfirmedByUserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213174058_InitialSecurityCommerce'
)
BEGIN
    CREATE UNIQUE INDEX [IX_PaymentTransactions_MerchantReference] ON [PaymentTransactions] ([MerchantReference]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213174058_InitialSecurityCommerce'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_PaymentTransactions_Method_ProviderTransactionNo] ON [PaymentTransactions] ([Method], [ProviderTransactionNo]) WHERE [ProviderTransactionNo] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213174058_InitialSecurityCommerce'
)
BEGIN
    CREATE INDEX [IX_PaymentTransactions_OrderId] ON [PaymentTransactions] ([OrderId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213174058_InitialSecurityCommerce'
)
BEGIN
    CREATE INDEX [IX_PointTransactions_ActorUserId] ON [PointTransactions] ([ActorUserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213174058_InitialSecurityCommerce'
)
BEGIN
    CREATE UNIQUE INDEX [IX_PointTransactions_OrderId_Kind] ON [PointTransactions] ([OrderId], [Kind]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213174058_InitialSecurityCommerce'
)
BEGIN
    CREATE INDEX [IX_PointTransactions_UserId] ON [PointTransactions] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213174058_InitialSecurityCommerce'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Publishers_Name] ON [Publishers] ([Name]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213174058_InitialSecurityCommerce'
)
BEGIN
    CREATE INDEX [IX_RefundCases_CancellationRequestId] ON [RefundCases] ([CancellationRequestId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213174058_InitialSecurityCommerce'
)
BEGIN
    CREATE INDEX [IX_RefundCases_HandledByUserId] ON [RefundCases] ([HandledByUserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213174058_InitialSecurityCommerce'
)
BEGIN
    CREATE INDEX [IX_RefundCases_OrderId] ON [RefundCases] ([OrderId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213174058_InitialSecurityCommerce'
)
BEGIN
    CREATE UNIQUE INDEX [IX_RefundCases_PaymentTransactionId] ON [RefundCases] ([PaymentTransactionId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213174058_InitialSecurityCommerce'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261213174058_InitialSecurityCommerce', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213180136_UniqueEmailAndCatalogFilters'
)
BEGIN
    DROP INDEX [EmailIndex] ON [AspNetUsers];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213180136_UniqueEmailAndCatalogFilters'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [EmailIndex] ON [AspNetUsers] ([NormalizedEmail]) WHERE [NormalizedEmail] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213180136_UniqueEmailAndCatalogFilters'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261213180136_UniqueEmailAndCatalogFilters', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213194319_AddProfilesAndAddresses'
)
BEGIN
    CREATE TABLE [ShippingAddresses] (
        [Id] bigint NOT NULL IDENTITY,
        [UserId] nvarchar(450) NOT NULL,
        [ReceiverName] nvarchar(100) NOT NULL,
        [ReceiverPhone] nvarchar(30) NOT NULL,
        [Address] nvarchar(1000) NOT NULL,
        [IsDefault] bit NOT NULL,
        CONSTRAINT [PK_ShippingAddresses] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_ShippingAddresses_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213194319_AddProfilesAndAddresses'
)
BEGIN
    CREATE TABLE [UserProfiles] (
        [UserId] nvarchar(450) NOT NULL,
        [DisplayName] nvarchar(100) NOT NULL,
        CONSTRAINT [PK_UserProfiles] PRIMARY KEY ([UserId]),
        CONSTRAINT [FK_UserProfiles_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213194319_AddProfilesAndAddresses'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_ShippingAddresses_Default] ON [ShippingAddresses] ([UserId]) WHERE [IsDefault] = 1');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213194319_AddProfilesAndAddresses'
)
BEGIN
    CREATE INDEX [IX_ShippingAddresses_UserId] ON [ShippingAddresses] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213194319_AddProfilesAndAddresses'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261213194319_AddProfilesAndAddresses', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213200403_AddCommunityInteractions'
)
BEGIN
    CREATE TABLE [BookLikes] (
        [UserId] nvarchar(450) NOT NULL,
        [BookId] int NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_BookLikes] PRIMARY KEY ([UserId], [BookId]),
        CONSTRAINT [FK_BookLikes_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_BookLikes_Books_BookId] FOREIGN KEY ([BookId]) REFERENCES [Books] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213200403_AddCommunityInteractions'
)
BEGIN
    CREATE TABLE [Comments] (
        [Id] bigint NOT NULL IDENTITY,
        [UserId] nvarchar(450) NOT NULL,
        [ReviewId] bigint NOT NULL,
        [ParentCommentId] bigint NULL,
        [ReplyToUserId] nvarchar(450) NULL,
        [Content] nvarchar(2000) NOT NULL,
        [IsHidden] bit NOT NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedByUserId] nvarchar(450) NULL,
        [DeletedAt] datetime2 NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_Comments] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Comments_AspNetUsers_DeletedByUserId] FOREIGN KEY ([DeletedByUserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Comments_AspNetUsers_ReplyToUserId] FOREIGN KEY ([ReplyToUserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Comments_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Comments_BookReviews_ReviewId] FOREIGN KEY ([ReviewId]) REFERENCES [BookReviews] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Comments_Comments_ParentCommentId] FOREIGN KEY ([ParentCommentId]) REFERENCES [Comments] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213200403_AddCommunityInteractions'
)
BEGIN
    CREATE TABLE [ReviewLikes] (
        [UserId] nvarchar(450) NOT NULL,
        [ReviewId] bigint NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_ReviewLikes] PRIMARY KEY ([UserId], [ReviewId]),
        CONSTRAINT [FK_ReviewLikes_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_ReviewLikes_BookReviews_ReviewId] FOREIGN KEY ([ReviewId]) REFERENCES [BookReviews] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213200403_AddCommunityInteractions'
)
BEGIN
    CREATE TABLE [CommentLikes] (
        [UserId] nvarchar(450) NOT NULL,
        [CommentId] bigint NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_CommentLikes] PRIMARY KEY ([UserId], [CommentId]),
        CONSTRAINT [FK_CommentLikes_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_CommentLikes_Comments_CommentId] FOREIGN KEY ([CommentId]) REFERENCES [Comments] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213200403_AddCommunityInteractions'
)
BEGIN
    CREATE INDEX [IX_BookLikes_BookId] ON [BookLikes] ([BookId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213200403_AddCommunityInteractions'
)
BEGIN
    CREATE INDEX [IX_CommentLikes_CommentId] ON [CommentLikes] ([CommentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213200403_AddCommunityInteractions'
)
BEGIN
    CREATE INDEX [IX_Comments_DeletedByUserId] ON [Comments] ([DeletedByUserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213200403_AddCommunityInteractions'
)
BEGIN
    CREATE INDEX [IX_Comments_ParentCommentId] ON [Comments] ([ParentCommentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213200403_AddCommunityInteractions'
)
BEGIN
    CREATE INDEX [IX_Comments_ReplyToUserId] ON [Comments] ([ReplyToUserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213200403_AddCommunityInteractions'
)
BEGIN
    CREATE INDEX [IX_Comments_ReviewId_Id] ON [Comments] ([ReviewId], [Id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213200403_AddCommunityInteractions'
)
BEGIN
    CREATE INDEX [IX_Comments_UserId] ON [Comments] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213200403_AddCommunityInteractions'
)
BEGIN
    CREATE INDEX [IX_ReviewLikes_ReviewId] ON [ReviewLikes] ([ReviewId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213200403_AddCommunityInteractions'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261213200403_AddCommunityInteractions', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213200837_AddModerationWorkflow'
)
BEGIN
    CREATE TABLE [ModerationReports] (
        [Id] bigint NOT NULL IDENTITY,
        [ReporterUserId] nvarchar(450) NOT NULL,
        [ReviewId] bigint NULL,
        [CommentId] bigint NULL,
        [ReasonCode] nvarchar(30) NOT NULL,
        [Description] nvarchar(1000) NULL,
        [Status] nvarchar(20) NOT NULL,
        [AssignedToUserId] nvarchar(450) NULL,
        [CreatedAt] datetime2 NOT NULL,
        [ResolvedAt] datetime2 NULL,
        [Version] int NOT NULL,
        CONSTRAINT [PK_ModerationReports] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_ModerationReports_OneTarget] CHECK ((CASE WHEN [ReviewId] IS NULL THEN 0 ELSE 1 END + CASE WHEN [CommentId] IS NULL THEN 0 ELSE 1 END) = 1),
        CONSTRAINT [FK_ModerationReports_AspNetUsers_AssignedToUserId] FOREIGN KEY ([AssignedToUserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_ModerationReports_AspNetUsers_ReporterUserId] FOREIGN KEY ([ReporterUserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_ModerationReports_BookReviews_ReviewId] FOREIGN KEY ([ReviewId]) REFERENCES [BookReviews] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_ModerationReports_Comments_CommentId] FOREIGN KEY ([CommentId]) REFERENCES [Comments] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213200837_AddModerationWorkflow'
)
BEGIN
    CREATE TABLE [ModerationActions] (
        [Id] bigint NOT NULL IDENTITY,
        [ReportId] bigint NOT NULL,
        [ActorUserId] nvarchar(450) NOT NULL,
        [Action] nvarchar(30) NOT NULL,
        [FromStatus] nvarchar(20) NULL,
        [ToStatus] nvarchar(20) NOT NULL,
        [Reason] nvarchar(1000) NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_ModerationActions] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_ModerationActions_AspNetUsers_ActorUserId] FOREIGN KEY ([ActorUserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_ModerationActions_ModerationReports_ReportId] FOREIGN KEY ([ReportId]) REFERENCES [ModerationReports] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213200837_AddModerationWorkflow'
)
BEGIN
    CREATE INDEX [IX_ModerationActions_ActorUserId] ON [ModerationActions] ([ActorUserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213200837_AddModerationWorkflow'
)
BEGIN
    CREATE INDEX [IX_ModerationActions_ReportId] ON [ModerationActions] ([ReportId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213200837_AddModerationWorkflow'
)
BEGIN
    CREATE INDEX [IX_ModerationReports_AssignedToUserId] ON [ModerationReports] ([AssignedToUserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213200837_AddModerationWorkflow'
)
BEGIN
    CREATE INDEX [IX_ModerationReports_CommentId] ON [ModerationReports] ([CommentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213200837_AddModerationWorkflow'
)
BEGIN
    CREATE INDEX [IX_ModerationReports_ReporterUserId] ON [ModerationReports] ([ReporterUserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213200837_AddModerationWorkflow'
)
BEGIN
    CREATE INDEX [IX_ModerationReports_ReviewId] ON [ModerationReports] ([ReviewId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213200837_AddModerationWorkflow'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261213200837_AddModerationWorkflow', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214125735_AddReadingListsAndFollows'
)
BEGIN
    CREATE TABLE [ReadingLists] (
        [Id] bigint NOT NULL IDENTITY,
        [UserId] nvarchar(450) NOT NULL,
        [Name] nvarchar(100) NOT NULL,
        [IsPublic] bit NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_ReadingLists] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_ReadingLists_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214125735_AddReadingListsAndFollows'
)
BEGIN
    CREATE TABLE [UserFollows] (
        [FollowerUserId] nvarchar(450) NOT NULL,
        [FollowedUserId] nvarchar(450) NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_UserFollows] PRIMARY KEY ([FollowerUserId], [FollowedUserId]),
        CONSTRAINT [FK_UserFollows_AspNetUsers_FollowedUserId] FOREIGN KEY ([FollowedUserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_UserFollows_AspNetUsers_FollowerUserId] FOREIGN KEY ([FollowerUserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214125735_AddReadingListsAndFollows'
)
BEGIN
    CREATE TABLE [ReadingListItems] (
        [Id] bigint NOT NULL IDENTITY,
        [ReadingListId] bigint NOT NULL,
        [BookId] int NOT NULL,
        [AddedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_ReadingListItems] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_ReadingListItems_Books_BookId] FOREIGN KEY ([BookId]) REFERENCES [Books] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_ReadingListItems_ReadingLists_ReadingListId] FOREIGN KEY ([ReadingListId]) REFERENCES [ReadingLists] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214125735_AddReadingListsAndFollows'
)
BEGIN
    CREATE INDEX [IX_ReadingListItems_BookId] ON [ReadingListItems] ([BookId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214125735_AddReadingListsAndFollows'
)
BEGIN
    CREATE UNIQUE INDEX [IX_ReadingListItems_ReadingListId_BookId] ON [ReadingListItems] ([ReadingListId], [BookId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214125735_AddReadingListsAndFollows'
)
BEGIN
    CREATE INDEX [IX_ReadingLists_UserId] ON [ReadingLists] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214125735_AddReadingListsAndFollows'
)
BEGIN
    CREATE INDEX [IX_UserFollows_FollowedUserId] ON [UserFollows] ([FollowedUserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214125735_AddReadingListsAndFollows'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261214125735_AddReadingListsAndFollows', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214130352_AddInventoryAdjustments'
)
BEGIN
    CREATE TABLE [InventoryAdjustments] (
        [Id] bigint NOT NULL IDENTITY,
        [BookId] int NOT NULL,
        [ActorUserId] nvarchar(450) NOT NULL,
        [BeforeQuantity] int NOT NULL,
        [Delta] int NOT NULL,
        [AfterQuantity] int NOT NULL,
        [Reason] nvarchar(500) NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_InventoryAdjustments] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_InventoryAdjustments_Amounts] CHECK ([BeforeQuantity] >= 0 AND [AfterQuantity] >= 0 AND [AfterQuantity] = [BeforeQuantity] + [Delta]),
        CONSTRAINT [FK_InventoryAdjustments_AspNetUsers_ActorUserId] FOREIGN KEY ([ActorUserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_InventoryAdjustments_Books_BookId] FOREIGN KEY ([BookId]) REFERENCES [Books] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214130352_AddInventoryAdjustments'
)
BEGIN
    CREATE INDEX [IX_InventoryAdjustments_ActorUserId] ON [InventoryAdjustments] ([ActorUserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214130352_AddInventoryAdjustments'
)
BEGIN
    CREATE INDEX [IX_InventoryAdjustments_BookId] ON [InventoryAdjustments] ([BookId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214130352_AddInventoryAdjustments'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261214130352_AddInventoryAdjustments', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214224016_AddDiscountCodes'
)
BEGIN
    ALTER TABLE [Orders] DROP CONSTRAINT [CK_Orders_Amounts];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214224016_AddDiscountCodes'
)
BEGIN
    ALTER TABLE [Orders] ADD [CouponDiscountAmount] decimal(18,2) NOT NULL DEFAULT 0.0;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214224016_AddDiscountCodes'
)
BEGIN
    ALTER TABLE [Orders] ADD [DiscountCode] nvarchar(32) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214224016_AddDiscountCodes'
)
BEGIN
    CREATE TABLE [DiscountCodes] (
        [Id] int NOT NULL IDENTITY,
        [Code] nvarchar(32) NOT NULL,
        [Percent] int NOT NULL,
        [MinimumSubtotal] decimal(18,2) NOT NULL,
        [MaximumDiscount] decimal(18,2) NOT NULL,
        [IsActive] bit NOT NULL,
        CONSTRAINT [PK_DiscountCodes] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_DiscountCodes_Rules] CHECK ([Percent] BETWEEN 1 AND 100 AND [MinimumSubtotal] >= 0 AND [MaximumDiscount] > 0)
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214224016_AddDiscountCodes'
)
BEGIN
    EXEC(N'ALTER TABLE [Orders] ADD CONSTRAINT [CK_Orders_Amounts] CHECK ([Subtotal] >= 0 AND [ShippingFee] >= 0 AND [UsedPoints] >= 0 AND [PointDiscountAmount] >= 0 AND [CouponDiscountAmount] >= 0 AND [TotalAmount] = [Subtotal] + [ShippingFee] - [PointDiscountAmount] - [CouponDiscountAmount])');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214224016_AddDiscountCodes'
)
BEGIN
    CREATE UNIQUE INDEX [IX_DiscountCodes_Code] ON [DiscountCodes] ([Code]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214224016_AddDiscountCodes'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261214224016_AddDiscountCodes', N'10.0.16');
END;

COMMIT;
GO

