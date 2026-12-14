using BookUs.Data;
using BookUs.Models;
using BookUs.Security;
using BookUs.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
namespace BookUs.Pages.Orders;

public class DemoPaymentModel(ApplicationDbContext db, CurrentActor actor, PaymentService payments) : UiPage
{
    public Order Order { get; private set; } = null!;
    public int RemainingSeconds { get; private set; }

    public async Task<IActionResult> OnGetAsync(long id)
    {
        var user = await actor.RequireUserAsync();
        var order = await db.Orders.SingleOrDefaultAsync(x => x.Id == id && x.UserId == user.Id);
        if (order is null) return NotFound();
        if (order.PaymentMethod != "VNPAYDEMO" || order.PaymentStatus == "Paid") return RedirectToPage("/Orders/Details", new { id });
        var payment = await db.PaymentTransactions.SingleOrDefaultAsync(x => x.OrderId == id && x.Method == "VNPAYDEMO" && x.Status == "Pending");
        if (payment is null) return RedirectToPage("/Orders/Details", new { id });
        Order = order;
        RemainingSeconds = Math.Max(0, (int)Math.Ceiling((payment.CreatedAt.AddSeconds(5) - DateTime.UtcNow).TotalSeconds));
        return Page();
    }

    public Task<IActionResult> OnPostAsync(long id) => RunAsync(async () =>
    {
        await payments.CompleteDemoAsync(id);
        TempData["Notice"] = "Đặt hàng thành công. Thanh toán VNPay QR Demo đã được mô phỏng, không có tiền thật được chuyển.";
        return RedirectToPage("/Orders/Details", new { id });
    });
}
