using BookUs.Models;
using BookUs.Services;
using Microsoft.AspNetCore.Mvc;

namespace BookUs.Pages.ReadingLists;

public class DetailsModel(ReadingService reading) : UiPage
{
    public ReadingList List { get; private set; } = null!;
    public async Task<IActionResult> OnGetAsync(long id)
    {
        try { List = await reading.GetListAsync(id); return Page(); }
        catch (UnauthorizedAccessException) { return NotFound(); }
    }
    public Task<IActionResult> OnPostRemoveAsync(long id, int bookId) => RunAsync(async () =>
    { await reading.SetBookAsync(id, bookId, false); return RedirectToPage(new { id }); });
}
