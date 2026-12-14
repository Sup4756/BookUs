using System.ComponentModel.DataAnnotations;
using BookUs.Data;
using BookUs.Models;
using BookUs.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
namespace BookUs.Pages.Reading;
[ReadingMember]
public class EditModel(ApplicationDbContext db, IBookService ratings) : PageModel
{
    [BindProperty(SupportsGet = true)] public string Kind { get; set; } = "review";
    [BindProperty(SupportsGet = true)] public int BookId { get; set; }
    [BindProperty(SupportsGet = true)] public int? Id { get; set; }
    [BindProperty] public InputModel Input { get; set; } = new();
    public Book Book { get; set; } = null!;
    public class InputModel
    {
        [Required, StringLength(5000, MinimumLength = 10)] public string Body { get; set; } = "";
        [Range(1, 5)] public int Rating { get; set; } = 5;
        [Range(1, 100000)] public int? PageNumber { get; set; }
        public Guid Revision { get; set; }
        public Guid RequestKey { get; set; } = Guid.NewGuid();
    }
    private async Task<ReaderContent?> FindAsync(string uid)
    {
        if (Kind == "review") return await db.BookReviews.SingleOrDefaultAsync(x => x.UserId == uid && x.BookId == BookId);
        return Id.HasValue ? await db.BookQuotes.SingleOrDefaultAsync(x => x.Id == Id && x.UserId == uid && x.BookId == BookId) : null;
    }
    private async Task<IActionResult?> LoadAsync()
    {
        if (Kind != "review" && Kind != "quote") return BadRequest();
        if (!await ReadingSchema.ReadyAsync(db)) return StatusCode(503, "Chưa áp dụng migration Module 4.");
        var book = await db.Books.SingleOrDefaultAsync(x => x.Id == BookId);
        if (book == null) return NotFound(); Book = book; return null;
    }
    public async Task<IActionResult> OnGetAsync()
    {
        var error = await LoadAsync(); if (error != null) return error;
        var item = await FindAsync(ReadingAccess.UserId(User)!);
        if (Id.HasValue && (item == null || item.Id != Id)) return NotFound();
        if (item != null) {
            Id = item.Id; Input.Body = item.Body; Input.Revision = item.Revision;
            if (item is BookReview review) Input.Rating = review.Rating;
            if (item is BookQuote quote) Input.PageNumber = quote.PageNumber;
        }
        return Page();
    }
    public async Task<IActionResult> OnPostAsync()
    {
        var error = await LoadAsync(); if (error != null) return error;
        Input.Body = Input.Body?.Trim() ?? "";
        if (Input.Body.Length < 10 || Input.Body.Length > 5000) ModelState.AddModelError("Input.Body", "Nội dung cần từ 10 đến 5000 ký tự.");
        if (Input.RequestKey == Guid.Empty) ModelState.AddModelError("", "Thiếu mã gửi nội dung. Hãy tải lại trang.");
        if (Kind == "quote" && Book.Pages.HasValue && Input.PageNumber > Book.Pages) ModelState.AddModelError("Input.PageNumber", "Số trang vượt quá số trang của sách.");
        var uid = ReadingAccess.UserId(User)!;
        var item = await FindAsync(uid);
        if (Id.HasValue && (item == null || item.Id != Id)) return NotFound();
        // A create request cannot overwrite an existing official review.
        if (item != null && item.Revision != Input.Revision) ModelState.AddModelError("", "Nội dung đã tồn tại hoặc vừa thay đổi. Hãy mở lại trang sửa.");
        if (!ModelState.IsValid) return Page();
        await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        if (item == null) {
            if (Kind == "review") { var r = new BookReview(); db.BookReviews.Add(r); item = r; }
            else { var q = new BookQuote { SubmissionKey = Input.RequestKey }; db.BookQuotes.Add(q); item = q; }
            item.UserId = uid; item.BookId = BookId;
        }
        item.Body = Input.Body; item.Status = ModerationStatus.Pending; item.IsDeleted = false;
        item.RejectionReason = null; item.ModeratorId = null; item.ModeratedAt = null;
        item.Revision = Guid.NewGuid(); item.UpdatedAt = DateTime.UtcNow;
        if (item is BookReview review) review.Rating = Input.Rating;
        if (item is BookQuote quote) quote.PageNumber = Input.PageNumber;
        try {
            await db.SaveChangesAsync();
            if (Kind == "review") await ratings.RecalculateRatingAsync(BookId);
            await tx.CommitAsync();
        } catch (DbUpdateException) {
            ModelState.AddModelError("", "Không thể lưu: nội dung có thể vừa được gửi hoặc thay đổi. Hãy tải lại trước khi gửi tiếp."); return Page();
        }
        TempData["Message"] = "Đã lưu nội dung, đang chờ kiểm duyệt.";
        return RedirectToPage("Mine", new { Kind });
    }
}

