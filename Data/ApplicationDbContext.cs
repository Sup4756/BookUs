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

    // ========== Module 3: Giỏ hàng, Đặt hàng COD, Voucher ==========
    public DbSet<Cart> Carts => Set<Cart>();
    public DbSet<CartItem> CartItems => Set<CartItem>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    public DbSet<Voucher> Vouchers => Set<Voucher>();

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
            .HasQueryFilter(b => !b.IsDeleted);

        // ===== Module 3: Giỏ hàng =====
        // Mỗi khách (CustomerToken) đúng một giỏ → unique index cũng là lưới an toàn khi 2 request tạo giỏ cùng lúc.
        modelBuilder.Entity<Cart>()
            .HasIndex(c => c.CustomerToken)
            .IsUnique();

        modelBuilder.Entity<CartItem>()
            .HasOne(i => i.Cart)
            .WithMany(c => c.Items)
            .HasForeignKey(i => i.CartId)
            .OnDelete(DeleteBehavior.Cascade);

        // Một sách chỉ có một dòng trong giỏ (thêm lần nữa = cộng dồn số lượng).
        modelBuilder.Entity<CartItem>()
            .HasIndex(i => new { i.CartId, i.BookId })
            .IsUnique();

        // Sách bị xóa mềm vẫn nằm trong giỏ cũ để báo khách, nên KHÔNG cascade/lọc theo Book.
        modelBuilder.Entity<CartItem>()
            .HasOne(i => i.Book)
            .WithMany()
            .HasForeignKey(i => i.BookId)
            .OnDelete(DeleteBehavior.Restrict);

        // ===== Module 3: Đơn hàng =====
        modelBuilder.Entity<Order>()
            .HasIndex(o => o.Code)
            .IsUnique();

        modelBuilder.Entity<Order>()
            .HasIndex(o => new { o.CustomerToken, o.CreatedAt });

        // Lưu enum dạng số (mặc định); đơn có nhiều dòng, xóa đơn thì xóa dòng.
        modelBuilder.Entity<OrderItem>()
            .HasOne(i => i.Order)
            .WithMany(o => o.Items)
            .HasForeignKey(i => i.OrderId)
            .OnDelete(DeleteBehavior.Cascade);

        // Giữ lịch sử đơn: không cho xóa cứng sách đang nằm trong đơn.
        modelBuilder.Entity<OrderItem>()
            .HasOne(i => i.Book)
            .WithMany()
            .HasForeignKey(i => i.BookId)
            .OnDelete(DeleteBehavior.Restrict);

        // ===== Module 3: Voucher =====
        modelBuilder.Entity<Voucher>()
            .HasIndex(v => v.Code)
            .IsUnique();
    }
}
