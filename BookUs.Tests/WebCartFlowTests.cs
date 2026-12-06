using System.Net;
using System.Text.RegularExpressions;
using BookUs.Data;
using BookUs.Models;
using BookUs.Services;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace BookUs.Tests;

/// <summary>
/// Kiểm thử trên trang web thật (form + cookie + antiforgery + thông báo flash) cho các ca ngoài luồng chính:
/// số lượng chọn ở trang sách, vượt tồn / hết hàng, "Mua ngay", giỏ trống khi đặt, voucher, và hủy đơn theo trạng thái.
/// Mỗi test là một khách riêng (cookie riêng). Dùng chung CSDL của lớp test nên các kiểm tra tồn kho đều so sánh tương đối.
///
/// Sách seed: Id 2 "Nhà giả kim" tồn 0 · Id 3 "Đắc nhân tâm" 88.000đ tồn 120 · Id 4 "Tâm lý học về tiền" tồn 8.
/// </summary>
public class WebCartFlowTests : IClassFixture<WebFlowTests.BookUsFactory>
{
    private readonly WebFlowTests.BookUsFactory _factory;

    public WebCartFlowTests(WebFlowTests.BookUsFactory factory) => _factory = factory;

    private HttpClient NewCustomer() => _factory.CreateClient(new WebApplicationFactoryClientOptions
    {
        AllowAutoRedirect = false,
        HandleCookies = true
    });

    private static async Task<string> Token(HttpClient c, string url)
    {
        var html = await c.GetStringAsync(url);
        var m = Regex.Match(html, "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"");
        Assert.True(m.Success, $"Không thấy antiforgery token ở {url}");
        return m.Groups[1].Value;
    }

    // Razor mã hóa HTML nội dung động (VD "đ" → "&#x111;"): decode trước khi so khớp.
    private static async Task<string> Html(HttpClient c, string url) =>
        WebUtility.HtmlDecode(await c.GetStringAsync(url));

    private static FormUrlEncodedContent Form(params (string Key, string Value)[] fields) =>
        new(fields.Select(f => new KeyValuePair<string, string>(f.Key, f.Value)));

    private static async Task AddToCart(HttpClient c, int bookId, int qty)
    {
        var token = await Token(c, $"/Books/Details/{bookId}");
        var res = await c.PostAsync($"/Books/Details/{bookId}?handler=AddToCart",
            Form(("qty", qty.ToString()), ("__RequestVerificationToken", token)));
        Assert.Equal(HttpStatusCode.Redirect, res.StatusCode);
    }

    /// <summary>Đặt COD 1 cuốn "Đắc nhân tâm" (88.000 + ship 25.000 = 113.000đ), trả về mã đơn.</summary>
    private static async Task<string> PlaceOneOrder(HttpClient c)
    {
        await AddToCart(c, 3, 1);
        var token = await Token(c, "/Checkout");
        var res = await c.PostAsync("/Checkout", Form(
            ("Input.ReceiverName", "Trần Thị Bình"), ("Input.ReceiverPhone", "0987654321"),
            ("Input.Province", "Hà Nội"), ("Input.District", "Cầu Giấy"),
            ("Input.Ward", "Dịch Vọng"), ("Input.AddressLine", "8 Xuân Thủy"),
            ("Input.PaymentMethod", "COD"), ("Input.ExpectedTotal", "113000"),
            ("__RequestVerificationToken", token)));
        Assert.Equal(HttpStatusCode.Redirect, res.StatusCode);

        var code = Regex.Match(res.Headers.Location!.OriginalString, @"BU\d{8}-[A-Z0-9]{5}").Value;
        Assert.False(string.IsNullOrEmpty(code), "Không lấy được mã đơn từ URL Success");
        return code;
    }

    private async Task<int> StockOf(int bookId)
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        return await db.Books.IgnoreQueryFilters().Where(b => b.Id == bookId).Select(b => b.StockQuantity).SingleAsync();
    }

    // ---------------------------------------------------------------- thêm giỏ

    [Fact]
    public async Task ThemGio_SoLuongChonOTrangSach_DuocGhiNhan_VaHeaderCoBadgeGio()
    {
        var c = NewCustomer();

        await AddToCart(c, 3, 3); // 3 × 88.000 = 264.000 (< 300.000 nên còn ship 25.000)

        var cart = await Html(c, "/Cart");
        Assert.Contains("Đắc nhân tâm", cart);
        Assert.Contains("264.000đ", cart);
        Assert.Contains("289.000đ", cart);          // tổng = 264.000 + 25.000
        Assert.Contains("cart-badge", cart);        // header có badge số lượng
        Assert.Contains("Đã thêm 3 cuốn", cart);    // thông báo flash hiện ở trang kế tiếp
    }

    [Fact]
    public async Task ThemVuotTon_BaoLoi_GioKhongDoi()
    {
        var c = NewCustomer();

        await AddToCart(c, 4, 9); // "Tâm lý học về tiền" chỉ còn 8

        var details = await Html(c, "/Books/Details/4");
        Assert.Contains("Kho chỉ còn 8 cuốn", details);

        var cart = await Html(c, "/Cart");
        Assert.Contains("Giỏ hàng của bạn đang trống", cart);
    }

    [Fact]
    public async Task SachHetHang_KhongThemDuocVaoGio()
    {
        var c = NewCustomer();

        await AddToCart(c, 2, 1); // "Nhà giả kim" tồn 0

        Assert.Contains("hiện đã hết hàng", await Html(c, "/Books/Details/2"));
        Assert.Contains("Giỏ hàng của bạn đang trống", await Html(c, "/Cart"));
    }

    [Fact]
    public async Task MuaNgay_ThemGioRoiChuyenThangSangDatHang()
    {
        var c = NewCustomer();
        var token = await Token(c, "/Books/Details/3");

        var res = await c.PostAsync("/Books/Details/3?handler=BuyNow",
            Form(("qty", "1"), ("__RequestVerificationToken", token)));

        Assert.Equal(HttpStatusCode.Redirect, res.StatusCode);
        Assert.Contains("/Checkout", res.Headers.Location!.OriginalString);
        Assert.Contains("Đắc nhân tâm", await Html(c, "/Cart"));
    }

    // ---------------------------------------------------------------- đặt hàng

    [Fact]
    public async Task GioTrong_BamDatHang_BiChuyenVeGioVaBaoLoi_KhongTaoDon()
    {
        var c = NewCustomer();
        var token = await Token(c, "/Books/Details/3"); // lấy token từ một trang có form

        var res = await c.PostAsync("/Checkout", Form(
            ("Input.ReceiverName", "Trần Thị Bình"), ("Input.ReceiverPhone", "0987654321"),
            ("Input.Province", "Hà Nội"), ("Input.District", "Cầu Giấy"),
            ("Input.Ward", "Dịch Vọng"), ("Input.AddressLine", "8 Xuân Thủy"),
            ("Input.PaymentMethod", "COD"), ("Input.ExpectedTotal", "0"),
            ("__RequestVerificationToken", token)));

        Assert.Equal(HttpStatusCode.Redirect, res.StatusCode);
        Assert.Contains("/Cart", res.Headers.Location!.OriginalString);
        Assert.Contains("Giỏ hàng đang trống", await Html(c, "/Cart"));
        Assert.Contains("Bạn chưa có đơn hàng nào", await Html(c, "/Orders"));
    }

    [Fact]
    public async Task DatHang_TongTienLech_BiTuChoi_VaHienLaiTrangDatHang()
    {
        var c = NewCustomer();
        await AddToCart(c, 3, 1);
        var token = await Token(c, "/Checkout");

        var res = await c.PostAsync("/Checkout", Form(
            ("Input.ReceiverName", "Trần Thị Bình"), ("Input.ReceiverPhone", "0987654321"),
            ("Input.Province", "Hà Nội"), ("Input.District", "Cầu Giấy"),
            ("Input.Ward", "Dịch Vọng"), ("Input.AddressLine", "8 Xuân Thủy"),
            ("Input.PaymentMethod", "COD"), ("Input.ExpectedTotal", "1000"), // khách "thấy" sai tổng
            ("__RequestVerificationToken", token)));

        Assert.Equal(HttpStatusCode.OK, res.StatusCode); // ở lại trang đặt hàng
        var html = WebUtility.HtmlDecode(await res.Content.ReadAsStringAsync());
        Assert.Contains("Tổng tiền đã thay đổi", html);
        Assert.Contains("113.000đ", html);                // hiển thị tổng đúng để khách kiểm tra lại
    }

    // ---------------------------------------------------------------- voucher

    [Fact]
    public async Task Voucher_ApMaHopLe_GiamGia_VaMaHetHanBiTuChoi()
    {
        var c = NewCustomer();
        await AddToCart(c, 3, 2); // 176.000

        // Mã hết hạn → báo lỗi, không giảm
        var token = await Token(c, "/Cart");
        var bad = await c.PostAsync("/Cart?handler=ApplyVoucher",
            Form(("code", "HETHAN"), ("__RequestVerificationToken", token)));
        Assert.Equal(HttpStatusCode.Redirect, bad.StatusCode);
        Assert.Contains("hết hạn", await Html(c, "/Cart"));

        // Mã hợp lệ (chữ thường vẫn nhận): 10% của 176.000 = 17.600 → 176.000 − 17.600 + 25.000 = 183.400
        token = await Token(c, "/Cart");
        var ok = await c.PostAsync("/Cart?handler=ApplyVoucher",
            Form(("code", "welcome10"), ("__RequestVerificationToken", token)));
        Assert.Equal(HttpStatusCode.Redirect, ok.StatusCode);

        var cart = await Html(c, "/Cart");
        Assert.Contains("WELCOME10", cart);
        Assert.Contains("17.600đ", cart);
        Assert.Contains("183.400đ", cart);
    }

    // ---------------------------------------------------------------- hủy đơn theo trạng thái

    [Fact]
    public async Task HuyDon_KhiChoXacNhan_ThanhCong_HoanKho_VaLichSuLocTheoDaHuy()
    {
        var c = NewCustomer();
        int stockBefore = await StockOf(3);

        var code = await PlaceOneOrder(c);
        Assert.Equal(stockBefore - 1, await StockOf(3));

        var details = await Html(c, $"/Orders/Details/{code}");
        Assert.Contains("Hủy đơn hàng", details);           // còn "Chờ xác nhận" → có nút hủy

        var token = await Token(c, $"/Orders/Details/{code}");
        var cancel = await c.PostAsync($"/Orders/Details/{code}?handler=Cancel",
            Form(("reason", "Đổi ý, không muốn mua nữa"), ("note", ""), ("__RequestVerificationToken", token)));
        Assert.Equal(HttpStatusCode.Redirect, cancel.StatusCode);

        var after = await Html(c, $"/Orders/Details/{code}");
        Assert.Contains($"Đã hủy đơn {code}", after);
        Assert.Contains("theo yêu cầu của bạn", after);
        Assert.Equal(stockBefore, await StockOf(3));         // kho được hoàn lại

        var cancelled = await Html(c, "/Orders?status=Cancelled");
        Assert.Contains(code, cancelled);
        var pending = await Html(c, "/Orders?status=Pending");
        Assert.DoesNotContain(code, pending);
    }

    [Fact]
    public async Task DonDaXacNhan_KhachKhongTuHuyDuoc_CaTrenGiaoDienLanKhiGuiThang()
    {
        var c = NewCustomer();
        var code = await PlaceOneOrder(c);

        // Quản trị xác nhận đơn
        int orderId;
        using (var scope = _factory.Services.CreateScope())
        {
            var orders = scope.ServiceProvider.GetRequiredService<IOrderService>();
            orderId = (await orders.GetAdminOrdersAsync(null, code, 1, 5)).Items.Single().Id;
        }
        var adminToken = await Token(c, $"/Admin/Orders/Details/{orderId}");
        var confirm = await c.PostAsync($"/Admin/Orders/Details/{orderId}?handler=ChangeStatus",
            Form(("to", "Confirmed"), ("__RequestVerificationToken", adminToken)));
        Assert.Equal(HttpStatusCode.Redirect, confirm.StatusCode);

        // Giao diện khách: không còn nút hủy, có giải thích
        var details = await Html(c, $"/Orders/Details/{code}");
        Assert.DoesNotContain("Hủy đơn hàng</button>", details);
        Assert.Contains("Không thể tự hủy đơn", details);

        // Cố tình gửi thẳng yêu cầu hủy → server vẫn chặn
        // (Trang chi tiết đơn đã xác nhận không còn form nên không có token → lấy token từ trang khác có form.)
        var token = await Token(c, "/Books/Details/1");
        var hack =await c.PostAsync($"/Orders/Details/{code}?handler=Cancel",
            Form(("reason", "Khác"), ("note", ""), ("__RequestVerificationToken", token)));
        Assert.Equal(HttpStatusCode.Redirect, hack.StatusCode);

        var after = await Html(c, $"/Orders/Details/{code}");
        Assert.Contains("không thể tự hủy", after);
        Assert.Contains("Đã xác nhận", after);
        Assert.DoesNotContain("Đã hủy bởi", after);
    }
}

/// <summary>Dữ liệu seed Module 3: 5 voucher mẫu với đúng các tình huống dùng để demo/kiểm thử.</summary>
public class SeedVoucherTests
{
    [Fact]
    public async Task SeedCo5VoucherMau_DungTinhChat()
    {
        using var t = new TestDb();
        using var db = t.NewContext();

        var vouchers = await db.Vouchers.AsNoTracking().ToListAsync();
        Assert.Equal(5, vouchers.Count);

        var now = DateTime.UtcNow;
        Assert.Null(vouchers.Single(v => v.Code == "WELCOME10").Validate(100000, now));
        Assert.Null(vouchers.Single(v => v.Code == "GIAM20K").Validate(150000, now));
        Assert.NotNull(vouchers.Single(v => v.Code == "GIAM20K").Validate(149999, now));   // chưa đủ tối thiểu
        Assert.NotNull(vouchers.Single(v => v.Code == "BOOKUS50K").Validate(399999, now)); // chưa đủ tối thiểu
        Assert.NotNull(vouchers.Single(v => v.Code == "HETHAN").Validate(500000, now));    // hết hạn
        Assert.NotNull(vouchers.Single(v => v.Code == "HETLUOT").Validate(500000, now));   // hết lượt
    }

    [Fact]
    public async Task SeedChayLai_KhongNhanDoiDuLieu()
    {
        using var t = new TestDb();
        using (var db = t.NewContext())
            await SeedData.InitializeAsync(db);

        using var check = t.NewContext();
        Assert.Equal(5, await check.Vouchers.CountAsync());
        Assert.Equal(9, await check.Books.IgnoreQueryFilters().CountAsync());
    }
}
