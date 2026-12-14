using BookUs.Data;
using BookUs.Models;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace BookUs.Pages.ReadingLists;

public class FollowingModel(ApplicationDbContext db) : PageModel
{
    public sealed record ReaderSummary(string Id, string DisplayName);
    public List<ReaderSummary> Readers { get; private set; } = [];

    public async Task OnGetAsync()
    {
        var id = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var readers = await db.UserFollows.Where(x => x.FollowerUserId == id)
            .Join(db.Users, follow => follow.FollowedUserId, user => user.Id, (follow, user) => user)
            .Where(user => !user.IsLocked)
            .Select(user => new { user.Id, DisplayName =
                db.UserProfiles.Where(profile => profile.UserId == user.Id).Select(profile => profile.DisplayName).FirstOrDefault() ?? "Độc giả" })
            .OrderBy(user => user.DisplayName).ToListAsync();
        Readers = readers.Select(user => new ReaderSummary(user.Id, user.DisplayName)).ToList();
    }
}
