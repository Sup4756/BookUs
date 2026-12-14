using BookUs.Models;
using Microsoft.EntityFrameworkCore;

namespace BookUs.Data;

public class ApplicationDbContext : DbContext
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
    public DbSet<AppUser> Users => Set<AppUser>();
    public DbSet<BookEdition> BookEditions => Set<BookEdition>();
    public DbSet<BookCollection> BookCollections => Set<BookCollection>();
    public DbSet<BookCollectionItem> BookCollectionItems => Set<BookCollectionItem>();
    public DbSet<BookFormatGuide> BookFormatGuides => Set<BookFormatGuide>();
    public DbSet<CustomerAddress> CustomerAddresses => Set<CustomerAddress>();
    public DbSet<SaleOrder> SaleOrders => Set<SaleOrder>();
    public DbSet<SaleOrderItem> SaleOrderItems => Set<SaleOrderItem>();
    public DbSet<PaymentTransaction> PaymentTransactions => Set<PaymentTransaction>();
    public DbSet<ReturnRequest> ReturnRequests => Set<ReturnRequest>();
    public DbSet<BookStore> BookStores => Set<BookStore>();
    public DbSet<StoreStock> StoreStocks => Set<StoreStock>();
    public DbSet<StockMovement> StockMovements => Set<StockMovement>();
    public DbSet<PointEntry> PointEntries => Set<PointEntry>();

    public DbSet<BookshelfEntry> BookshelfEntries => Set<BookshelfEntry>();
    public DbSet<BookReview> BookReviews => Set<BookReview>();
    public DbSet<BookQuote> BookQuotes => Set<BookQuote>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.Entity<AppUser>().HasIndex(x => x.Email).IsUnique();
        modelBuilder.Entity<BookCollectionItem>().HasKey(x => new { x.BookId, x.CollectionId });
        modelBuilder.Entity<StoreStock>().HasIndex(x => new { x.StoreId, x.BookId }).IsUnique();
        modelBuilder.Ignore<ReaderContent>();
        modelBuilder.Entity<BookReview>().HasBaseType((Type?)null).ToTable("BookReviews");
        modelBuilder.Entity<BookQuote>().HasBaseType((Type?)null).ToTable("BookQuotes");
        modelBuilder.Entity<BookshelfEntry>().HasIndex(x => new { x.UserId, x.BookId }).IsUnique();
        modelBuilder.Entity<BookReview>().HasIndex(x => new { x.UserId, x.BookId }).IsUnique();
        modelBuilder.Entity<BookReview>().HasIndex(x => new { x.BookId, x.Status, x.IsDeleted });
        modelBuilder.Entity<BookQuote>().HasIndex(x => new { x.BookId, x.Status, x.IsDeleted });
        modelBuilder.Entity<BookQuote>().HasIndex(x => new { x.UserId, x.SubmissionKey }).IsUnique();
        modelBuilder.Entity<BookshelfEntry>().ToTable(t => t.HasCheckConstraint("CK_BookshelfEntries_Status", "Status >= 0 AND Status <= 2"));
        modelBuilder.Entity<BookReview>().ToTable(t => {
            t.HasCheckConstraint("CK_BookReviews_Rating", "Rating >= 1 AND Rating <= 5");
            t.HasCheckConstraint("CK_BookReviews_Status", "Status >= 0 AND Status <= 3");
        });
        modelBuilder.Entity<BookQuote>().ToTable(t => {
            t.HasCheckConstraint("CK_BookQuotes_Status", "Status >= 0 AND Status <= 3");
            t.HasCheckConstraint("CK_BookQuotes_PageNumber", "PageNumber IS NULL OR (PageNumber >= 1 AND PageNumber <= 100000)");
        });
        modelBuilder.Entity<BookshelfEntry>().HasOne(x => x.Book).WithMany().HasForeignKey(x => x.BookId).OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<BookshelfEntry>().HasOne<AppUser>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<BookReview>().HasOne(x => x.Book).WithMany().HasForeignKey(x => x.BookId).OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<BookReview>().HasOne<AppUser>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<BookReview>().HasOne<AppUser>().WithMany().HasForeignKey(x => x.ModeratorId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<BookQuote>().HasOne(x => x.Book).WithMany().HasForeignKey(x => x.BookId).OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<BookQuote>().HasOne<AppUser>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<BookQuote>().HasOne<AppUser>().WithMany().HasForeignKey(x => x.ModeratorId).OnDelete(DeleteBehavior.Restrict);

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
            .HasQueryFilter(b => !b.IsDeleted);
    }
}
