using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BookUs.Models;

public class Order
{
    public int Id { get; set; }

    /// <summary>Mã đơn hiển thị cho khách, VD: BU20261119-K7M2Q</summary>
    [Required, MaxLength(30)]
    public string Code { get; set; } = string.Empty;

    [Required, MaxLength(64)]
    public string CustomerToken { get; set; } = string.Empty;

    // ===== Thông tin người nhận =====
    [Required, MaxLength(100)] public string ReceiverName  { get; set; } = string.Empty;
    [Required, MaxLength(15)]  public string ReceiverPhone { get; set; } = string.Empty;
    [MaxLength(150)]           public string? ReceiverEmail { get; set; }

    // ===== Địa chỉ giao hàng =====
    [Required, MaxLength(100)] public string Province    { get; set; } = string.Empty; // Tỉnh/Thành phố
    [Required, MaxLength(100)] public string District    { get; set; } = string.Empty; // Quận/Huyện
    [Required, MaxLength(100)] public string Ward        { get; set; } = string.Empty; // Phường/Xã
    [Required, MaxLength(250)] public string AddressLine { get; set; } = string.Empty; // Số nhà, đường
    [MaxLength(500)]           public string? Note       { get; set; }

    // ===== Thanh toán & trạng thái =====
    public PaymentMethod PaymentMethod { get; set; } = PaymentMethod.COD;
    public PaymentStatus PaymentStatus { get; set; } = PaymentStatus.Unpaid;
    public OrderStatus   Status        { get; set; } = OrderStatus.Pending;

    // ===== Tiền (chốt tại thời điểm đặt) =====
    [Column(TypeName = "decimal(18,2)")] public decimal Subtotal       { get; set; }
    [Column(TypeName = "decimal(18,2)")] public decimal ShippingFee    { get; set; }
    [Column(TypeName = "decimal(18,2)")] public decimal DiscountAmount { get; set; }
    [Column(TypeName = "decimal(18,2)")] public decimal Total          { get; set; }

    [MaxLength(30)] public string? VoucherCode { get; set; }

    // ===== Mốc thời gian (UTC) =====
    public DateTime  CreatedAt   { get; set; } = DateTime.UtcNow;
    public DateTime? ConfirmedAt { get; set; }
    public DateTime? ShippedAt   { get; set; }
    public DateTime? DeliveredAt { get; set; }
    public DateTime? PaidAt      { get; set; }
    public DateTime? CancelledAt { get; set; }

    [MaxLength(500)] public string? CancelReason { get; set; }
    [MaxLength(20)]  public string? CancelledBy  { get; set; } // "Customer" | "Admin"

    public ICollection<OrderItem> Items { get; set; } = new List<OrderItem>();

    [NotMapped] public bool CanCustomerCancel => OrderStatusRules.CanCustomerCancel(Status);
    [NotMapped] public bool CanAdminCancel    => OrderStatusRules.CanAdminCancel(Status);
    [NotMapped] public int  TotalQuantity     => Items.Sum(i => i.Quantity);
    [NotMapped] public string FullAddress     => $"{AddressLine}, {Ward}, {District}, {Province}";
}

/// <summary>Dòng sản phẩm của đơn: lưu "ảnh chụp" tên/giá tại lúc đặt, không đổi khi sách đổi giá.</summary>
public class OrderItem
{
    public int Id { get; set; }

    public int OrderId { get; set; }
    public Order Order { get; set; } = null!;

    public int BookId { get; set; }
    public Book Book { get; set; } = null!;

    [Required, MaxLength(500)] public string Title { get; set; } = string.Empty;
    [MaxLength(50)]            public string? Sku  { get; set; }
    [MaxLength(500)]           public string? CoverImageUrl { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal UnitPrice { get; set; }

    public int Quantity { get; set; }

    [NotMapped] public decimal LineTotal => UnitPrice * Quantity;
}
