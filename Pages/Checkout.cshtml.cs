using BookUs.Data;
using System.ComponentModel.DataAnnotations;
using BookUs.Models;
using BookUs.Security;
using BookUs.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
namespace BookUs.Pages;

public class CheckoutModel(CartService carts, OrderService orders, PaymentService payments, ApplicationDbContext db, CurrentActor actor, IConfiguration config) : UiPage
{
    [BindProperty] public CheckoutInput Input { get; set; } = new();
    public Cart Cart { get; set; } = new();
    public long Points { get; set; }
    public decimal Shipping { get; set; }
    public List<ShippingAddress> SavedAddresses { get; set; } = [];
    public List<DiscountCode> AvailableCodes { get; private set; } = [];
    public decimal CouponDiscount { get; private set; }
    public bool VnpayAvailable =>
        !string.IsNullOrWhiteSpace(config["Vnpay:TmnCode"]) &&
        !string.IsNullOrWhiteSpace(config["Vnpay:HashSecret"]) &&
        Uri.TryCreate(config["Vnpay:ReturnUrl"], UriKind.Absolute, out var returnUrl) && returnUrl.Scheme == "https";
    public async Task<IActionResult> OnGetAsync()
    {
        await LoadAsync();
        if (Cart.Items.Count == 0) return RedirectToPage("/Cart");
        if(CartRules.Issues(Cart).Length>0){TempData["Error"]="Giá/tồn thay đổi; rà soát và xác nhận lại giỏ.";return RedirectToPage("/Cart");}
        Input.Ticket = await orders.MakeTicketAsync(Cart);
        if (SavedAddresses.FirstOrDefault() is { } saved)
        {
            Input.ReceiverName = saved.ReceiverName;
            Input.ReceiverPhone = saved.ReceiverPhone;
            Input.Address = saved.Address;
        }
        return Page();
    }
    private async Task LoadAsync()
    {
        Cart = await carts.GetAsync();
        var user = await actor.RequireUserAsync();
        Points = await db.PointAccounts.Where(x => x.UserId == user.Id).Select(x => x.Balance).SingleAsync();
        Shipping = config.GetValue<decimal>("Checkout:ShippingFee", 25000m);
        Input.ReceiverEmail ??= user.Email;
        SavedAddresses = await db.ShippingAddresses.AsNoTracking().Where(x => x.UserId == user.Id)
            .OrderByDescending(x => x.IsDefault).ThenBy(x => x.Id).ToListAsync();
        AvailableCodes = await db.DiscountCodes.AsNoTracking().Where(x => x.IsActive)
            .OrderBy(x => x.MinimumSubtotal).ThenBy(x => x.Code).ToListAsync();
        if (!string.IsNullOrWhiteSpace(Input.DiscountCode))
        {
            try { CouponDiscount = await orders.QuoteDiscountAsync(Input.DiscountCode, Cart.Items.Sum(x => x.Book.SalePrice * x.Quantity)); }
            catch (InvalidOperationException ex) { ModelState.AddModelError("Input.DiscountCode", ex.Message); }
        }
    }
    public async Task<IActionResult> OnGetCouponQuoteAsync(string? code, long usedPoints = 0)
    {
        var cart = await carts.GetAsync();
        if (cart.Items.Count == 0) return BadRequest(new { error = "Giỏ hàng trống." });
        try
        {
            var subtotal = cart.Items.Sum(x => x.Book.SalePrice * x.Quantity);
            var user = await actor.RequireUserAsync();
            var balance = await db.PointAccounts.Where(x => x.UserId == user.Id).Select(x => x.Balance).SingleAsync();
            var pointDiscount = PaymentRules.Discount(subtotal, usedPoints, balance);
            var amount = Math.Min(await orders.QuoteDiscountAsync(code, subtotal), subtotal - pointDiscount);
            return new JsonResult(new { amount, message = amount > 0 ? $"Đã áp dụng mã, giảm {amount:N0}đ." : "Chưa nhập mã giảm giá." });
        }
        catch (InvalidOperationException ex) { return BadRequest(new { error = ex.Message }); }
    }
    public async Task<IActionResult> OnPostAsync()
    {
        if (Input.Method == "VNPAY" && !VnpayAvailable)
            ModelState.AddModelError("Input.Method", "VNPAY Sandbox chưa sẵn sàng. Vui lòng chọn COD hoặc quay lại sau.");
        try
        {
            if (ModelState.IsValid)
            {
                var order = await orders.CreateAsync(Input);
                if (Input.Method == "VNPAYDEMO")
                {
                    await payments.StartDemoAsync(order.Id);
                    return RedirectToPage("/Orders/DemoPayment", new { id = order.Id });
                }
                if (Input.Method == "VNPAY")
                {
                    try
                    {
                        var url = await payments.StartAsync(order.Id, HttpContext.Connection.RemoteIpAddress?.ToString() ?? "127.0.0.1");
                        return Redirect(url);
                    }
                    catch (Exception ex) when (ex is InvalidOperationException or DbUpdateException)
                    {
                        TempData["Error"] = ex is DbUpdateException
                            ? "Đã tạo đơn nhưng chưa mở được VNPAY. Vui lòng thử thanh toán lại từ chi tiết đơn."
                            : ex.Message;
                    }
                }
                return RedirectToPage("/Orders/Details", new { id = order.Id });
            }
        }
        catch (UnauthorizedAccessException) { return Forbid(); }
        catch (Exception ex) when (ex is InvalidOperationException or ValidationException)
        { ModelState.AddModelError(ex.Message.StartsWith("Mã") ? "Input.DiscountCode" : "", ex.Message); }
        catch (DbUpdateException)
        { ModelState.AddModelError("", "Giỏ hàng hoặc tồn kho vừa thay đổi. Vui lòng kiểm tra lại thông tin và xác nhận."); }
        await LoadAsync();
        if (Cart.Items.Count == 0) return RedirectToPage("/Cart");
        if(CartRules.Issues(Cart).Length>0){TempData["Error"]="Giá/tồn thay đổi; rà soát và xác nhận lại giỏ.";return RedirectToPage("/Cart");}
        Input.Ticket = await orders.MakeTicketAsync(Cart);
        ModelState.Remove("Input.Ticket");
        return Page();
    }
}

