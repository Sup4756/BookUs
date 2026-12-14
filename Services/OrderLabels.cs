namespace BookUs.Services;

public static class OrderLabels
{
    public static string Role(string value) => value switch
    {
        "Customer" => "Khách hàng",
        "Staff" or "OrderStaff" => "Nhân viên xử lý đơn",
        "Moderator" => "Kiểm duyệt viên",
        "Admin" => "Quản trị viên",
        _ => value
    };

    public static string Status(string value) => value == "Pending" ? "Chờ xác nhận" : Text(value);

    public static string Payment(string value) => value == "Pending" ? "Chờ xác nhận thanh toán" : Text(value);

    public static string Text(string value) => value switch
    {
        "Pending" => "Đang chờ",
        "Preparing" => "Đang chuẩn bị",
        "Shipping" => "Đang giao hàng",
        "Completed" => "Hoàn tất",
        "Cancelled" => "Đã hủy",
        "Unpaid" => "Chưa thanh toán",
        "Paid" or "Succeeded" => "Đã thanh toán",
        "Failed" => "Thất bại",
        "RefundRequired" => "Cần xử lý hoàn tiền",
        "Refunded" => "Đã ghi nhận hoàn tiền",
        "Resolved" => "Đã xử lý",
        "Accepted" => "Đã chấp thuận",
        "Rejected" => "Đã từ chối",
        "Escalated" => "Đã chuyển Admin",
        "ClosedNoViolation" => "Không vi phạm",
        "Earn" => "Tích điểm",
        "Redeem" => "Dùng điểm",
        "RestoreRedeem" => "Hoàn điểm",
        "Spam" => "Spam",
        "Abuse" => "Quấy rối",
        "Hate" => "Thù ghét",
        "Spoiler" => "Tiết lộ tình tiết",
        "Other" => "Khác",
        _ => value
    };
}
