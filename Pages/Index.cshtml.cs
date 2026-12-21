using BookUs.Data;
using BookUs.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace BookUs.Pages;

public class IndexModel : PageModel
{
    private const int NewestPageSize = 6;
    private readonly ApplicationDbContext _db;

    public IndexModel(ApplicationDbContext db) => _db = db;

    public List<Book> HighlyRated { get; set; } = new();
    public List<Book> Newest { get; set; } = new();
    public List<Category> RootCategories { get; set; } = new();
    public int BookCount { get; set; }
    [BindProperty(SupportsGet = true)] public int PageIndex { get; set; } = 1;
    public int NewestPageCount => (int)Math.Ceiling((double)BookCount / NewestPageSize);

    public async Task OnGetAsync()
    {
        BookCount = await _db.Books.CountAsync();
        PageIndex = Math.Clamp(PageIndex, 1, Math.Max(1, NewestPageCount));
        HighlyRated = await _db.Books
            .Include(b => b.BookAuthors).ThenInclude(ba => ba.Author)
            .Where(b => b.ReviewCount > 0)
            .OrderByDescending(b => b.AverageRating).ThenByDescending(b => b.ReviewCount)
            .Take(5)
            .ToListAsync();

        Newest = await _db.Books
            .OrderByDescending(b => b.CreatedAt)
            .ThenByDescending(b => b.Id)
            .Skip((PageIndex - 1) * NewestPageSize)
            .Take(NewestPageSize)
            .ToListAsync();

        // Danh mục gốc cho header và sidebar
        RootCategories = await _db.Categories
            .Where(c => c.ParentCategoryId == null)
            .OrderBy(c => c.Name)
            .ToListAsync();

        ViewData["RootCategories"] = RootCategories;
        ViewData["Title"] = "Trang chủ";
    }
}
