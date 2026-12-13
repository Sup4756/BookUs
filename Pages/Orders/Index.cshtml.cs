using BookUs.Data;
using BookUs.Models;
using BookUs.Security;
using Microsoft.EntityFrameworkCore;
namespace BookUs.Pages.Orders;
public class IndexModel(ApplicationDbContext db, CurrentActor actor) : UiPage
{
    public List<Order> Orders { get; set; } = [];
    public long Points { get; set; }
    public List<PointTransaction> PointHistory { get; set; } = [];
    public async Task OnGetAsync()
    {
        var user = await actor.RequireUserAsync();
        Orders = await db.Orders.Where(x => x.UserId == user.Id).OrderByDescending(x => x.Id).ToListAsync();
        Points = await db.PointAccounts.Where(x => x.UserId == user.Id).Select(x => x.Balance).SingleAsync();
        PointHistory = await db.PointTransactions.Where(x => x.UserId == user.Id).OrderByDescending(x => x.Id).Take(100).ToListAsync();
    }
}

