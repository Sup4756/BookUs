using BookUs.Models;
using BookUs.Services;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace BookUs.Tests;

/// <summary>Đặt đơn COD (tổng tiền, thông tin nhận hàng, trạng thái COD), lịch sử đơn, hủy đơn theo trạng thái, xử lý phía quản trị.</summary>
public class OrderServiceTests
{
    private const string A = TestDb.TokenA;
    private const string B = TestDb.TokenB;

    // ---------- helper ----------

    private static async Task<long> TotalOf(TestDb t, string token)
    {
        var (_, cart, _) = t.NewServices();
        return (long)(await cart.GetCartAsync(token)).Total;
    }

    private static async Task Add(TestDb t, string token, int bookId, int qty)
    {
        var (_, cart, _) = t.NewServices();
        var r = await cart.AddAsync(token, bookId, qty);
        Assert.True(r.Success, r.Message);
    }

    private static async Task<int> StockOf(TestDb t, int bookId)
    {
        using var db = t.NewContext();
        return await db.Books.IgnoreQueryFilters().Where(b => b.Id == bookId).Select(b => b.StockQuantity).SingleAsync();
    }

    private static async Task<int> OrderCount(TestDb t)
    {
        using var db = t.NewContext();
        return await db.Orders.CountAsync();
    }

    /// <summary>Đặt thành công 1 đơn gồm 1 cuốn "Đắc nhân tâm" (88.000 + ship 25.000 = 113.000đ).</summary>
    private static async Task<Order> PlaceSimpleOrder(TestDb t, string token, int bookId = 3, int qty = 1)
    {
        await Add(t, token, bookId, qty);
        var (_, _, orders) = t.NewServices();
        var res = await orders.PlaceOrderAsync(token, TestDb.ValidInput(await TotalOf(t, token)));
        Assert.True(res.Success, res.Message);
        return res.Order!;
    }

    // ---------- Đặt đơn: các ca lỗi ----------

    [Fact]
    public async Task GioTrong_KhongDatDuocDon()
    {
        using var t = new TestDb();
        var (_, _, orders) = t.NewServices();

        var res = await orders.PlaceOrderAsync(A, TestDb.ValidInput(0));

        Assert.False(res.Success);
        Assert.Contains("trống", res.Message);
        Assert.Equal(0, await OrderCount(t));
    }

    [Fact]
    public async Task SoLuongVuotTonLucDat_BiChan_KhongTruKho_GiuNguyenGio()
    {
        using var t = new TestDb();
        await Add(t, A, 8, 3); // "Mắt biếc" tồn 3
        using (var db = t.NewContext())
            await db.Books.Where(b => b.Id == 8).ExecuteUpdateAsync(s => s.SetProperty(b => b.StockQuantity, 1));

        var (_, cart, orders) = t.NewServices();
        var res = await orders.PlaceOrderAsync(A, TestDb.ValidInput(await TotalOf(t, A)));

        Assert.False(res.Success);
        Assert.Contains("Mắt biếc", res.Message);
        Assert.Equal(1, await StockOf(t, 8));
        Assert.Equal(0, await OrderCount(t));
        Assert.Equal(3, (await cart.GetCartAsync(A)).Lines[0].Quantity);
    }

    [Fact]
    public async Task ThieuThongTinNhanHang_BaoLoiTungO_KhongTaoDon_KhongTruKho()
    {
        using var t = new TestDb();
        await Add(t, A, 3, 1);
        long total = await TotalOf(t, A);

        var (_, cart, orders) = t.NewServices();
        var input = new CheckoutInput { ExpectedTotal = total }; // bỏ trống người nhận + địa chỉ
        var res = await orders.PlaceOrderAsync(A, input);

        Assert.False(res.Success);
        Assert.Contains(nameof(CheckoutInput.ReceiverName), res.FieldErrors.Keys);
        Assert.Contains(nameof(CheckoutInput.ReceiverPhone), res.FieldErrors.Keys);
        Assert.Contains(nameof(CheckoutInput.AddressLine), res.FieldErrors.Keys);
        Assert.Equal(120, await StockOf(t, 3));
        Assert.Equal(0, await OrderCount(t));
        Assert.False((await cart.GetCartAsync(A)).IsEmpty);
    }

    [Fact]
    public async Task SoDienThoaiSai_BiChan()
    {
        using var t = new TestDb();
        await Add(t, A, 3, 1);
        var input = TestDb.ValidInput(await TotalOf(t, A));
        input.ReceiverPhone = "12345";

        var (_, _, orders) = t.NewServices();
        var res = await orders.PlaceOrderAsync(A, input);

        Assert.False(res.Success);
        Assert.Contains(nameof(CheckoutInput.ReceiverPhone), res.FieldErrors.Keys);
    }

    [Fact]
    public async Task TongTienKhachThayLechVoiServer_BiTuChoi()
    {
        using var t = new TestDb();
        await Add(t, A, 3, 1); // thật: 113.000

        var (_, _, orders) = t.NewServices();
        var res = await orders.PlaceOrderAsync(A, TestDb.ValidInput(expectedTotal: 88000)); // khách thấy tổng cũ

        Assert.False(res.Success);
        Assert.Contains("Tổng tiền đã thay đổi", res.Message);
        Assert.Equal(0, await OrderCount(t));
        Assert.Equal(120, await StockOf(t, 3));
    }

    [Fact]
    public async Task PhuongThucKhacCOD_BiChan()
    {
        using var t = new TestDb();
        await Add(t, A, 3, 1);
        var input = TestDb.ValidInput(await TotalOf(t, A));
        input.PaymentMethod = (PaymentMethod)7;

        var (_, _, orders) = t.NewServices();
        var res = await orders.PlaceOrderAsync(A, input);

        Assert.False(res.Success);
        Assert.Contains(nameof(CheckoutInput.PaymentMethod), res.FieldErrors.Keys);
    }

    // ---------- Đặt đơn: thành công ----------

    [Fact]
    public async Task DatCOD_ThanhCong_TrangThaiTongTienTonKhoVaGio()
    {
        using var t = new TestDb();
        await Add(t, A, 1, 2); // 152.000
        await Add(t, A, 3, 1); //  88.000  → tạm tính 240.000, ship 25.000, tổng 265.000

        var (_, cart, orders) = t.NewServices();
        var res = await orders.PlaceOrderAsync(A, TestDb.ValidInput(265000));

        Assert.True(res.Success, res.Message);
        var o = res.Order!;
        Assert.StartsWith("BU", o.Code);
        Assert.Equal(OrderStatus.Pending, o.Status);
        Assert.Equal(PaymentMethod.COD, o.PaymentMethod);
        Assert.Equal(PaymentStatus.Unpaid, o.PaymentStatus);
        Assert.Null(o.PaidAt);
        Assert.Equal(240000, o.Subtotal);
        Assert.Equal(25000, o.ShippingFee);
        Assert.Equal(0, o.DiscountAmount);
        Assert.Equal(265000, o.Total);
        Assert.Equal(2, o.Items.Count);
        Assert.Equal(3, o.TotalQuantity);
        Assert.Equal("Nguyễn Văn An", o.ReceiverName);
        Assert.Equal("0912345678", o.ReceiverPhone);
        Assert.Equal("12 Nguyễn Huệ, Phường Bến Nghé, Quận 1, TP. Hồ Chí Minh", o.FullAddress);

        Assert.Equal(40, await StockOf(t, 1));   // 42 − 2
        Assert.Equal(119, await StockOf(t, 3));  // 120 − 1
        Assert.True((await cart.GetCartAsync(A)).IsEmpty);
        Assert.Equal(0, await cart.GetItemCountAsync(A));
    }

    [Fact]
    public async Task BamDatHaiLan_ChiTaoMotDon()
    {
        using var t = new TestDb();
        await Add(t, A, 3, 1);
        long total = await TotalOf(t, A);

        var (_, _, o1) = t.NewServices();
        Assert.True((await o1.PlaceOrderAsync(A, TestDb.ValidInput(total))).Success);

        var (_, _, o2) = t.NewServices();
        var second = await o2.PlaceOrderAsync(A, TestDb.ValidInput(total));

        Assert.False(second.Success);
        Assert.Equal(1, await OrderCount(t));
        Assert.Equal(119, await StockOf(t, 3)); // chỉ trừ một lần
    }

    [Fact]
    public async Task DonLuuAnhChupGia_KhongDoiKhiSachDoiGia()
    {
        using var t = new TestDb();
        var order = await PlaceSimpleOrder(t, A); // 88.000

        using (var db = t.NewContext())
        {
            var book = await db.Books.SingleAsync(b => b.Id == 3);
            book.SalePrice = 1000;
            book.Title = "Tên mới";
            await db.SaveChangesAsync();
        }

        var (_, _, orders) = t.NewServices();
        var detail = await orders.GetOrderAsync(A, order.Code);
        Assert.NotNull(detail);
        Assert.Equal(88000, detail!.Items.Single().UnitPrice);
        Assert.Equal("Đắc nhân tâm", detail.Items.Single().Title);
        Assert.Equal(113000, detail.Total);
    }

    // ---------- Voucher đi cùng đơn ----------

    [Fact]
    public async Task DonCoVoucher_TinhLuotDung_VaHuyDonThiHoanLuot()
    {
        using var t = new TestDb();
        await Add(t, A, 1, 2); // 152.000
        await Add(t, A, 3, 1); //  88.000 → 240.000
        var (_, cart, orders) = t.NewServices();
        Assert.True((await cart.ApplyVoucherAsync(A, "WELCOME10")).Success); // −24.000

        long total = await TotalOf(t, A);
        Assert.Equal(241000, total); // 240.000 − 24.000 + 25.000

        var res = await orders.PlaceOrderAsync(A, TestDb.ValidInput(total));
        Assert.True(res.Success, res.Message);
        Assert.Equal("WELCOME10", res.Order!.VoucherCode);
        Assert.Equal(24000, res.Order.DiscountAmount);
        Assert.Equal(241000, res.Order.Total);
        Assert.Equal(1, await UsedCount(t, "WELCOME10"));

        var cancel = await orders.CancelByCustomerAsync(A, res.Order.Code, "Đổi ý");
        Assert.True(cancel.Success, cancel.Message);
        Assert.Equal(0, await UsedCount(t, "WELCOME10"));
        Assert.Equal(42, await StockOf(t, 1));
        Assert.Equal(120, await StockOf(t, 3));
    }

    private static async Task<int> UsedCount(TestDb t, string code)
    {
        using var db = t.NewContext();
        return await db.Vouchers.Where(v => v.Code == code).Select(v => v.UsedCount).SingleAsync();
    }

    // ---------- Lịch sử đơn ----------

    [Fact]
    public async Task LichSuDon_MoiNhatTruoc_PhanTrang_LocTrangThai_VaChiThayDonCuaMinh()
    {
        using var t = new TestDb();
        var o1 = await PlaceSimpleOrder(t, A);
        var o2 = await PlaceSimpleOrder(t, A);
        var o3 = await PlaceSimpleOrder(t, A);
        await PlaceSimpleOrder(t, B);

        var (_, _, orders) = t.NewServices();

        var page1 = await orders.GetOrdersAsync(A, null, 1, 2);
        Assert.Equal(3, page1.TotalCount);
        Assert.Equal(2, page1.TotalPages);
        Assert.Equal(new[] { o3.Code, o2.Code }, page1.Items.Select(o => o.Code).ToArray()); // mới nhất trước

        var page2 = await orders.GetOrdersAsync(A, null, 2, 2);
        Assert.Equal(new[] { o1.Code }, page2.Items.Select(o => o.Code).ToArray());

        Assert.Equal(1, (await orders.GetOrdersAsync(B, null, 1, 10)).TotalCount);
        Assert.Equal(0, (await orders.GetOrdersAsync(A, OrderStatus.Cancelled, 1, 10)).TotalCount);
        Assert.Equal(3, (await orders.GetOrdersAsync(A, OrderStatus.Pending, 1, 10)).TotalCount);

        // Khách B không xem được đơn của khách A
        Assert.Null(await orders.GetOrderAsync(B, o1.Code));
        Assert.NotNull(await orders.GetOrderAsync(A, o1.Code.ToLowerInvariant())); // mã không phân biệt hoa/thường
    }

    [Fact]
    public async Task KhachChuaCoDon_LichSuRong_VaKhongCoThongTinNhanHangCu()
    {
        using var t = new TestDb();
        var (_, _, orders) = t.NewServices();

        var page = await orders.GetOrdersAsync(A, null, 1, 5);
        Assert.Equal(0, page.TotalCount);
        Assert.Null(await orders.GetLastReceiverAsync(A));
    }

    [Fact]
    public async Task DatLanSau_DuocDienSanThongTinNhanHangLanTruoc()
    {
        using var t = new TestDb();
        await PlaceSimpleOrder(t, A);

        var (_, _, orders) = t.NewServices();
        var last = await orders.GetLastReceiverAsync(A);

        Assert.NotNull(last);
        Assert.Equal("Nguyễn Văn An", last!.ReceiverName);
        Assert.Equal("0912345678", last.ReceiverPhone);
        Assert.Equal("Quận 1", last.District);
    }

    // ---------- Hủy đơn theo trạng thái ----------

    [Fact]
    public async Task KhachHuyDonChoXacNhan_ThanhCong_HoanKho()
    {
        using var t = new TestDb();
        var order = await PlaceSimpleOrder(t, A, bookId: 3, qty: 2);
        Assert.Equal(118, await StockOf(t, 3));

        var (_, _, orders) = t.NewServices();
        var r = await orders.CancelByCustomerAsync(A, order.Code, "Đặt nhầm sản phẩm");

        Assert.True(r.Success, r.Message);
        var after = await orders.GetOrderAsync(A, order.Code);
        Assert.Equal(OrderStatus.Cancelled, after!.Status);
        Assert.Equal("Customer", after.CancelledBy);
        Assert.Equal("Đặt nhầm sản phẩm", after.CancelReason);
        Assert.NotNull(after.CancelledAt);
        Assert.Equal(120, await StockOf(t, 3));
    }

    [Fact]
    public async Task HuyDonHaiLan_LanHaiBaoDaHuy_KhongHoanKhoLanNua()
    {
        using var t = new TestDb();
        var order = await PlaceSimpleOrder(t, A);

        var (_, _, orders) = t.NewServices();
        Assert.True((await orders.CancelByCustomerAsync(A, order.Code, null)).Success);
        var again = await orders.CancelByCustomerAsync(A, order.Code, null);

        Assert.False(again.Success);
        Assert.Contains("đã được hủy", again.Message);
        Assert.Equal(120, await StockOf(t, 3)); // không bị cộng dư thành 121
    }

    [Fact]
    public async Task KhachKhongHuyDuocDonDaXacNhan_DangGiao_DaGiao()
    {
        using var t = new TestDb();
        var order = await PlaceSimpleOrder(t, A);
        var (_, _, orders) = t.NewServices();

        Assert.True((await orders.AdminChangeStatusAsync(order.Id, OrderStatus.Confirmed, null)).Success);
        var r1 = await orders.CancelByCustomerAsync(A, order.Code, null);
        Assert.False(r1.Success);
        Assert.Contains("Đã xác nhận", r1.Message);

        Assert.True((await orders.AdminChangeStatusAsync(order.Id, OrderStatus.Shipping, null)).Success);
        Assert.False((await orders.CancelByCustomerAsync(A, order.Code, null)).Success);

        Assert.True((await orders.AdminChangeStatusAsync(order.Id, OrderStatus.Delivered, null)).Success);
        Assert.False((await orders.CancelByCustomerAsync(A, order.Code, null)).Success);

        var final = await orders.GetOrderAsync(A, order.Code);
        Assert.Equal(OrderStatus.Delivered, final!.Status);
        Assert.Equal(119, await StockOf(t, 3)); // đơn không bị hủy nên kho vẫn đã trừ
    }

    [Fact]
    public async Task KhachKhacKhongHuyDuocDonCuaNguoiKhac()
    {
        using var t = new TestDb();
        var order = await PlaceSimpleOrder(t, A);

        var (_, _, orders) = t.NewServices();
        var r = await orders.CancelByCustomerAsync(B, order.Code, null);

        Assert.False(r.Success);
        Assert.Equal(OrderStatus.Pending, (await orders.GetOrderAsync(A, order.Code))!.Status);
    }

    // ---------- Phía quản trị: luồng trạng thái COD ----------

    [Fact]
    public async Task QuanTri_LuongXacNhan_Giao_ThuTienCOD()
    {
        using var t = new TestDb();
        var order = await PlaceSimpleOrder(t, A);
        var (_, _, orders) = t.NewServices();

        // Không được nhảy cóc
        Assert.False((await orders.AdminChangeStatusAsync(order.Id, OrderStatus.Shipping, null)).Success);
        Assert.False((await orders.AdminChangeStatusAsync(order.Id, OrderStatus.Delivered, null)).Success);

        Assert.True((await orders.AdminChangeStatusAsync(order.Id, OrderStatus.Confirmed, null)).Success);
        Assert.True((await orders.AdminChangeStatusAsync(order.Id, OrderStatus.Shipping, null)).Success);

        var shipping = await orders.GetOrderByIdAsync(order.Id);
        Assert.Equal(PaymentStatus.Unpaid, shipping!.PaymentStatus); // COD: chưa thu tiền khi đang giao

        // Đã giao vận chuyển → không hủy được nữa
        Assert.False((await orders.AdminChangeStatusAsync(order.Id, OrderStatus.Cancelled, "x")).Success);

        Assert.True((await orders.AdminChangeStatusAsync(order.Id, OrderStatus.Delivered, null)).Success);
        var done = await orders.GetOrderByIdAsync(order.Id);
        Assert.Equal(OrderStatus.Delivered, done!.Status);
        Assert.Equal(PaymentStatus.Paid, done.PaymentStatus);
        Assert.NotNull(done.PaidAt);
        Assert.NotNull(done.DeliveredAt);
        Assert.NotNull(done.ConfirmedAt);
        Assert.NotNull(done.ShippedAt);
    }

    [Fact]
    public async Task QuanTriHuyDonDaXacNhan_HoanKho_NhungKhongHuyDonDaGiao()
    {
        using var t = new TestDb();
        var order = await PlaceSimpleOrder(t, A, 3, 5);
        var (_, _, orders) = t.NewServices();
        await orders.AdminChangeStatusAsync(order.Id, OrderStatus.Confirmed, null);

        var cancel = await orders.AdminChangeStatusAsync(order.Id, OrderStatus.Cancelled, "Hết hàng thực tế");
        Assert.True(cancel.Success, cancel.Message);

        var after = await orders.GetOrderByIdAsync(order.Id);
        Assert.Equal(OrderStatus.Cancelled, after!.Status);
        Assert.Equal("Admin", after.CancelledBy);
        Assert.Equal(120, await StockOf(t, 3));

        // Đã hủy rồi thì không đổi trạng thái nữa
        Assert.False((await orders.AdminChangeStatusAsync(order.Id, OrderStatus.Confirmed, null)).Success);
        Assert.False((await orders.AdminChangeStatusAsync(order.Id, OrderStatus.Cancelled, null)).Success);
    }

    [Fact]
    public async Task QuanTri_TimKiemVaDemTheoTrangThai()
    {
        using var t = new TestDb();
        var o1 = await PlaceSimpleOrder(t, A);
        await PlaceSimpleOrder(t, B);
        var (_, _, orders) = t.NewServices();
        await orders.AdminChangeStatusAsync(o1.Id, OrderStatus.Confirmed, null);

        var counts = await orders.GetStatusCountsAsync();
        Assert.Equal(1, counts[OrderStatus.Pending]);
        Assert.Equal(1, counts[OrderStatus.Confirmed]);

        Assert.Equal(2, (await orders.GetAdminOrdersAsync(null, "0912345678", 1, 10)).TotalCount);
        Assert.Equal(1, (await orders.GetAdminOrdersAsync(null, o1.Code, 1, 10)).TotalCount);
        Assert.Equal(1, (await orders.GetAdminOrdersAsync(OrderStatus.Confirmed, null, 1, 10)).TotalCount);
        Assert.Equal(0, (await orders.GetAdminOrdersAsync(null, "khong-co-don-nay", 1, 10)).TotalCount);
    }

    // ---------- Chống bán lố khi nhiều người cùng mua ----------

    [Fact]
    public async Task HaiKhachCungMuaCuonCuoiCung_ChiMotNguoiDatDuoc()
    {
        using var t = new TestDb();
        using (var db = t.NewContext())
            await db.Books.Where(b => b.Id == 8).ExecuteUpdateAsync(s => s.SetProperty(b => b.StockQuantity, 1));

        await Add(t, A, 8, 1);
        await Add(t, B, 8, 1);
        long totalA = await TotalOf(t, A);
        long totalB = await TotalOf(t, B);

        var (_, _, ordersA) = t.NewServices();
        var (_, _, ordersB) = t.NewServices();
        var rA = await ordersA.PlaceOrderAsync(A, TestDb.ValidInput(totalA));
        var rB = await ordersB.PlaceOrderAsync(B, TestDb.ValidInput(totalB));

        Assert.True(rA.Success, rA.Message);
        Assert.False(rB.Success);
        Assert.Equal(0, await StockOf(t, 8)); // không âm
        Assert.Equal(1, await OrderCount(t));
    }
}
