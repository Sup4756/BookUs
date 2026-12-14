using BookUs.Models;
using Microsoft.EntityFrameworkCore;
namespace BookUs.Data;

public partial class ApplicationDbContext
{
    public DbSet<Cart> Carts => Set<Cart>();
    public DbSet<CartItem> CartItems => Set<CartItem>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<DiscountCode> DiscountCodes => Set<DiscountCode>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    public DbSet<OrderStatusHistory> OrderStatusHistories => Set<OrderStatusHistory>();
    public DbSet<CancellationRequest> CancellationRequests => Set<CancellationRequest>();
    public DbSet<PaymentTransaction> PaymentTransactions => Set<PaymentTransaction>();
    public DbSet<RefundCase> RefundCases => Set<RefundCase>();
    public DbSet<PointAccount> PointAccounts => Set<PointAccount>();
    public DbSet<PointTransaction> PointTransactions => Set<PointTransaction>();
    public DbSet<BookReview> BookReviews => Set<BookReview>();
    public DbSet<AdminAuditLog> AdminAuditLogs => Set<AdminAuditLog>();

    private static void ConfigureCommerce(ModelBuilder m)
    {
        m.Entity<ApplicationUser>().HasIndex(x => x.NormalizedEmail).IsUnique().HasFilter("[NormalizedEmail] IS NOT NULL");
        m.Entity<BookAuthor>().HasQueryFilter(x => !x.Book.IsDeleted && x.Book.IsForSale);
        m.Entity<BookCategory>().HasQueryFilter(x => !x.Book.IsDeleted && x.Book.IsForSale);
        m.Entity<CartItem>().HasQueryFilter(x => !x.Book.IsDeleted && x.Book.IsForSale);
        m.Entity<Book>().ToTable(t => t.HasCheckConstraint("CK_Books_Amounts", "[StockQuantity] >= 0 AND [SalePrice] >= 0 AND [OriginalPrice] >= [SalePrice]"));
        m.Entity<Cart>().HasIndex(x => x.UserId).IsUnique().HasFilter("[UserId] IS NOT NULL AND [State] = 'Active'");
        m.Entity<Cart>().HasIndex(x => x.GuestTokenHash).IsUnique().HasFilter("[GuestTokenHash] IS NOT NULL AND [State] = 'Active'");
        m.Entity<Cart>().ToTable(t => t.HasCheckConstraint("CK_Carts_Owner", "([UserId] IS NULL AND [GuestTokenHash] IS NOT NULL) OR ([UserId] IS NOT NULL AND [GuestTokenHash] IS NULL)"));
        m.Entity<Cart>().HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.UserId);
        m.Entity<Cart>().HasMany(x => x.Items).WithOne().HasForeignKey(x => x.CartId);
        m.Entity<CartItem>().HasOne(x => x.Book).WithMany().HasForeignKey(x => x.BookId);
        m.Entity<CartItem>().HasIndex(x => new { x.CartId, x.BookId }).IsUnique();
        m.Entity<CartItem>().ToTable(t => t.HasCheckConstraint("CK_CartItems_Quantity", "[Quantity] > 0"));
        m.Entity<Order>().HasIndex(x => x.Code).IsUnique();
        m.Entity<DiscountCode>().HasIndex(x => x.Code).IsUnique();
        m.Entity<DiscountCode>().Property(x => x.MinimumSubtotal).HasPrecision(18, 2);
        m.Entity<DiscountCode>().Property(x => x.MaximumDiscount).HasPrecision(18, 2);
        m.Entity<DiscountCode>().ToTable(t => t.HasCheckConstraint("CK_DiscountCodes_Rules", "[Percent] BETWEEN 1 AND 100 AND [MinimumSubtotal] >= 0 AND [MaximumDiscount] > 0"));
        m.Entity<Order>().Property(x => x.Version).IsConcurrencyToken();
        m.Entity<Order>().HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.UserId);
        m.Entity<Order>().HasMany(x => x.Items).WithOne(x => x.Order).HasForeignKey(x => x.OrderId);
        m.Entity<Order>().ToTable(t => t.HasCheckConstraint("CK_Orders_Amounts",
            "[Subtotal] >= 0 AND [ShippingFee] >= 0 AND [UsedPoints] >= 0 AND [PointDiscountAmount] >= 0 AND [CouponDiscountAmount] >= 0 AND [TotalAmount] = [Subtotal] + [ShippingFee] - [PointDiscountAmount] - [CouponDiscountAmount]"));
        m.Entity<OrderItem>().HasOne<Book>().WithMany().HasForeignKey(x => x.BookId);
        m.Entity<OrderItem>().HasIndex(x => new { x.OrderId, x.BookId }).IsUnique();
        m.Entity<OrderItem>().ToTable(t => t.HasCheckConstraint("CK_OrderItems_Quantity", "[Quantity] > 0 AND [UnitPriceSnapshot] >= 0"));
        m.Entity<OrderStatusHistory>().HasOne<Order>().WithMany().HasForeignKey(x => x.OrderId);
        m.Entity<OrderStatusHistory>().HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.ActorUserId);
        m.Entity<CancellationRequest>().Property(x => x.Version).IsConcurrencyToken();
        m.Entity<CancellationRequest>().HasIndex(x => x.OrderId).IsUnique().HasFilter("[Status] = 'Pending'");
        m.Entity<CancellationRequest>().HasOne<Order>().WithMany().HasForeignKey(x => x.OrderId);
        m.Entity<CancellationRequest>().HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.RequestedByUserId);
        m.Entity<CancellationRequest>().HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.HandledByUserId);
        m.Entity<PaymentTransaction>().Property(x => x.Version).IsConcurrencyToken();
        m.Entity<PaymentTransaction>().HasIndex(x => x.MerchantReference).IsUnique();
        m.Entity<PaymentTransaction>().HasIndex(x => new { x.Method, x.ProviderTransactionNo }).IsUnique().HasFilter("[ProviderTransactionNo] IS NOT NULL");
        m.Entity<PaymentTransaction>().HasOne<Order>().WithMany().HasForeignKey(x => x.OrderId);
        m.Entity<PaymentTransaction>().HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.ConfirmedByUserId);
        m.Entity<RefundCase>().HasIndex(x => x.PaymentTransactionId).IsUnique();
        m.Entity<RefundCase>().HasOne<Order>().WithMany().HasForeignKey(x => x.OrderId);
        m.Entity<RefundCase>().HasOne<PaymentTransaction>().WithMany().HasForeignKey(x => x.PaymentTransactionId);
        m.Entity<RefundCase>().HasOne<CancellationRequest>().WithMany().HasForeignKey(x => x.CancellationRequestId);
        m.Entity<RefundCase>().HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.HandledByUserId);
        m.Entity<PointAccount>().HasKey(x => x.UserId);
        m.Entity<PointAccount>().Property(x => x.Version).IsConcurrencyToken();
        m.Entity<PointAccount>().HasOne<ApplicationUser>().WithOne().HasForeignKey<PointAccount>(x => x.UserId);
        m.Entity<PointAccount>().ToTable(t => t.HasCheckConstraint("CK_PointAccounts_Balance", "[Balance] >= 0"));
        m.Entity<PointTransaction>().HasIndex(x => new { x.OrderId, x.Kind }).IsUnique();
        m.Entity<PointTransaction>().HasOne<PointAccount>().WithMany().HasForeignKey(x => x.UserId);
        m.Entity<PointTransaction>().HasOne<Order>().WithMany().HasForeignKey(x => x.OrderId);
        m.Entity<PointTransaction>().HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.ActorUserId);
        m.Entity<BookReview>().HasIndex(x => new { x.UserId, x.BookId }).IsUnique();
        m.Entity<BookReview>().HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.UserId);
        m.Entity<BookReview>().HasOne<Book>().WithMany().HasForeignKey(x => x.BookId);
        m.Entity<BookReview>().HasOne<OrderItem>().WithMany().HasForeignKey(x => x.VerifiedOrderItemId);
        m.Entity<BookReview>().HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.DeletedByUserId);
        m.Entity<BookReview>().ToTable(t => t.HasCheckConstraint("CK_BookReviews_Rating", "[Rating] >= 1 AND [Rating] <= 5"));
        m.Entity<AdminAuditLog>().HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.ActorUserId);
        m.Entity<AdminAuditLog>().HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.TargetUserId);
        foreach (var entity in m.Model.GetEntityTypes())
        {
            foreach (var fk in entity.GetForeignKeys()) fk.DeleteBehavior = DeleteBehavior.NoAction;
            foreach (var property in entity.GetProperties().Where(p => p.ClrType == typeof(decimal)))
            {
                property.SetPrecision(18);
                property.SetScale(2);
            }
        }
        m.Entity<Book>().Property(x => x.AverageRating).HasPrecision(3, 2);
    }
}

