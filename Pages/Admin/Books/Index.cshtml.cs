using BookUs.Data;
using BookUs.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace BookUs.Pages.Admin.Books;

public class IndexModel : PageModel
{
    private readonly ApplicationDbContext _db;

    public IndexModel(ApplicationDbContext db) => _db = db;

    // Filters
    [BindProperty(SupportsGet = true)] public string? Q          { get; set; }
    [BindProperty(SupportsGet = true)] public int?    CategoryId { get; set; }
    [BindProperty(SupportsGet = true)] public string? Status     { get; set; } = "all";
    private const int BatchSize = 10;
    public int TotalCount { get; set; }

    // Stats
    public int TotalBooks      { get; set; }
    public int TotalOutOfStock { get; set; }
    public int TotalLowStock   { get; set; }
    public int TotalDeleted    { get; set; }

    // Output
    public List<Book> Books { get; set; } = new();
    public List<Category> Categories { get; set; } = new();

    [TempData] public string? SuccessMessage { get; set; }
    [TempData] public string? ErrorMessage   { get; set; }

    public async Task OnGetAsync()
    {
        // Danh mục cho filter dropdown
        Categories = await _db.Categories
            .OrderBy(c => c.Name)
            .ToListAsync();

        // Thống kê toàn bộ kho (bỏ qua query filter)
        var stats = await _db.Books
            .IgnoreQueryFilters()
            .GroupBy(b => 1)
            .Select(g => new
            {
                Selling = g.Count(b => !b.IsDeleted && b.IsForSale),
                Empty = g.Count(b => !b.IsDeleted && b.IsForSale && b.StockQuantity == 0),
                Low = g.Count(b => !b.IsDeleted && b.IsForSale && b.StockQuantity > 0 && b.StockQuantity <= 10),
                Hidden = g.Count(b => b.IsDeleted)
            }).SingleOrDefaultAsync();
        TotalBooks = stats?.Selling ?? 0;
        TotalOutOfStock = stats?.Empty ?? 0;
        TotalLowStock = stats?.Low ?? 0;
        TotalDeleted = stats?.Hidden ?? 0;

        var query = FilteredBooks();
        TotalCount = await query.CountAsync();
        Books = await query.OrderByDescending(b => b.Id).Take(BatchSize).ToListAsync();
        ViewData["Title"] = "Quản lý sách";
    }

    public async Task<IActionResult> OnGetMoreAsync(int beforeId)
    {
        if (beforeId <= 0) return BadRequest();
        Books = await FilteredBooks().Where(x => x.Id < beforeId)
            .OrderByDescending(x => x.Id).Take(BatchSize).ToListAsync();
        return Partial("_BookRows", Books);
    }

    private IQueryable<Book> FilteredBooks()
    {
        var query = _db.Books
            .IgnoreQueryFilters().AsNoTracking()
            .Include(b => b.Publisher)
            .Include(b => b.BookAuthors).ThenInclude(ba => ba.Author)
            .AsQueryable();

        // Tìm kiếm
        if (!string.IsNullOrWhiteSpace(Q))
        {
            var q = Q.Trim().ToLower();
            query = query.Where(b =>
                b.Title.ToLower().Contains(q) ||
                (b.ISBN != null && b.ISBN.Contains(q)) ||
                (b.SKU != null && b.SKU.ToLower().Contains(q)));
        }

        // Lọc danh mục
        if (CategoryId.HasValue)
        {
            query = query.Where(b => b.BookCategories.Any(bc => bc.CategoryId == CategoryId));
        }

        // Lọc trạng thái
        query = Status switch
        {
            "active"  => query.Where(b => !b.IsDeleted && b.IsForSale && b.StockQuantity > 0),
            "low"     => query.Where(b => !b.IsDeleted && b.IsForSale && b.StockQuantity > 0 && b.StockQuantity <= 10),
            "out"     => query.Where(b => !b.IsDeleted && b.IsForSale && b.StockQuantity == 0),
            "paused"  => query.Where(b => !b.IsDeleted && !b.IsForSale),
            "deleted" => query.Where(b => b.IsDeleted),
            _         => query
        };

        return query;
    }

    // Xóa mềm (Soft Delete)
    public async Task<IActionResult> OnPostSoftDeleteAsync(int id)
    {
        var book = await _db.Books.IgnoreQueryFilters().FirstOrDefaultAsync(b => b.Id == id);
        if (book == null)
        {
            ErrorMessage = "Không tìm thấy cuốn sách yêu cầu.";
            return RedirectToPage();
        }

        book.IsDeleted = true;
        await _db.SaveChangesAsync();
        SuccessMessage = $"Đã ẩn sách \"{book.Title}\" khỏi cửa hàng.";
        return RedirectToPage(new { Q, CategoryId, Status });
    }

    // Khôi phục sách đã xóa mềm
    public async Task<IActionResult> OnPostRestoreAsync(int id)
    {
        var book = await _db.Books.IgnoreQueryFilters().FirstOrDefaultAsync(b => b.Id == id);
        if (book == null)
        {
            ErrorMessage = "Không tìm thấy cuốn sách yêu cầu.";
            return RedirectToPage();
        }

        book.IsDeleted = false;
        await _db.SaveChangesAsync();
        SuccessMessage = $"Đã khôi phục sách \"{book.Title}\" thành công!";
        return RedirectToPage(new { Q, CategoryId, Status });
    }

    // Legacy handler remains safe for old forms; books are always soft-deleted.
    public async Task<IActionResult> OnPostDeletePermanentAsync(int id)
    {
        var book = await _db.Books.IgnoreQueryFilters().FirstOrDefaultAsync(b => b.Id == id);
        if (book == null)
        {
            ErrorMessage = "Không tìm thấy cuốn sách.";
            return RedirectToPage();
        }

        book.IsDeleted = true;
        book.IsForSale = false;
        await _db.SaveChangesAsync();
        SuccessMessage = $"Đã ẩn cuốn sách \"{book.Title}\"; giữ lịch sử và liên kết dữ liệu.";
        return RedirectToPage(new { Q, CategoryId, Status });
    }
}
