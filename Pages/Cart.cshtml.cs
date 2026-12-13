using BookUs.Models;
using BookUs.Services;
using Microsoft.AspNetCore.Mvc;
namespace BookUs.Pages;

public class CartModel(CartService carts) : UiPage
{
    public Cart Cart { get; set; } = new();
    public async Task OnGetAsync() => Cart = await carts.GetAsync();
    public Task<IActionResult> OnPostAsync(int bookId, int quantity) => RunAsync(async () =>
    {
        await carts.SetAsync(bookId, quantity, false);
        return RedirectToPage();
    });
}

