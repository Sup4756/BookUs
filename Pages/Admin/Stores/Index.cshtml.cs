using BookUs.Data;
using BookUs.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace BookUs.Pages.Admin.Stores;

public class IndexModel(ApplicationDbContext db) : PageModel
{
    public List<BookStore> Stores { get; private set; } = [];
    public List<Book> Books { get; private set; } = [];
    public List<StoreStock> Stocks { get; private set; } = [];
    public List<StockMovement> Movements { get; private set; } = [];
    [TempData] public string? Notice { get; set; }
    [TempData] public string? Error { get; set; }
    public async Task OnGetAsync()
    {
        Stores = await db.BookStores.AsNoTracking().OrderBy(s => s.Name).ToListAsync();
        Books = await db.Books.IgnoreQueryFilters().AsNoTracking().OrderBy(b => b.Title).ToListAsync();
        Stocks = await db.StoreStocks.AsNoTracking().ToListAsync();
        Movements = await db.StockMovements.AsNoTracking().OrderByDescending(m => m.Id).Take(100).ToListAsync();
    }
    public async Task<IActionResult> OnPostStoreAsync(string name, string address)
    {
        name = name?.Trim() ?? "";
        if (name.Length is < 1 or > 150 || (address?.Length ?? 0) > 500) Error = "Thông tin cửa hàng không hợp lệ.";
        else if (await db.BookStores.AnyAsync(s => s.Name == name)) Error = "Cửa hàng đã tồn tại.";
        else { db.BookStores.Add(new BookStore { Name = name, Address = address?.Trim() ?? "" }); await db.SaveChangesAsync(); Notice = "Đã thêm cửa hàng."; }
        return RedirectToPage();
    }
    public async Task<IActionResult> OnPostAdjustAsync(int storeId, int bookId, int change, string reason)
    {
        if (change == 0 || change is < -100000 or > 100000 || string.IsNullOrWhiteSpace(reason) || reason.Length > 200 ||
            !await db.BookStores.AnyAsync(s => s.Id == storeId))
        { Error = "Điều chỉnh kho không hợp lệ."; return RedirectToPage(); }
        await using var tx = await db.Database.BeginTransactionAsync();
        var book = await db.Books.IgnoreQueryFilters().FirstOrDefaultAsync(b => b.Id == bookId);
        if (book is null) { Error = "Không tìm thấy sách."; return RedirectToPage(); }
        var stock = await db.StoreStocks.FirstOrDefaultAsync(s => s.StoreId == storeId && s.BookId == bookId);
        if (stock is null) { stock = new StoreStock { StoreId = storeId, BookId = bookId }; db.StoreStocks.Add(stock); }
        if (stock.Quantity + change < 0 || book.StockQuantity + change < 0) { Error = "Tồn kho không đủ để xuất."; return RedirectToPage(); }
        stock.Quantity += change;
        book.StockQuantity += change;
        db.StockMovements.Add(new StockMovement { StoreId = storeId, BookId = bookId, Change = change, Reason = reason.Trim() });
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        Notice = "Đã điều chỉnh tồn kho.";
        return RedirectToPage();
    }
}
