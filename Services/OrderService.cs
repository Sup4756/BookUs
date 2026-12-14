using System.ComponentModel.DataAnnotations;
using System.Data;
using System.Security.Cryptography;
using System.Text.Json;
using BookUs.Data;
using BookUs.Models;
using BookUs.Security;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;

namespace BookUs.Services;

public class OrderService(ApplicationDbContext db, CurrentActor actor, IDataProtectionProvider protection, IConfiguration config)
{
    private readonly IDataProtector tickets = protection.CreateProtector("BookUs.Checkout.v1");

    public async Task<string> MakeTicketAsync(Cart cart)
    {
        var user = await actor.RequireUserAsync();
        if (cart.UserId != user.Id || cart.Items.Count == 0) throw new InvalidOperationException("Giỏ hàng trống hoặc không thuộc tài khoản.");
        var ticket = new CheckoutTicket(user.Id, Guid.NewGuid().ToString("N"), DateTime.UtcNow,
            cart.Items.OrderBy(x => x.BookId).Select(x => new CheckoutLine(x.BookId, x.Quantity, x.Book.SalePrice)).ToArray());
        return tickets.Protect(JsonSerializer.Serialize(ticket));
    }

    public async Task<Order> CreateAsync(CheckoutInput input)
    {
        Validator.ValidateObject(input, new ValidationContext(input), true);
        if (string.IsNullOrWhiteSpace(input.ReceiverName) || string.IsNullOrWhiteSpace(input.ReceiverPhone) ||
            string.IsNullOrWhiteSpace(input.Address) || input.Method is not ("COD" or "VNPAY" or "VNPAYDEMO"))
            throw new InvalidOperationException("Thông tin giao hàng hoặc phương thức thanh toán không hợp lệ.");
        var user = await actor.RequireUserAsync();
        CheckoutTicket ticket;
        try { ticket = JsonSerializer.Deserialize<CheckoutTicket>(tickets.Unprotect(input.Ticket))!; }
        catch (Exception ex) when (ex is CryptographicException or JsonException or ArgumentException)
        { throw new InvalidOperationException("Phiên checkout không hợp lệ; vui lòng mở lại giỏ."); }
        if (ticket is null || ticket.UserId != user.Id || !Guid.TryParseExact(ticket.Code, "N", out _) ||
            ticket.Lines.Length == 0) throw new InvalidOperationException("Phiên checkout không hợp lệ.");
        var prior = await db.Orders.Include(x => x.Items).SingleOrDefaultAsync(x => x.Code == ticket.Code);
        if (prior is not null) return MatchRetry(prior, input, ticket);
        if (DateTime.UtcNow - ticket.IssuedAt > TimeSpan.FromHours(2))
            throw new InvalidOperationException("Phiên checkout đã hết hạn; vui lòng rà soát lại giỏ.");
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        try
        {
            var cart = await db.Carts.IgnoreQueryFilters().Include(x => x.Items).ThenInclude(x => x.Book)
                .SingleOrDefaultAsync(x => x.UserId == user.Id && x.State == "Active");
            if (cart is null || cart.Items.Count != ticket.Lines.Length ||
                !cart.Items.OrderBy(x => x.BookId).Select(x => new CheckoutLine(x.BookId, x.Quantity, x.Book.SalePrice)).SequenceEqual(ticket.Lines))
                throw new InvalidOperationException("Giỏ hoặc giá đã thay đổi; vui lòng rà soát lại trước khi đặt.");
            var account = await db.PointAccounts.SingleAsync(x => x.UserId == user.Id);
            var subtotal = cart.Items.Sum(x => x.Book.SalePrice * x.Quantity);
            var discount = PaymentRules.Discount(subtotal, input.UsedPoints, account.Balance);
            var code = input.DiscountCode?.Trim().ToUpperInvariant();
            var couponDiscount = Math.Min(await QuoteDiscountAsync(code, subtotal), subtotal - discount);
            var shipping = config.GetValue<decimal>("Checkout:ShippingFee", 25000m);
            if (shipping < 0 || shipping != decimal.Truncate(shipping))
                throw new InvalidOperationException("Phí giao hàng chưa được cấu hình hợp lệ.");
            var order = new Order
            {
                Code = ticket.Code, UserId = user.Id, ReceiverName = input.ReceiverName.Trim(),
                ReceiverPhone = input.ReceiverPhone.Trim(), ReceiverEmail = input.ReceiverEmail?.Trim(),
                AddressSnapshot = input.Address.Trim(), Note = input.Note?.Trim(), PaymentMethod = input.Method,
                Subtotal = subtotal, ShippingFee = shipping, UsedPoints = input.UsedPoints,
                PointDiscountAmount = discount, DiscountCode = string.IsNullOrEmpty(code) ? null : code,
                CouponDiscountAmount = couponDiscount, TotalAmount = subtotal + shipping - discount - couponDiscount
            };
            foreach (var item in cart.Items)
            {
                if (item.Quantity <= 0 || item.Book.IsDeleted || !item.Book.IsForSale ||
                    await db.Books.Where(x => x.Id == item.BookId && x.StockQuantity >= item.Quantity)
                        .ExecuteUpdateAsync(x => x.SetProperty(b => b.StockQuantity, b => b.StockQuantity - item.Quantity)) != 1)
                    throw new InvalidOperationException("Sách ngừng bán hoặc không đủ tồn; đơn chưa được tạo.");
                order.Items.Add(new OrderItem
                {
                    BookId = item.BookId, Quantity = item.Quantity, UnitPriceSnapshot = item.Book.SalePrice,
                    TitleSnapshot = item.Book.Title, SkuSnapshot = item.Book.SKU
                });
            }
            db.Orders.Add(order);
            await db.SaveChangesAsync();
            if (order.UsedPoints > 0) ApplyPoints(account, order, "Redeem", -order.UsedPoints, user.Id);
            db.OrderStatusHistories.Add(new OrderStatusHistory { OrderId = order.Id, ActorUserId = user.Id, ToStatus = "Pending" });
            db.CartItems.RemoveRange(cart.Items);
            await db.SaveChangesAsync();
            await tx.CommitAsync();
            return order;
        }
        catch (DbUpdateException)
        {
            await tx.RollbackAsync();
            db.ChangeTracker.Clear();
            var existing = await db.Orders.Include(x => x.Items).SingleOrDefaultAsync(x => x.Code == ticket.Code);
            if (existing is not null) return MatchRetry(existing, input, ticket);
            throw;
        }
    }

    private static Order MatchRetry(Order order, CheckoutInput input, CheckoutTicket ticket)
    {
        if (order.UserId != ticket.UserId || order.ReceiverName != input.ReceiverName.Trim() ||
            order.ReceiverPhone != input.ReceiverPhone.Trim() || order.ReceiverEmail != input.ReceiverEmail?.Trim() ||
            order.AddressSnapshot != input.Address.Trim() || order.Note != input.Note?.Trim() ||
            order.PaymentMethod != input.Method || order.UsedPoints != input.UsedPoints ||
            order.DiscountCode != (string.IsNullOrWhiteSpace(input.DiscountCode) ? null : input.DiscountCode.Trim().ToUpperInvariant()) ||
            !order.Items.OrderBy(x => x.BookId).Select(x => new CheckoutLine(x.BookId, x.Quantity, x.UnitPriceSnapshot)).SequenceEqual(ticket.Lines))
            throw new InvalidOperationException("Mã checkout đã dùng với nội dung khác; vui lòng mở phiên checkout mới.");
        return order;
    }

    public async Task<decimal> QuoteDiscountAsync(string? code, decimal subtotal)
    {
        if (string.IsNullOrWhiteSpace(code)) return 0;
        code = code.Trim().ToUpperInvariant();
        var coupon = await db.DiscountCodes.AsNoTracking().SingleOrDefaultAsync(x => x.Code == code && x.IsActive);
        if (coupon is null) throw new InvalidOperationException("Mã giảm giá không tồn tại hoặc đã ngừng áp dụng.");
        if (subtotal < coupon.MinimumSubtotal)
            throw new InvalidOperationException($"Mã này áp dụng cho tiền sách từ {coupon.MinimumSubtotal:N0}đ.");
        return Math.Min(decimal.Floor(subtotal * coupon.Percent / 100m), coupon.MaximumDiscount);
    }

    public async Task RequestCancelAsync(long orderId, string reason)
    {
        var user = await actor.RequireUserAsync();
        if (string.IsNullOrWhiteSpace(reason) || reason.Length > 500) throw new InvalidOperationException("Nhập lý do hủy, tối đa 500 ký tự.");
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var order = await db.Orders.SingleOrDefaultAsync(x => x.Id == orderId && x.UserId == user.Id)
            ?? throw new UnauthorizedAccessException();
        if (order.OrderStatus != "Pending") throw new InvalidOperationException("Chỉ yêu cầu hủy khi đơn Chờ xác nhận.");
        if (!await db.CancellationRequests.AnyAsync(x => x.OrderId == orderId && x.Status == "Pending"))
            db.CancellationRequests.Add(new CancellationRequest { OrderId = orderId, RequestedByUserId = user.Id, RequestReason = reason.Trim() });
        await db.SaveChangesAsync();
        await tx.CommitAsync();
    }

    public async Task MoveAsync(long orderId, int version, string next, bool confirmCod, string reason)
    {
        var staff = await actor.RequireOrdersAsync();
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var order = await db.Orders.Include(x => x.Items).SingleOrDefaultAsync(x => x.Id == orderId)
            ?? throw new InvalidOperationException("Không tìm thấy đơn.");
        if (order.Version != version) throw new InvalidOperationException("Đơn đã thay đổi; hãy tải lại.");
        if (next == "Cancelled")
        {
            await CancelCoreAsync(order, staff.Id, reason, null);
            await db.SaveChangesAsync();
            await tx.CommitAsync();
            return;
        }
        var from = order.OrderStatus;
        if (!((from == "Pending" && next == "Preparing") || (from == "Preparing" && next == "Shipping") ||
              (from == "Shipping" && next == "Completed")))
            throw new InvalidOperationException("Không được nhảy trạng thái đơn.");
        if (next == "Preparing" && !PaymentRules.CanPrepare(order.PaymentMethod, order.PaymentStatus))
            throw new InvalidOperationException("Đơn VNPAY phải thanh toán trước khi chuẩn bị.");
        if (next == "Shipping" && await db.CancellationRequests.AnyAsync(x => x.OrderId == order.Id && x.Status == "Pending"))
            throw new InvalidOperationException("Cần xử lý yêu cầu hủy trước khi giao.");
        if (next == "Completed")
        {
            if (!PaymentRules.CanComplete(order.PaymentMethod, order.PaymentStatus, confirmCod))
                throw new InvalidOperationException("Chưa đủ điều kiện thanh toán; COD cần xác nhận đã giao và thu tiền.");
            if (order.PaymentMethod == "COD")
            {
                order.PaymentStatus = "Paid";
                db.PaymentTransactions.Add(new PaymentTransaction
                {
                    OrderId = order.Id, Method = "COD", MerchantReference = "COD-" + order.Code,
                    Amount = order.TotalAmount, Status = "Succeeded", VerifiedAt = DateTime.UtcNow, ConfirmedByUserId = staff.Id
                });
            }
            var earned = checked((long)decimal.Floor((order.Subtotal - order.PointDiscountAmount - order.CouponDiscountAmount) / order.EarnVndPerPoint));
            if (earned > 0 && !await db.PointTransactions.AnyAsync(x => x.OrderId == order.Id && x.Kind == "Earn"))
                ApplyPoints(await db.PointAccounts.SingleAsync(x => x.UserId == order.UserId), order, "Earn", earned, staff.Id);
        }
        ChangeStatus(order, next, staff.Id, reason);
        await db.SaveChangesAsync();
        await tx.CommitAsync();
    }

    public async Task DecideCancelAsync(long requestId, bool accept, string reason)
    {
        var staff = await actor.RequireOrdersAsync();
        if (string.IsNullOrWhiteSpace(reason) || reason.Length > 500) throw new InvalidOperationException("Nhập lý do xử lý, tối đa 500 ký tự.");
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var request = await db.CancellationRequests.SingleAsync(x => x.Id == requestId);
        if (request.Status != "Pending") return;
        var order = await db.Orders.Include(x => x.Items).SingleAsync(x => x.Id == request.OrderId);
        if (accept) await CancelCoreAsync(order, staff.Id, reason, request.Id);
        request.Status = accept ? "Accepted" : "Rejected";
        request.HandledByUserId = staff.Id;
        request.HandledAt = DateTime.UtcNow;
        request.HandlingReason = reason.Trim();
        request.Version++;
        await db.SaveChangesAsync();
        await tx.CommitAsync();
    }


    private async Task CancelCoreAsync(Order order, string actorId, string reason, long? requestId)
    {
        if (string.IsNullOrWhiteSpace(reason) || reason.Length > 500)
            throw new InvalidOperationException("Nhập lý do hủy, tối đa 500 ký tự.");

            if (order.OrderStatus is not ("Pending" or "Preparing"))
                throw new InvalidOperationException("Chỉ hủy trước khi giao.");
            foreach (var item in order.Items)
                await db.Books.IgnoreQueryFilters().Where(x => x.Id == item.BookId)
                    .ExecuteUpdateAsync(x => x.SetProperty(b => b.StockQuantity, b => b.StockQuantity + item.Quantity));
            if (order.UsedPoints > 0)
                ApplyPoints(await db.PointAccounts.SingleAsync(x => x.UserId == order.UserId), order, "RestoreRedeem", order.UsedPoints, actorId);
            var received = await db.PaymentTransactions.Where(x => x.OrderId == order.Id && x.Status == "Succeeded").ToListAsync();
            foreach (var payment in received)
                if (!await db.RefundCases.AnyAsync(x => x.PaymentTransactionId == payment.Id))
                    db.RefundCases.Add(new RefundCase { OrderId = order.Id, PaymentTransactionId = payment.Id,
                        CancellationRequestId = requestId, Amount = payment.Amount, Reason = "Đơn đã hủy" });
            order.PaymentStatus = received.Count > 0 ? "RefundRequired" : "Unpaid";
            ChangeStatus(order, "Cancelled", actorId, reason);
        if (requestId is null)
            foreach (var pending in await db.CancellationRequests.Where(x => x.OrderId == order.Id && x.Status == "Pending").ToListAsync())
            {
                pending.Status = "Accepted"; pending.HandledByUserId = actorId;
                pending.HandledAt = DateTime.UtcNow; pending.HandlingReason = reason.Trim(); pending.Version++;
            }
    }

    private void ApplyPoints(PointAccount account, Order order, string kind, long delta, string actorId)
    {
        account.Balance = checked(account.Balance + delta);
        if (account.Balance < 0) throw new InvalidOperationException("Số dư điểm không đủ.");
        account.Version++;
        account.UpdatedAt = DateTime.UtcNow;
        db.PointTransactions.Add(new PointTransaction
        {
            UserId = account.UserId, OrderId = order.Id, Kind = kind, Delta = delta, BalanceAfter = account.Balance, ActorUserId = actorId
        });
    }
    private void ChangeStatus(Order order, string next, string actorId, string? reason)
    {
        if (reason?.Length > 500) throw new InvalidOperationException("Lý do tối đa 500 ký tự.");
        db.OrderStatusHistories.Add(new OrderStatusHistory
        {
            OrderId = order.Id, ActorUserId = actorId, FromStatus = order.OrderStatus, ToStatus = next, Reason = reason
        });
        order.OrderStatus = next;
        order.UpdatedAt = DateTime.UtcNow;
        order.Version++;
    }
}

