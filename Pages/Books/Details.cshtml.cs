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
    private readonly CommunityService _community;
    private readonly ModerationService _moderation;
    public DetailsModel(ApplicationDbContext db, CartService carts, ReviewService reviews, CommunityService community, ModerationService moderation)
    { _db = db; _carts = carts; _reviews = reviews; _community = community; _moderation = moderation; }
    public List<BookReview> Reviews { get; set; } = [];
    public List<BookComment> Comments { get; set; } = [];
    public Dictionary<string, string> Names { get; set; } = [];
    public Dictionary<long, int> ReviewLikeCounts { get; set; } = [];
    public Dictionary<long, int> CommentLikeCounts { get; set; } = [];
    public HashSet<long> LikedReviews { get; set; } = [];
    public HashSet<long> LikedComments { get; set; } = [];
    public int BookLikeCount { get; set; }
    public bool LikedBook { get; set; }
    public string? ViewerId { get; set; }
    public bool CanReview { get; set; }
    public BookReview? OwnReview { get; set; }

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
        var reviewIds = Reviews.Select(x => x.Id).ToArray();
        var visible = await _db.Comments.Where(x => reviewIds.Contains(x.ReviewId) && !x.IsHidden && !x.IsDeleted).ToListAsync();
        var roots = visible.Where(x => x.ParentCommentId == null).Select(x => x.Id).ToHashSet();
        Comments = visible.Where(x => x.ParentCommentId == null || roots.Contains(x.ParentCommentId.Value)).OrderBy(x => x.Id).ToList();
        var commentIds = Comments.Select(x => x.Id).ToArray();
        var authorIds = Reviews.Select(x => x.UserId).Concat(Comments.Select(x => x.UserId)).Concat(Comments.Select(x => x.ReplyToUserId))
            .Where(x => x != null).Distinct().ToArray();
        Names = await _db.UserProfiles.Where(x => authorIds.Contains(x.UserId)).ToDictionaryAsync(x => x.UserId, x => x.DisplayName);
        BookLikeCount = await _db.BookLikes.CountAsync(x => x.BookId == id);
        ReviewLikeCounts = await _db.ReviewLikes.Where(x => reviewIds.Contains(x.ReviewId)).GroupBy(x => x.ReviewId)
            .Select(x => new { Id = x.Key, Count = x.Count() }).ToDictionaryAsync(x => x.Id, x => x.Count);
        CommentLikeCounts = await _db.CommentLikes.Where(x => commentIds.Contains(x.CommentId)).GroupBy(x => x.CommentId)
            .Select(x => new { Id = x.Key, Count = x.Count() }).ToDictionaryAsync(x => x.Id, x => x.Count);
        ViewerId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        if (ViewerId is not null)
        {
            CanReview = await _db.OrderItems.AnyAsync(x => x.BookId == id && x.Order.UserId == ViewerId && x.Order.OrderStatus == "Completed");
            OwnReview = await _db.BookReviews.FirstOrDefaultAsync(x => x.BookId == id && x.UserId == ViewerId && !x.IsDeleted);
            LikedBook = await _db.BookLikes.AnyAsync(x => x.BookId == id && x.UserId == ViewerId);
            LikedReviews = (await _db.ReviewLikes.Where(x => reviewIds.Contains(x.ReviewId) && x.UserId == ViewerId).Select(x => x.ReviewId).ToListAsync()).ToHashSet();
            LikedComments = (await _db.CommentLikes.Where(x => commentIds.Contains(x.CommentId) && x.UserId == ViewerId).Select(x => x.CommentId).ToListAsync()).ToHashSet();
        }
        return Page();
    }

    public Task<IActionResult> OnPostAddToCartAsync(int id) => RunAsync(async () =>
    {
        await _carts.SetAsync(id, Qty, true);
        TempData["CartMsg"] = $"Đã thêm vào giỏ (SL: {Qty})";
        return RedirectToPage(new { id });
    });
    public Task<IActionResult> OnPostBuyNowAsync(int id) => RunAsync(async () =>
    {
        await _carts.SetAsync(id, Qty, true);
        return RedirectToPage("/Cart");
    });
    private IActionResult BackToReviews(int id) =>
        RedirectToPage(pageName: null, pageHandler: null, routeValues: new { id }, fragment: "tab-reviews");

    public Task<IActionResult> OnPostReviewAsync(int id, int rating, string content) => RunAsync(async () =>
    {
        if (User.Identity?.IsAuthenticated != true) return Challenge();
        await _reviews.SaveAsync(id, rating, content); return BackToReviews(id);
    });
    public Task<IActionResult> OnPostDeleteReviewAsync(int id) => RunAsync(async () =>
    {
        if (User.Identity?.IsAuthenticated != true) return Challenge();
        await _reviews.DeleteAsync(id); return BackToReviews(id);
    });
    public Task<IActionResult> OnPostLikeAsync(int id, string kind, long targetId, bool liked) => RunAsync(async () =>
    {
        if (User.Identity?.IsAuthenticated != true) return Challenge();
        await _community.SetLikeAsync(id, kind, targetId, liked);
        return BackToReviews(id);
    });
    public Task<IActionResult> OnPostCommentAsync(int id, long reviewId, long? replyToCommentId, string content) => RunAsync(async () =>
    {
        if (User.Identity?.IsAuthenticated != true) return Challenge();
        await _community.AddCommentAsync(id, reviewId, replyToCommentId, content);
        return BackToReviews(id);
    });
    public Task<IActionResult> OnPostEditCommentAsync(int id, long commentId, string content) => RunAsync(async () =>
    {
        if (User.Identity?.IsAuthenticated != true) return Challenge();
        await _community.EditCommentAsync(id, commentId, content);
        return BackToReviews(id);
    });
    public Task<IActionResult> OnPostDeleteCommentAsync(int id, long commentId) => RunAsync(async () =>
    {
        if (User.Identity?.IsAuthenticated != true) return Challenge();
        await _community.DeleteCommentAsync(id, commentId);
        return BackToReviews(id);
    });
    public Task<IActionResult> OnPostReportAsync(int id, string kind, long targetId, string reasonCode, string? description) => RunAsync(async () =>
    {
        if (User.Identity?.IsAuthenticated != true) return Challenge();
        await _moderation.SubmitAsync(id, kind, targetId, reasonCode, description);
        TempData["Notice"] = "Đã gửi báo cáo. Bạn có thể theo dõi kết quả trong Báo cáo của tôi.";
        return RedirectToPage(new { id });
    });
}
