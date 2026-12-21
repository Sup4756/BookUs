namespace BookUs.Frontend.Models;
// Presentation DTOs only. No persistence, identity store or business service dependency.
public class Author {
 public int Id {get;set;}
 public string FullName {get;set;} = string.Empty;
 public string? Bio {get;set;}
 public ICollection<BookAuthor> BookAuthors {get;set;} = new List<BookAuthor>();
}
public class Book {
 public int Id {get;set;}
 public string Title {get;set;} = string.Empty;
 public string? ISBN {get;set;}
 public string SKU {get;set;} = string.Empty;
 public bool IsForSale {get;set;} = true;
 public string? Description {get;set;}
 public string? CoverImageUrl {get;set;}
 public decimal OriginalPrice {get;set;}
 public decimal SalePrice {get;set;}
 public int StockQuantity {get;set;}
 public int? Pages {get;set;}
 public int? PublishYear {get;set;}
 public decimal AverageRating {get;set;} = 0;
 public int ReviewCount {get;set;} = 0;
 public bool IsDeleted {get;set;} = false;
 public DateTime CreatedAt {get;set;} = DateTime.UtcNow;
 public int? PublisherId {get;set;}
 public Publisher? Publisher {get;set;}
 public ICollection<BookAuthor> BookAuthors {get;set;} = new List<BookAuthor>();
 public ICollection<BookCategory> BookCategories {get;set;} = new List<BookCategory>();
 public bool IsOutOfStock=>StockQuantity<=0 || IsDeleted || !IsForSale;
 public int DiscountPercent=>OriginalPrice>0?(int)Math.Round((1-SalePrice/OriginalPrice)*100):0;
}
public class BookAuthor {
 public int BookId {get;set;}
 public Book Book {get;set;} = null!;
 public int AuthorId {get;set;}
 public Author Author {get;set;} = null!;
}
public class BookCategory {
 public int BookId {get;set;}
 public Book Book {get;set;} = null!;
 public int CategoryId {get;set;}
 public Category Category {get;set;} = null!;
}
public class Category {
 public int Id {get;set;}
 public string Name {get;set;} = string.Empty;
 public int? ParentCategoryId {get;set;}
 public Category? ParentCategory {get;set;}
 public ICollection<Category> Children {get;set;} = new List<Category>();
 public ICollection<BookCategory> BookCategories {get;set;} = new List<BookCategory>();
}
public class Order {
 public DateTime? EstimatedDeliveryFromUtc {get;set;}
 public DateTime? EstimatedDeliveryToUtc {get;set;}
 public long Id {get;set;}
 public string Code {get;set;} = "";
 public string UserId {get;set;} = "";
 public string ReceiverName {get;set;} = "";
 public string ReceiverPhone {get;set;} = "";
 public string? ReceiverEmail {get;set;}
 public string AddressSnapshot {get;set;} = "";
 public string? Note {get;set;}
 public string OrderStatus {get;set;} = "Pending";
 public string PaymentMethod {get;set;} = "COD";
 public string PaymentStatus {get;set;} = "Unpaid";
 public decimal Subtotal {get;set;}
 public decimal ShippingFee {get;set;}
 public long UsedPoints {get;set;}
 public int PointValueVnd {get;set;} = 100;
 public int EarnVndPerPoint {get;set;} = 10000;
 public int MaxPointDiscountPercent {get;set;} = 50;
 public decimal PointDiscountAmount {get;set;}
 public string? DiscountCode {get;set;}
 public decimal CouponDiscountAmount {get;set;}
 public decimal TotalAmount {get;set;}
 public string Currency {get;set;} = "VND";
 public DateTime CreatedAt {get;set;} = DateTime.UtcNow;
 public DateTime UpdatedAt {get;set;} = DateTime.UtcNow;
 public int Version {get;set;}
 public List<OrderItem> Items {get;set;} = [];
}
public class OrderItem {
 public long Id {get;set;}
 public long OrderId {get;set;}
 public int BookId {get;set;}
 public string TitleSnapshot {get;set;} = "";
 public string SkuSnapshot {get;set;} = "";
 public decimal UnitPriceSnapshot {get;set;}
 public int Quantity {get;set;}
 public Order Order {get;set;} = null!;
}
public class OrderStatusHistory {
 public long Id {get;set;}
 public long OrderId {get;set;}
 public string ActorUserId {get;set;} = "";
 public string? FromStatus {get;set;}
 public string ToStatus {get;set;} = "";
 public string? Reason {get;set;}
 public DateTime CreatedAt {get;set;} = DateTime.UtcNow;
}
public class CancellationRequest {
 public long Id {get;set;}
 public long OrderId {get;set;}
 public string RequestedByUserId {get;set;} = "";
 public string RequestReason {get;set;} = "";
 public string Status {get;set;} = "Pending";
 public DateTime RequestedAt {get;set;} = DateTime.UtcNow;
 public string? HandledByUserId {get;set;}
 public DateTime? HandledAt {get;set;}
 public string? HandlingReason {get;set;}
 public int Version {get;set;}
}
public class PaymentTransaction {
 public long Id {get;set;}
 public long OrderId {get;set;}
 public string MerchantReference {get;set;} = "";
 public string Method {get;set;} = "";
 public decimal Amount {get;set;}
 public string Currency {get;set;} = "VND";
 public string Status {get;set;} = "Pending";
 public string? ProviderTransactionNo {get;set;}
 public string? ResponseCode {get;set;}
 public DateTime CreatedAt {get;set;} = DateTime.UtcNow;
 public DateTime? VerifiedAt {get;set;}
 public string? ConfirmedByUserId {get;set;}
 public int Version {get;set;}
}
public class RefundCase {
 public long Id {get;set;}
 public long OrderId {get;set;}
 public long PaymentTransactionId {get;set;}
 public long? CancellationRequestId {get;set;}
 public decimal Amount {get;set;}
 public string Reason {get;set;} = "";
 public string Status {get;set;} = "Pending";
 public DateTime CreatedAt {get;set;} = DateTime.UtcNow;
 public string? HandledByUserId {get;set;}
 public DateTime? HandledAt {get;set;}
 public string? ResolutionReference {get;set;}
 public string? ResolutionNote {get;set;}
}
public class BookReview {
 public long Id {get;set;}
 public string UserId {get;set;} = "";
 public int BookId {get;set;}
 public long VerifiedOrderItemId {get;set;}
 public int Rating {get;set;}
 public string Content {get;set;} = "";
 public bool IsHidden {get;set;}
 public bool IsDeleted {get;set;}
 public string? DeletedByUserId {get;set;}
 public DateTime? DeletedAt {get;set;}
 public DateTime CreatedAt {get;set;} = DateTime.UtcNow;
 public DateTime UpdatedAt {get;set;} = DateTime.UtcNow;
}
public class AdminAuditLog {
 public long Id {get;set;}
 public string ActorUserId {get;set;} = "";
 public string TargetUserId {get;set;} = "";
 public string Action {get;set;} = "";
 public string? OldValueJson {get;set;}
 public string? NewValueJson {get;set;}
 public string Reason {get;set;} = "";
 public DateTime CreatedAt {get;set;} = DateTime.UtcNow;
}
public class ModerationReport {
 public long Id {get;set;}
 public string ReporterUserId {get;set;} = "";
 public long? ReviewId {get;set;}
 public long? CommentId {get;set;}
 public string ReasonCode {get;set;} = "";
 public string? Description {get;set;}
 public string Status {get;set;} = "Pending";
 public string? AssignedToUserId {get;set;}
 public DateTime CreatedAt {get;set;} = DateTime.UtcNow;
 public DateTime? ResolvedAt {get;set;}
 public int Version {get;set;}
}
public class ModerationAction {
 public long Id {get;set;}
 public long ReportId {get;set;}
 public string ActorUserId {get;set;} = "";
 public string Action {get;set;} = "";
 public string? FromStatus {get;set;}
 public string ToStatus {get;set;} = "";
 public string Reason {get;set;} = "";
 public DateTime CreatedAt {get;set;} = DateTime.UtcNow;
}
public class InventoryAdjustment {
 public long Id {get;set;}
 public int BookId {get;set;}
 public string ActorUserId {get;set;} = "";
 public int BeforeQuantity {get;set;}
 public int Delta {get;set;}
 public int AfterQuantity {get;set;}
 public string Reason {get;set;} = "";
 public DateTime CreatedAt {get;set;} = DateTime.UtcNow;
}
public class Publisher {
 public int Id {get;set;}
 public string Name {get;set;} = string.Empty;
 public ICollection<Book> Books {get;set;} = new List<Book>();
}
public class ShippingAddress {
 public long Id {get;set;}
 public string UserId {get;set;} = "";
 public string ReceiverName {get;set;} = "";
 public string ReceiverPhone {get;set;} = "";
 public string Address {get;set;} = "";
 public bool IsDefault {get;set;}
}
public sealed record BookCoverViewModel(string? Url,string Title) { public string ImageId {get;}="cover-"+Guid.NewGuid().ToString("N"); }
public sealed record CommentViewModel(Comment Comment,int BookId,int LikeCount,bool Liked,string? ViewerId,string AuthorName,string? ReplyToName);
public sealed record PageData<T>(int Total,List<T> Items);
public sealed record RoleDto(string Id,string Name,string Version,bool IsSystem,string[] Permissions);
public sealed record UserDto(string Id,string Email,bool IsLocked);
public sealed record AddressInput(string ReceiverName,string ReceiverPhone,string Address,bool IsDefault);
public sealed class CartLine
{
 public int BookId{get;set;}public string Title{get;set;}="";public int Quantity{get;set;}public decimal UnitPrice{get;set;}public decimal? LastSeenUnitPrice{get;set;}public int Stock{get;set;}public int? LastSeenStockQuantity{get;set;}
 public bool PriceChanged{get;set;}public bool StockChanged{get;set;}public bool Available{get;set;}public bool ObservationMissing{get;set;}
 public Book Book{get;set;}=new();
}
public sealed class CartView{public long Id{get;set;}public List<CartLine> Items{get;set;}=[];public decimal Subtotal{get;set;}public bool NeedsAcknowledgement{get;set;}public string ReviewToken{get;set;}="";}
public sealed class CheckoutInput{public string ReceiverName{get;set;}="";public string ReceiverPhone{get;set;}="";public string? ReceiverEmail{get;set;}public string Address{get;set;}="";public string? Note{get;set;}public string Method{get;set;}="COD";public string Ticket{get;set;}="";public long UsedPoints{get;set;}public string? DiscountCode{get;set;}}
public sealed record QuoteView(string Ticket,decimal Subtotal,decimal ShippingFee,decimal PointDiscount,decimal CouponDiscount,decimal Total,DeliveryEstimate Eta);
public sealed record DeliveryEstimate(int MinDays,int MaxDays);
public class Comment{public long Id{get;set;}public long ReviewId{get;set;}public string UserId{get;set;}="";public long? ParentCommentId{get;set;}public string? ReplyToUserId{get;set;}public string Content{get;set;}="";public DateTime CreatedAt{get;set;}}
