using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;
using BookUs.Models;

namespace BookUs.Services;

/// <summary>Kiểm tra + chuẩn hóa thông tin nhận hàng ở server (hàm thuần, dễ kiểm thử).</summary>
public static class CheckoutValidator
{
    // Di động VN: 10 số, đầu 03/05/07/08/09
    private static readonly Regex MobilePhone = new(@"^0(3|5|7|8|9)\d{8}$", RegexOptions.Compiled);
    private static readonly Regex MultiSpace = new(@"\s+", RegexOptions.Compiled);

    /// <summary>"+84 912 345 678", "0912.345.678", "84912345678" → "0912345678". Sai định dạng → null.</summary>
    public static string? NormalizePhone(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;

        var s = new string(raw.Where(c => !char.IsWhiteSpace(c) && c != '.' && c != '-' && c != '(' && c != ')').ToArray());
        if (s.StartsWith("+84")) s = "0" + s[3..];
        else if (s.StartsWith("84") && s.Length == 11) s = "0" + s[2..];

        return MobilePhone.IsMatch(s) ? s : null;
    }

    /// <summary>
    /// Chuẩn hóa <paramref name="input"/> tại chỗ (trim, gộp khoảng trắng, chuẩn số điện thoại)
    /// và trả về lỗi theo từng trường (key = tên thuộc tính). Rỗng = hợp lệ.
    /// </summary>
    public static Dictionary<string, string> Validate(CheckoutInput input)
    {
        var errors = new Dictionary<string, string>();

        input.ReceiverName = Collapse(input.ReceiverName);
        if (input.ReceiverName.Length < 2)
            errors[nameof(CheckoutInput.ReceiverName)] = "Vui lòng nhập họ tên người nhận (tối thiểu 2 ký tự).";
        else if (input.ReceiverName.Length > 100)
            errors[nameof(CheckoutInput.ReceiverName)] = "Họ tên tối đa 100 ký tự.";

        if (string.IsNullOrWhiteSpace(input.ReceiverPhone))
        {
            errors[nameof(CheckoutInput.ReceiverPhone)] = "Vui lòng nhập số điện thoại.";
        }
        else
        {
            var phone = NormalizePhone(input.ReceiverPhone);
            if (phone == null)
                errors[nameof(CheckoutInput.ReceiverPhone)] = "Số điện thoại không hợp lệ. Nhập 10 số, bắt đầu bằng 03, 05, 07, 08 hoặc 09.";
            else
                input.ReceiverPhone = phone;
        }

        input.ReceiverEmail = string.IsNullOrWhiteSpace(input.ReceiverEmail) ? null : input.ReceiverEmail.Trim();
        if (input.ReceiverEmail != null &&
            (input.ReceiverEmail.Length > 150 || !new EmailAddressAttribute().IsValid(input.ReceiverEmail)))
            errors[nameof(CheckoutInput.ReceiverEmail)] = "Email không hợp lệ.";

        input.Province = Collapse(input.Province);
        input.District = Collapse(input.District);
        input.Ward = Collapse(input.Ward);
        input.AddressLine = Collapse(input.AddressLine);

        Require(errors, nameof(CheckoutInput.Province), input.Province, 100, "Tỉnh / Thành phố");
        Require(errors, nameof(CheckoutInput.District), input.District, 100, "Quận / Huyện");
        Require(errors, nameof(CheckoutInput.Ward), input.Ward, 100, "Phường / Xã");
        Require(errors, nameof(CheckoutInput.AddressLine), input.AddressLine, 250, "Số nhà, tên đường");

        input.Note = string.IsNullOrWhiteSpace(input.Note) ? null : input.Note.Trim();
        if (input.Note != null && input.Note.Length > 500)
            errors[nameof(CheckoutInput.Note)] = "Ghi chú tối đa 500 ký tự.";

        if (input.PaymentMethod != PaymentMethod.COD)
            errors[nameof(CheckoutInput.PaymentMethod)] = "Hiện chỉ hỗ trợ thanh toán khi nhận hàng (COD).";

        return errors;
    }

    private static void Require(Dictionary<string, string> errors, string key, string value, int max, string label)
    {
        if (value.Length == 0) errors[key] = $"Vui lòng nhập {label}.";
        else if (value.Length > max) errors[key] = $"{label} tối đa {max} ký tự.";
    }

    private static string Collapse(string? s) => MultiSpace.Replace((s ?? string.Empty).Trim(), " ");
}
