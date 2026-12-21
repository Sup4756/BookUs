using BookUs.Data;
using BookUs.Models;
using BookUs.Services;
using BookUs.Security;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
namespace BookUs.Pages.Admin.Orders;
public class IndexModel(ApplicationDbContext db, OrderService orders, PaymentService payments,CurrentActor actor,PermissionAccess access) : UiPage
{
    [BindProperty(SupportsGet=true)] public string? Q { get; set; }
    [BindProperty(SupportsGet=true)] public string? Status { get; set; }
    [BindProperty(SupportsGet=true)] public DateTime? Date { get; set; }
    [BindProperty(SupportsGet=true)] public string? Transaction { get; set; }
    [BindProperty(SupportsGet=true)] public string? PaymentMethod { get; set; }
    [BindProperty(SupportsGet=true)] public string? PaymentStatus { get; set; }
    [BindProperty(SupportsGet=true)] public int OrderPage { get; set; } = 1;
    [BindProperty(SupportsGet=true)] public int PaymentPage { get; set; } = 1;
    public int OrderPages { get; set; }=1;
    public int PaymentPages { get; set; }=1;
    public bool CanProcess {get;private set;}
    public bool CanCancel {get;private set;}
    public List<Order> Orders { get; set; } = [];
    public List<CancellationRequest> Requests { get; set; } = [];
    public List<RefundCase> Refunds { get; set; } = [];
    public List<PaymentTransaction> Payments { get; set; } = [];
    public Dictionary<long, string> OrderCodes { get; set; } = [];
    public async Task OnGetAsync()
    {
        var current=await actor.RequireUserAsync();var grants=await access.ForUserAsync(current.Id);
        CanProcess=grants.Contains(Permissions.Orders);CanCancel=grants.Contains(Permissions.Cancel);
        if(grants.Contains(Permissions.OrdersRead))
        {
        var query = db.Orders.Include(x => x.Items).AsQueryable();
        if (!string.IsNullOrWhiteSpace(Q)) query = query.Where(x => x.Code.Contains(Q));
        if (!string.IsNullOrWhiteSpace(Status)) query = query.Where(x => x.OrderStatus == Status);
        if (Date.HasValue) { var day = DateTime.SpecifyKind(Date.Value.Date, DateTimeKind.Local).ToUniversalTime(); query = query.Where(x => x.CreatedAt >= day && x.CreatedAt < day.AddDays(1)); }
        OrderPages = Math.Max(1, (int)Math.Ceiling(await query.CountAsync() / 20.0));
        OrderPage = Math.Clamp(OrderPage, 1, OrderPages);
        Orders = await query.OrderByDescending(x => x.Id).Skip((OrderPage - 1) * 20).Take(20).ToListAsync();
        }
        if(CanCancel)Requests = await db.CancellationRequests.OrderByDescending(x => x.Id).Take(100).ToListAsync();
        if(grants.Contains(Permissions.Refunds))Refunds = await db.RefundCases.OrderByDescending(x => x.Id).Take(100).ToListAsync();
        if(grants.Contains(Permissions.Payments))
        {
        var paymentQuery = db.PaymentTransactions.AsQueryable();
        if (!string.IsNullOrWhiteSpace(Q)) paymentQuery = paymentQuery.Where(x => db.Orders.Any(o => o.Id == x.OrderId && o.Code.Contains(Q)));
        if (!string.IsNullOrWhiteSpace(Transaction)) paymentQuery = paymentQuery.Where(x => x.MerchantReference.Contains(Transaction) || (x.ProviderTransactionNo != null && x.ProviderTransactionNo.Contains(Transaction)));
        if (!string.IsNullOrWhiteSpace(PaymentMethod)) paymentQuery = paymentQuery.Where(x => x.Method == PaymentMethod);
        if (!string.IsNullOrWhiteSpace(PaymentStatus)) paymentQuery = paymentQuery.Where(x => x.Status == PaymentStatus);
        if (Date.HasValue) { var day = DateTime.SpecifyKind(Date.Value.Date, DateTimeKind.Local).ToUniversalTime(); paymentQuery = paymentQuery.Where(x => x.CreatedAt >= day && x.CreatedAt < day.AddDays(1)); }
        PaymentPages = Math.Max(1, (int)Math.Ceiling(await paymentQuery.CountAsync() / 20.0));
        PaymentPage = Math.Clamp(PaymentPage, 1, PaymentPages);
        Payments = await paymentQuery.OrderByDescending(x => x.Id).Skip((PaymentPage - 1) * 20).Take(20).ToListAsync();
        }
        var ids = Requests.Select(x => x.OrderId).Concat(Refunds.Select(x => x.OrderId)).Concat(Payments.Select(x => x.OrderId)).Distinct().ToArray();
        OrderCodes = await db.Orders.Where(x => ids.Contains(x.Id)).ToDictionaryAsync(x => x.Id, x => x.Code);
    }
    public Task<IActionResult> OnPostMoveAsync(long id, int version, string next, bool confirmCod, string reason) => RunAsync(async () =>
    { await orders.MoveAsync(id, version, next, confirmCod, reason ?? ""); return RedirectToPage(new { Q, Status, Date, Transaction, PaymentMethod, PaymentStatus, OrderPage, PaymentPage }); }, new { Q, Status, Date, Transaction, PaymentMethod, PaymentStatus, OrderPage, PaymentPage });
    public Task<IActionResult> OnPostCancelAsync(long requestId, bool accept, string reason) => RunAsync(async () =>
    { await orders.DecideCancelAsync(requestId, accept, reason); return RedirectToPage(new { Q, Status, Date, Transaction, PaymentMethod, PaymentStatus, OrderPage, PaymentPage }); }, new { Q, Status, Date, Transaction, PaymentMethod, PaymentStatus, OrderPage, PaymentPage });
    public Task<IActionResult> OnPostRefundAsync(long refundId, string reference, string note) => RunAsync(async () =>
    { await payments.ResolveRefundAsync(refundId, reference, note); return RedirectToPage(new { Q, Status, Date, Transaction, PaymentMethod, PaymentStatus, OrderPage, PaymentPage }); }, new { Q, Status, Date, Transaction, PaymentMethod, PaymentStatus, OrderPage, PaymentPage });
}

