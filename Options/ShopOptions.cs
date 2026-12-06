namespace BookUs.Options;

/// <summary>Cấu hình cửa hàng, đọc từ appsettings.json mục "Shop".</summary>
public class ShopOptions
{
    public const string SectionName = "Shop";

    /// <summary>Phí giao hàng tiêu chuẩn (đ).</summary>
    public decimal ShippingFee { get; set; } = 25000;

    /// <summary>Tạm tính từ mức này trở lên được miễn phí giao hàng (đ).</summary>
    public decimal FreeShipThreshold { get; set; } = 300000;

    /// <summary>Bật/tắt tính năng voucher (yêu cầu có thể chưa chốt).</summary>
    public bool EnableVoucher { get; set; } = true;
}
