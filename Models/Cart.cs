using System.ComponentModel.DataAnnotations;

namespace BookUs.Models;

/// <summary>
/// Giỏ hàng. Hiện chưa có đăng nhập (Module 1) nên giỏ gắn với "CustomerToken" lưu trong cookie.
/// Khi có tài khoản, thêm cột UserId và gộp giỏ theo user.
/// </summary>
public class Cart
{
    public int Id { get; set; }

    [Required, MaxLength(64)]
    public string CustomerToken { get; set; } = string.Empty;

    /// <summary>Mã voucher đang áp dụng cho giỏ (nếu có). Luôn lưu dạng chữ hoa.</summary>
    [MaxLength(30)]
    public string? VoucherCode { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<CartItem> Items { get; set; } = new List<CartItem>();
}

public class CartItem
{
    public int Id { get; set; }

    public int CartId { get; set; }
    public Cart Cart { get; set; } = null!;

    public int BookId { get; set; }
    public Book Book { get; set; } = null!;

    public int Quantity { get; set; }

    public DateTime AddedAt { get; set; } = DateTime.UtcNow;
}
