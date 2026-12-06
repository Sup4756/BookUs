using BookUs.Data;
using BookUs.Options;
using BookUs.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace BookUs.Tests;

/// <summary>
/// CSDL SQLite in-memory đã seed (9 sách, 5 voucher mẫu). Mỗi lần gọi <see cref="NewContext"/> là một DbContext mới
/// (giống một request mới trên web) nhưng dùng chung một kết nối nên dữ liệu được giữ giữa các lần gọi.
///
/// Sách seed dùng trong test:
///   Id 1 "Cho tôi xin một vé đi tuổi thơ"  76.000đ  tồn 42
///   Id 2 "Nhà giả kim"                      69.000đ  tồn 0   (hết hàng)
///   Id 3 "Đắc nhân tâm"                     88.000đ  tồn 120
///   Id 4 "Tâm lý học về tiền"              151.000đ  tồn 8
///   Id 6 "Clean Code"                      272.000đ  tồn 15
///   Id 8 "Mắt biếc"                         93.000đ  tồn 3
///   Id 9 (đã xóa mềm)
/// </summary>
public sealed class TestDb : IDisposable
{
    public const string TokenA = "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa";
    public const string TokenB = "bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb";

    private readonly SqliteConnection _connection;
    private readonly DbContextOptions<ApplicationDbContext> _options;

    public ShopOptions Shop { get; }

    public TestDb(ShopOptions? shop = null)
    {
        Shop = shop ?? new ShopOptions { ShippingFee = 25000, FreeShipThreshold = 300000, EnableVoucher = true };

        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();
        _options = new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlite(_connection).Options;

        using var db = NewContext();
        SeedData.InitializeAsync(db).GetAwaiter().GetResult();
    }

    public ApplicationDbContext NewContext() => new(_options);

    public (ApplicationDbContext Db, CartService Cart, OrderService Orders) NewServices()
    {
        var db = NewContext();
        var cart = new CartService(db, Microsoft.Extensions.Options.Options.Create(Shop));
        var orders = new OrderService(db, cart);
        return (db, cart, orders);
    }

    /// <summary>Thông tin nhận hàng hợp lệ + tổng tiền khách đang thấy.</summary>
    public static CheckoutInput ValidInput(long expectedTotal) => new()
    {
        ReceiverName = "Nguyễn Văn An",
        ReceiverPhone = "0912345678",
        ReceiverEmail = "an@example.com",
        Province = "TP. Hồ Chí Minh",
        District = "Quận 1",
        Ward = "Phường Bến Nghé",
        AddressLine = "12 Nguyễn Huệ",
        Note = "Gọi trước khi giao",
        ExpectedTotal = expectedTotal
    };

    public void Dispose() => _connection.Dispose();
}
