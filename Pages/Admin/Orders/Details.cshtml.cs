using BookUs.Models;
using BookUs.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace BookUs.Pages.Admin.Orders;

/// <summary>Quản trị xử lý đơn: Xác nhận → Giao hàng → Đã giao (thu tiền COD); hủy khi Chờ xác nhận/Đã xác nhận.</summary>
public class DetailsModel : PageModel
{
    private readonly IOrderService _orders;

    public DetailsModel(IOrderService orders) => _orders = orders;

    public Order Order { get; private set; } = null!;

    public async Task<IActionResult> OnGetAsync(int id)
    {
        var order = await _orders.GetOrderByIdAsync(id);
        if (order == null) return NotFound();

        Order = order;
        ViewData["Title"] = $"Đơn {order.Code}";
        return Page();
    }

    public async Task<IActionResult> OnPostChangeStatusAsync(int id, OrderStatus to, string? reason)
    {
        var result = await _orders.AdminChangeStatusAsync(id, to, reason);
        TempData[result.Success ? "AdminMsg" : "AdminErr"] = result.Message;
        return RedirectToPage(new { id });
    }
}
