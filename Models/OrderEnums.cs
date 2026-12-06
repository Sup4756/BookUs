namespace BookUs.Models;

/// <summary>Trạng thái đơn hàng. Luồng hợp lệ: Pending → Confirmed → Shipping → Delivered; Pending/Confirmed → Cancelled.</summary>
public enum OrderStatus
{
    Pending   = 0,  // Chờ xác nhận
    Confirmed = 1,  // Đã xác nhận
    Shipping  = 2,  // Đang giao
    Delivered = 3,  // Đã giao
    Cancelled = 4   // Đã hủy
}

/// <summary>Phương thức thanh toán. Hiện chỉ hỗ trợ COD (thanh toán khi nhận hàng).</summary>
public enum PaymentMethod
{
    COD = 0
}

/// <summary>Trạng thái thanh toán. COD: Unpaid đến khi giao thành công (thu tiền) thì thành Paid.</summary>
public enum PaymentStatus
{
    Unpaid = 0,
    Paid   = 1
}

public enum DiscountType
{
    Percent = 0, // Giảm theo %
    Fixed   = 1  // Giảm số tiền cố định
}

/// <summary>Quy tắc trạng thái đơn hàng – tập trung một chỗ để UI, service và test dùng chung.</summary>
public static class OrderStatusRules
{
    /// <summary>Khách chỉ được tự hủy khi đơn còn "Chờ xác nhận".</summary>
    public static bool CanCustomerCancel(OrderStatus s) => s == OrderStatus.Pending;

    /// <summary>Quản trị được hủy khi đơn chưa giao cho đơn vị vận chuyển.</summary>
    public static bool CanAdminCancel(OrderStatus s) => s == OrderStatus.Pending || s == OrderStatus.Confirmed;

    public static bool CanTransition(OrderStatus from, OrderStatus to) => (from, to) switch
    {
        (OrderStatus.Pending,   OrderStatus.Confirmed) => true,
        (OrderStatus.Confirmed, OrderStatus.Shipping)  => true,
        (OrderStatus.Shipping,  OrderStatus.Delivered) => true,
        (OrderStatus.Pending,   OrderStatus.Cancelled) => true,
        (OrderStatus.Confirmed, OrderStatus.Cancelled) => true,
        _ => false
    };

    public static string ToDisplay(this OrderStatus s) => s switch
    {
        OrderStatus.Pending   => "Chờ xác nhận",
        OrderStatus.Confirmed => "Đã xác nhận",
        OrderStatus.Shipping  => "Đang giao",
        OrderStatus.Delivered => "Đã giao",
        OrderStatus.Cancelled => "Đã hủy",
        _ => s.ToString()
    };

    /// <summary>Lớp CSS badge (xem site.css) tương ứng trạng thái.</summary>
    public static string BadgeClass(this OrderStatus s) => s switch
    {
        OrderStatus.Pending   => "badge-warning",
        OrderStatus.Confirmed => "badge-gray",
        OrderStatus.Shipping  => "badge-gray",
        OrderStatus.Delivered => "badge-success",
        OrderStatus.Cancelled => "badge-error",
        _ => "badge-gray"
    };

    public static string ToDisplay(this PaymentMethod m) => m switch
    {
        PaymentMethod.COD => "Thanh toán khi nhận hàng (COD)",
        _ => m.ToString()
    };

    public static string ToDisplay(this PaymentStatus s) => s switch
    {
        PaymentStatus.Unpaid => "Chưa thanh toán",
        PaymentStatus.Paid   => "Đã thanh toán",
        _ => s.ToString()
    };
}
