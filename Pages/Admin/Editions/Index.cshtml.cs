using BookUs.Data;
using BookUs.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace BookUs.Pages.Admin.Editions;

public class IndexModel(ApplicationDbContext db) : PageModel
{
    public List<BookEdition> Editions { get; private set; } = [];
    public List<Book> Books { get; private set; } = [];
    [TempData] public string? Notice { get; set; }
    [TempData] public string? Error { get; set; }
    public async Task OnGetAsync()
    {
        Editions = await db.BookEditions.AsNoTracking().OrderBy(e => e.BookId).ToListAsync();
        Books = await db.Books.IgnoreQueryFilters().AsNoTracking().OrderBy(b => b.Title).ToListAsync();
    }
    public async Task<IActionResult> OnPostSaveAsync(int? id, int bookId, string name, string? format, decimal price, int stockQuantity, string? imageUrl)
    {
        name = name?.Trim() ?? "";
        if (!await db.Books.IgnoreQueryFilters().AnyAsync(b => b.Id == bookId) || name.Length is < 1 or > 100 || format?.Length > 30 || price < 0 || stockQuantity < 0 || imageUrl?.Length > 500)
            Error = "Thông tin phiên bản không hợp lệ.";
        else
        {
            var edition = id.HasValue ? await db.BookEditions.FindAsync(id.Value) : null;
            if (id.HasValue && edition is null) Error = "Không tìm thấy phiên bản.";
            else if (edition is not null && await db.SaleOrderItems.AnyAsync(i => i.EditionId == id) && (edition.BookId != bookId || edition.StockQuantity != stockQuantity))
                Error = "Phiên bản đã có đơn hàng; không thể đổi sách hoặc sửa tồn kho trực tiếp.";
            else
            {
                edition ??= new BookEdition();
                if (!id.HasValue) db.BookEditions.Add(edition);
                edition.BookId = bookId; edition.Name = name; edition.Format = format?.Trim(); edition.Price = price; edition.StockQuantity = stockQuantity; edition.ImageUrl = imageUrl?.Trim();
                await db.SaveChangesAsync(); Notice = "Đã lưu phiên bản sách.";
            }
        }
        return RedirectToPage();
    }
    public async Task<IActionResult> OnPostDeleteAsync(int id)
    {
        var edition = await db.BookEditions.FindAsync(id);
        if (edition is null) Error = "Không tìm thấy phiên bản.";
        else if (await db.SaleOrderItems.AnyAsync(i => i.EditionId == id)) Error = "Không thể xóa phiên bản đã có đơn hàng.";
        else { db.BookEditions.Remove(edition); await db.SaveChangesAsync(); Notice = "Đã xóa phiên bản."; }
        return RedirectToPage();
    }
}
