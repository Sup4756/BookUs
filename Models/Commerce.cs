using System.ComponentModel.DataAnnotations;
namespace BookUs.Models;

public class Cart
{
    public long Id { get; set; }
    public string? UserId { get; set; }
    [MaxLength(64)] public string? GuestTokenHash { get; set; }
    [MaxLength(16)] public string State { get; set; } = "Active";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public List<CartItem> Items { get; set; } = [];
}
public class CartItem
{
    public decimal? LastSeenUnitPrice { get; set; }
    public int? LastSeenStockQuantity { get; set; }
    public long Id { get; set; }
    public long CartId { get; set; }
    public int BookId { get; set; }
    public int Quantity { get; set; }
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public Book Book { get; set; } = null!;
}
public class Order
{
    public DateTime? EstimatedDeliveryFromUtc { get; set; }
    public DateTime? EstimatedDeliveryToUtc { get; set; }
    public long Id { get; set; }
    [MaxLength(32)] public string Code { get; set; } = "";
    public string UserId { get; set; } = "";
    [MaxLength(100)] public string ReceiverName { get; set; } = "";
    [MaxLength(30)] public string ReceiverPhone { get; set; } = "";
    [MaxLength(256)] public string? ReceiverEmail { get; set; }
    [MaxLength(1000)] public string AddressSnapshot { get; set; } = "";
    [MaxLength(500)] public string? Note { get; set; }
    [MaxLength(20)] public string OrderStatus { get; set; } = "Pending";
    [MaxLength(10)] public string PaymentMethod { get; set; } = "COD";
    [MaxLength(24)] public string PaymentStatus { get; set; } = "Unpaid";
    public decimal Subtotal { get; set; }
    public decimal ShippingFee { get; set; }
    public long UsedPoints { get; set; }
    public int PointValueVnd { get; set; } = 100;
    public int EarnVndPerPoint { get; set; } = 10000;
    public int MaxPointDiscountPercent { get; set; } = 50;
    public decimal PointDiscountAmount { get; set; }
    [MaxLength(32)] public string? DiscountCode { get; set; }
    public decimal CouponDiscountAmount { get; set; }
    public decimal TotalAmount { get; set; }
    [MaxLength(3)] public string Currency { get; set; } = "VND";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public int Version { get; set; }
    public List<OrderItem> Items { get; set; } = [];
}
public class OrderItem
{
    public long Id { get; set; }
    public long OrderId { get; set; }
    public int BookId { get; set; }
    [MaxLength(500)] public string TitleSnapshot { get; set; } = "";
    [MaxLength(50)] public string SkuSnapshot { get; set; } = "";
    public decimal UnitPriceSnapshot { get; set; }
    public int Quantity { get; set; }
    public Order Order { get; set; } = null!;
}
public class OrderStatusHistory
{
    public long Id { get; set; }
    public long OrderId { get; set; }
    public string ActorUserId { get; set; } = "";
    [MaxLength(20)] public string? FromStatus { get; set; }
    [MaxLength(20)] public string ToStatus { get; set; } = "";
    [MaxLength(500)] public string? Reason { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
public class CancellationRequest
{
    public long Id { get; set; }
    public long OrderId { get; set; }
    public string RequestedByUserId { get; set; } = "";
    [MaxLength(500)] public string RequestReason { get; set; } = "";
    [MaxLength(16)] public string Status { get; set; } = "Pending";
    public DateTime RequestedAt { get; set; } = DateTime.UtcNow;
    public string? HandledByUserId { get; set; }
    public DateTime? HandledAt { get; set; }
    [MaxLength(500)] public string? HandlingReason { get; set; }
    public int Version { get; set; }
}
public class PaymentTransaction
{
    public long Id { get; set; }
    public long OrderId { get; set; }
    [MaxLength(64)] public string MerchantReference { get; set; } = "";
    [MaxLength(10)] public string Method { get; set; } = "";
    public decimal Amount { get; set; }
    [MaxLength(3)] public string Currency { get; set; } = "VND";
    [MaxLength(16)] public string Status { get; set; } = "Pending";
    [MaxLength(100)] public string? ProviderTransactionNo { get; set; }
    [MaxLength(10)] public string? ResponseCode { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? VerifiedAt { get; set; }
    public string? ConfirmedByUserId { get; set; }
    public int Version { get; set; }
}
public class RefundCase
{
    public long Id { get; set; }
    public long OrderId { get; set; }
    public long PaymentTransactionId { get; set; }
    public long? CancellationRequestId { get; set; }
    public decimal Amount { get; set; }
    [MaxLength(500)] public string Reason { get; set; } = "";
    [MaxLength(24)] public string Status { get; set; } = "Pending";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public string? HandledByUserId { get; set; }
    public DateTime? HandledAt { get; set; }
    [MaxLength(200)] public string? ResolutionReference { get; set; }
    [MaxLength(1000)] public string? ResolutionNote { get; set; }
}
public class PointAccount
{
    public string UserId { get; set; } = "";
    public long Balance { get; set; }
    public int Version { get; set; }
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
public class PointTransaction
{
    public long Id { get; set; }
    public string UserId { get; set; } = "";
    public long OrderId { get; set; }
    [MaxLength(20)] public string Kind { get; set; } = "";
    public long Delta { get; set; }
    public long BalanceAfter { get; set; }
    public string? ActorUserId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
public class BookReview
{
    public long Id { get; set; }
    public string UserId { get; set; } = "";
    public int BookId { get; set; }
    public long VerifiedOrderItemId { get; set; }
    public int Rating { get; set; }
    [MaxLength(5000)] public string Content { get; set; } = "";
    public bool IsHidden { get; set; }
    public bool IsDeleted { get; set; }
    public string? DeletedByUserId { get; set; }
    public DateTime? DeletedAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
public class AdminAuditLog
{
    public long Id { get; set; }
    public string ActorUserId { get; set; } = "";
    public string TargetUserId { get; set; } = "";
    [MaxLength(40)] public string Action { get; set; } = "";
    [MaxLength(2000)] public string? OldValueJson { get; set; }
    [MaxLength(2000)] public string? NewValueJson { get; set; }
    [MaxLength(500)] public string Reason { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

