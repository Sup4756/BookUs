using BookUs.Data;
using BookUs.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace BookUs.Pages.Books;

public class IndexModel : PageModel
{
    private readonly ApplicationDbContext _db;
    private const int PageSize = 4;

    public IndexModel(ApplicationDbContext db) => _db = db;

    // ===== Filter Params =====
    [BindProperty(SupportsGet = true)] public string? Q           { get; set; }
    [BindProperty(SupportsGet = true)] public int?    CategoryId  { get; set; }
    [BindProperty(SupportsGet = true)] public int?    AuthorId    { get; set; }
    [BindProperty(SupportsGet = true)] public int?    PublisherId { get; set; }
    [BindProperty(SupportsGet = true)] public decimal? MinPrice   { get; set; }
    [BindProperty(SupportsGet = true)] public decimal? MaxPrice   { get; set; }
    [BindProperty(SupportsGet = true)] public decimal? MinRating  { get; set; }
    [BindProperty(SupportsGet = true)] public string? Sort        { get; set; } = "popular";
    [BindProperty(SupportsGet = true)] public bool    InStock     { get; set; }
    [BindProperty(SupportsGet = true)] public int     PageIndex   { get; set; } = 1;

    // ===== Output =====
    public List<Book> Books           { get; set; } = new();
    public int TotalCount             { get; set; }
    public int TotalPages             { get; set; }
    public int FirstResult            => TotalCount == 0 ? 0 : (PageIndex - 1) * PageSize + 1;
    public int LastResult             => (PageIndex - 1) * PageSize + Books.Count;
    public List<Category> RootCategories { get; set; } = new();
    public List<Author>   Authors     { get; set; } = new();
    public List<Publisher> Publishers { get; set; } = new();
    public Category? SelectedCategory { get; set; }

    public async Task OnGetAsync()
    {
        // Dữ liệu cho bộ lọc
        RootCategories = await _db.Categories
            .Include(c => c.Children)
            .Where(c => c.ParentCategoryId == null)
            .OrderBy(c => c.Name)
            .ToListAsync();

        Authors    = await _db.Authors.OrderBy(a => a.FullName).ToListAsync();
        Publishers = await _db.Publishers.OrderBy(p => p.Name).ToListAsync();

        if (CategoryId.HasValue)
            SelectedCategory = await _db.Categories.FindAsync(CategoryId.Value);

        ViewData["RootCategories"] = RootCategories;
        ViewData["ActivePage"]     = "Books";
        ViewData["ActiveCategoryId"] = CategoryId?.ToString();
        ViewData["SearchQuery"]    = Q;

        // ===== LINQ Query với bộ lọc =====
        var query = _db.Books
            .Include(b => b.BookAuthors).ThenInclude(ba => ba.Author)
            .Include(b => b.BookCategories).ThenInclude(bc => bc.Category)
            .Include(b => b.Publisher)
            .AsQueryable();

        // Full-text search theo tiêu đề
        if (!string.IsNullOrWhiteSpace(Q))
        {
            var q = Q.Trim().ToLower();
            query = query.Where(b =>
                b.Title.ToLower().Contains(q) ||
                (b.ISBN != null && b.ISBN.Contains(q)) ||
                b.BookAuthors.Any(ba => ba.Author!.FullName.ToLower().Contains(q)));
        }

        // Lọc theo danh mục (bao gồm danh mục con)
        if (CategoryId.HasValue)
        {
            query = query.Where(b =>
                b.BookCategories.Any(bc =>
                    bc.CategoryId == CategoryId ||
                    bc.Category.ParentCategoryId == CategoryId));
        }

        // Lọc theo tác giả
        if (AuthorId.HasValue)
            query = query.Where(b => b.BookAuthors.Any(ba => ba.AuthorId == AuthorId));

        // Lọc theo NXB
        if (PublisherId.HasValue)
            query = query.Where(b => b.PublisherId == PublisherId);

        // Lọc theo giá (SalePrice)
        if (MinPrice.HasValue) query = query.Where(b => b.SalePrice >= MinPrice);
        if (MaxPrice.HasValue) query = query.Where(b => b.SalePrice <= MaxPrice);

        // Lọc theo đánh giá sao
        if (MinRating.HasValue) query = query.Where(b => b.AverageRating >= MinRating);

        // Chỉ còn hàng
        if (InStock) query = query.Where(b => b.StockQuantity > 0);

        // Sắp xếp
        var sorted = Sort switch
        {
            "newest"    => query.OrderByDescending(b => b.CreatedAt),
            "priceAsc"  => query.OrderBy(b => (double)b.SalePrice),
            "priceDesc" => query.OrderByDescending(b => (double)b.SalePrice),
            "rating"    => query.OrderByDescending(b => (double)b.AverageRating).ThenByDescending(b => b.ReviewCount),
            _           => query.OrderByDescending(b => b.ReviewCount)
        };

        TotalCount  = await query.CountAsync();
        TotalPages  = (int)Math.Ceiling((double)TotalCount / PageSize);
        PageIndex   = Math.Clamp(PageIndex, 1, Math.Max(1, TotalPages));

        Books = await sorted.ThenBy(b => b.Id)
            .Skip((PageIndex - 1) * PageSize)
            .Take(PageSize)
            .ToListAsync();

        ViewData["Title"] = string.IsNullOrEmpty(Q)
            ? (SelectedCategory != null ? $"Sách {SelectedCategory.Name}" : "Tất cả sách")
            : $"Tìm kiếm: \"{Q}\"";
    }
}
