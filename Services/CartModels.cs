namespace BookUs.Services;

/// <summary>Một dòng trong giỏ, đã gắn giá/tồn kho HIỆN TẠI của sách.</summary>
public class CartLineView
{
    public int BookId { get; init; }
    public string Title { get; init; } = string.Empty;
    public string? CoverImageUrl { get; init; }
    public string? Sku { get; init; }
    public decimal UnitPrice { get; init; }
    public decimal OriginalPrice { get; init; }
    public int Quantity { get; init; }
    public int Stock { get; init; }

    /// <summary>Sách đã bị xóa mềm (ngừng kinh doanh) sau khi khách thêm vào giỏ.</summary>
    public bool IsUnavailable { get; init; }

    public decimal LineTotal => UnitPrice * Quantity;
    public bool ExceedsStock => !IsUnavailable && Quantity > Stock;
    public bool HasIssue => IsUnavailable || ExceedsStock;

    public string? IssueText =>
        IsUnavailable ? "Sách đã ngừng kinh doanh – vui lòng xóa khỏi giỏ."
        : Stock <= 0 ? "Sách đã hết hàng – vui lòng xóa khỏi giỏ."
        : Quantity > Stock ? $"Chỉ còn {Stock} cuốn trong kho – vui lòng giảm số lượng."
        : null;
}

/// <summary>Toàn bộ giỏ hàng cùng tiền đã tính (dùng chung cho trang Giỏ hàng, Checkout và khi tạo đơn).</summary>
public class CartView
{
    public static CartView Empty => new();

    public int CartId { get; init; }
    public List<CartLineView> Lines { get; init; } = new();

    public decimal Subtotal { get; init; }
    public decimal Discount { get; init; }
    public decimal ShippingFee { get; init; }
    public decimal Total { get; init; }

    /// <summary>Mã khách đã nhập (kể cả khi hiện không còn hợp lệ).</summary>
    public string? VoucherCode { get; init; }
    public int? VoucherId { get; init; }

    /// <summary>true = mã đang hợp lệ và đã được trừ vào Discount.</summary>
    public bool VoucherApplied { get; init; }

    /// <summary>Lý do mã không còn dùng được (hết hạn, chưa đủ đơn tối thiểu...). Null nếu mã ổn/không có mã.</summary>
    public string? VoucherMessage { get; init; }

    public decimal FreeShipThreshold { get; init; }

    public bool IsEmpty => Lines.Count == 0;
    public int TotalQuantity => Lines.Where(l => !l.IsUnavailable).Sum(l => l.Quantity);
    public bool HasIssues => Lines.Any(l => l.HasIssue);
    public bool CanCheckout => !IsEmpty && !HasIssues;

    /// <summary>Còn thiếu bao nhiêu tiền để được miễn phí giao hàng (0 nếu đã miễn phí / không áp dụng).</summary>
    public decimal FreeShipRemaining =>
        ShippingFee > 0 && FreeShipThreshold > 0 ? Math.Max(0, FreeShipThreshold - Subtotal) : 0;

    public IEnumerable<string> Issues =>
        Lines.Where(l => l.HasIssue).Select(l => $"“{l.Title}”: {l.IssueText}");
}
