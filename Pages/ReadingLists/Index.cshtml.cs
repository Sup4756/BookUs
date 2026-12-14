using BookUs.Data;
using BookUs.Models;
using BookUs.Security;
using BookUs.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BookUs.Pages.ReadingLists;

public class IndexModel(ApplicationDbContext db, CurrentActor actor, ReadingService reading) : UiPage
{
    public List<ReadingList> Lists { get; private set; } = [];
    public Book? SelectedBook { get; private set; }
    [BindProperty(SupportsGet = true)] public int? BookId { get; set; }
    public async Task OnGetAsync()
    {
        var user = await actor.RequireUserAsync();
        if (BookId.HasValue) SelectedBook = await db.Books.AsNoTracking().SingleOrDefaultAsync(x => x.Id == BookId.Value);
        Lists = await db.ReadingLists.Include(x => x.Items).Where(x => x.UserId == user.Id).OrderByDescending(x => x.Id).ToListAsync();
    }
    public Task<IActionResult> OnPostSaveAsync(long? id, string name, bool isPublic) => RunAsync(async () =>
    { await reading.SaveListAsync(id, name, isPublic); return RedirectToPage(new { BookId }); }, new { BookId });
    public Task<IActionResult> OnPostDeleteAsync(long id) => RunAsync(async () =>
    { await reading.DeleteListAsync(id); return RedirectToPage(new { BookId }); }, new { BookId });
    public Task<IActionResult> OnPostBookAsync(long listId, int bookId, bool add) => RunAsync(async () =>
    { await reading.SetBookAsync(listId, bookId, add); return RedirectToPage(new { BookId = bookId }); }, new { BookId = bookId });
}
