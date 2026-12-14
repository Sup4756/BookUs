namespace BookUs.Services;

public static class OrderLabels
{
    public static string Status(string value) => value switch
    {
        "Pending" => "Chờ xác nhận", "Preparing" => "Đang chuẩn bị", "Shipping" => "Đang giao hàng",
        "Completed" => "Hoàn tất", "Cancelled" => "Đã hủy", _ => value
    };

    public static string Payment(string value) => value switch
    {
        "Unpaid" => "Chưa thanh toán", "Pending" => "Chờ xác nhận thanh toán", "Paid" => "Đã thanh toán",
        "Failed" => "Thanh toán thất bại", "RefundPending" => "Chờ xử lý hoàn tiền", "Refunded" => "Đã ghi nhận hoàn tiền",
        _ => value
    };
}
