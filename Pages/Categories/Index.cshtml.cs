using BookUs.Data;
using BookUs.Models;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace BookUs.Pages.Categories;

public class IndexModel : PageModel
{
    private readonly ApplicationDbContext _db;

    public IndexModel(ApplicationDbContext db) => _db = db;

    public List<Category> RootCategories { get; set; } = new();

    // (CategoryId -> số sách)
    public Dictionary<int, int> BookCounts { get; set; } = new();

    public async Task OnGetAsync()
    {
        // Danh mục gốc kèm danh mục con
        RootCategories = await _db.Categories
            .Include(c => c.Children)
            .Where(c => c.ParentCategoryId == null)
            .OrderBy(c => c.Name)
            .ToListAsync();

        // Đếm số sách theo từng danh mục (LINQ GroupBy)
        var counts = await _db.BookCategories
            .GroupBy(bc => bc.CategoryId)
            .Select(g => new { CategoryId = g.Key, Count = g.Count() })
            .ToListAsync();

        BookCounts = counts.ToDictionary(x => x.CategoryId, x => x.Count);

        ViewData["RootCategories"] = RootCategories;
        ViewData["Title"]          = "Danh mục sách";
        ViewData["MetaDescription"]= "Khám phá các danh mục sách tại BookUs: Văn học, Kinh tế, Kỹ năng sống, Thiếu nhi...";
    }
}
