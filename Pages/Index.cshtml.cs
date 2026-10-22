using BookUs.Data;
using BookUs.Models;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace BookUs.Pages;

public class IndexModel : PageModel
{
    private readonly ApplicationDbContext _db;

    public IndexModel(ApplicationDbContext db) => _db = db;

    public List<Book> BestSellers { get; set; } = new();
    public List<Book> Newest { get; set; } = new();
    public List<Category> RootCategories { get; set; } = new();

    public async Task OnGetAsync()
    {
        // Sách bán chạy (sắp theo ReviewCount DESC)
        BestSellers = await _db.Books
            .Include(b => b.BookAuthors).ThenInclude(ba => ba.Author)
            .OrderByDescending(b => b.ReviewCount)
            .Take(5)
            .ToListAsync();

        // Sách mới nhất (sắp theo PublishYear DESC)
        Newest = await _db.Books
            .Include(b => b.BookAuthors).ThenInclude(ba => ba.Author)
            .OrderByDescending(b => b.PublishYear)
            .Take(5)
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
