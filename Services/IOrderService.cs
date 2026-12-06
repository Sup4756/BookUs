using BookUs.Models;

namespace BookUs.Services;

public class PlaceOrderResult
{
    public bool Success { get; init; }
    public Order? Order { get; init; }

    /// <summary>Thông báo chung (không gắn với một ô nhập cụ thể).</summary>
    public string? Message { get; init; }

    /// <summary>Lỗi theo từng ô nhập: key = tên thuộc tính của <see cref="CheckoutInput"/>.</summary>
    public Dictionary<string, string> FieldErrors { get; init; } = new();

    public static PlaceOrderResult Ok(Order order) => new() { Success = true, Order = order };
    public static PlaceOrderResult Fail(string message) => new() { Message = message };
    public static PlaceOrderResult Invalid(Dictionary<string, string> errors) =>
        new() { Message = "Vui lòng kiểm tra lại thông tin nhận hàng.", FieldErrors = errors };
}

public class OrderPage
{
    public List<Order> Items { get; init; } = new();
    public int TotalCount { get; init; }
    public int Page { get; init; }
    public int PageSize { get; init; }
    public int TotalPages => Math.Max(1, (int)Math.Ceiling(TotalCount / (double)Math.Max(1, PageSize)));
}

/// <summary>Nghiệp vụ đặt hàng COD, lịch sử đơn, hủy đơn theo trạng thái, và xử lý trạng thái phía quản trị.</summary>
public interface IOrderService
{
    // ===== Phía khách hàng =====

    /// <summary>
    /// Tạo đơn COD từ giỏ hiện tại. Thứ tự kiểm tra:
    /// giỏ trống → sản phẩm hết hàng/ngừng bán/vượt tồn → thông tin nhận hàng → tổng tiền lệch → trừ tồn kho (nguyên tử).
    /// Thành công: đơn ở trạng thái Chờ xác nhận / Chưa thanh toán, tồn kho đã trừ, voucher đã tính lượt, giỏ đã xóa.
    /// </summary>
    Task<PlaceOrderResult> PlaceOrderAsync(string customerToken, CheckoutInput input);

    /// <summary>Lịch sử đơn của khách (mới nhất trước), có lọc theo trạng thái và phân trang.</summary>
    Task<OrderPage> GetOrdersAsync(string customerToken, OrderStatus? status, int page, int pageSize);

    /// <summary>Chi tiết một đơn theo mã – chỉ trả về nếu đơn thuộc khách này.</summary>
    Task<Order?> GetOrderAsync(string customerToken, string code);

    /// <summary>Thông tin nhận hàng của đơn gần nhất, để điền sẵn form.</summary>
    Task<CheckoutInput?> GetLastReceiverAsync(string customerToken);

    /// <summary>Khách tự hủy đơn: chỉ khi đơn còn "Chờ xác nhận". Hoàn lại tồn kho và lượt dùng voucher.</summary>
    Task<ServiceResult> CancelByCustomerAsync(string customerToken, string code, string? reason);

    // ===== Phía quản trị =====
    Task<OrderPage> GetAdminOrdersAsync(OrderStatus? status, string? search, int page, int pageSize);
    Task<Order?> GetOrderByIdAsync(int id);
    Task<Dictionary<OrderStatus, int>> GetStatusCountsAsync();

    /// <summary>Chuyển trạng thái theo <see cref="OrderStatusRules"/>. Hủy: Chờ xác nhận / Đã xác nhận. Đã giao = đã thu tiền COD.</summary>
    Task<ServiceResult> AdminChangeStatusAsync(int orderId, OrderStatus newStatus, string? reason);
}
