using BookUs.Data;
using BookUs.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
namespace BookUs.Pages.Admin.Dashboard;

public class IndexModel(ApplicationDbContext db) : PageModel
{
    private static readonly TimeSpan VietnamOffset = TimeSpan.FromHours(7);
    [BindProperty(SupportsGet = true)] public string? Period { get; set; } = "7";
    [BindProperty(SupportsGet = true)] public DateTime? From { get; set; }
    [BindProperty(SupportsGet = true)] public DateTime? To { get; set; }
    public DateTime StartDate { get; private set; }
    public DateTime EndDate { get; private set; }
    public decimal Revenue { get; private set; }
    public decimal SimulatedRevenue { get; private set; }
    public int TotalOrders { get; private set; }
    public int PendingOrders { get; private set; }
    public int LowStockBooks { get; private set; }
    public Dictionary<string, int> OrderCounts { get; private set; } = [];
    public List<ChartDay> Chart { get; private set; } = [];
    public List<Order> RecentOrders { get; private set; } = [];
    public List<BestSeller> BestSellers { get; private set; } = [];
    public record ChartDay(DateTime Day, decimal Amount);
    public record BestSeller(string Title, int Quantity);

    public async Task OnGetAsync()
    {
        var today = DateTime.SpecifyKind(DateTime.UtcNow.Add(VietnamOffset).Date, DateTimeKind.Unspecified);
        EndDate = today;
        StartDate = Period switch
        {
            "today" => today,
            "30" => today.AddDays(-29),
            "range" when From.HasValue && To.HasValue && From.Value.Date <= To.Value.Date &&
                To.Value.Date <= today && (To.Value.Date - From.Value.Date).TotalDays <= 365 => From.Value.Date,
            _ => today.AddDays(-6)
        };
        if (Period == "range")
        {
            if (!From.HasValue || !To.HasValue || From.Value.Date > To.Value.Date || To.Value.Date > today ||
                (To.Value.Date - From.Value.Date).TotalDays > 365)
                ModelState.AddModelError("", "Chọn khoảng ngày hợp lệ, tối đa 366 ngày và không vượt hôm nay.");
            else EndDate = To.Value.Date;
        }
        var startUtc = new DateTimeOffset(StartDate, VietnamOffset).UtcDateTime;
        var endUtc = new DateTimeOffset(EndDate.AddDays(1), VietnamOffset).UtcDateTime;
        OrderCounts = await db.Orders.Where(x => x.CreatedAt >= startUtc && x.CreatedAt < endUtc)
            .GroupBy(x => x.OrderStatus).Select(group => new { Status = group.Key, Count = group.Count() })
            .ToDictionaryAsync(group => group.Status, group => group.Count);
        TotalOrders = OrderCounts.Values.Sum();
        PendingOrders = OrderCounts.GetValueOrDefault("Pending");
        LowStockBooks = await db.Books.CountAsync(x => x.StockQuantity > 0 && x.StockQuantity <= 10);
        RecentOrders = await db.Orders.AsNoTracking().Where(x => x.CreatedAt >= startUtc && x.CreatedAt < endUtc)
            .OrderByDescending(x => x.CreatedAt).Take(8).ToListAsync();

        var completions = await db.OrderStatusHistories.AsNoTracking()
            .Where(x => x.ToStatus == "Completed" && x.CreatedAt >= startUtc && x.CreatedAt < endUtc)
            .Join(db.Orders.AsNoTracking().Where(x => x.OrderStatus == "Completed" && x.PaymentStatus == "Paid"),
                h => h.OrderId, o => o.Id, (h, o) => new { h.OrderId, h.CreatedAt, o.TotalAmount, o.PaymentMethod })
            .ToListAsync();
        var ids = completions.Select(x => x.OrderId).Distinct().ToArray();
        var refunds = await db.RefundCases.AsNoTracking().Where(x => ids.Contains(x.OrderId) &&
            x.Status == "Resolved" && x.Reason != "Khoản thu trùng cần hoàn riêng")
            .GroupBy(x => x.OrderId).Select(x => new { OrderId = x.Key, Amount = x.Sum(y => y.Amount) }).ToListAsync();
        var refundByOrder = refunds.ToDictionary(x => x.OrderId, x => x.Amount);
        var revenueByDay = new Dictionary<DateTime, decimal>();
        foreach (var item in completions.GroupBy(x => x.OrderId).Select(x => x.OrderBy(y => y.CreatedAt).First()))
        {
            var amount = Math.Max(0, item.TotalAmount - refundByOrder.GetValueOrDefault(item.OrderId));
            if (item.PaymentMethod == "VNPAYDEMO") { SimulatedRevenue += amount; continue; }
            Revenue += amount;
            var day = item.CreatedAt.Add(VietnamOffset).Date;
            revenueByDay[day] = revenueByDay.GetValueOrDefault(day) + amount;
        }
        for (var day = StartDate; day <= EndDate; day = day.AddDays(1))
            Chart.Add(new ChartDay(day, revenueByDay.GetValueOrDefault(day)));
        var realIds = completions.Where(x => x.PaymentMethod != "VNPAYDEMO").Select(x => x.OrderId).Distinct().ToArray();
        var items = await db.OrderItems.AsNoTracking().Where(x => realIds.Contains(x.OrderId)).ToListAsync();
        BestSellers = items.GroupBy(x => x.BookId).Select(x => new BestSeller(x.First().TitleSnapshot, x.Sum(y => y.Quantity)))
            .OrderByDescending(x => x.Quantity).ThenBy(x => x.Title).Take(5).ToList();
    }
}
