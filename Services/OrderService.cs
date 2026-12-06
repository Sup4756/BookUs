using System.Globalization;
using BookUs.Data;
using BookUs.Helpers;
using BookUs.Models;
using Microsoft.EntityFrameworkCore;

namespace BookUs.Services;

public class OrderService : IOrderService
{
    private const string CodeAlphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789"; // bỏ I, O, 0, 1 cho dễ đọc

    private readonly ApplicationDbContext _db;
    private readonly ICartService _carts;

    public OrderService(ApplicationDbContext db, ICartService carts)
    {
        _db = db;
        _carts = carts;
    }

    // =====================================================================
    //  ĐẶT HÀNG
    // =====================================================================

    public async Task<PlaceOrderResult> PlaceOrderAsync(string customerToken, CheckoutInput input)
    {
        // 1) Giỏ phải có hàng
        var cart = await _carts.GetCartAsync(customerToken);
        if (cart.IsEmpty)
            return PlaceOrderResult.Fail("Giỏ hàng đang trống. Hãy thêm sách vào giỏ trước khi đặt hàng.");

        // 2) Từng dòng phải còn bán và đủ tồn kho
        if (cart.HasIssues)
            return PlaceOrderResult.Fail("Giỏ hàng có sản phẩm không thể đặt: " + string.Join(" ", cart.Issues));

        // 3) Thông tin nhận hàng đầy đủ & đúng định dạng (chuẩn hóa tại chỗ)
        var errors = CheckoutValidator.Validate(input);
        if (errors.Count > 0)
            return PlaceOrderResult.Invalid(errors);

        // 4) Tổng tiền khách đã thấy phải khớp tổng server tính lại
        long actualTotal = (long)Math.Round(cart.Total, 0, MidpointRounding.AwayFromZero);
        if (input.ExpectedTotal != actualTotal)
            return PlaceOrderResult.Fail(
                $"Tổng tiền đã thay đổi (bạn thấy {input.ExpectedTotal.Vnd()}, hiện tại {actualTotal.Vnd()}) " +
                "do giá, khuyến mãi hoặc phí giao hàng được cập nhật. Vui lòng kiểm tra lại rồi bấm Đặt hàng.");

        var now = DateTime.UtcNow;

        // 5) Mọi thay đổi (xóa giỏ, trừ kho, tính lượt voucher, tạo đơn) nằm trong MỘT transaction.
        await using var tx = await _db.Database.BeginTransactionAsync();

        // 5a) "Chiếm" giỏ trước: nếu khách bấm Đặt hàng 2 lần/2 tab, chỉ một request xóa được dòng giỏ.
        int removed = await _db.CartItems.Where(i => i.CartId == cart.CartId).ExecuteDeleteAsync();
        if (removed != cart.Lines.Count)
        {
            await tx.RollbackAsync();
            return PlaceOrderResult.Fail("Giỏ hàng vừa thay đổi hoặc đơn đã được đặt. Vui lòng kiểm tra lại giỏ hàng.");
        }

        // 5b) Trừ tồn kho nguyên tử: UPDATE ... WHERE StockQuantity >= qty (không bán lố khi nhiều người cùng mua)
        foreach (var line in cart.Lines)
        {
            int bookId = line.BookId;
            int qty = line.Quantity;
            int updated = await _db.Books
                .Where(b => b.Id == bookId && b.StockQuantity >= qty)
                .ExecuteUpdateAsync(s => s.SetProperty(b => b.StockQuantity, b => b.StockQuantity - qty));
            if (updated == 0)
            {
                await tx.RollbackAsync();
                return PlaceOrderResult.Fail($"Sách “{line.Title}” vừa không còn đủ hàng. Vui lòng kiểm tra lại giỏ hàng.");
            }
        }

        // 5c) Voucher: tăng lượt dùng nguyên tử (không vượt UsageLimit)
        string? appliedVoucherCode = null;
        if (cart.VoucherApplied && cart.VoucherId.HasValue)
        {
            int voucherId = cart.VoucherId.Value;
            int used = await _db.Vouchers
                .Where(v => v.Id == voucherId && (v.UsageLimit == null || v.UsedCount < v.UsageLimit))
                .ExecuteUpdateAsync(s => s.SetProperty(v => v.UsedCount, v => v.UsedCount + 1));
            if (used == 0)
            {
                await tx.RollbackAsync();
                return PlaceOrderResult.Fail("Mã giảm giá vừa hết lượt sử dụng. Vui lòng bỏ mã hoặc chọn mã khác rồi đặt lại.");
            }
            appliedVoucherCode = cart.VoucherCode;
        }

        // 5d) Tạo đơn: lưu "ảnh chụp" tên/giá từng sách tại thời điểm đặt
        var order = new Order
        {
            Code = await GenerateCodeAsync(now),
            CustomerToken = customerToken,
            ReceiverName = input.ReceiverName,
            ReceiverPhone = input.ReceiverPhone,
            ReceiverEmail = input.ReceiverEmail,
            Province = input.Province,
            District = input.District,
            Ward = input.Ward,
            AddressLine = input.AddressLine,
            Note = input.Note,
            PaymentMethod = PaymentMethod.COD,
            PaymentStatus = PaymentStatus.Unpaid,
            Status = OrderStatus.Pending,
            Subtotal = cart.Subtotal,
            ShippingFee = cart.ShippingFee,
            DiscountAmount = cart.Discount,
            Total = cart.Total,
            VoucherCode = appliedVoucherCode,
            CreatedAt = now
        };
        foreach (var line in cart.Lines)
        {
            order.Items.Add(new OrderItem
            {
                BookId = line.BookId,
                Title = line.Title,
                Sku = line.Sku,
                CoverImageUrl = line.CoverImageUrl,
                UnitPrice = line.UnitPrice,
                Quantity = line.Quantity
            });
        }
        _db.Orders.Add(order);
        await _db.SaveChangesAsync();

        // 5e) Bỏ mã voucher khỏi giỏ (các dòng giỏ đã xóa ở bước 5a)
        await _db.Carts
            .Where(c => c.Id == cart.CartId)
            .ExecuteUpdateAsync(s => s
                .SetProperty(c => c.VoucherCode, (string?)null)
                .SetProperty(c => c.UpdatedAt, now));

        await tx.CommitAsync();
        return PlaceOrderResult.Ok(order);
    }

    // =====================================================================
    //  LỊCH SỬ / CHI TIẾT
    // =====================================================================

    public async Task<OrderPage> GetOrdersAsync(string customerToken, OrderStatus? status, int page, int pageSize)
    {
        var query = _db.Orders.AsNoTracking().Where(o => o.CustomerToken == customerToken);
        if (status.HasValue)
            query = query.Where(o => o.Status == status.Value);
        return await ToPageAsync(query, page, pageSize);
    }

    public Task<Order?> GetOrderAsync(string customerToken, string code)
    {
        var normalized = NormalizeCode(code);
        return _db.Orders
            .AsNoTracking()
            .Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.CustomerToken == customerToken && o.Code == normalized);
    }

    public async Task<CheckoutInput?> GetLastReceiverAsync(string customerToken)
    {
        var last = await _db.Orders
            .AsNoTracking()
            .Where(o => o.CustomerToken == customerToken)
            .OrderByDescending(o => o.CreatedAt).ThenByDescending(o => o.Id)
            .FirstOrDefaultAsync();
        if (last == null) return null;

        return new CheckoutInput
        {
            ReceiverName = last.ReceiverName,
            ReceiverPhone = last.ReceiverPhone,
            ReceiverEmail = last.ReceiverEmail,
            Province = last.Province,
            District = last.District,
            Ward = last.Ward,
            AddressLine = last.AddressLine
        };
    }

    // =====================================================================
    //  HỦY ĐƠN
    // =====================================================================

    public async Task<ServiceResult> CancelByCustomerAsync(string customerToken, string code, string? reason)
    {
        var order = await GetOrderAsync(customerToken, code);
        if (order == null)
            return ServiceResult.Fail("Không tìm thấy đơn hàng.");

        if (order.Status == OrderStatus.Cancelled)
            return ServiceResult.Fail("Đơn hàng này đã được hủy trước đó.");

        if (!OrderStatusRules.CanCustomerCancel(order.Status))
            return ServiceResult.Fail(
                $"Đơn đang ở trạng thái “{order.Status.ToDisplay()}” nên bạn không thể tự hủy. " +
                "Vui lòng liên hệ cửa hàng để được hỗ trợ.");

        return await CancelCoreAsync(order, "Customer", reason);
    }

    /// <summary>
    /// Hủy đơn: đổi trạng thái (chỉ khi trạng thái chưa bị ai đổi), hoàn tồn kho, hoàn lượt voucher — một transaction.
    /// Người gọi đã kiểm tra quyền hủy theo trạng thái.
    /// </summary>
    private async Task<ServiceResult> CancelCoreAsync(Order order, string cancelledBy, string? reason)
    {
        var now = DateTime.UtcNow;
        var cleanReason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();
        if (cleanReason != null && cleanReason.Length > 500) cleanReason = cleanReason[..500];

        var fromStatus = order.Status;
        int orderId = order.Id;

        await using var tx = await _db.Database.BeginTransactionAsync();

        int changed = await _db.Orders
            .Where(o => o.Id == orderId && o.Status == fromStatus)
            .ExecuteUpdateAsync(s => s
                .SetProperty(o => o.Status, OrderStatus.Cancelled)
                .SetProperty(o => o.CancelledAt, (DateTime?)now)
                .SetProperty(o => o.CancelledBy, cancelledBy)
                .SetProperty(o => o.CancelReason, cleanReason));
        if (changed == 0)
        {
            await tx.RollbackAsync();
            return ServiceResult.Fail("Trạng thái đơn hàng vừa được cập nhật. Vui lòng tải lại trang và thử lại.");
        }

        // Hoàn tồn kho (kể cả sách đã xóa mềm)
        foreach (var item in order.Items)
        {
            int bookId = item.BookId;
            int qty = item.Quantity;
            await _db.Books
                .IgnoreQueryFilters()
                .Where(b => b.Id == bookId)
                .ExecuteUpdateAsync(s => s.SetProperty(b => b.StockQuantity, b => b.StockQuantity + qty));
        }

        // Hoàn lượt dùng voucher
        if (!string.IsNullOrEmpty(order.VoucherCode))
        {
            var voucherCode = order.VoucherCode;
            await _db.Vouchers
                .Where(v => v.Code == voucherCode && v.UsedCount > 0)
                .ExecuteUpdateAsync(s => s.SetProperty(v => v.UsedCount, v => v.UsedCount - 1));
        }

        await tx.CommitAsync();
        return ServiceResult.Ok($"Đã hủy đơn {order.Code}.");
    }

    // =====================================================================
    //  QUẢN TRỊ
    // =====================================================================

    public async Task<OrderPage> GetAdminOrdersAsync(OrderStatus? status, string? search, int page, int pageSize)
    {
        var query = _db.Orders.AsNoTracking().AsQueryable();
        if (status.HasValue)
            query = query.Where(o => o.Status == status.Value);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var raw = search.Trim();
            var upper = raw.ToUpperInvariant();
            var lower = raw.ToLowerInvariant();
            query = query.Where(o =>
                o.Code.Contains(upper) ||
                o.ReceiverPhone.Contains(raw) ||
                o.ReceiverName.ToLower().Contains(lower));
        }
        return await ToPageAsync(query, page, pageSize);
    }

    public Task<Order?> GetOrderByIdAsync(int id) =>
        _db.Orders.AsNoTracking().Include(o => o.Items).FirstOrDefaultAsync(o => o.Id == id);

    public async Task<Dictionary<OrderStatus, int>> GetStatusCountsAsync()
    {
        var rows = await _db.Orders
            .GroupBy(o => o.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToListAsync();
        return rows.ToDictionary(r => r.Status, r => r.Count);
    }

    public async Task<ServiceResult> AdminChangeStatusAsync(int orderId, OrderStatus newStatus, string? reason)
    {
        var order = await GetOrderByIdAsync(orderId);
        if (order == null)
            return ServiceResult.Fail("Không tìm thấy đơn hàng.");

        var from = order.Status;

        if (newStatus == OrderStatus.Cancelled)
        {
            if (from == OrderStatus.Cancelled)
                return ServiceResult.Fail("Đơn hàng này đã được hủy trước đó.");
            if (!OrderStatusRules.CanAdminCancel(from))
                return ServiceResult.Fail($"Không thể hủy đơn ở trạng thái “{from.ToDisplay()}”. Chỉ hủy được đơn Chờ xác nhận hoặc Đã xác nhận.");
            return await CancelCoreAsync(order, "Admin", reason);
        }

        if (!OrderStatusRules.CanTransition(from, newStatus))
            return ServiceResult.Fail($"Không thể chuyển đơn từ “{from.ToDisplay()}” sang “{newStatus.ToDisplay()}”.");

        var now = DateTime.UtcNow;
        var query = _db.Orders.Where(o => o.Id == orderId && o.Status == from);

        int changed = newStatus switch
        {
            OrderStatus.Confirmed => await query.ExecuteUpdateAsync(s => s
                .SetProperty(o => o.Status, OrderStatus.Confirmed)
                .SetProperty(o => o.ConfirmedAt, (DateTime?)now)),

            OrderStatus.Shipping => await query.ExecuteUpdateAsync(s => s
                .SetProperty(o => o.Status, OrderStatus.Shipping)
                .SetProperty(o => o.ShippedAt, (DateTime?)now)),

            // COD: giao thành công = đã thu tiền
            OrderStatus.Delivered => await query.ExecuteUpdateAsync(s => s
                .SetProperty(o => o.Status, OrderStatus.Delivered)
                .SetProperty(o => o.DeliveredAt, (DateTime?)now)
                .SetProperty(o => o.PaymentStatus, PaymentStatus.Paid)
                .SetProperty(o => o.PaidAt, (DateTime?)now)),

            _ => 0
        };

        if (changed == 0)
            return ServiceResult.Fail("Trạng thái đơn hàng vừa được cập nhật. Vui lòng tải lại trang và thử lại.");

        return ServiceResult.Ok($"Đơn {order.Code}: {from.ToDisplay()} → {newStatus.ToDisplay()}.");
    }

    // =====================================================================
    //  HELPER
    // =====================================================================

    private static string NormalizeCode(string? code) => (code ?? string.Empty).Trim().ToUpperInvariant();

    private static async Task<OrderPage> ToPageAsync(IQueryable<Order> query, int page, int pageSize)
    {
        pageSize = Math.Max(1, pageSize);
        int total = await query.CountAsync();
        int totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
        page = Math.Clamp(page, 1, totalPages);

        var items = await query
            .Include(o => o.Items)
            .OrderByDescending(o => o.CreatedAt).ThenByDescending(o => o.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return new OrderPage { Items = items, TotalCount = total, Page = page, PageSize = pageSize };
    }

    /// <summary>Mã đơn dạng BU20261119-K7M2Q (ngày theo giờ VN + 5 ký tự ngẫu nhiên), đảm bảo không trùng.</summary>
    private async Task<string> GenerateCodeAsync(DateTime nowUtc)
    {
        var date = nowUtc.ToVietnamTime().ToString("yyyyMMdd", CultureInfo.InvariantCulture);
        for (int attempt = 0; attempt < 20; attempt++)
        {
            var suffix = new string(Enumerable.Range(0, 5)
                .Select(_ => CodeAlphabet[Random.Shared.Next(CodeAlphabet.Length)])
                .ToArray());
            var code = $"BU{date}-{suffix}";
            if (!await _db.Orders.AnyAsync(o => o.Code == code))
                return code;
        }
        throw new InvalidOperationException("Không tạo được mã đơn hàng duy nhất.");
    }
}
