using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BookUs.Models;

public class Book
{
    public int Id { get; set; }

    [Required, MaxLength(500)]
    public string Title { get; set; } = string.Empty;

    [MaxLength(13)]
    public string? ISBN { get; set; }

    [MaxLength(50)]
    public string SKU { get; set; } = string.Empty;

    public bool IsForSale { get; set; } = true;

    [MaxLength(5000)]
    public string? Description { get; set; }

    [MaxLength(500)]
    public string? CoverImageUrl { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal OriginalPrice { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal SalePrice { get; set; }

    public int StockQuantity { get; set; }

    public int? Pages { get; set; }

    public int? PublishYear { get; set; }

    // Lưu cứng để tối ưu query - cập nhật khi có Review mới
    [Column(TypeName = "decimal(3,2)")]
    public decimal AverageRating { get; set; } = 0;

    public int ReviewCount { get; set; } = 0;

    // Xóa mềm (Soft Delete) - sách ẩn khỏi cửa hàng nhưng giữ lịch sử
    public bool IsDeleted { get; set; } = false;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // FK - Nhà xuất bản
    public int? PublisherId { get; set; }
    public Publisher? Publisher { get; set; }

    // Navigation - Many-to-Many
    public ICollection<BookAuthor> BookAuthors { get; set; } = new List<BookAuthor>();
    public ICollection<BookCategory> BookCategories { get; set; } = new List<BookCategory>();

    // Computed helpers (không map DB)
    [NotMapped]
    public bool IsOutOfStock => StockQuantity == 0;

    [NotMapped]
    public int DiscountPercent =>
        OriginalPrice > 0 && SalePrice < OriginalPrice
            ? (int)Math.Round((1 - SalePrice / OriginalPrice) * 100)
            : 0;
}
