using System.ComponentModel.DataAnnotations;

namespace BookUs.Models;

public class BookEdition
{
    public int Id { get; set; }
    public int BookId { get; set; }
    [MaxLength(100)] public string Name { get; set; } = "";
    [MaxLength(30)] public string? Format { get; set; }
    public decimal Price { get; set; }
    public int StockQuantity { get; set; }
    [MaxLength(500)] public string? ImageUrl { get; set; }
}
public class BookCollection
{
    public int Id { get; set; }
    [MaxLength(150)] public string Name { get; set; } = "";
    [MaxLength(500)] public string? Description { get; set; }
}
public class BookCollectionItem
{
    public int BookId { get; set; }
    public int CollectionId { get; set; }
}
public class BookFormatGuide
{
    public int Id { get; set; }
    public int CategoryId { get; set; }
    [MaxLength(100)] public string FormatName { get; set; } = "";
    [MaxLength(100)] public string Dimensions { get; set; } = "";
    [MaxLength(300)] public string? Note { get; set; }
}
public class CustomerAddress
{
    public int Id { get; set; }
    [MaxLength(450)] public string UserId { get; set; } = "";
    [MaxLength(150)] public string Recipient { get; set; } = "";
    [MaxLength(30)] public string Phone { get; set; } = "";
    [MaxLength(500)] public string Line { get; set; } = "";
}
public class SaleOrder
{
    public int Id { get; set; }
    [MaxLength(450)] public string UserId { get; set; } = "";
    [MaxLength(30)] public string Status { get; set; } = "Pending";
    public decimal Total { get; set; }
    [MaxLength(500)] public string ShippingAddress { get; set; } = "";
    [MaxLength(100)] public string? TrackingCode { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? CompletedAt { get; set; }
    public bool PointsGranted { get; set; }
}
public class SaleOrderItem
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public int BookId { get; set; }
    public int? EditionId { get; set; }
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
}
public class PaymentTransaction
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    [MaxLength(30)] public string Type { get; set; } = "Payment";
    [MaxLength(30)] public string Status { get; set; } = "Pending";
    public decimal Amount { get; set; }
    [MaxLength(100)] public string? Reference { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
public class ReturnRequest
{
    public int Id { get; set; }
    public int OrderItemId { get; set; }
    public int Quantity { get; set; }
    [MaxLength(30)] public string Status { get; set; } = "Pending";
    [MaxLength(500)] public string Reason { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
public class BookStore
{
    public int Id { get; set; }
    [MaxLength(150)] public string Name { get; set; } = "";
    [MaxLength(500)] public string Address { get; set; } = "";
}
public class StoreStock
{
    public int Id { get; set; }
    public int StoreId { get; set; }
    public int BookId { get; set; }
    public int Quantity { get; set; }
}
public class StockMovement
{
    public int Id { get; set; }
    public int StoreId { get; set; }
    public int BookId { get; set; }
    public int Change { get; set; }
    [MaxLength(200)] public string Reason { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
public class PointEntry
{
    public int Id { get; set; }
    [MaxLength(450)] public string UserId { get; set; } = "";
    public int OrderId { get; set; }
    public int Change { get; set; }
    [MaxLength(100)] public string Reason { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
