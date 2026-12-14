using BookUs.Data;
using BookUs.Models;
using BookUs.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
namespace BookUs.Pages.Reading;
[ReadingMember]
public class MineModel(ApplicationDbContext db, IBookService ratings) : PageModel
{
    [BindProperty(SupportsGet = true)] public string Kind { get; set; } = "review";
    [BindProperty(SupportsGet = true)] public int PageIndex { get; set; } = 1;
    public List<ReaderContent> Items { get; set; } = [];
    public int TotalPages { get; set; }
    public bool Ready { get; set; }
    [TempData] public string? Message { get; set; }
    public async Task<IActionResult> OnGetAsync()
    {
        if (Kind != "review" && Kind != "quote") return BadRequest();
        Ready = await ReadingSchema.ReadyAsync(db); if (!Ready) return Page();
        var uid = ReadingAccess.UserId(User)!;
        var count = Kind == "review" ? await db.BookReviews.CountAsync(x => x.UserId == uid && !x.IsDeleted && !x.Book.IsDeleted) : await db.BookQuotes.CountAsync(x => x.UserId == uid && !x.IsDeleted && !x.Book.IsDeleted);
        TotalPages = Math.Max(1, (int)Math.Ceiling(count / 12d)); PageIndex = Math.Clamp(PageIndex, 1, TotalPages);
        if (Kind == "review") Items = (await db.BookReviews.Include(x => x.Book).Where(x => x.UserId == uid && !x.IsDeleted && !x.Book.IsDeleted).OrderByDescending(x => x.UpdatedAt).ThenBy(x => x.Id).Skip((PageIndex - 1) * 12).Take(12).ToListAsync()).Cast<ReaderContent>().ToList();
        else Items = (await db.BookQuotes.Include(x => x.Book).Where(x => x.UserId == uid && !x.IsDeleted && !x.Book.IsDeleted).OrderByDescending(x => x.UpdatedAt).ThenBy(x => x.Id).Skip((PageIndex - 1) * 12).Take(12).ToListAsync()).Cast<ReaderContent>().ToList();
        return Page();
    }
    public async Task<IActionResult> OnPostDeleteAsync(int id, Guid revision)
    {
        if (!ModelState.IsValid || (Kind != "review" && Kind != "quote")) return BadRequest();
        if (!await ReadingSchema.ReadyAsync(db)) return StatusCode(503);
        var uid = ReadingAccess.UserId(User)!;
        ReaderContent? item = Kind == "review" ? await db.BookReviews.SingleOrDefaultAsync(x => x.Id == id && x.UserId == uid) : await db.BookQuotes.SingleOrDefaultAsync(x => x.Id == id && x.UserId == uid);
        if (item == null) return NotFound();
        if (item.IsDeleted) return RedirectToPage(new { Kind });
        if (item.Revision != revision) { Message = "Nội dung đã thay đổi, hãy tải lại."; return RedirectToPage(new { Kind }); }
        await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        item.IsDeleted = true; item.Revision = Guid.NewGuid(); item.UpdatedAt = DateTime.UtcNow;
        try {
            await db.SaveChangesAsync();
            if (Kind == "review") await ratings.RecalculateRatingAsync(item.BookId);
            await tx.CommitAsync(); Message = "Đã xóa nội dung.";
        } catch (DbUpdateConcurrencyException) { Message = "Nội dung đã thay đổi, hãy tải lại."; }
        return RedirectToPage(new { Kind });
    }
}


