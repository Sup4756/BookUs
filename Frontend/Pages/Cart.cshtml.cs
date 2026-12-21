using BookUs.Frontend.Infrastructure;using BookUs.Frontend.Models;using Microsoft.AspNetCore.Mvc;
namespace BookUs.Frontend.Pages;
public class CartModel(ApiClient api):ApiPage(api)
{
    public CartView Cart{get;set;}=new();public async Task OnGetAsync()=>Cart=await Api.Get<CartView>("api/cart");
    public Task<IActionResult> OnPostAsync(int bookId,int quantity)=>RunAsync(async()=>{await Api.Put("api/cart/items",new{bookId,quantity});});
    public Task<IActionResult> OnPostAcknowledgeAsync(string reviewToken)=>RunAsync(async()=>{await Api.Post("api/cart/acknowledge",new{reviewToken});});
}
