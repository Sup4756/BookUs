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
    [BindProperty(SupportsGet = true)] public string  Status     { get; set; } = "all";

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
        var allBooks = await _db.Books
            .IgnoreQueryFilters()
            .Select(b => new { b.IsDeleted, b.StockQuantity })
            .ToListAsync();

        TotalBooks      = allBooks.Count(b => !b.IsDeleted);
        TotalOutOfStock = allBooks.Count(b => !b.IsDeleted && b.StockQuantity == 0);
        TotalLowStock   = allBooks.Count(b => !b.IsDeleted && b.StockQuantity > 0 && b.StockQuantity <= 10);
        TotalDeleted    = allBooks.Count(b => b.IsDeleted);

        // Truy vấn sách quản trị
        var query = _db.Books
            .IgnoreQueryFilters()
            .Include(b => b.Publisher)
            .Include(b => b.BookAuthors).ThenInclude(ba => ba.Author)
            .Include(b => b.BookCategories).ThenInclude(bc => bc.Category)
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
            "active"  => query.Where(b => !b.IsDeleted && b.StockQuantity > 0),
            "out"     => query.Where(b => !b.IsDeleted && b.StockQuantity == 0),
            "deleted" => query.Where(b => b.IsDeleted),
            _         => query
        };

        Books = await query
            .OrderByDescending(b => b.Id)
            .ToListAsync();

        ViewData["Title"] = "Quản lý sách";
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
        SuccessMessage = $"Đã chuyển sách \"{book.Title}\" vào danh sách đã xóa mềm (ẩn khỏi cửa hàng).";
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

    // Xóa vĩnh viễn (Hard delete)
    public async Task<IActionResult> OnPostDeletePermanentAsync(int id)
    {
        var book = await _db.Books.IgnoreQueryFilters().FirstOrDefaultAsync(b => b.Id == id);
        if (book == null)
        {
            ErrorMessage = "Không tìm thấy cuốn sách.";
            return RedirectToPage();
        }

        // Sách đã nằm trong đơn hàng (lịch sử) hoặc giỏ hàng của khách thì không được xóa cứng: dùng Xóa mềm.
        bool inOrders = await _db.OrderItems.AnyAsync(i => i.BookId == id);
        bool inCarts  = await _db.CartItems.AnyAsync(i => i.BookId == id);
        if (inOrders || inCarts)
        {
            ErrorMessage = $"Không thể xóa vĩnh viễn \"{book.Title}\" vì sách đã nằm trong " +
                           (inOrders ? "đơn hàng" : "giỏ hàng") +
                           " của khách. Hãy dùng \"Xóa mềm\" để ẩn sách khỏi cửa hàng.";
            return RedirectToPage(new { Q, CategoryId, Status });
        }

        _db.Books.Remove(book);
        await _db.SaveChangesAsync();
        SuccessMessage = $"Đã xóa vĩnh viễn cuốn sách \"{book.Title}\".";
        return RedirectToPage(new { Q, CategoryId, Status });
    }
}
