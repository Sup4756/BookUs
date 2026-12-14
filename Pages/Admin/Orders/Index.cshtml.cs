using BookUs.Data;
using BookUs.Models;
using BookUs.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
namespace BookUs.Pages.Admin.Orders;
public class IndexModel(ApplicationDbContext db, OrderService orders, PaymentService payments) : UiPage
{
    [BindProperty(SupportsGet=true)] public string? Q { get; set; }
    [BindProperty(SupportsGet=true)] public string? Status { get; set; }
    [BindProperty(SupportsGet=true)] public DateTime? Date { get; set; }
    [BindProperty(SupportsGet=true)] public string? Transaction { get; set; }
    [BindProperty(SupportsGet=true)] public string? PaymentMethod { get; set; }
    [BindProperty(SupportsGet=true)] public string? PaymentStatus { get; set; }
    public List<Order> Orders { get; set; } = [];
    public List<CancellationRequest> Requests { get; set; } = [];
    public List<RefundCase> Refunds { get; set; } = [];
    public List<PaymentTransaction> Payments { get; set; } = [];
    public async Task OnGetAsync()
    {
        var query = db.Orders.Include(x => x.Items).AsQueryable();
        if (!string.IsNullOrWhiteSpace(Q)) query = query.Where(x => x.Code.Contains(Q));
        if (!string.IsNullOrWhiteSpace(Status)) query = query.Where(x => x.OrderStatus == Status);
        if (Date.HasValue) { var day = Date.Value.Date; query = query.Where(x => x.CreatedAt >= day && x.CreatedAt < day.AddDays(1)); }
        Orders = await query.OrderByDescending(x => x.Id).Take(100).ToListAsync();
        Requests = await db.CancellationRequests.OrderByDescending(x => x.Id).Take(100).ToListAsync();
        Refunds = await db.RefundCases.OrderByDescending(x => x.Id).Take(100).ToListAsync();
        var paymentQuery = db.PaymentTransactions.AsQueryable();
        if (!string.IsNullOrWhiteSpace(Transaction)) paymentQuery = paymentQuery.Where(x => x.MerchantReference.Contains(Transaction) || (x.ProviderTransactionNo != null && x.ProviderTransactionNo.Contains(Transaction)));
        if (!string.IsNullOrWhiteSpace(PaymentMethod)) paymentQuery = paymentQuery.Where(x => x.Method == PaymentMethod);
        if (!string.IsNullOrWhiteSpace(PaymentStatus)) paymentQuery = paymentQuery.Where(x => x.Status == PaymentStatus);
        if (Date.HasValue) { var day = Date.Value.Date; paymentQuery = paymentQuery.Where(x => x.CreatedAt >= day && x.CreatedAt < day.AddDays(1)); }
        Payments = await paymentQuery.OrderByDescending(x => x.Id).Take(100).ToListAsync();
    }
    public Task<IActionResult> OnPostMoveAsync(long id, int version, string next, bool confirmCod, string reason) => RunAsync(async () =>
    { await orders.MoveAsync(id, version, next, confirmCod, reason ?? ""); return RedirectToPage(); });
    public Task<IActionResult> OnPostCancelAsync(long requestId, bool accept, string reason) => RunAsync(async () =>
    { await orders.DecideCancelAsync(requestId, accept, reason); return RedirectToPage(); });
    public Task<IActionResult> OnPostRefundAsync(long refundId, string reference, string note) => RunAsync(async () =>
    { await payments.ResolveRefundAsync(refundId, reference, note); return RedirectToPage(); });
}

