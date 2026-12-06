using System.Globalization;

namespace BookUs.Helpers;

/// <summary>
/// Định dạng tiền / ngày giờ kiểu Việt Nam, KHÔNG phụ thuộc culture của máy chạy
/// (máy en-US vẫn hiện 1.234.567đ và giờ Việt Nam).
/// </summary>
public static class Formatting
{
    private static readonly NumberFormatInfo VnNumber = new()
    {
        NumberGroupSeparator = ".",
        NumberDecimalSeparator = ",",
        NumberGroupSizes = new[] { 3 }
    };

    /// <summary>1234567 → "1.234.567đ"</summary>
    public static string Vnd(this decimal value) =>
        Math.Round(value, 0, MidpointRounding.AwayFromZero).ToString("N0", VnNumber) + "đ";

    public static string Vnd(this long value) =>
        value.ToString("N0", VnNumber) + "đ";

    /// <summary>Số nguyên có dấu chấm ngăn cách hàng nghìn (không kèm "đ").</summary>
    public static string Num(this int value) => value.ToString("N0", VnNumber);

    /// <summary>Đổi giờ UTC (lưu trong DB) sang giờ Việt Nam (UTC+7, không có giờ mùa hè).</summary>
    public static DateTime ToVietnamTime(this DateTime utc) =>
        DateTime.SpecifyKind(utc, DateTimeKind.Utc).AddHours(7);

    /// <summary>"dd/MM/yyyy HH:mm" theo giờ Việt Nam.</summary>
    public static string ToVnString(this DateTime utc) =>
        utc.ToVietnamTime().ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture);

    public static string ToVnString(this DateTime? utc) =>
        utc.HasValue ? utc.Value.ToVnString() : "—";
}
