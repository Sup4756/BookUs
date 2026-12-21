using BookUs.Models;
using BookUs.Services;
using Microsoft.AspNetCore.Mvc;
namespace BookUs.Pages;

public class CartModel(CartService carts) : UiPage
{
    public Cart Cart { get; set; } = new();
    public string ReviewToken {get;private set;}="";
    public async Task OnGetAsync() {Cart = await carts.GetAsync();ReviewToken=carts.CreateReviewToken(Cart);}
    public Task<IActionResult> OnPostAcknowledgeAsync(string reviewToken)=>RunAsync(async()=>
    {await carts.AcknowledgeAsync(reviewToken);return RedirectToPage();});
    public Task<IActionResult> OnPostAsync(int bookId, int quantity) => RunAsync(async () =>
    {
        await carts.SetAsync(bookId, quantity, false);
        return RedirectToPage();
    });
}

