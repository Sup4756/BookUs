using BookUs.Models;
using BookUs.Options;

namespace BookUs.Services;

/// <summary>Kết quả tính tiền của một giỏ hàng.</summary>
public record PriceBreakdown(decimal Subtotal, decimal Discount, decimal ShippingFee, decimal Total, string? VoucherError);

/// <summary>
/// Công thức tính tiền – hàm thuần (không đụng DB) nên dễ kiểm thử.
///   Tổng cộng = Tạm tính − Giảm giá (voucher) + Phí giao hàng
///   Phí giao hàng = 0 nếu Tạm tính ≥ FreeShipThreshold (hoặc giỏ trống), ngược lại = ShippingFee.
///   Ngưỡng miễn phí giao hàng xét trên Tạm tính TRƯỚC khi trừ voucher.
/// </summary>
public static class CartPricing
{
    public static PriceBreakdown Calculate(decimal subtotal, Voucher? voucher, ShopOptions shop, DateTime nowUtc)
    {
        decimal discount = 0;
        string? voucherError = null;

        if (voucher != null && shop.EnableVoucher)
        {
            voucherError = voucher.Validate(subtotal, nowUtc);
            if (voucherError == null)
                discount = voucher.CalculateDiscount(subtotal);
        }

        decimal shipping = subtotal <= 0 || subtotal >= shop.FreeShipThreshold
            ? 0
            : shop.ShippingFee;

        decimal total = Math.Max(0, subtotal - discount + shipping);
        return new PriceBreakdown(subtotal, discount, shipping, total, voucherError);
    }
}
