using BookUs.Data;
using BookUs.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace BookUs.Pages.Admin.Users;

[Authorize(Policy = "OwnerOnly")]
public class DetailsModel(ApplicationDbContext db) : PageModel
{
    public AppUser? Account { get; private set; }
    public List<CustomerAddress> Addresses { get; private set; } = [];
    public List<SaleOrder> Orders { get; private set; } = [];
    public List<PointEntry> Points { get; private set; } = [];
    public int PointBalance => Points.Sum(p => p.Change);
    public string Tier => PointBalance >= 1000 ? "Vàng" : PointBalance >= 300 ? "Bạc" : "Thường";
    public async Task OnGetAsync(string id)
    {
        Account = await db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == id);
        if (Account is null) return;
        Addresses = await db.CustomerAddresses.AsNoTracking().Where(a => a.UserId == id).ToListAsync();
        Orders = await db.SaleOrders.AsNoTracking().Where(o => o.UserId == id).OrderByDescending(o => o.Id).ToListAsync();
        Points = await db.PointEntries.AsNoTracking().Where(p => p.UserId == id).OrderByDescending(p => p.Id).ToListAsync();
    }
}
