using BookUs.Data;
using BookUs.Models;
using BookUs.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace BookUs.Pages.Books;

public class DetailsModel : UiPage
{
    private readonly ApplicationDbContext _db;

    private readonly CartService _carts;
    private readonly ReviewService _reviews;
    public DetailsModel(ApplicationDbContext db, CartService carts, ReviewService reviews)
    { _db = db; _carts = carts; _reviews = reviews; }
    public List<BookReview> Reviews { get; set; } = [];

    public Book Book { get; set; } = null!;
    public List<Book> RelatedBooks { get; set; } = new();
    public List<Category> RootCategories { get; set; } = new();

    [BindProperty] public int Qty { get; set; } = 1;

    public async Task<IActionResult> OnGetAsync(int id)
    {
        // Lấy sách kèm quan hệ (bỏ qua global filter IsDeleted để admin xem được)
        var book = await _db.Books
            .IgnoreQueryFilters()
            .Include(b => b.BookAuthors).ThenInclude(ba => ba.Author)
            .Include(b => b.BookCategories).ThenInclude(bc => bc.Category)
            .Include(b => b.Publisher)
            .FirstOrDefaultAsync(b => b.Id == id);

        if (book == null || book.IsDeleted || !book.IsForSale)
            return NotFound();

        Book = book;

        // Sách cùng danh mục (Related Books)
        var catIds = book.BookCategories.Select(bc => bc.CategoryId).ToList();
        RelatedBooks = await _db.Books
            .Include(b => b.BookAuthors).ThenInclude(ba => ba.Author)
            .Where(b => b.Id != id && b.BookCategories.Any(bc => catIds.Contains(bc.CategoryId)))
            .OrderByDescending(b => (double)b.AverageRating)
            .Take(5)
            .ToListAsync();

        RootCategories = await _db.Categories
            .Where(c => c.ParentCategoryId == null)
            .OrderBy(c => c.Name)
            .ToListAsync();

        ViewData["RootCategories"] = RootCategories;
        ViewData["Title"]          = book.Title;
        ViewData["MetaDescription"]= book.Description?.Length > 160
            ? book.Description[..157] + "..."
            : book.Description;

        Reviews = await _db.BookReviews.Where(r => r.BookId == id && !r.IsHidden && !r.IsDeleted).OrderByDescending(r => r.Id).ToListAsync();
        return Page();
    }

    public Task<IActionResult> OnPostAddToCartAsync(int id) => RunAsync(async () =>
    {
        await _carts.SetAsync(id, Qty, true);
        TempData["CartMsg"] = $"Đã thêm vào giỏ (SL: {Qty})";
        return RedirectToPage(new { id });
    });
    public Task<IActionResult> OnPostReviewAsync(int id, int rating, string content) => RunAsync(async () =>
    {
        if (User.Identity?.IsAuthenticated != true) return Challenge();
        await _reviews.SaveAsync(id, rating, content); return RedirectToPage(new { id });
    });
    public Task<IActionResult> OnPostDeleteReviewAsync(int id) => RunAsync(async () =>
    {
        if (User.Identity?.IsAuthenticated != true) return Challenge();
        await _reviews.DeleteAsync(id); return RedirectToPage(new { id });
    });
}
