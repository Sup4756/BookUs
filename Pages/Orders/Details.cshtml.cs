using BookUs.Models;
using BookUs.Services;
using Microsoft.AspNetCore.Mvc;

namespace BookUs.Pages.Orders;

/// <summary>Chi tiết một đơn + hủy đơn (chỉ khi còn "Chờ xác nhận").</summary>
public class DetailsModel : CommercePageModel
{
    public static readonly string[] CancelReasons =
    {
        "Đổi ý, không muốn mua nữa",
        "Đặt nhầm sản phẩm hoặc số lượng",
        "Muốn thay đổi địa chỉ / thông tin nhận hàng",
        "Tìm được nơi bán giá tốt hơn",
        "Khác"
    };

    private readonly IOrderService _orders;
    private readonly ICustomerTokenProvider _tokens;

    public DetailsModel(IOrderService orders, ICustomerTokenProvider tokens)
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
        ViewData["Title"] = $"Đơn {order.Code}";
        ViewData["ActivePage"] = "Orders";
        return Page();
    }

    public async Task<IActionResult> OnPostCancelAsync(string code, string? reason, string? note)
    {
        var token = _tokens.Peek();
        if (token == null) return NotFound();

        var detail = (note ?? string.Empty).Trim();
        var full = string.IsNullOrEmpty(reason) ? detail
                 : string.IsNullOrEmpty(detail) ? reason
                 : $"{reason}: {detail}";

        Flash(await _orders.CancelByCustomerAsync(token, code, full));
        return RedirectToPage(new { code });
    }
}
