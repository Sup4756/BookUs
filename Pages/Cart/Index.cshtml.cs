using BookUs.Options;
using BookUs.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace BookUs.Pages.Cart;

public class IndexModel : CommercePageModel
{
    private readonly ICartService _cart;
    private readonly ICustomerTokenProvider _tokens;
    private readonly ShopOptions _shop;

    public IndexModel(ICartService cart, ICustomerTokenProvider tokens, IOptions<ShopOptions> shop)
    {
        _cart = cart;
        _tokens = tokens;
        _shop = shop.Value;
    }

    public CartView CartData { get; private set; } = CartView.Empty;
    public bool VoucherEnabled => _shop.EnableVoucher;

    public async Task OnGetAsync()
    {
        var token = _tokens.Peek();   // chỉ xem giỏ: không cần tạo cookie
        if (token != null)
            CartData = await _cart.GetCartAsync(token);

        ViewData["Title"] = "Giỏ hàng";
        ViewData["ActivePage"] = "Cart";
    }

    /// <summary>Đổi số lượng: qty = số trong ô nhập, delta = −1/+1 (nút −/+) hoặc 0 (nhập tay).</summary>
    public async Task<IActionResult> OnPostUpdateAsync(int bookId, int qty, int delta)
    {
        Flash(await _cart.UpdateQuantityAsync(_tokens.GetOrCreate(), bookId, qty + delta));
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostRemoveAsync(int bookId)
    {
        Flash(await _cart.RemoveAsync(_tokens.GetOrCreate(), bookId));
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostClearAsync()
    {
        Flash(await _cart.ClearAsync(_tokens.GetOrCreate()));
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostApplyVoucherAsync(string? code)
    {
        Flash(await _cart.ApplyVoucherAsync(_tokens.GetOrCreate(), code));
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostRemoveVoucherAsync()
    {
        Flash(await _cart.RemoveVoucherAsync(_tokens.GetOrCreate()));
        return RedirectToPage();
    }
}
