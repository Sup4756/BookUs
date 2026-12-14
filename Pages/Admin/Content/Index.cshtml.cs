using BookUs.Data;
using BookUs.Models;
using BookUs.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
namespace BookUs.Pages.Admin.Content;
[ReadingMember(Admin = true)]
public class IndexModel(ApplicationDbContext db, IBookService ratings) : PageModel
{
    [BindProperty(SupportsGet = true)] public string Kind { get; set; } = "review";
    [BindProperty(SupportsGet = true)] public ModerationStatus? Status { get; set; } = ModerationStatus.Pending;
    [BindProperty(SupportsGet = true)] public int PageIndex { get; set; } = 1;
    public List<ReaderContent> Items { get; set; } = [];
    public Dictionary<string, string> AccountNames { get; set; } = [];
    public string AccountName(string? id) => id == null ? "—" : AccountNames.GetValueOrDefault(id, id);
    public int TotalPages { get; set; }
    public bool Ready { get; set; }
    [TempData] public string? Message { get; set; }
    public async Task<IActionResult> OnGetAsync()
    {
        if (Kind != "review" && Kind != "quote") return BadRequest();
        Ready = await ReadingSchema.ReadyAsync(db); if (!Ready) return Page();
        if (Kind == "review") {
            var query = db.BookReviews.Where(x => !x.IsDeleted && !x.Book.IsDeleted);
            if (Status.HasValue) query = query.Where(x => x.Status == Status);
            TotalPages = Math.Max(1, (int)Math.Ceiling(await query.CountAsync() / 12d)); PageIndex = Math.Clamp(PageIndex, 1, TotalPages);
            Items = (await query.Include(x => x.Book).OrderBy(x => x.UpdatedAt).ThenBy(x => x.Id).Skip((PageIndex - 1) * 12).Take(12).ToListAsync()).Cast<ReaderContent>().ToList();
        } else {
            var query = db.BookQuotes.Where(x => !x.IsDeleted && !x.Book.IsDeleted);
            if (Status.HasValue) query = query.Where(x => x.Status == Status);
            TotalPages = Math.Max(1, (int)Math.Ceiling(await query.CountAsync() / 12d)); PageIndex = Math.Clamp(PageIndex, 1, TotalPages);
            Items = (await query.Include(x => x.Book).OrderBy(x => x.UpdatedAt).ThenBy(x => x.Id).Skip((PageIndex - 1) * 12).Take(12).ToListAsync()).Cast<ReaderContent>().ToList();
        }
        var accountIds = Items.Select(x => x.UserId)
            .Concat(Items.Select(x => x.ModeratorId).Where(x => x != null).Select(x => x!))
            .Distinct().ToList();
        AccountNames = await db.Users.Where(x => accountIds.Contains(x.Id)).ToDictionaryAsync(x => x.Id, x => x.Email);
        return Page();
    }
    public async Task<IActionResult> OnPostModerateAsync(int id, Guid revision, ModerationStatus decision, string? reason)
    {
        if (!ModelState.IsValid || (Kind != "review" && Kind != "quote") || !Enum.IsDefined(decision) || decision == ModerationStatus.Pending) return BadRequest();
        reason = reason?.Trim();
        if (reason?.Length > 1000 || (decision == ModerationStatus.Rejected && string.IsNullOrWhiteSpace(reason))) {
            Message = "Từ chối cần lý do, tối đa 1000 ký tự."; return RedirectToPage(new { Kind, Status, PageIndex });
        }
        if (!await ReadingSchema.ReadyAsync(db)) return StatusCode(503);
        ReaderContent? item = Kind == "review" ? await db.BookReviews.SingleOrDefaultAsync(x => x.Id == id && !x.IsDeleted && !x.Book.IsDeleted) : await db.BookQuotes.SingleOrDefaultAsync(x => x.Id == id && !x.IsDeleted && !x.Book.IsDeleted);
        if (item == null) return NotFound();
        if (item.Revision != revision) { Message = "Nội dung vừa thay đổi; hãy đọc lại trước khi duyệt."; return RedirectToPage(new { Kind, Status, PageIndex }); }
        await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        item.Status = decision; item.RejectionReason = decision == ModerationStatus.Rejected ? reason : null;
        item.ModeratorId = ReadingAccess.UserId(User); item.ModeratedAt = DateTime.UtcNow; item.Revision = Guid.NewGuid();
        try {
            await db.SaveChangesAsync();
            if (Kind == "review") await ratings.RecalculateRatingAsync(item.BookId);
            await tx.CommitAsync(); Message = "Đã cập nhật trạng thái kiểm duyệt.";
        } catch (DbUpdateConcurrencyException) { Message = "Nội dung vừa thay đổi, hãy tải lại."; }
        return RedirectToPage(new { Kind, Status, PageIndex });
    }
}

