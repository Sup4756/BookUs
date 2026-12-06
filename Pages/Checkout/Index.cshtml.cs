using System.Globalization;
using BookUs.Services;
using Microsoft.AspNetCore.Mvc;

namespace BookUs.Pages.Checkout;

public class IndexModel : CommercePageModel
{
    private readonly ICartService _cart;
    private readonly IOrderService _orders;
    private readonly ICustomerTokenProvider _tokens;

    public IndexModel(ICartService cart, IOrderService orders, ICustomerTokenProvider tokens)
    {
        _cart = cart;
        _orders = orders;
        _tokens = tokens;
    }

    [BindProperty] public CheckoutInput Input { get; set; } = new();

    public CartView CartData { get; private set; } = CartView.Empty;

    /// <summary>Tổng tiền hiện tại dạng số nguyên (đồng), gửi kèm form để server đối chiếu lúc đặt.</summary>
    public string ExpectedTotalValue =>
        ((long)Math.Round(CartData.Total, 0, MidpointRounding.AwayFromZero)).ToString(CultureInfo.InvariantCulture);

    public async Task<IActionResult> OnGetAsync()
    {
        var token = _tokens.Peek();
        if (token != null)
            CartData = await _cart.GetCartAsync(token);

        if (CartData.IsEmpty)
        {
            FlashError("Giỏ hàng đang trống – hãy chọn sách trước khi đặt hàng.");
            return RedirectToPage("/Cart/Index");
        }
        if (CartData.HasIssues)
        {
            FlashError("Giỏ hàng có sản phẩm cần xử lý trước khi đặt hàng.");
            return RedirectToPage("/Cart/Index");
        }

        // Khách từng đặt hàng: điền sẵn thông tin nhận hàng gần nhất cho đỡ nhập lại
        var last = await _orders.GetLastReceiverAsync(token!);
        if (last != null) Input = last;

        SetTitle();
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        var token = _tokens.GetOrCreate();
        CartData = await _cart.GetCartAsync(token);

        // Giỏ trống (VD: đã đặt ở tab khác, hoặc bấm đặt 2 lần)
        if (CartData.IsEmpty)
        {
            FlashError("Giỏ hàng đang trống nên không thể đặt hàng. Nếu bạn vừa đặt xong, hãy xem mục Đơn hàng.");
            return RedirectToPage("/Cart/Index");
        }

        // Thiếu/sai thông tin nhận hàng → hiện lỗi ngay tại từng ô
        if (!ModelState.IsValid)
        {
            SetTitle();
            return Page();
        }

        var result = await _orders.PlaceOrderAsync(token, Input);
        if (result.Success)
        {
            return RedirectToPage("/Orders/Success", new { code = result.Order!.Code });
        }

        // Thất bại: hiện lỗi từng ô + lỗi chung, đồng thời tải lại giỏ mới nhất (tổng tiền có thể đã đổi)
        foreach (var (field, message) in result.FieldErrors)
            ModelState.AddModelError($"{nameof(Input)}.{field}", message);
        if (result.FieldErrors.Count == 0 && !string.IsNullOrEmpty(result.Message))
            ModelState.AddModelError(string.Empty, result.Message);

        CartData = await _cart.GetCartAsync(token);
        if (CartData.IsEmpty)
        {
            FlashError(result.Message ?? "Giỏ hàng đang trống.");
            return RedirectToPage("/Cart/Index");
        }

        SetTitle();
        return Page();
    }

    private void SetTitle()
    {
        ViewData["Title"] = "Đặt hàng";
        ViewData["ActivePage"] = "Cart";
    }
}
