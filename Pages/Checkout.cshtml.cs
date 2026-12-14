using BookUs.Data;
using System.ComponentModel.DataAnnotations;
using BookUs.Models;
using BookUs.Security;
using BookUs.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
namespace BookUs.Pages;

public class CheckoutModel(CartService carts, OrderService orders, ApplicationDbContext db, CurrentActor actor, IConfiguration config) : UiPage
{
    [BindProperty] public CheckoutInput Input { get; set; } = new();
    public Cart Cart { get; set; } = new();
    public long Points { get; set; }
    public decimal Shipping { get; set; }
    public List<ShippingAddress> SavedAddresses { get; set; } = [];
    public bool VnpayAvailable =>
        !string.IsNullOrWhiteSpace(config["Vnpay:TmnCode"]) &&
        !string.IsNullOrWhiteSpace(config["Vnpay:HashSecret"]) &&
        Uri.TryCreate(config["Vnpay:ReturnUrl"], UriKind.Absolute, out var returnUrl) && returnUrl.Scheme == "https";
    public async Task<IActionResult> OnGetAsync()
    {
        await LoadAsync();
        if (Cart.Items.Count == 0) return RedirectToPage("/Cart");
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
                return RedirectToPage("/Orders/Details", new { id = order.Id });
            }
        }
        catch (UnauthorizedAccessException) { return Forbid(); }
        catch (Exception ex) when (ex is InvalidOperationException or ValidationException)
        { ModelState.AddModelError("", ex.Message); }
        catch (DbUpdateException)
        { ModelState.AddModelError("", "Giỏ hàng hoặc tồn kho vừa thay đổi. Vui lòng kiểm tra lại thông tin và xác nhận."); }
        await LoadAsync();
        if (Cart.Items.Count == 0) return RedirectToPage("/Cart");
        Input.Ticket = await orders.MakeTicketAsync(Cart);
        ModelState.Remove("Input.Ticket");
        return Page();
    }
}

