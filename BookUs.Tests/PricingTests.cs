using BookUs.Models;
using BookUs.Options;
using BookUs.Services;
using Xunit;

namespace BookUs.Tests;

/// <summary>Công thức tiền: Tổng = Tạm tính − Giảm giá + Phí giao. Miễn ship khi Tạm tính ≥ ngưỡng (xét trước voucher).</summary>
public class PricingTests
{
    private static readonly ShopOptions Shop = new() { ShippingFee = 25000, FreeShipThreshold = 300000, EnableVoucher = true };
    private static readonly DateTime Now = new(2026, 11, 20, 3, 0, 0, DateTimeKind.Utc);

    private static Voucher Percent(decimal value, decimal? max = null, decimal min = 0) =>
        new() { Code = "P", Type = DiscountType.Percent, Value = value, MaxDiscount = max, MinOrderAmount = min };

    private static Voucher Fixed(decimal value, decimal min = 0) =>
        new() { Code = "F", Type = DiscountType.Fixed, Value = value, MinOrderAmount = min };

    [Fact]
    public void KhongVoucher_DuoiNguong_CoPhiGiaoHang()
    {
        var p = CartPricing.Calculate(100000, null, Shop, Now);
        Assert.Equal(100000, p.Subtotal);
        Assert.Equal(0, p.Discount);
        Assert.Equal(25000, p.ShippingFee);
        Assert.Equal(125000, p.Total);
    }

    [Fact]
    public void TamTinhDungBangNguong_MienPhiGiaoHang()
    {
        var p = CartPricing.Calculate(300000, null, Shop, Now);
        Assert.Equal(0, p.ShippingFee);
        Assert.Equal(300000, p.Total);
    }

    [Fact]
    public void GioTrong_TongBangKhong()
    {
        var p = CartPricing.Calculate(0, null, Shop, Now);
        Assert.Equal(0, p.ShippingFee);
        Assert.Equal(0, p.Total);
    }

    [Fact]
    public void VoucherPhanTram_BiChanBoiMaxDiscount()
    {
        // 10% của 400.000 = 40.000 nhưng trần 30.000
        var p = CartPricing.Calculate(400000, Percent(10, max: 30000), Shop, Now);
        Assert.Equal(30000, p.Discount);
        Assert.Equal(370000, p.Total); // đã ≥ ngưỡng nên miễn ship
    }

    [Fact]
    public void VoucherPhanTram_LamTronDenDong()
    {
        var p = CartPricing.Calculate(99999, Percent(10), Shop, Now); // 9999,9 → 10000
        Assert.Equal(10000, p.Discount);
    }

    [Fact]
    public void VoucherCoDinh_KhongVuotQuaTamTinh()
    {
        var p = CartPricing.Calculate(15000, Fixed(20000), Shop, Now);
        Assert.Equal(15000, p.Discount);
        Assert.Equal(25000, p.Total); // 15.000 − 15.000 + ship 25.000
    }

    [Fact]
    public void NguongMienShip_XetTrenTamTinhTruocVoucher()
    {
        // 320.000 − 30.000 = 290.000 (< ngưỡng) nhưng tạm tính 320.000 ≥ ngưỡng ⇒ vẫn miễn ship
        var p = CartPricing.Calculate(320000, Percent(10, max: 30000), Shop, Now);
        Assert.Equal(0, p.ShippingFee);
        Assert.Equal(290000, p.Total);
    }

    [Fact]
    public void VoucherChuaDuDonToiThieu_BaoLoiVaKhongGiam()
    {
        var p = CartPricing.Calculate(80000, Percent(10, min: 100000), Shop, Now);
        Assert.NotNull(p.VoucherError);
        Assert.Equal(0, p.Discount);
        Assert.Equal(105000, p.Total);
    }

    [Fact]
    public void VoucherHetHan_ChuaToiHan_HetLuot_NgungApDung()
    {
        var expired = Percent(10); expired.ExpiresAt = Now.AddDays(-1);
        var future  = Percent(10); future.StartsAt = Now.AddDays(1);
        var used    = Percent(10); used.UsageLimit = 5; used.UsedCount = 5;
        var off     = Percent(10); off.IsActive = false;

        foreach (var v in new[] { expired, future, used, off })
        {
            var p = CartPricing.Calculate(200000, v, Shop, Now);
            Assert.NotNull(p.VoucherError);
            Assert.Equal(0, p.Discount);
        }
    }

    [Fact]
    public void TinhNangVoucherTat_KhongApDungDuCoMa()
    {
        var shop = new ShopOptions { ShippingFee = 25000, FreeShipThreshold = 300000, EnableVoucher = false };
        var p = CartPricing.Calculate(200000, Percent(10), shop, Now);
        Assert.Equal(0, p.Discount);
        Assert.Null(p.VoucherError);
    }
}
