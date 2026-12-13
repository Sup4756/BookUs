CREATE TABLE [AspNetUsers] (
  [UserId] varchar(450) PRIMARY KEY,
  [UserName] varchar(100) UNIQUE NOT NULL,
  [Email] varchar(255) UNIQUE,
  [PhoneNumber] varchar(20) UNIQUE,
  [PasswordHash] varchar(500) NOT NULL,
  [IsLocked] boolean DEFAULT (false),
  [CreatedAt] datetime
)
GO

CREATE TABLE [AspNetRoles] (
  [RoleId] varchar(450) PRIMARY KEY,
  [Name] varchar(100) UNIQUE NOT NULL
)
GO

CREATE TABLE [UserRoles] (
  [UserId] varchar(450),
  [RoleId] varchar(450),
  PRIMARY KEY ([UserId], [RoleId])
)
GO

CREATE TABLE [UserProfile] (
  [ProfileId] int PRIMARY KEY IDENTITY(1, 1),
  [UserId] varchar(450) UNIQUE NOT NULL,
  [FullName] varchar(150),
  [Avatar] varchar(500),
  [CoverPhoto] varchar(500),
  [Bio] text,
  [IsReadingListPublic] boolean DEFAULT (true),
  [CreatedAt] datetime,
  [UpdatedAt] datetime
)
GO

CREATE TABLE [CustomerMembership] (
  [MembershipId] int PRIMARY KEY IDENTITY(1, 1),
  [UserId] varchar(450) UNIQUE NOT NULL,
  [MembershipName] varchar(100),
  [Point] int DEFAULT (0),
  [CreatedAt] datetime
)
GO

CREATE TABLE [PointHistory] (
  [PointHistoryId] int PRIMARY KEY IDENTITY(1, 1),
  [UserId] varchar(450) NOT NULL,
  [Point] int NOT NULL,
  [Type] varchar(30),
  [Description] varchar(500),
  [CreatedAt] datetime
)
GO

CREATE TABLE [ShippingAddress] (
  [AddressId] int PRIMARY KEY IDENTITY(1, 1),
  [UserId] varchar(450) NOT NULL,
  [ReceiverName] varchar(150) NOT NULL,
  [Phone] varchar(20) NOT NULL,
  [Province] varchar(100),
  [District] varchar(100),
  [DetailAddress] varchar(500),
  [IsDefault] boolean DEFAULT (false)
)
GO

CREATE TABLE [Category] (
  [CategoryId] int PRIMARY KEY IDENTITY(1, 1),
  [Name] varchar(150) UNIQUE NOT NULL,
  [Description] text,
  [CreatedAt] datetime
)
GO

CREATE TABLE [Book] (
  [BookId] int PRIMARY KEY IDENTITY(1, 1),
  [CategoryId] int NOT NULL,
  [PublisherId] int,
  [ISBN] varchar(30) UNIQUE,
  [SKU] varchar(50) UNIQUE NOT NULL,
  [Title] varchar(300) NOT NULL,
  [Description] text,
  [Price] decimal(18,2) NOT NULL,
  [SalePrice] decimal(18,2),
  [StockQuantity] int DEFAULT (0),
  [AverageRating] decimal(3,2) DEFAULT (0),
  [ReviewCount] int DEFAULT (0),
  [CoverImage] varchar(500),
  [CreatedAt] datetime,
  [UpdatedAt] datetime
)
GO

CREATE TABLE [Author] (
  [AuthorId] int PRIMARY KEY IDENTITY(1, 1),
  [Name] varchar(150) NOT NULL,
  [Biography] text,
  [CreatedAt] datetime
)
GO

CREATE TABLE [BookAuthor] (
  [BookId] int,
  [AuthorId] int,
  PRIMARY KEY ([BookId], [AuthorId])
)
GO

CREATE TABLE [Publisher] (
  [PublisherId] int PRIMARY KEY IDENTITY(1, 1),
  [Name] varchar(200) NOT NULL,
  [Address] varchar(500),
  [Phone] varchar(20),
  [Email] varchar(255)
)
GO

CREATE TABLE [BookImage] (
  [BookImageId] int PRIMARY KEY IDENTITY(1, 1),
  [BookId] int NOT NULL,
  [ImageUrl] varchar(500) NOT NULL,
  [IsPrimary] boolean DEFAULT (false)
)
GO

CREATE TABLE [Cart] (
  [CartId] int PRIMARY KEY IDENTITY(1, 1),
  [UserId] varchar(450) UNIQUE NOT NULL,
  [CreatedAt] datetime,
  [UpdatedAt] datetime
)
GO

CREATE TABLE [CartItem] (
  [CartItemId] int PRIMARY KEY IDENTITY(1, 1),
  [CartId] int NOT NULL,
  [BookId] int NOT NULL,
  [Quantity] int NOT NULL,
  [UnitPrice] decimal(18,2) NOT NULL
)
GO

CREATE TABLE [Orders] (
  [OrderId] int PRIMARY KEY IDENTITY(1, 1),
  [UserId] varchar(450) NOT NULL,
  [AddressId] int NOT NULL,
  [ShippingMethodId] int,
  [SubTotal] decimal(18,2) NOT NULL,
  [ShippingFee] decimal(18,2) DEFAULT (0),
  [Discount] decimal(18,2) DEFAULT (0),
  [TotalAmount] decimal(18,2) NOT NULL,
  [Status] varchar(30) NOT NULL,
  [CreatedAt] datetime,
  [UpdatedAt] datetime
)
GO

CREATE TABLE [OrderDetail] (
  [OrderDetailId] int PRIMARY KEY IDENTITY(1, 1),
  [OrderId] int NOT NULL,
  [BookId] int NOT NULL,
  [Quantity] int NOT NULL,
  [UnitPrice] decimal(18,2) NOT NULL,
  [TotalPrice] decimal(18,2) NOT NULL
)
GO

CREATE TABLE [PaymentTransaction] (
  [PaymentId] int PRIMARY KEY IDENTITY(1, 1),
  [OrderId] int NOT NULL,
  [PaymentMethod] varchar(50) NOT NULL,
  [TransactionCode] varchar(150),
  [Amount] decimal(18,2) NOT NULL,
  [Status] varchar(30),
  [PaidAt] datetime
)
GO

CREATE TABLE [ShippingMethod] (
  [ShippingMethodId] int PRIMARY KEY IDENTITY(1, 1),
  [Name] varchar(150) NOT NULL,
  [Fee] decimal(18,2) NOT NULL,
  [EstimatedDays] int
)
GO

CREATE TABLE [Promotion] (
  [PromotionId] int PRIMARY KEY IDENTITY(1, 1),
  [Code] varchar(50) UNIQUE NOT NULL,
  [Name] varchar(200) NOT NULL,
  [DiscountValue] decimal(18,2) NOT NULL,
  [DiscountType] varchar(30) NOT NULL,
  [StartDate] datetime,
  [EndDate] datetime,
  [IsActive] boolean DEFAULT (true)
)
GO

CREATE TABLE [PromotionBook] (
  [PromotionId] int,
  [BookId] int,
  PRIMARY KEY ([PromotionId], [BookId])
)
GO

CREATE TABLE [PromotionUsage] (
  [UsageId] int PRIMARY KEY IDENTITY(1, 1),
  [PromotionId] int NOT NULL,
  [UserId] varchar(450) NOT NULL,
  [OrderId] int NOT NULL,
  [DiscountAmount] decimal(18,2) NOT NULL,
  [UsedAt] datetime
)
GO

CREATE TABLE [BookReview] (
  [ReviewId] int PRIMARY KEY IDENTITY(1, 1),
  [UserId] varchar(450) NOT NULL,
  [BookId] int NOT NULL,
  [OrderId] int,
  [Rating] int NOT NULL,
  [Title] varchar(300),
  [Content] text,
  [VerifiedPurchase] boolean DEFAULT (false),
  [CreatedAt] datetime,
  [UpdatedAt] datetime
)
GO

CREATE TABLE [ReviewLike] (
  [ReviewLikeId] int PRIMARY KEY IDENTITY(1, 1),
  [ReviewId] int NOT NULL,
  [UserId] varchar(450) NOT NULL,
  [CreatedAt] datetime
)
GO

CREATE TABLE [Comment] (
  [CommentId] int PRIMARY KEY IDENTITY(1, 1),
  [UserId] varchar(450) NOT NULL,
  [ReviewId] int NOT NULL,
  [ParentCommentId] int,
  [Content] text NOT NULL,
  [CreatedAt] datetime,
  [UpdatedAt] datetime
)
GO

CREATE TABLE [CommentLike] (
  [CommentLikeId] int PRIMARY KEY IDENTITY(1, 1),
  [CommentId] int NOT NULL,
  [UserId] varchar(450) NOT NULL,
  [CreatedAt] datetime
)
GO

CREATE TABLE [UserFollow] (
  [FollowId] int PRIMARY KEY IDENTITY(1, 1),
  [FollowerId] varchar(450) NOT NULL,
  [FolloweeId] varchar(450) NOT NULL,
  [CreatedAt] datetime
)
GO

CREATE TABLE [UserBookTracking] (
  [TrackingId] int PRIMARY KEY IDENTITY(1, 1),
  [UserId] varchar(450) NOT NULL,
  [BookId] int NOT NULL,
  [Status] varchar(30) NOT NULL,
  [StartedAt] datetime,
  [FinishedAt] datetime
)
GO

CREATE TABLE [ReadingList] (
  [ReadingListId] int PRIMARY KEY IDENTITY(1, 1),
  [UserId] varchar(450) NOT NULL,
  [Name] varchar(200) NOT NULL,
  [Description] text,
  [IsPrivate] boolean DEFAULT (false),
  [CreatedAt] datetime,
  [UpdatedAt] datetime
)
GO

CREATE TABLE [ReadingListItem] (
  [ReadingListItemId] int PRIMARY KEY IDENTITY(1, 1),
  [ReadingListId] int NOT NULL,
  [BookId] int NOT NULL,
  [AddedAt] datetime
)
GO

CREATE TABLE [Report] (
  [ReportId] int PRIMARY KEY IDENTITY(1, 1),
  [UserId] varchar(450) NOT NULL,
  [ReviewId] int,
  [CommentId] int,
  [Reason] varchar(500) NOT NULL,
  [Status] varchar(30) NOT NULL,
  [CreatedAt] datetime,
  [ResolvedAt] datetime
)
GO

CREATE TABLE [Notification] (
  [NotificationId] int PRIMARY KEY IDENTITY(1, 1),
  [UserId] varchar(450) NOT NULL,
  [Title] varchar(200) NOT NULL,
  [Content] varchar(1000),
  [IsRead] boolean DEFAULT (false),
  [CreatedAt] datetime
)
GO

CREATE UNIQUE INDEX [BookReview_index_0] ON [BookReview] ("UserId", "BookId")
GO

CREATE UNIQUE INDEX [ReviewLike_index_1] ON [ReviewLike] ("ReviewId", "UserId")
GO

CREATE UNIQUE INDEX [CommentLike_index_2] ON [CommentLike] ("CommentId", "UserId")
GO

CREATE UNIQUE INDEX [UserFollow_index_3] ON [UserFollow] ("FollowerId", "FolloweeId")
GO

CREATE UNIQUE INDEX [UserBookTracking_index_4] ON [UserBookTracking] ("UserId", "BookId")
GO

CREATE UNIQUE INDEX [ReadingListItem_index_5] ON [ReadingListItem] ("ReadingListId", "BookId")
GO

ALTER TABLE [UserRoles] ADD FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([UserId])
GO

ALTER TABLE [UserRoles] ADD FOREIGN KEY ([RoleId]) REFERENCES [AspNetRoles] ([RoleId])
GO

ALTER TABLE [UserProfile] ADD FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([UserId])
GO

ALTER TABLE [CustomerMembership] ADD FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([UserId])
GO

ALTER TABLE [PointHistory] ADD FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([UserId])
GO

ALTER TABLE [ShippingAddress] ADD FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([UserId])
GO

ALTER TABLE [Book] ADD FOREIGN KEY ([CategoryId]) REFERENCES [Category] ([CategoryId])
GO

ALTER TABLE [Book] ADD FOREIGN KEY ([PublisherId]) REFERENCES [Publisher] ([PublisherId])
GO

ALTER TABLE [BookAuthor] ADD FOREIGN KEY ([BookId]) REFERENCES [Book] ([BookId])
GO

ALTER TABLE [BookAuthor] ADD FOREIGN KEY ([AuthorId]) REFERENCES [Author] ([AuthorId])
GO

ALTER TABLE [BookImage] ADD FOREIGN KEY ([BookId]) REFERENCES [Book] ([BookId])
GO

ALTER TABLE [Cart] ADD FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([UserId])
GO

ALTER TABLE [CartItem] ADD FOREIGN KEY ([CartId]) REFERENCES [Cart] ([CartId])
GO

ALTER TABLE [CartItem] ADD FOREIGN KEY ([BookId]) REFERENCES [Book] ([BookId])
GO

ALTER TABLE [Orders] ADD FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([UserId])
GO

ALTER TABLE [Orders] ADD FOREIGN KEY ([AddressId]) REFERENCES [ShippingAddress] ([AddressId])
GO

ALTER TABLE [Orders] ADD FOREIGN KEY ([ShippingMethodId]) REFERENCES [ShippingMethod] ([ShippingMethodId])
GO

ALTER TABLE [OrderDetail] ADD FOREIGN KEY ([OrderId]) REFERENCES [Orders] ([OrderId])
GO

ALTER TABLE [OrderDetail] ADD FOREIGN KEY ([BookId]) REFERENCES [Book] ([BookId])
GO

ALTER TABLE [PaymentTransaction] ADD FOREIGN KEY ([OrderId]) REFERENCES [Orders] ([OrderId])
GO

ALTER TABLE [PromotionBook] ADD FOREIGN KEY ([PromotionId]) REFERENCES [Promotion] ([PromotionId])
GO

ALTER TABLE [PromotionBook] ADD FOREIGN KEY ([BookId]) REFERENCES [Book] ([BookId])
GO

ALTER TABLE [PromotionUsage] ADD FOREIGN KEY ([PromotionId]) REFERENCES [Promotion] ([PromotionId])
GO

ALTER TABLE [PromotionUsage] ADD FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([UserId])
GO

ALTER TABLE [PromotionUsage] ADD FOREIGN KEY ([OrderId]) REFERENCES [Orders] ([OrderId])
GO

ALTER TABLE [BookReview] ADD FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([UserId])
GO

ALTER TABLE [BookReview] ADD FOREIGN KEY ([BookId]) REFERENCES [Book] ([BookId])
GO

ALTER TABLE [BookReview] ADD FOREIGN KEY ([OrderId]) REFERENCES [Orders] ([OrderId])
GO

ALTER TABLE [ReviewLike] ADD FOREIGN KEY ([ReviewId]) REFERENCES [BookReview] ([ReviewId])
GO

ALTER TABLE [ReviewLike] ADD FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([UserId])
GO

ALTER TABLE [Comment] ADD FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([UserId])
GO

ALTER TABLE [Comment] ADD FOREIGN KEY ([ReviewId]) REFERENCES [BookReview] ([ReviewId])
GO

ALTER TABLE [Comment] ADD FOREIGN KEY ([ParentCommentId]) REFERENCES [Comment] ([CommentId])
GO

ALTER TABLE [CommentLike] ADD FOREIGN KEY ([CommentId]) REFERENCES [Comment] ([CommentId])
GO

ALTER TABLE [CommentLike] ADD FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([UserId])
GO

ALTER TABLE [UserFollow] ADD FOREIGN KEY ([FollowerId]) REFERENCES [AspNetUsers] ([UserId])
GO

ALTER TABLE [UserFollow] ADD FOREIGN KEY ([FolloweeId]) REFERENCES [AspNetUsers] ([UserId])
GO

ALTER TABLE [UserBookTracking] ADD FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([UserId])
GO

ALTER TABLE [UserBookTracking] ADD FOREIGN KEY ([BookId]) REFERENCES [Book] ([BookId])
GO

ALTER TABLE [ReadingList] ADD FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([UserId])
GO

ALTER TABLE [ReadingListItem] ADD FOREIGN KEY ([ReadingListId]) REFERENCES [ReadingList] ([ReadingListId])
GO

ALTER TABLE [ReadingListItem] ADD FOREIGN KEY ([BookId]) REFERENCES [Book] ([BookId])
GO

ALTER TABLE [Report] ADD FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([UserId])
GO

ALTER TABLE [Report] ADD FOREIGN KEY ([ReviewId]) REFERENCES [BookReview] ([ReviewId])
GO

ALTER TABLE [Report] ADD FOREIGN KEY ([CommentId]) REFERENCES [Comment] ([CommentId])
GO

ALTER TABLE [Notification] ADD FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([UserId])
GO
