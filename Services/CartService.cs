using BookUs.Data;
using BookUs.Helpers;
using BookUs.Models;
using BookUs.Options;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace BookUs.Services;

public class CartService : ICartService
{
    /// <summary>Trần số lượng mỗi dòng (chặn nhập số quá lớn/tràn số).</summary>
    public const int MaxQuantityPerLine = 99;

    private readonly ApplicationDbContext _db;
    private readonly ShopOptions _shop;

    public CartService(ApplicationDbContext db, IOptions<ShopOptions> shop)
    {
        _db = db;
        _shop = shop.Value;
    }

    // ------------------------------------------------------------------ đọc

    public async Task<CartView> GetCartAsync(string customerToken)
    {
        // IgnoreQueryFilters: vẫn thấy sách đã xóa mềm để báo cho khách thay vì làm dòng biến mất âm thầm.
        var cart = await _db.Carts
            .AsNoTracking()
            .IgnoreQueryFilters()
            .Include(c => c.Items).ThenInclude(i => i.Book)
            .FirstOrDefaultAsync(c => c.CustomerToken == customerToken);

        if (cart == null)
            return new CartView { FreeShipThreshold = _shop.FreeShipThreshold };

        var lines = cart.Items
            .OrderBy(i => i.AddedAt).ThenBy(i => i.Id)
            .Select(i => new CartLineView
            {
                BookId = i.BookId,
                Title = i.Book.Title,
                CoverImageUrl = i.Book.CoverImageUrl,
                Sku = i.Book.SKU,
                UnitPrice = i.Book.SalePrice,
                OriginalPrice = i.Book.OriginalPrice,
                Quantity = i.Quantity,
                Stock = i.Book.StockQuantity,
                IsUnavailable = i.Book.IsDeleted
            })
            .ToList();

        // Sách đã ngừng kinh doanh không được tính tiền (và sẽ chặn đặt hàng).
        decimal subtotal = lines.Where(l => !l.IsUnavailable).Sum(l => l.LineTotal);

        Voucher? voucher = null;
        string? voucherMissing = null;
        if (_shop.EnableVoucher && !string.IsNullOrEmpty(cart.VoucherCode))
        {
            voucher = await _db.Vouchers.AsNoTracking().FirstOrDefaultAsync(v => v.Code == cart.VoucherCode);
            if (voucher == null)
                voucherMissing = "Mã giảm giá không tồn tại hoặc đã ngừng áp dụng.";
        }

        var price = CartPricing.Calculate(subtotal, voucher, _shop, DateTime.UtcNow);
        bool applied = voucher != null && price.VoucherError == null;

        return new CartView
        {
            CartId = cart.Id,
            Lines = lines,
            Subtotal = price.Subtotal,
            Discount = price.Discount,
            ShippingFee = price.ShippingFee,
            Total = price.Total,
            VoucherCode = _shop.EnableVoucher ? cart.VoucherCode : null,
            VoucherId = applied ? voucher!.Id : null,
            VoucherApplied = applied,
            VoucherMessage = voucherMissing ?? price.VoucherError,
            FreeShipThreshold = _shop.FreeShipThreshold
        };
    }

    public Task<int> GetItemCountAsync(string customerToken) =>
        _db.CartItems
            .Where(i => i.Cart.CustomerToken == customerToken)
            .SumAsync(i => i.Quantity);

    // ------------------------------------------------------------------ thêm / sửa / xóa

    public async Task<ServiceResult> AddAsync(string customerToken, int bookId, int quantity)
    {
        if (quantity < 1)
            return ServiceResult.Fail("Số lượng phải từ 1 trở lên.");
        if (quantity > MaxQuantityPerLine)
            return ServiceResult.Fail($"Mỗi lần chỉ thêm tối đa {MaxQuantityPerLine} cuốn.");

        // Query filter Book (IsDeleted) tự loại sách đã ngừng kinh doanh.
        var book = await _db.Books.AsNoTracking().FirstOrDefaultAsync(b => b.Id == bookId);
        if (book == null)
            return ServiceResult.Fail("Sách không tồn tại hoặc đã ngừng kinh doanh.");
        if (book.StockQuantity <= 0)
            return ServiceResult.Fail($"“{book.Title}” hiện đã hết hàng.");

        var cart = await GetOrCreateCartAsync(customerToken);
        var item = cart.Items.FirstOrDefault(i => i.BookId == bookId);
        int current = item?.Quantity ?? 0;
        int wanted = current + quantity;

        if (wanted > book.StockQuantity)
        {
            int canAdd = book.StockQuantity - current;
            return ServiceResult.Fail(canAdd <= 0
                ? $"Giỏ của bạn đã có {current} cuốn “{book.Title}” – bằng số lượng còn trong kho ({book.StockQuantity})."
                : $"Kho chỉ còn {book.StockQuantity} cuốn “{book.Title}” (giỏ đã có {current}). Bạn chỉ có thể thêm tối đa {canAdd} cuốn nữa.");
        }
        if (wanted > MaxQuantityPerLine)
            return ServiceResult.Fail($"Mỗi sản phẩm tối đa {MaxQuantityPerLine} cuốn trong giỏ.");

        if (item == null)
            cart.Items.Add(new CartItem { BookId = bookId, Quantity = quantity, AddedAt = DateTime.UtcNow });
        else
            item.Quantity = wanted;

        cart.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        return ServiceResult.Ok($"Đã thêm {quantity} cuốn “{book.Title}” vào giỏ hàng.");
    }

    public async Task<ServiceResult> UpdateQuantityAsync(string customerToken, int bookId, int quantity)
    {
        if (quantity < 1)
            return ServiceResult.Fail("Số lượng tối thiểu là 1. Hãy dùng nút Xóa nếu bạn không muốn mua sản phẩm này.");
        if (quantity > MaxQuantityPerLine)
            return ServiceResult.Fail($"Mỗi sản phẩm tối đa {MaxQuantityPerLine} cuốn.");

        var cart = await FindCartAsync(customerToken);
        var item = cart?.Items.FirstOrDefault(i => i.BookId == bookId);
        if (cart == null || item == null)
            return ServiceResult.Fail("Sản phẩm không có trong giỏ hàng.");

        var book = await _db.Books.AsNoTracking().FirstOrDefaultAsync(b => b.Id == bookId);
        if (book == null)
            return ServiceResult.Fail("Sách đã ngừng kinh doanh. Vui lòng xóa khỏi giỏ.");
        if (quantity > book.StockQuantity)
            return ServiceResult.Fail($"Kho chỉ còn {book.StockQuantity} cuốn “{book.Title}”, không thể đặt {quantity} cuốn.");

        item.Quantity = quantity;
        cart.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return ServiceResult.Ok("Đã cập nhật số lượng.");
    }

    public async Task<ServiceResult> RemoveAsync(string customerToken, int bookId)
    {
        var cart = await FindCartAsync(customerToken);
        var item = cart?.Items.FirstOrDefault(i => i.BookId == bookId);
        if (cart == null || item == null)
            return ServiceResult.Fail("Sản phẩm không có trong giỏ hàng.");

        cart.Items.Remove(item);
        _db.CartItems.Remove(item);
        if (cart.Items.Count == 0) cart.VoucherCode = null;
        cart.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return ServiceResult.Ok("Đã xóa sản phẩm khỏi giỏ hàng.");
    }

    public async Task<ServiceResult> ClearAsync(string customerToken)
    {
        var cart = await FindCartAsync(customerToken);
        if (cart == null || cart.Items.Count == 0)
            return ServiceResult.Fail("Giỏ hàng đang trống.");

        _db.CartItems.RemoveRange(cart.Items.ToList());
        cart.Items.Clear();
        cart.VoucherCode = null;
        cart.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return ServiceResult.Ok("Đã xóa toàn bộ giỏ hàng.");
    }

    // ------------------------------------------------------------------ voucher

    public async Task<ServiceResult> ApplyVoucherAsync(string customerToken, string? code)
    {
        if (!_shop.EnableVoucher)
            return ServiceResult.Fail("Tính năng mã giảm giá hiện chưa được bật.");

        var normalized = NormalizeCode(code);
        if (normalized.Length == 0)
            return ServiceResult.Fail("Vui lòng nhập mã giảm giá.");

        var view = await GetCartAsync(customerToken);
        if (view.IsEmpty)
            return ServiceResult.Fail("Giỏ hàng đang trống – hãy thêm sách trước khi áp mã giảm giá.");

        var voucher = await _db.Vouchers.AsNoTracking().FirstOrDefaultAsync(v => v.Code == normalized);
        if (voucher == null)
            return ServiceResult.Fail("Mã giảm giá không tồn tại hoặc đã ngừng áp dụng.");

        var error = voucher.Validate(view.Subtotal, DateTime.UtcNow);
        if (error != null)
            return ServiceResult.Fail(error);

        var cart = await _db.Carts.FirstAsync(c => c.Id == view.CartId);
        cart.VoucherCode = voucher.Code;
        cart.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        var discount = voucher.CalculateDiscount(view.Subtotal);
        return ServiceResult.Ok($"Đã áp dụng mã {voucher.Code}: giảm {discount.Vnd()}.");
    }

    public async Task<ServiceResult> RemoveVoucherAsync(string customerToken)
    {
        var cart = await _db.Carts.FirstOrDefaultAsync(c => c.CustomerToken == customerToken);
        if (cart == null || string.IsNullOrEmpty(cart.VoucherCode))
            return ServiceResult.Fail("Giỏ hàng chưa áp dụng mã giảm giá.");

        cart.VoucherCode = null;
        cart.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return ServiceResult.Ok("Đã bỏ mã giảm giá.");
    }

    // ------------------------------------------------------------------ helper

    /// <summary>Mã luôn lưu/so sánh dạng CHỮ HOA, bỏ khoảng trắng thừa.</summary>
    public static string NormalizeCode(string? code) => (code ?? string.Empty).Trim().ToUpperInvariant();

    private Task<Cart?> FindCartAsync(string customerToken) =>
        _db.Carts.Include(c => c.Items).FirstOrDefaultAsync(c => c.CustomerToken == customerToken);

    private async Task<Cart> GetOrCreateCartAsync(string customerToken)
    {
        var cart = await FindCartAsync(customerToken);
        if (cart != null) return cart;

        cart = new Cart { CustomerToken = customerToken };
        _db.Carts.Add(cart);
        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            // Hai request đầu tiên của cùng một khách tạo giỏ cùng lúc → unique index CustomerToken chặn bản thứ hai.
            _db.Entry(cart).State = EntityState.Detached;
            cart = await FindCartAsync(customerToken)
                   ?? throw new InvalidOperationException("Không thể tạo giỏ hàng.");
        }
        return cart;
    }
}
