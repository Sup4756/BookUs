using System.ComponentModel.DataAnnotations;
namespace BookUs.Services;

public sealed class CheckoutInput
{
    [Required(ErrorMessage = "Vui lòng nhập tên người nhận."), MaxLength(100)] public string ReceiverName { get; set; } = "";
    [Required(ErrorMessage = "Vui lòng nhập số điện thoại."), RegularExpression(@"^[0-9]{9,11}$", ErrorMessage = "Số điện thoại phải gồm 9–11 chữ số.")] public string ReceiverPhone { get; set; } = "";
    [EmailAddress(ErrorMessage = "Email nhận thông tin chưa đúng định dạng."), MaxLength(256)] public string? ReceiverEmail { get; set; }
    [Required(ErrorMessage = "Vui lòng nhập địa chỉ giao hàng."), MaxLength(1000)] public string Address { get; set; } = "";
    [MaxLength(500)] public string? Note { get; set; }
    [Required] public string Method { get; set; } = "COD";
    [MaxLength(32)] public string? DiscountCode { get; set; }
    [Range(0, long.MaxValue, ErrorMessage = "Số điểm phải là số nguyên không âm.")] public long UsedPoints { get; set; }
    [Required] public string Ticket { get; set; } = "";
}
public sealed record CheckoutLine(int BookId, int Quantity, decimal Price);
public sealed record CheckoutTicket(string UserId, string Code, DateTime IssuedAt, CheckoutLine[] Lines);
public static class PaymentRules
{
    public static decimal Discount(decimal subtotal, long points, long balance)
    {
        if (points < 0 || points > balance || points > decimal.Floor(subtotal * .5m / 100m))
            throw new InvalidOperationException("Số điểm vượt số dư hoặc giới hạn giảm 50% tiền sách.");
        return points * 100m;
    }
    public static long Earn(decimal subtotal, decimal discount) => checked((long)decimal.Floor((subtotal - discount) / 10000m));
    public static bool CanPrepare(string method, string paymentStatus) => method == "COD" || paymentStatus == "Paid";
    public static bool CanComplete(string method, string paymentStatus, bool confirmsCod) =>
        method == "COD" ? confirmsCod && paymentStatus == "Unpaid" : method is "VNPAY" or "VNPAYDEMO" && paymentStatus == "Paid";
}

