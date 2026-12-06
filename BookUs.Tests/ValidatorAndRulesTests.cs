using BookUs.Models;
using BookUs.Services;
using Xunit;

namespace BookUs.Tests;

public class CheckoutValidatorTests
{
    [Theory]
    [InlineData("0912345678", "0912345678")]
    [InlineData("0912 345 678", "0912345678")]
    [InlineData("0912.345.678", "0912345678")]
    [InlineData("+84912345678", "0912345678")]
    [InlineData("84912345678", "0912345678")]
    [InlineData("(091) 234-5678", "0912345678")]
    public void NormalizePhone_ChapNhanCacDangPhoBien(string raw, string expected) =>
        Assert.Equal(expected, CheckoutValidator.NormalizePhone(raw));

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("123")]
    [InlineData("0112345678")]   // đầu 01 không hợp lệ
    [InlineData("091234567")]    // thiếu số
    [InlineData("09123456789")]  // thừa số
    [InlineData("abcdefghij")]
    public void NormalizePhone_TuChoiSaiDinhDang(string raw) =>
        Assert.Null(CheckoutValidator.NormalizePhone(raw));

    [Fact]
    public void ThongTinDayDu_HopLe_VaDuocChuanHoa()
    {
        var input = TestDb.ValidInput(100000);
        input.ReceiverName = "   Nguyễn   Văn   An  ";
        input.ReceiverPhone = "+84 912 345 678";

        var errors = CheckoutValidator.Validate(input);

        Assert.Empty(errors);
        Assert.Equal("Nguyễn Văn An", input.ReceiverName);
        Assert.Equal("0912345678", input.ReceiverPhone);
    }

    [Fact]
    public void ThieuThongTinNhanHang_BaoLoiTungO()
    {
        var errors = CheckoutValidator.Validate(new CheckoutInput());

        Assert.Contains(nameof(CheckoutInput.ReceiverName), errors.Keys);
        Assert.Contains(nameof(CheckoutInput.ReceiverPhone), errors.Keys);
        Assert.Contains(nameof(CheckoutInput.Province), errors.Keys);
        Assert.Contains(nameof(CheckoutInput.District), errors.Keys);
        Assert.Contains(nameof(CheckoutInput.Ward), errors.Keys);
        Assert.Contains(nameof(CheckoutInput.AddressLine), errors.Keys);
        Assert.DoesNotContain(nameof(CheckoutInput.ReceiverEmail), errors.Keys); // email không bắt buộc
    }

    [Fact]
    public void EmailSai_BaoLoi_EmailTrongThiBoQua()
    {
        var bad = TestDb.ValidInput(1);
        bad.ReceiverEmail = "khong-phai-email";
        Assert.Contains(nameof(CheckoutInput.ReceiverEmail), CheckoutValidator.Validate(bad).Keys);

        var empty = TestDb.ValidInput(1);
        empty.ReceiverEmail = "  ";
        Assert.Empty(CheckoutValidator.Validate(empty));
        Assert.Null(empty.ReceiverEmail);
    }

    [Fact]
    public void ChiHoTroCOD()
    {
        var input = TestDb.ValidInput(1);
        input.PaymentMethod = (PaymentMethod)99;
        Assert.Contains(nameof(CheckoutInput.PaymentMethod), CheckoutValidator.Validate(input).Keys);
    }

    [Fact]
    public void GhiChuQuaDai_BaoLoi()
    {
        var input = TestDb.ValidInput(1);
        input.Note = new string('x', 501);
        Assert.Contains(nameof(CheckoutInput.Note), CheckoutValidator.Validate(input).Keys);
    }
}

public class OrderStatusRulesTests
{
    [Theory]
    [InlineData(OrderStatus.Pending, true)]
    [InlineData(OrderStatus.Confirmed, false)]
    [InlineData(OrderStatus.Shipping, false)]
    [InlineData(OrderStatus.Delivered, false)]
    [InlineData(OrderStatus.Cancelled, false)]
    public void KhachChiHuyKhiChoXacNhan(OrderStatus s, bool expected) =>
        Assert.Equal(expected, OrderStatusRules.CanCustomerCancel(s));

    [Theory]
    [InlineData(OrderStatus.Pending, true)]
    [InlineData(OrderStatus.Confirmed, true)]
    [InlineData(OrderStatus.Shipping, false)]
    [InlineData(OrderStatus.Delivered, false)]
    [InlineData(OrderStatus.Cancelled, false)]
    public void QuanTriHuyDuocKhiChuaGiaoVanChuyen(OrderStatus s, bool expected) =>
        Assert.Equal(expected, OrderStatusRules.CanAdminCancel(s));

    [Fact]
    public void ChiChuyenTrangThaiTheoDungLuong()
    {
        Assert.True(OrderStatusRules.CanTransition(OrderStatus.Pending, OrderStatus.Confirmed));
        Assert.True(OrderStatusRules.CanTransition(OrderStatus.Confirmed, OrderStatus.Shipping));
        Assert.True(OrderStatusRules.CanTransition(OrderStatus.Shipping, OrderStatus.Delivered));

        Assert.False(OrderStatusRules.CanTransition(OrderStatus.Pending, OrderStatus.Shipping));   // nhảy cóc
        Assert.False(OrderStatusRules.CanTransition(OrderStatus.Pending, OrderStatus.Delivered));
        Assert.False(OrderStatusRules.CanTransition(OrderStatus.Shipping, OrderStatus.Cancelled)); // đã giao vận chuyển
        Assert.False(OrderStatusRules.CanTransition(OrderStatus.Delivered, OrderStatus.Pending));  // đi lùi
        Assert.False(OrderStatusRules.CanTransition(OrderStatus.Cancelled, OrderStatus.Pending));
    }
}
