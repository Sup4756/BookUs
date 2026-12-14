using System.Data;
using BookUs.Data;
using BookUs.Models;
using BookUs.Security;
using Microsoft.EntityFrameworkCore;

namespace BookUs.Services;

public class InventoryService(ApplicationDbContext db, CurrentActor actor)
{
    public async Task AdjustAsync(int bookId, int delta, string reason)
    {
        var admin = await actor.RequireAdminAsync();
        if (delta == 0 || string.IsNullOrWhiteSpace(reason) || reason.Length > 500)
            throw new InvalidOperationException("Nhập số điều chỉnh khác 0 và lý do tối đa 500 ký tự.");
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var book = await db.Books.IgnoreQueryFilters().SingleOrDefaultAsync(x => x.Id == bookId)
            ?? throw new InvalidOperationException("Không tìm thấy sách.");
        int after;
        try { after = checked(book.StockQuantity + delta); }
        catch (OverflowException) { throw new InvalidOperationException("Số tồn sau điều chỉnh không hợp lệ."); }
        if (after < 0 || after > 1000000) throw new InvalidOperationException("Số tồn sau điều chỉnh phải từ 0 đến 1.000.000.");
        var before = book.StockQuantity;
        book.StockQuantity = after;
        db.InventoryAdjustments.Add(new InventoryAdjustment
        {
            BookId = bookId, ActorUserId = admin.Id, BeforeQuantity = before,
            Delta = delta, AfterQuantity = after, Reason = reason.Trim()
        });
        await db.SaveChangesAsync();
        await tx.CommitAsync();
    }
}
