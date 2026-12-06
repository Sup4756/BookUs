using BookUs.Models;
using BookUs.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace BookUs.Pages.Admin.Orders;

public class IndexModel : PageModel
{
    private const int PageSize = 15;

    private readonly IOrderService _orders;

    public IndexModel(IOrderService orders) => _orders = orders;

    [BindProperty(SupportsGet = true)] public OrderStatus? Status { get; set; }
    [BindProperty(SupportsGet = true)] public string? Q { get; set; }
    [BindProperty(SupportsGet = true)] public int PageIndex { get; set; } = 1;

    public OrderPage Result { get; private set; } = new() { Page = 1, PageSize = PageSize };
    public Dictionary<OrderStatus, int> Counts { get; private set; } = new();

    public async Task OnGetAsync()
    {
        Counts = await _orders.GetStatusCountsAsync();
        Result = await _orders.GetAdminOrdersAsync(Status, Q, PageIndex, PageSize);
        ViewData["Title"] = "Quản lý đơn hàng";
    }

    public int CountOf(OrderStatus s) => Counts.TryGetValue(s, out var n) ? n : 0;
}
