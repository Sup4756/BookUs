using BookUs.Models;
using BookUs.Services;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace BookUs.Tests;

/// <summary>
/// Luồng khách hàng trọn vẹn ở tầng nghiệp vụ:
/// xem sách → thêm giỏ → sửa số lượng → áp voucher → đặt COD → xem lịch sử → xem chi tiết → hủy đơn.
/// </summary>
public class EndToEndFlowTests
{
    [Fact]
    public async Task XemSach_ThemGio_DatCOD_XemLichSu_HuyDon()
    {
        const string token = TestDb.TokenA;
        using var t = new TestDb();

        // 1) Xem sách: cửa hàng chỉ hiển thị sách chưa xóa mềm (8/9 cuốn), có cả sách hết hàng
        using (var db = t.NewContext())
        {
            var visible = await db.Books.ToListAsync();
            Assert.Equal(8, visible.Count);
            Assert.DoesNotContain(visible, b => b.Id == 9);
            Assert.Contains(visible, b => b.IsOutOfStock && b.Id == 2);
        }

        var (_, cart, orders) = t.NewServices();

        // 2) Thêm giỏ: 2 × "Cho tôi xin một vé đi tuổi thơ" + 1 × "Đắc nhân tâm"
        Assert.True((await cart.AddAsync(token, 1, 2)).Success);
        Assert.True((await cart.AddAsync(token, 3, 1)).Success);
        Assert.False((await cart.AddAsync(token, 2, 1)).Success);      // hết hàng → báo lỗi, giỏ không đổi

        // 3) Sửa số lượng "Đắc nhân tâm" thành 2, tạm tính = 152.000 + 176.000 = 328.000 ⇒ miễn ship
        Assert.True((await cart.UpdateQuantityAsync(token, 3, 2)).Success);
        var view = await cart.GetCartAsync(token);
        Assert.Equal(328000, view.Subtotal);
        Assert.Equal(0, view.ShippingFee);
        Assert.Equal(328000, view.Total);

        // 4) Áp voucher GIAM20K (đơn ≥ 150.000): −20.000
        Assert.True((await cart.ApplyVoucherAsync(token, "giam20k")).Success);
        view = await cart.GetCartAsync(token);
        Assert.Equal(20000, view.Discount);
        Assert.Equal(308000, view.Total);

        // 5) Đặt COD
        var res = await orders.PlaceOrderAsync(token, TestDb.ValidInput((long)view.Total));
        Assert.True(res.Success, res.Message);
        var code = res.Order!.Code;
        Assert.Equal(OrderStatus.Pending, res.Order.Status);
        Assert.Equal(PaymentStatus.Unpaid, res.Order.PaymentStatus);
        Assert.Equal(308000, res.Order.Total);

        // 6) Giỏ đã trống, kho đã trừ
        Assert.True((await cart.GetCartAsync(token)).IsEmpty);

        // 7) Lịch sử đơn có đơn vừa đặt (trạng thái Chờ xác nhận)
        var history = await orders.GetOrdersAsync(token, null, 1, 10);
        Assert.Single(history.Items);
        Assert.Equal(code, history.Items[0].Code);
        Assert.Equal(OrderStatus.Pending, history.Items[0].Status);

        // 8) Chi tiết đơn: đủ sản phẩm, người nhận, địa chỉ
        var detail = await orders.GetOrderAsync(token, code);
        Assert.NotNull(detail);
        Assert.Equal(2, detail!.Items.Count);
        Assert.Equal(4, detail.TotalQuantity);
        Assert.Equal("0912345678", detail.ReceiverPhone);
        Assert.Equal("GIAM20K", detail.VoucherCode);
        Assert.True(detail.CanCustomerCancel);

        // 9) Hủy đơn khi còn Chờ xác nhận → lịch sử phản ánh trạng thái Đã hủy, kho & voucher được hoàn
        Assert.True((await orders.CancelByCustomerAsync(token, code, "Đổi ý")).Success);
        var cancelled = await orders.GetOrdersAsync(token, OrderStatus.Cancelled, 1, 10);
        Assert.Single(cancelled.Items);
        Assert.Empty((await orders.GetOrdersAsync(token, OrderStatus.Pending, 1, 10)).Items);

        using (var db = t.NewContext())
        {
            Assert.Equal(42, await db.Books.Where(b => b.Id == 1).Select(b => b.StockQuantity).SingleAsync());
            Assert.Equal(120, await db.Books.Where(b => b.Id == 3).Select(b => b.StockQuantity).SingleAsync());
            Assert.Equal(0, await db.Vouchers.Where(v => v.Code == "GIAM20K").Select(v => v.UsedCount).SingleAsync());
        }
    }
}
