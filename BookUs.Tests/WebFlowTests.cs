using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace BookUs.Tests;

/// <summary>
/// Chạy ứng dụng web thật (Razor Pages + DI + cookie + antiforgery) trên CSDL SQLite tạm:
/// kiểm tra các trang render được và đi hết luồng xem sách → thêm giỏ → đặt COD → xem lịch sử đơn.
/// </summary>
public class WebFlowTests : IClassFixture<WebFlowTests.BookUsFactory>
{
    public sealed class BookUsFactory : WebApplicationFactory<Program>
    {
        private readonly string _dbFile = Path.Combine(Path.GetTempPath(), $"bookus-test-{Guid.NewGuid():N}.db");

        protected override void ConfigureWebHost(Microsoft.AspNetCore.Hosting.IWebHostBuilder builder)
        {
            builder.UseSetting("UseSqlite", "true");
            builder.UseSetting("ConnectionStrings:SqliteConnection", $"Data Source={_dbFile}");
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            try { if (File.Exists(_dbFile)) File.Delete(_dbFile); } catch { /* bỏ qua */ }
        }
    }

    private readonly BookUsFactory _factory;

    public WebFlowTests(BookUsFactory factory) => _factory = factory;

    // Mỗi test dùng HttpClient riêng = một khách riêng (cookie riêng), không tự theo redirect để kiểm tra từng bước.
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

    // Razor mã hóa HTML các ký tự ngoài Basic Latin của nội dung động (VD "đ" → "&#x111;"): decode trước khi so khớp.
    private static async Task<string> Html(HttpClient c, string url) =>
        WebUtility.HtmlDecode(await c.GetStringAsync(url));

    private static FormUrlEncodedContent Form(params (string Key, string Value)[] fields) =>
        new(fields.Select(f => new KeyValuePair<string, string>(f.Key, f.Value)));

    [Theory]
    [InlineData("/")]
    [InlineData("/Books")]
    [InlineData("/Books/Details/1")]
    [InlineData("/Cart")]
    [InlineData("/Orders")]
    [InlineData("/Admin/Orders")]
    [InlineData("/Admin/Books")]
    public async Task CacTrang_RenderDuoc(string url)
    {
        var c = NewCustomer();
        var res = await c.GetAsync(url);
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
    }

    [Fact]
    public async Task GioTrong_VaoTrangDatHang_BiChuyenVeGio()
    {
        var c = NewCustomer();
        var res = await c.GetAsync("/Checkout");

        Assert.Equal(HttpStatusCode.Redirect, res.StatusCode);
        Assert.Contains("/Cart", res.Headers.Location!.OriginalString);
    }

    [Fact]
    public async Task XemSach_ThemGio_DatCOD_XemLichSuDon()
    {
        var c = NewCustomer();

        // 1) Xem chi tiết sách
        var token = await Token(c, "/Books/Details/1");

        // 2) Thêm 2 cuốn vào giỏ
        var add = await c.PostAsync("/Books/Details/1?handler=AddToCart",
            Form(("qty", "2"), ("__RequestVerificationToken", token)));
        Assert.Equal(HttpStatusCode.Redirect, add.StatusCode);

        // 3) Giỏ hàng hiển thị sách + tổng tiền: 2 × 76.000 = 152.000 + ship 25.000 = 177.000
        var cartHtml = await Html(c, "/Cart");
        Assert.Contains("Cho tôi xin một vé đi tuổi thơ", cartHtml);
        Assert.Contains("177.000đ", cartHtml);
        Assert.Contains("Thanh toán khi nhận hàng (COD)", cartHtml);

        // 4) Trang đặt hàng: có form người nhận + địa chỉ + lựa chọn COD
        var checkoutHtml = await Html(c, "/Checkout");
        Assert.Contains("Thông tin người nhận", checkoutHtml);
        Assert.Contains("Địa chỉ giao hàng", checkoutHtml);
        Assert.Contains("value=\"COD\"", checkoutHtml);
        var ckToken = await Token(c, "/Checkout");

        // 5) Gửi thiếu thông tin → ở lại trang, báo lỗi, KHÔNG tạo đơn
        var bad = await c.PostAsync("/Checkout", Form(
            ("Input.ReceiverName", ""), ("Input.ReceiverPhone", ""),
            ("Input.Province", ""), ("Input.District", ""), ("Input.Ward", ""), ("Input.AddressLine", ""),
            ("Input.PaymentMethod", "COD"), ("Input.ExpectedTotal", "177000"),
            ("__RequestVerificationToken", ckToken)));
        Assert.Equal(HttpStatusCode.OK, bad.StatusCode);
        var badHtml = WebUtility.HtmlDecode(await bad.Content.ReadAsStringAsync());
        Assert.Contains("Vui lòng nhập họ tên người nhận", badHtml);
        Assert.Contains("Vui lòng nhập số điện thoại", badHtml);

        // 6) Gửi đủ thông tin → đặt thành công, chuyển sang trang Success
        ckToken = await Token(c, "/Checkout");
        var ok = await c.PostAsync("/Checkout", Form(
            ("Input.ReceiverName", "Nguyễn Văn An"), ("Input.ReceiverPhone", "0912345678"),
            ("Input.Province", "TP. Hồ Chí Minh"), ("Input.District", "Quận 1"),
            ("Input.Ward", "Phường Bến Nghé"), ("Input.AddressLine", "12 Nguyễn Huệ"),
            ("Input.PaymentMethod", "COD"), ("Input.ExpectedTotal", "177000"),
            ("__RequestVerificationToken", ckToken)));
        Assert.Equal(HttpStatusCode.Redirect, ok.StatusCode);
        var successUrl = ok.Headers.Location!.OriginalString;
        Assert.Contains("/Orders/Success/BU", successUrl);

        var successHtml = await Html(c, successUrl);
        Assert.Contains("Đặt hàng thành công", successHtml);
        Assert.Contains("177.000đ", successHtml);

        // 7) Lịch sử đơn có đơn vừa đặt, trạng thái Chờ xác nhận
        var code = Regex.Match(successUrl, @"BU\d{8}-[A-Z0-9]{5}").Value;
        Assert.False(string.IsNullOrEmpty(code));
        var historyHtml = await Html(c, "/Orders");
        Assert.Contains(code, historyHtml);
        Assert.Contains("Chờ xác nhận", historyHtml);

        // 8) Giỏ đã trống
        var emptyCart = await Html(c, "/Cart");
        Assert.Contains("Giỏ hàng của bạn đang trống", emptyCart);

        // 9) Một khách khác (cookie khác) không xem được đơn này
        var other = NewCustomer();
        var peek = await other.GetAsync($"/Orders/Details/{code}");
        Assert.Equal(HttpStatusCode.NotFound, peek.StatusCode);
    }
}
