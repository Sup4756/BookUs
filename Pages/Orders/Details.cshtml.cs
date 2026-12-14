using BookUs.Data;
using BookUs.Models;
using BookUs.Security;
using BookUs.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
namespace BookUs.Pages.Orders;

public class DetailsModel(ApplicationDbContext db, CurrentActor actor, OrderService orders, PaymentService payments) : UiPage
{
    public Order Order { get; set; } = null!;
    public List<CancellationRequest> Requests { get; set; } = [];
    public List<PaymentTransaction> Payments { get; set; } = [];
    public bool VnpayAttemptActive => Payments.Any(x => x.Method == "VNPAY" && x.Status == "Pending" &&
        x.CreatedAt > DateTime.UtcNow.AddMinutes(-15));
    public List<RefundCase> Refunds { get; set; } = [];
    public List<OrderStatusHistory> History { get; set; } = [];
    public async Task<IActionResult> OnGetAsync(long id)
    {
        var user = await actor.RequireUserAsync();
        var order = await db.Orders.Include(x => x.Items).SingleOrDefaultAsync(x => x.Id == id && x.UserId == user.Id);
        if (order is null) return NotFound();
        Order = order;
        Requests = await db.CancellationRequests.Where(x => x.OrderId == id).OrderByDescending(x => x.Id).ToListAsync();
        Payments = await db.PaymentTransactions.Where(x => x.OrderId == id).OrderByDescending(x => x.Id).ToListAsync();
        Refunds = await db.RefundCases.Where(x => x.OrderId == id).OrderByDescending(x => x.Id).ToListAsync();
        History = await db.OrderStatusHistories.Where(x => x.OrderId == id).OrderBy(x => x.Id).ToListAsync();
        return Page();
    }
    public Task<IActionResult> OnPostCancelAsync(long id, string reason) => RunAsync(async () =>
    {
        await orders.RequestCancelAsync(id, reason); return RedirectToPage(new { id });
    });
    public Task<IActionResult> OnPostPayAsync(long id) => RunAsync(async () =>
    {
        var url = await payments.StartAsync(id, HttpContext.Connection.RemoteIpAddress?.ToString() ?? "127.0.0.1");
        return Redirect(url);
    });
    public Task<IActionResult> OnPostPayDemoAsync(long id) => RunAsync(async () =>
    {
        await payments.StartDemoAsync(id);
        return RedirectToPage("/Orders/DemoPayment", new { id });
    });
}

