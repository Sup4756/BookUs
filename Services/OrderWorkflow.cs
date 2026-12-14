using BookUs.Data;
using BookUs.Models;
using Microsoft.EntityFrameworkCore;

namespace BookUs.Services;

public static class OrderWorkflow
{
    public static async Task<int> PlaceAsync(ApplicationDbContext db, string userId, int bookId, int? editionId, int quantity, string address)
    {
        if (quantity < 1 || quantity > 100) throw new InvalidOperationException("Số lượng không hợp lệ.");
        if (string.IsNullOrWhiteSpace(address)) throw new InvalidOperationException("Vui lòng nhập địa chỉ giao hàng.");
        await using var tx = await db.Database.BeginTransactionAsync();
        var book = await db.Books.FirstOrDefaultAsync(b => b.Id == bookId)
            ?? throw new InvalidOperationException("Không tìm thấy sách.");
        BookEdition? edition = null;
        if (editionId.HasValue)
            edition = await db.BookEditions.FirstOrDefaultAsync(e => e.Id == editionId && e.BookId == bookId)
                ?? throw new InvalidOperationException("Không tìm thấy phiên bản sách.");
        if (edition is null && book.StockQuantity < quantity || edition is not null && edition.StockQuantity < quantity)
            throw new InvalidOperationException("Số lượng tồn kho không đủ.");
        if (edition is null) book.StockQuantity -= quantity;
        else edition.StockQuantity -= quantity;
        var price = edition?.Price ?? book.SalePrice;
        var order = new SaleOrder { UserId = userId, Total = price * quantity, ShippingAddress = address.Trim() };
        db.SaleOrders.Add(order);
        if (!await db.CustomerAddresses.AnyAsync(a => a.UserId == userId && a.Line == address.Trim()))
            db.CustomerAddresses.Add(new CustomerAddress { UserId = userId, Line = address.Trim(), Recipient = "", Phone = "" });
        await db.SaveChangesAsync();
        db.SaleOrderItems.Add(new SaleOrderItem { OrderId = order.Id, BookId = bookId, EditionId = editionId, Quantity = quantity, UnitPrice = price });
        db.PaymentTransactions.Add(new PaymentTransaction { OrderId = order.Id, Amount = order.Total, Type = "Payment", Status = "Pending" });
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return order.Id;
    }

    public static async Task ChangeStatusAsync(ApplicationDbContext db, int id, string action, string? tracking = null)
    {
        await using var tx = await db.Database.BeginTransactionAsync();
        var order = await db.SaleOrders.FindAsync(id) ?? throw new InvalidOperationException("Không tìm thấy đơn hàng.");
        switch (action)
        {
            case "confirm" when order.Status == "Pending":
                order.Status = "Confirmed";
                break;
            case "ship" when order.Status == "Confirmed":
                if (string.IsNullOrWhiteSpace(tracking)) throw new InvalidOperationException("Vui lòng nhập mã vận đơn.");
                order.TrackingCode = tracking.Trim();
                order.Status = "Shipping";
                break;
            case "complete" when order.Status is "Confirmed" or "Shipping":
                order.Status = "Completed";
                order.CompletedAt = DateTime.UtcNow;
                if (!order.PointsGranted)
                {
                    db.PointEntries.Add(new PointEntry { UserId = order.UserId, OrderId = id, Change = (int)(order.Total / 10000m), Reason = "Đơn hàng hoàn tất" });
                    order.PointsGranted = true;
                }
                var payment = await db.PaymentTransactions.FirstOrDefaultAsync(p => p.OrderId == id && p.Type == "Payment");
                if (payment is not null) payment.Status = "Paid";
                break;
            case "cancel" when order.Status is "Pending" or "Confirmed":
                order.Status = "Cancelled";
                foreach (var item in await db.SaleOrderItems.Where(i => i.OrderId == id).ToListAsync())
                {
                    if (item.EditionId.HasValue)
                    {
                        var edition = await db.BookEditions.FindAsync(item.EditionId.Value);
                        if (edition is not null) edition.StockQuantity += item.Quantity;
                    }
                    else
                    {
                        var book = await db.Books.IgnoreQueryFilters().FirstOrDefaultAsync(b => b.Id == item.BookId);
                        if (book is not null) book.StockQuantity += item.Quantity;
                    }
                }
                break;
            default: throw new InvalidOperationException("Chuyển trạng thái không hợp lệ.");
        }
        await db.SaveChangesAsync();
        await tx.CommitAsync();
    }

    public static async Task ProcessReturnAsync(ApplicationDbContext db, int id, string action)
    {
        await using var tx = await db.Database.BeginTransactionAsync();
        var request = await db.ReturnRequests.FindAsync(id) ?? throw new InvalidOperationException("Không tìm thấy yêu cầu đổi/trả.");
        if (action == "approve" && request.Status == "Pending") request.Status = "Approved";
        else if (action == "reject" && request.Status == "Pending") request.Status = "Rejected";
        else if (action == "complete" && request.Status == "Approved")
        {
            var item = await db.SaleOrderItems.FindAsync(request.OrderItemId) ?? throw new InvalidOperationException("Không tìm thấy sản phẩm trong đơn.");
            var order = await db.SaleOrders.FindAsync(item.OrderId) ?? throw new InvalidOperationException("Không tìm thấy đơn hàng.");
            if (item.EditionId.HasValue)
            {
                var edition = await db.BookEditions.FindAsync(item.EditionId.Value);
                if (edition is not null) edition.StockQuantity += request.Quantity;
            }
            else
            {
                var book = await db.Books.IgnoreQueryFilters().FirstOrDefaultAsync(b => b.Id == item.BookId);
                if (book is not null) book.StockQuantity += request.Quantity;
            }
            var refund = item.UnitPrice * request.Quantity;
            db.PaymentTransactions.Add(new PaymentTransaction { OrderId = order.Id, Amount = refund, Type = "Refund", Status = "Pending" });
            var points = (int)(refund / 10000m);
            if (points > 0) db.PointEntries.Add(new PointEntry { UserId = order.UserId, OrderId = order.Id, Change = -points, Reason = "Hoàn trả sách" });
            request.Status = "Completed";
        }
        else throw new InvalidOperationException("Chuyển trạng thái không hợp lệ.");
        await db.SaveChangesAsync();
        await tx.CommitAsync();
    }
}
