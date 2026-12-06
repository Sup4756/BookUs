using BookUs.Data;
using BookUs.Models;
using BookUs.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BookUs.Pages.Books;

public class DetailsModel : CommercePageModel
{
    private readonly ApplicationDbContext _db;
    private readonly ICartService _cart;
    private readonly ICustomerTokenProvider _tokens;

    public DetailsModel(ApplicationDbContext db, ICartService cart, ICustomerTokenProvider tokens)
    {
        _db = db;
        _cart = cart;
        _tokens = tokens;
    }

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

        if (book == null || book.IsDeleted)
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

        return Page();
    }

    /// <summary>
    /// Thêm sách vào giỏ (cộng dồn nếu đã có). Dùng chung cho trang chi tiết và các thẻ sách ở danh sách:
    /// thẻ sách gửi kèm returnUrl để quay lại đúng trang khách đang xem.
    /// </summary>
    public async Task<IActionResult> OnPostAddToCartAsync(int id, string? returnUrl)
    {
        var result = await _cart.AddAsync(_tokens.GetOrCreate(), id, Qty);
        Flash(result);

        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            return LocalRedirect(returnUrl);

        // Sách không tồn tại / đã ngừng kinh doanh: không có trang chi tiết để quay lại
        if (!result.Success && !await _db.Books.AnyAsync(b => b.Id == id))
            return RedirectToPage("/Books/Index");

        return RedirectToPage(new { id });
    }

    /// <summary>"Mua ngay": thêm vào giỏ rồi chuyển thẳng sang bước đặt hàng.</summary>
    public async Task<IActionResult> OnPostBuyNowAsync(int id)
    {
        var result = await _cart.AddAsync(_tokens.GetOrCreate(), id, Qty);
        if (result.Success)
            return RedirectToPage("/Checkout/Index");

        Flash(result);
        return RedirectToPage(new { id });
    }
}
