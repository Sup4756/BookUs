using BookUs.Data;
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
    public async Task<IActionResult> OnGetAsync()
    {
        Cart = await carts.GetAsync();
        if (!Cart.Items.Any()) return RedirectToPage("/Cart");
        var user = await actor.RequireUserAsync();
        Points = await db.PointAccounts.Where(x => x.UserId == user.Id).Select(x => x.Balance).SingleAsync();
        Shipping = config.GetValue<decimal>("Checkout:ShippingFee", 25000m);
        Input.Ticket = await orders.MakeTicketAsync(Cart);
        Input.ReceiverEmail = user.Email;
        SavedAddresses = await db.ShippingAddresses.AsNoTracking().Where(x => x.UserId == user.Id)
            .OrderByDescending(x => x.IsDefault).ThenBy(x => x.Id).ToListAsync();
        if (SavedAddresses.FirstOrDefault() is { } saved)
        {
            Input.ReceiverName = saved.ReceiverName;
            Input.ReceiverPhone = saved.ReceiverPhone;
            Input.Address = saved.Address;
        }
        return Page();
    }
    public Task<IActionResult> OnPostAsync() => RunAsync(async () =>
    {
        if (!ModelState.IsValid) throw new InvalidOperationException("Kiểm tra thông tin giao nhận và số điểm.");
        var order = await orders.CreateAsync(Input);
        return RedirectToPage("/Orders/Details", new { id = order.Id });
    });
}

