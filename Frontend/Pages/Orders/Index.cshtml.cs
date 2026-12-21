using BookUs.Frontend.Infrastructure;using BookUs.Frontend.Models;using Microsoft.AspNetCore.Mvc;
namespace BookUs.Frontend.Pages.Orders;
public class IndexModel(ApiClient api):ApiPage(api)
{
    [BindProperty(SupportsGet=true)]public int PageNumber{get;set;}=1;public int TotalPages{get;set;}=1;public List<Order> Orders{get;set;}=[];
    public async Task OnGetAsync(){var data=await Api.Get<PageData<Order>>($"api/orders?page={PageNumber}");Orders=data.Items;TotalPages=Math.Max(1,(int)Math.Ceiling(data.Total/20d));}
}
