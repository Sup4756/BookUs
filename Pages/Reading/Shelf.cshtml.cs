using BookUs.Data;
using BookUs.Models;
using BookUs.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
namespace BookUs.Pages.Reading;
[ReadingMember]
public class ShelfModel(ApplicationDbContext db, IHostEnvironment env, IConfiguration config) : PageModel
{
    [BindProperty(SupportsGet = true)] public ReadingStatus? Status { get; set; }
    [BindProperty(SupportsGet = true)] public int PageIndex { get; set; } = 1;
    public int TotalPages { get; set; }
    public List<BookshelfEntry> Entries { get; set; } = [];
    [TempData] public string? Message { get; set; }
    public bool Ready { get; set; }
    public bool CanSeedDemo => SeedData.CanSeedReadingDemo(db, env, config);
    public async Task<IActionResult> OnPostDemoAsync()
    {
        if (!CanSeedDemo) return StatusCode(403);
        if (!await ReadingSchema.ReadyAsync(db)) return StatusCode(503);
        try { await SeedData.SeedReadingDemoAsync(db, User, env, config); Message = "Đã chuẩn bị dữ liệu demo cho tài khoản hiện tại."; }
        catch (DbUpdateException) { Message = "Dữ liệu demo có thể vừa được tạo. Hãy tải lại."; }
        return RedirectToPage();
    }
    public async Task OnGetAsync()
    {
        Ready = await ReadingSchema.ReadyAsync(db);
        if (!Ready) return;
        var uid = ReadingAccess.UserId(User)!;
        var query = db.BookshelfEntries.Where(x => x.UserId == uid && !x.Book.IsDeleted);
        if (Status.HasValue && Enum.IsDefined(Status.Value)) query = query.Where(x => x.Status == Status.Value);
        TotalPages = Math.Max(1, (int)Math.Ceiling(await query.CountAsync() / 12d));
        PageIndex = Math.Clamp(PageIndex, 1, TotalPages);
        Entries = await query.Include(x => x.Book).ThenInclude(b => b.BookAuthors).ThenInclude(a => a.Author)
            .OrderByDescending(x => x.UpdatedAt).ThenBy(x => x.Id).Skip((PageIndex - 1) * 12).Take(12).ToListAsync();
    }
    public async Task<IActionResult> OnPostSaveAsync(int bookId, ReadingStatus status)
    {
        if (!ModelState.IsValid || !Enum.IsDefined(status)) return BadRequest();
        if (!await ReadingSchema.ReadyAsync(db)) return StatusCode(503);
        if (!await db.Books.AnyAsync(b => b.Id == bookId)) return NotFound();
        var uid = ReadingAccess.UserId(User)!;
        var entry = await db.BookshelfEntries.SingleOrDefaultAsync(x => x.UserId == uid && x.BookId == bookId);
        if (entry == null) { entry = new BookshelfEntry { UserId = uid, BookId = bookId }; db.BookshelfEntries.Add(entry); }
        entry.Status = status; entry.UpdatedAt = DateTime.UtcNow;
        try { await db.SaveChangesAsync(); Message = "Đã lưu vào tủ sách."; }
        catch (DbUpdateException) { Message = "Không thể lưu; sách có thể vừa được thêm hoặc thay đổi. Hãy tải lại."; }
        return RedirectToPage(new { Status, PageIndex });
    }
    public async Task<IActionResult> OnPostRemoveAsync(int id)
    {
        if (!await ReadingSchema.ReadyAsync(db)) return StatusCode(503);
        var uid = ReadingAccess.UserId(User)!;
        var entry = await db.BookshelfEntries.IgnoreQueryFilters().SingleOrDefaultAsync(x => x.Id == id && x.UserId == uid);
        if (entry != null) { db.BookshelfEntries.Remove(entry); try { await db.SaveChangesAsync(); } catch (DbUpdateConcurrencyException) { } }
        Message = "Đã xóa khỏi tủ sách (nếu còn tồn tại).";
        return RedirectToPage(new { Status, PageIndex });
    }
}
