using BookUs.Data;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace BookUs.Pages.Admin;

public class IndexModel(ApplicationDbContext db) : PageModel
{
    public int Books { get; private set; }
    public int Categories { get; private set; }
    public int Authors { get; private set; }
    public int Publishers { get; private set; }
    public int Users { get; private set; }
    public int Orders { get; private set; }
    public int PendingOrders { get; private set; }
    public int LowStock { get; private set; }
    public decimal Revenue { get; private set; }
    public int Days { get; private set; } = 7;
    public List<(DateTime Day, decimal Amount)> DailyRevenue { get; private set; } = [];
    public List<(string Title, int Quantity)> TopBooks { get; private set; } = [];
    public async Task OnGetAsync(int days = 7)
    {
        Books = await db.Books.CountAsync();
        Categories = await db.Categories.CountAsync();
        Authors = await db.Authors.CountAsync();
        Publishers = await db.Publishers.CountAsync();
        Users = await db.Users.CountAsync();
        Orders = await db.SaleOrders.CountAsync();
        PendingOrders = await db.SaleOrders.CountAsync(o => o.Status == "Pending");
        LowStock = await db.Books.CountAsync(b => b.StockQuantity <= 10);
        Days = days == 30 ? 30 : 7;
        var completed = await db.SaleOrders.AsNoTracking().Where(o => o.Status == "Completed").ToListAsync();
        Revenue = completed.Sum(o => o.Total);
        var today = DateTime.UtcNow.Date;
        DailyRevenue = Enumerable.Range(0, Days).Select(offset =>
        {
            var date = today.AddDays(offset - Days + 1);
            return (date, completed.Where(o => o.CompletedAt?.Date == date).Sum(o => o.Total));
        }).ToList();
        var completedIds = completed.Select(o => o.Id).ToHashSet();
        var items = await db.SaleOrderItems.AsNoTracking().ToListAsync();
        var titles = await db.Books.IgnoreQueryFilters().AsNoTracking().ToDictionaryAsync(b => b.Id, b => b.Title);
        TopBooks = items.Where(i => completedIds.Contains(i.OrderId))
            .GroupBy(i => i.BookId).Select(g => (Title: titles.GetValueOrDefault(g.Key, "Sách đã xóa"), Quantity: g.Sum(i => i.Quantity)))
            .OrderByDescending(x => x.Quantity).Take(5).ToList();
    }
}
