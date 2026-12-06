using BookUs.Models;
using BookUs.Options;
using BookUs.Services;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace BookUs.Tests;

/// <summary>Thêm / sửa / xóa sản phẩm trong giỏ, tính tổng tiền, voucher, và các ca lỗi (hết hàng, vượt tồn...).</summary>
public class CartServiceTests
{
    private const string A = TestDb.TokenA;
    private const string B = TestDb.TokenB;

    // ---------- Giỏ trống ----------

    [Fact]
    public async Task KhachChuaCoGio_GioTrong_KhongChoDatHang()
    {
        using var t = new TestDb();
        var (_, cart, _) = t.NewServices();

        var view = await cart.GetCartAsync(A);

        Assert.True(view.IsEmpty);
        Assert.False(view.CanCheckout);
        Assert.Equal(0, view.Total);
        Assert.Equal(0, await cart.GetItemCountAsync(A));
    }

    // ---------- Thêm ----------

    [Fact]
    public async Task ThemSach_TinhTamTinh_PhiShip_VaTong()
    {
        using var t = new TestDb();
        var (_, cart, _) = t.NewServices();

        var r = await cart.AddAsync(A, bookId: 1, quantity: 2); // 2 × 76.000
        Assert.True(r.Success, r.Message);

        var view = await cart.GetCartAsync(A);
        Assert.Single(view.Lines);
        Assert.Equal(2, view.Lines[0].Quantity);
        Assert.Equal(152000, view.Subtotal);
        Assert.Equal(25000, view.ShippingFee);
        Assert.Equal(177000, view.Total);
        Assert.Equal(2, view.TotalQuantity);
        Assert.Equal(2, await cart.GetItemCountAsync(A));
        Assert.True(view.CanCheckout);
    }

    [Fact]
    public async Task ThemCungSachNhieuLan_CongDonSoLuong()
    {
        using var t = new TestDb();
        var (_, cart, _) = t.NewServices();

        await cart.AddAsync(A, 1, 2);
        await cart.AddAsync(A, 1, 3);

        var view = await cart.GetCartAsync(A);
        Assert.Single(view.Lines);
        Assert.Equal(5, view.Lines[0].Quantity);
    }

    [Fact]
    public async Task DonHangDatNguongMienPhiShip()
    {
        using var t = new TestDb();
        var (_, cart, _) = t.NewServices();

        await cart.AddAsync(A, 6, 2); // 2 × 272.000 = 544.000 ≥ 300.000

        var view = await cart.GetCartAsync(A);
        Assert.Equal(544000, view.Subtotal);
        Assert.Equal(0, view.ShippingFee);
        Assert.Equal(544000, view.Total);
    }

    [Fact]
    public async Task SachHetHang_KhongThemDuoc()
    {
        using var t = new TestDb();
        var (_, cart, _) = t.NewServices();

        var r = await cart.AddAsync(A, 2, 1); // "Nhà giả kim" tồn 0

        Assert.False(r.Success);
        Assert.Contains("hết hàng", r.Message);
        Assert.True((await cart.GetCartAsync(A)).IsEmpty);
    }

    [Fact]
    public async Task SoLuongVuotTon_BiChan_KeCaCongDon()
    {
        using var t = new TestDb();
        var (_, cart, _) = t.NewServices();

        // "Mắt biếc" tồn 3
        var tooMany = await cart.AddAsync(A, 8, 4);
        Assert.False(tooMany.Success);

        Assert.True((await cart.AddAsync(A, 8, 3)).Success);

        var more = await cart.AddAsync(A, 8, 1); // đã có 3 = tồn
        Assert.False(more.Success);
        Assert.Equal(3, (await cart.GetCartAsync(A)).Lines[0].Quantity);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(100)]
    public async Task SoLuongKhongHopLe_BiChan(int qty)
    {
        using var t = new TestDb();
        var (_, cart, _) = t.NewServices();

        var r = await cart.AddAsync(A, 1, qty);

        Assert.False(r.Success);
        Assert.True((await cart.GetCartAsync(A)).IsEmpty);
    }

    [Fact]
    public async Task SachKhongTonTai_HoacDaXoaMem_KhongThemDuoc()
    {
        using var t = new TestDb();
        var (_, cart, _) = t.NewServices();

        Assert.False((await cart.AddAsync(A, 999, 1)).Success);
        Assert.False((await cart.AddAsync(A, 9, 1)).Success); // sách Id 9 đã xóa mềm
    }

    [Fact]
    public async Task HaiKhachCoHaiGioRiengBiet()
    {
        using var t = new TestDb();
        var (_, cart, _) = t.NewServices();

        await cart.AddAsync(A, 1, 1);
        await cart.AddAsync(B, 3, 2);

        Assert.Equal(1, await cart.GetItemCountAsync(A));
        Assert.Equal(2, await cart.GetItemCountAsync(B));
        Assert.Equal(1, (await cart.GetCartAsync(A)).Lines[0].BookId);
        Assert.Equal(3, (await cart.GetCartAsync(B)).Lines[0].BookId);
    }

    // ---------- Sửa ----------

    [Fact]
    public async Task SuaSoLuong_CapNhatTongTien()
    {
        using var t = new TestDb();
        var (_, cart, _) = t.NewServices();
        await cart.AddAsync(A, 1, 1);

        var r = await cart.UpdateQuantityAsync(A, 1, 4);

        Assert.True(r.Success, r.Message);
        var view = await cart.GetCartAsync(A);
        Assert.Equal(4, view.Lines[0].Quantity);
        Assert.Equal(304000, view.Subtotal);
        Assert.Equal(0, view.ShippingFee); // ≥ 300.000 miễn ship
        Assert.Equal(304000, view.Total);
    }

    [Fact]
    public async Task SuaSoLuong_VuotTonHoacNhoHon1_BiChan_VaGioKhongDoi()
    {
        using var t = new TestDb();
        var (_, cart, _) = t.NewServices();
        await cart.AddAsync(A, 1, 2); // tồn 42

        Assert.False((await cart.UpdateQuantityAsync(A, 1, 43)).Success);
        Assert.False((await cart.UpdateQuantityAsync(A, 1, 0)).Success);
        Assert.False((await cart.UpdateQuantityAsync(A, 1, -3)).Success);
        Assert.False((await cart.UpdateQuantityAsync(A, 3, 1)).Success); // dòng không có trong giỏ

        Assert.Equal(2, (await cart.GetCartAsync(A)).Lines[0].Quantity);
    }

    // ---------- Xóa ----------

    [Fact]
    public async Task XoaMotSanPham_RoiXoaLanNuaBaoLoi()
    {
        using var t = new TestDb();
        var (_, cart, _) = t.NewServices();
        await cart.AddAsync(A, 1, 1);
        await cart.AddAsync(A, 3, 1);

        Assert.True((await cart.RemoveAsync(A, 1)).Success);
        var view = await cart.GetCartAsync(A);
        Assert.Single(view.Lines);
        Assert.Equal(3, view.Lines[0].BookId);

        Assert.False((await cart.RemoveAsync(A, 1)).Success);
    }

    [Fact]
    public async Task XoaToanBoGio_GioTrongThiBaoLoi()
    {
        using var t = new TestDb();
        var (_, cart, _) = t.NewServices();
        await cart.AddAsync(A, 1, 1);
        await cart.AddAsync(A, 3, 1);

        Assert.True((await cart.ClearAsync(A)).Success);
        Assert.True((await cart.GetCartAsync(A)).IsEmpty);
        Assert.False((await cart.ClearAsync(A)).Success);
    }

    // ---------- Giá / tồn kho thay đổi sau khi đã thêm vào giỏ ----------

    [Fact]
    public async Task TonKhoGiamSauKhiThem_GioBaoVuotTon_VaChanDatHang()
    {
        using var t = new TestDb();
        var (_, cart, _) = t.NewServices();
        await cart.AddAsync(A, 8, 3);

        using (var db = t.NewContext())
            await db.Books.Where(b => b.Id == 8).ExecuteUpdateAsync(s => s.SetProperty(b => b.StockQuantity, 1));

        var view = await cart.GetCartAsync(A);
        Assert.True(view.Lines[0].ExceedsStock);
        Assert.True(view.HasIssues);
        Assert.False(view.CanCheckout);
        Assert.Contains("1", view.Lines[0].IssueText);
    }

    [Fact]
    public async Task SachBiXoaMemSauKhiThem_DongBaoNgungKinhDoanh_KhongTinhTien()
    {
        using var t = new TestDb();
        var (_, cart, _) = t.NewServices();
        await cart.AddAsync(A, 7, 1); // 48.000
        await cart.AddAsync(A, 3, 1); // 88.000

        using (var db = t.NewContext())
            await db.Books.IgnoreQueryFilters().Where(b => b.Id == 7)
                .ExecuteUpdateAsync(s => s.SetProperty(b => b.IsDeleted, true));

        var view = await cart.GetCartAsync(A);
        Assert.Equal(2, view.Lines.Count);
        Assert.True(view.Lines.Single(l => l.BookId == 7).IsUnavailable);
        Assert.Equal(88000, view.Subtotal);
        Assert.False(view.CanCheckout);
    }

    // ---------- Voucher ----------

    [Fact]
    public async Task ApVoucherHopLe_GiamGia_VaBoMa()
    {
        using var t = new TestDb();
        var (_, cart, _) = t.NewServices();
        await cart.AddAsync(A, 1, 2); // 152.000

        var r = await cart.ApplyVoucherAsync(A, "  welcome10 "); // chữ thường + khoảng trắng vẫn nhận
        Assert.True(r.Success, r.Message);

        var view = await cart.GetCartAsync(A);
        Assert.True(view.VoucherApplied);
        Assert.Equal("WELCOME10", view.VoucherCode);
        Assert.Equal(15200, view.Discount);
        Assert.Equal(161800, view.Total); // 152.000 − 15.200 + 25.000

        Assert.True((await cart.RemoveVoucherAsync(A)).Success);
        Assert.Equal(177000, (await cart.GetCartAsync(A)).Total);
        Assert.False((await cart.RemoveVoucherAsync(A)).Success);
    }

    [Theory]
    [InlineData("")]          // trống
    [InlineData("KHONGCO")]   // không tồn tại
    [InlineData("HETHAN")]    // hết hạn
    [InlineData("HETLUOT")]   // hết lượt
    [InlineData("GIAM20K")]   // đơn tối thiểu 150.000 nhưng giỏ chỉ 76.000
    public async Task VoucherKhongHopLe_BiTuChoi_GioKhongDoi(string code)
    {
        using var t = new TestDb();
        var (_, cart, _) = t.NewServices();
        await cart.AddAsync(A, 1, 1); // 76.000

        var r = await cart.ApplyVoucherAsync(A, code);

        Assert.False(r.Success);
        var view = await cart.GetCartAsync(A);
        Assert.False(view.VoucherApplied);
        Assert.Equal(0, view.Discount);
        Assert.Equal(101000, view.Total); // 76.000 + ship 25.000
    }

    [Fact]
    public async Task ApVoucherKhiGioTrong_BiTuChoi()
    {
        using var t = new TestDb();
        var (_, cart, _) = t.NewServices();

        Assert.False((await cart.ApplyVoucherAsync(A, "WELCOME10")).Success);
    }

    [Fact]
    public async Task GiamSoLuongLamVoucherHetDieuKien_GioBaoMaKhongConApDung()
    {
        using var t = new TestDb();
        var (_, cart, _) = t.NewServices();
        await cart.AddAsync(A, 1, 2);                                   // 152.000
        Assert.True((await cart.ApplyVoucherAsync(A, "GIAM20K")).Success); // tối thiểu 150.000

        await cart.UpdateQuantityAsync(A, 1, 1);                        // còn 76.000 < 150.000

        var view = await cart.GetCartAsync(A);
        Assert.False(view.VoucherApplied);
        Assert.Equal("GIAM20K", view.VoucherCode);
        Assert.False(string.IsNullOrEmpty(view.VoucherMessage));
        Assert.Equal(0, view.Discount);
        Assert.Equal(101000, view.Total);
    }

    [Fact]
    public async Task TinhNangVoucherTat_KhongApMa()
    {
        using var t = new TestDb(new ShopOptions { ShippingFee = 25000, FreeShipThreshold = 300000, EnableVoucher = false });
        var (_, cart, _) = t.NewServices();
        await cart.AddAsync(A, 1, 2);

        Assert.False((await cart.ApplyVoucherAsync(A, "WELCOME10")).Success);
        Assert.Equal(177000, (await cart.GetCartAsync(A)).Total);
    }
}
