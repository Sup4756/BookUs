using BookUs.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;

namespace BookUs.Data;

public partial class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options) { }

    // ========== Module 2: Catalog & Products ==========
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Author> Authors => Set<Author>();
    public DbSet<Publisher> Publishers => Set<Publisher>();
    public DbSet<Book> Books => Set<Book>();
    public DbSet<BookAuthor> BookAuthors => Set<BookAuthor>();
    public DbSet<BookCategory> BookCategories => Set<BookCategory>();
    public DbSet<UserProfile> UserProfiles => Set<UserProfile>();
    public DbSet<ShippingAddress> ShippingAddresses => Set<ShippingAddress>();
    public DbSet<BookComment> Comments => Set<BookComment>();
    public DbSet<BookLike> BookLikes => Set<BookLike>();
    public DbSet<ReviewLike> ReviewLikes => Set<ReviewLike>();
    public DbSet<CommentLike> CommentLikes => Set<CommentLike>();
    public DbSet<ModerationReport> ModerationReports => Set<ModerationReport>();
    public DbSet<ModerationAction> ModerationActions => Set<ModerationAction>();
    public DbSet<UserFollow> UserFollows => Set<UserFollow>();
    public DbSet<ReadingList> ReadingLists => Set<ReadingList>();
    public DbSet<ReadingListItem> ReadingListItems => Set<ReadingListItem>();
    public DbSet<InventoryAdjustment> InventoryAdjustments => Set<InventoryAdjustment>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // ===== BookAuthor: Composite PK =====
        modelBuilder.Entity<BookAuthor>()
            .HasKey(ba => new { ba.BookId, ba.AuthorId });

        modelBuilder.Entity<BookAuthor>()
            .HasOne(ba => ba.Book)
            .WithMany(b => b.BookAuthors)
            .HasForeignKey(ba => ba.BookId);

        modelBuilder.Entity<BookAuthor>()
            .HasOne(ba => ba.Author)
            .WithMany(a => a.BookAuthors)
            .HasForeignKey(ba => ba.AuthorId);

        // ===== BookCategory: Composite PK =====
        modelBuilder.Entity<BookCategory>()
            .HasKey(bc => new { bc.BookId, bc.CategoryId });

        modelBuilder.Entity<BookCategory>()
            .HasOne(bc => bc.Book)
            .WithMany(b => b.BookCategories)
            .HasForeignKey(bc => bc.BookId);

        modelBuilder.Entity<BookCategory>()
            .HasOne(bc => bc.Category)
            .WithMany(c => c.BookCategories)
            .HasForeignKey(bc => bc.CategoryId);

        // ===== Category: Self-referencing (cây danh mục) =====
        modelBuilder.Entity<Category>()
            .HasOne(c => c.ParentCategory)
            .WithMany(c => c.Children)
            .HasForeignKey(c => c.ParentCategoryId)
            .OnDelete(DeleteBehavior.Restrict);

        // ===== Book: Unique Index cho ISBN và SKU =====
        modelBuilder.Entity<Book>()
            .HasIndex(b => b.ISBN)
            .IsUnique()
            .HasFilter("[ISBN] IS NOT NULL");

        modelBuilder.Entity<Book>()
            .HasIndex(b => b.SKU)
            .IsUnique()
            .HasFilter("[SKU] IS NOT NULL");

        // ===== Publisher: Unique Index cho Name =====
        modelBuilder.Entity<Publisher>()
            .HasIndex(p => p.Name)
            .IsUnique();

        // ===== Global Query Filter: IsDeleted (Soft Delete) =====
        modelBuilder.Entity<Book>()
            .HasQueryFilter(b => !b.IsDeleted && b.IsForSale);

        ConfigureCommerce(modelBuilder);
        ConfigureApi(modelBuilder);
        modelBuilder.Entity<UserProfile>().HasOne(x => x.User).WithOne().HasForeignKey<UserProfile>(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<ShippingAddress>().HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<ShippingAddress>().HasIndex(x => x.UserId);
        modelBuilder.Entity<ShippingAddress>().HasIndex(x => x.UserId, "IX_ShippingAddresses_Default").IsUnique().HasFilter("[IsDefault] = 1");
        modelBuilder.Entity<BookComment>().HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<BookComment>().HasOne<BookReview>().WithMany().HasForeignKey(x => x.ReviewId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<BookComment>().HasOne<BookComment>().WithMany().HasForeignKey(x => x.ParentCommentId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<BookComment>().HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.ReplyToUserId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<BookComment>().HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.DeletedByUserId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<BookComment>().HasIndex(x => new { x.ReviewId, x.Id });
        modelBuilder.Entity<BookLike>().HasKey(x => new { x.UserId, x.BookId });
        modelBuilder.Entity<BookLike>().HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<BookLike>().HasOne<Book>().WithMany().HasForeignKey(x => x.BookId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<ReviewLike>().HasKey(x => new { x.UserId, x.ReviewId });
        modelBuilder.Entity<ReviewLike>().HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<ReviewLike>().HasOne<BookReview>().WithMany().HasForeignKey(x => x.ReviewId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<CommentLike>().HasKey(x => new { x.UserId, x.CommentId });
        modelBuilder.Entity<CommentLike>().HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<CommentLike>().HasOne<BookComment>().WithMany().HasForeignKey(x => x.CommentId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<ModerationReport>().HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.ReporterUserId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<ModerationReport>().HasOne<BookReview>().WithMany().HasForeignKey(x => x.ReviewId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<ModerationReport>().HasOne<BookComment>().WithMany().HasForeignKey(x => x.CommentId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<ModerationReport>().HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.AssignedToUserId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<ModerationReport>().ToTable(x => x.HasCheckConstraint("CK_ModerationReports_OneTarget", "(CASE WHEN [ReviewId] IS NULL THEN 0 ELSE 1 END + CASE WHEN [CommentId] IS NULL THEN 0 ELSE 1 END) = 1"));
        modelBuilder.Entity<ModerationReport>().Property(x => x.Version).IsConcurrencyToken();
        modelBuilder.Entity<ModerationAction>().HasOne<ModerationReport>().WithMany().HasForeignKey(x => x.ReportId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<ModerationAction>().HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.ActorUserId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<UserFollow>().HasKey(x => new { x.FollowerUserId, x.FollowedUserId });
        modelBuilder.Entity<UserFollow>().HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.FollowerUserId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<UserFollow>().HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.FollowedUserId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<ReadingList>().HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<ReadingList>().HasMany(x => x.Items).WithOne(x => x.ReadingList).HasForeignKey(x => x.ReadingListId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<ReadingListItem>().HasOne(x => x.Book).WithMany().HasForeignKey(x => x.BookId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<ReadingListItem>().HasQueryFilter(x => !x.Book.IsDeleted && x.Book.IsForSale);
        modelBuilder.Entity<ReadingListItem>().HasIndex(x => new { x.ReadingListId, x.BookId }).IsUnique();
        modelBuilder.Entity<InventoryAdjustment>().HasOne<Book>().WithMany().HasForeignKey(x => x.BookId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<InventoryAdjustment>().HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.ActorUserId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<InventoryAdjustment>().ToTable(x => x.HasCheckConstraint("CK_InventoryAdjustments_Amounts", "[BeforeQuantity] >= 0 AND [AfterQuantity] >= 0 AND [AfterQuantity] = [BeforeQuantity] + [Delta]"));
    }
}
