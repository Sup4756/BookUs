using System.Security.Claims;
using BookUs.Data;
using BookUs.Models;
using BookUs.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace BookUs.Pages.Orders;

[Authorize]
public class IndexModel(ApplicationDbContext db) : PageModel
{
    [BindProperty(SupportsGet = true)] public int? BookId { get; set; }
    [BindProperty] public int Quantity { get; set; } = 1;
    [BindProperty] public int? EditionId { get; set; }
    [BindProperty] public string Address { get; set; } = "";
    public List<Book> Books { get; private set; } = [];
    public List<BookEdition> Editions { get; private set; } = [];
    public List<SaleOrder> Orders { get; private set; } = [];
    public Dictionary<int, List<SaleOrderItem>> Items { get; private set; } = [];
    public Dictionary<int, string> Titles { get; private set; } = [];
    [TempData] public string? Notice { get; set; }
    [TempData] public string? Error { get; set; }
    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;
    public async Task OnGetAsync() => await LoadAsync();
    public async Task<IActionResult> OnPostPlaceAsync(int bookId)
    {
        try { var id = await OrderWorkflow.PlaceAsync(db, UserId, bookId, EditionId, Quantity, Address); Notice = $"Đã tạo đơn hàng #{id}."; }
        catch (InvalidOperationException ex) { Error = ex.Message; }
        return RedirectToPage();
    }
    public async Task<IActionResult> OnPostReturnAsync(int itemId, int quantity, string reason)
    {
        var item = await db.SaleOrderItems.FindAsync(itemId);
        var order = item is null ? null : await db.SaleOrders.FindAsync(item.OrderId);
        if (order is null || order.UserId != UserId || order.Status != "Completed" || quantity < 1 || quantity > item!.Quantity || string.IsNullOrWhiteSpace(reason))
            Error = "Yêu cầu đổi/trả không hợp lệ.";
        else
        {
            var used = await db.ReturnRequests.Where(r => r.OrderItemId == itemId && r.Status != "Rejected").SumAsync(r => (int?)r.Quantity) ?? 0;
            if (used + quantity > item!.Quantity) Error = "Số lượng đổi/trả vượt quá số lượng đã mua.";
            else { db.ReturnRequests.Add(new ReturnRequest { OrderItemId = itemId, Quantity = quantity, Reason = reason.Trim() }); await db.SaveChangesAsync(); Notice = "Đã gửi yêu cầu đổi/trả."; }
        }
        return RedirectToPage();
    }
    private async Task LoadAsync()
    {
        Books = await db.Books.AsNoTracking().OrderBy(b => b.Title).ToListAsync();
        Editions = await db.BookEditions.AsNoTracking().ToListAsync();
        Orders = await db.SaleOrders.AsNoTracking().Where(o => o.UserId == UserId).OrderByDescending(o => o.Id).ToListAsync();
        var ids = Orders.Select(o => o.Id).ToList();
        Items = (await db.SaleOrderItems.AsNoTracking().Where(i => ids.Contains(i.OrderId)).ToListAsync()).GroupBy(i => i.OrderId).ToDictionary(g => g.Key, g => g.ToList());
        Titles = Books.ToDictionary(b => b.Id, b => b.Title);
    }
}
