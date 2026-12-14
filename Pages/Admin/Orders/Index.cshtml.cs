using BookUs.Data;
using BookUs.Models;
using BookUs.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace BookUs.Pages.Admin.Orders;

public class IndexModel(ApplicationDbContext db) : PageModel
{
    [BindProperty(SupportsGet = true)] public string? Status { get; set; }
    public List<SaleOrder> Orders { get; private set; } = [];
    public Dictionary<string, string> Customers { get; private set; } = [];
    public Dictionary<int, List<SaleOrderItem>> Items { get; private set; } = [];
    public Dictionary<int, string> Titles { get; private set; } = [];
    public Dictionary<int, List<PaymentTransaction>> Payments { get; private set; } = [];
    [TempData] public string? Notice { get; set; }
    [TempData] public string? Error { get; set; }
    public async Task OnGetAsync()
    {
        var query = db.SaleOrders.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(Status)) query = query.Where(o => o.Status == Status);
        Orders = await query.OrderByDescending(o => o.Id).Take(100).ToListAsync();
        Customers = await db.Users.AsNoTracking().ToDictionaryAsync(u => u.Id, u => u.Email);
        var ids = Orders.Select(o => o.Id).ToList();
        Items = (await db.SaleOrderItems.AsNoTracking().Where(i => ids.Contains(i.OrderId)).ToListAsync()).GroupBy(i => i.OrderId).ToDictionary(g => g.Key, g => g.ToList());
        Payments = (await db.PaymentTransactions.AsNoTracking().Where(p => ids.Contains(p.OrderId)).ToListAsync()).GroupBy(p => p.OrderId).ToDictionary(g => g.Key, g => g.ToList());
        Titles = await db.Books.IgnoreQueryFilters().AsNoTracking().ToDictionaryAsync(b => b.Id, b => b.Title);
    }
    public async Task<IActionResult> OnPostStatusAsync(int id, string action, string? tracking)
    {
        try { await OrderWorkflow.ChangeStatusAsync(db, id, action, tracking); Notice = "Đã cập nhật đơn hàng."; }
        catch (InvalidOperationException ex) { Error = ex.Message; }
        return RedirectToPage(new { Status });
    }
    public async Task<IActionResult> OnPostPaymentAsync(int id, string status, string? reference)
    {
        var payment = await db.PaymentTransactions.FindAsync(id);
        if (payment is null) Error = "Không tìm thấy giao dịch.";
        else if (status is not ("Paid" or "Failed" or "Refunded")) Error = "Trạng thái không hợp lệ.";
        else { payment.Status = status; payment.Reference = reference?.Trim(); await db.SaveChangesAsync(); Notice = "Đã cập nhật giao dịch."; }
        return RedirectToPage(new { Status });
    }
}
