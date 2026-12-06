using BookUs.Models;
using BookUs.Services;
using Microsoft.AspNetCore.Mvc;

namespace BookUs.Pages.Orders;

/// <summary>Màn hình xác nhận sau khi đặt hàng COD thành công.</summary>
public class SuccessModel : CommercePageModel
{
    private readonly IOrderService _orders;
    private readonly ICustomerTokenProvider _tokens;

    public SuccessModel(IOrderService orders, ICustomerTokenProvider tokens)
    {
        _orders = orders;
        _tokens = tokens;
    }

    public Order Order { get; private set; } = null!;

    public async Task<IActionResult> OnGetAsync(string code)
    {
        var token = _tokens.Peek();
        if (token == null) return NotFound();

        var order = await _orders.GetOrderAsync(token, code);
        if (order == null) return NotFound();

        Order = order;
        ViewData["Title"] = "Đặt hàng thành công";
        ViewData["ActivePage"] = "Orders";
        return Page();
    }
}
