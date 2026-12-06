using BookUs.Models;
using BookUs.Services;
using Microsoft.AspNetCore.Mvc;

namespace BookUs.Pages.Orders;

/// <summary>Lịch sử đơn hàng của khách (theo CustomerToken), lọc theo trạng thái, phân trang.</summary>
public class IndexModel : CommercePageModel
{
    private const int PageSize = 5;

    private readonly IOrderService _orders;
    private readonly ICustomerTokenProvider _tokens;

    public IndexModel(IOrderService orders, ICustomerTokenProvider tokens)
    {
        _orders = orders;
        _tokens = tokens;
    }

    [BindProperty(SupportsGet = true)] public OrderStatus? Status { get; set; }
    [BindProperty(SupportsGet = true)] public int PageIndex { get; set; } = 1;

    public OrderPage Result { get; private set; } = new() { Page = 1, PageSize = PageSize };

    public async Task OnGetAsync()
    {
        var token = _tokens.Peek();
        if (token != null)
            Result = await _orders.GetOrdersAsync(token, Status, PageIndex, PageSize);

        ViewData["Title"] = "Đơn hàng của tôi";
        ViewData["ActivePage"] = "Orders";
    }
}
