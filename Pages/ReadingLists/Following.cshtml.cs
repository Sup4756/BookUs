using BookUs.Data;
using BookUs.Models;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace BookUs.Pages.ReadingLists;

public class FollowingModel(ApplicationDbContext db) : PageModel
{
    public List<ApplicationUser> Readers { get; private set; } = [];

    public async Task OnGetAsync()
    {
        var id = User.FindFirstValue(ClaimTypes.NameIdentifier);
        Readers = await db.UserFollows.Where(x => x.FollowerUserId == id)
            .Join(db.Users, follow => follow.FollowedUserId, user => user.Id, (follow, user) => user)
            .Where(user => !user.IsLocked).OrderBy(user => user.UserName).ToListAsync();
    }
}
