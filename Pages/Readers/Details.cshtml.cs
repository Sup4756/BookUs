using BookUs.Data;
using BookUs.Models;
using BookUs.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BookUs.Pages.Readers;

public class DetailsModel(ApplicationDbContext db, ReadingService reading) : UiPage
{
    public string ReaderId { get; private set; } = "";
    public string Name { get; private set; } = "Độc giả";
    public bool Following { get; private set; }
    public int FollowerCount { get; private set; }
    public List<ReadingList> Lists { get; private set; } = [];
    public async Task<IActionResult> OnGetAsync(string id)
    {
        if (!await db.Users.AnyAsync(x => x.Id == id && !x.IsLocked)) return NotFound();
        ReaderId = id;
        Name = await db.UserProfiles.Where(x => x.UserId == id).Select(x => x.DisplayName).FirstOrDefaultAsync() ?? "Độc giả";
        var viewer = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        Following = viewer is not null && await db.UserFollows.AnyAsync(x => x.FollowerUserId == viewer && x.FollowedUserId == id);
        FollowerCount = await db.UserFollows.CountAsync(x => x.FollowedUserId == id);
        Lists = await db.ReadingLists.Where(x => x.UserId == id && (x.IsPublic || x.UserId == viewer)).OrderByDescending(x => x.Id).ToListAsync();
        return Page();
    }
    public Task<IActionResult> OnPostFollowAsync(string id, bool follow) => RunAsync(async () =>
    { await reading.SetFollowAsync(id, follow); return RedirectToPage(new { id }); });
}
