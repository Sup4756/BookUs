using System.ComponentModel.DataAnnotations;
using BookUs.Models;

namespace BookUs.Services;

/// <summary>
/// Thông tin khách nhập ở bước đặt hàng: người nhận + địa chỉ + phương thức thanh toán.
/// Các DataAnnotations phục vụ kiểm tra ngay trên form (client + ModelState);
/// <see cref="CheckoutValidator"/> kiểm tra lại ở server khi tạo đơn.
/// </summary>
public class CheckoutInput
{
    // ===== Người nhận =====
    [Display(Name = "Họ tên người nhận")]
    [Required(ErrorMessage = "Vui lòng nhập họ tên người nhận.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Họ tên từ 2 đến 100 ký tự.")]
    public string ReceiverName { get; set; } = string.Empty;

    [Display(Name = "Số điện thoại")]
    [Required(ErrorMessage = "Vui lòng nhập số điện thoại.")]
    [RegularExpression(@"^[0-9+\s.\-()]{9,16}$", ErrorMessage = "Số điện thoại không hợp lệ. Nhập 10 số, bắt đầu bằng 03, 05, 07, 08 hoặc 09.")]
    public string ReceiverPhone { get; set; } = string.Empty;

    [Display(Name = "Email")]
    [EmailAddress(ErrorMessage = "Email không hợp lệ.")]
    [StringLength(150, ErrorMessage = "Email tối đa 150 ký tự.")]
    public string? ReceiverEmail { get; set; }

    // ===== Địa chỉ giao hàng =====
    [Display(Name = "Tỉnh / Thành phố")]
    [Required(ErrorMessage = "Vui lòng nhập Tỉnh / Thành phố.")]
    [StringLength(100, ErrorMessage = "Tối đa 100 ký tự.")]
    public string Province { get; set; } = string.Empty;

    [Display(Name = "Quận / Huyện")]
    [Required(ErrorMessage = "Vui lòng nhập Quận / Huyện.")]
    [StringLength(100, ErrorMessage = "Tối đa 100 ký tự.")]
    public string District { get; set; } = string.Empty;

    [Display(Name = "Phường / Xã")]
    [Required(ErrorMessage = "Vui lòng nhập Phường / Xã.")]
    [StringLength(100, ErrorMessage = "Tối đa 100 ký tự.")]
    public string Ward { get; set; } = string.Empty;

    [Display(Name = "Số nhà, tên đường")]
    [Required(ErrorMessage = "Vui lòng nhập số nhà, tên đường.")]
    [StringLength(250, MinimumLength = 3, ErrorMessage = "Địa chỉ từ 3 đến 250 ký tự.")]
    public string AddressLine { get; set; } = string.Empty;

    [Display(Name = "Ghi chú cho người giao hàng")]
    [StringLength(500, ErrorMessage = "Ghi chú tối đa 500 ký tự.")]
    public string? Note { get; set; }

    // ===== Thanh toán =====
    public PaymentMethod PaymentMethod { get; set; } = PaymentMethod.COD;

    /// <summary>
    /// Tổng tiền (đồng, số nguyên) mà khách đã nhìn thấy trên trang đặt hàng.
    /// Server tính lại; nếu lệch (giá/voucher/phí ship đổi) thì từ chối để khách xem lại.
    /// </summary>
    public long ExpectedTotal { get; set; }
}
