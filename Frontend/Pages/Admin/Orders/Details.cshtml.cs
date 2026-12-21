using BookUs.Frontend.Infrastructure;using BookUs.Frontend.Models;using Microsoft.AspNetCore.Mvc;using System.Text.Json.Nodes;
namespace BookUs.Frontend.Pages.Admin.Orders;
[Microsoft.AspNetCore.Authorization.Authorize(Policy="Order.Read")]
public class DetailsModel(ApiClient api):ApiPage(api)
{
    public Order Order{get;set;}=new();public List<OrderStatusHistory> History{get;set;}=[];
    public async Task OnGetAsync(long id){var detail=await Api.Get<JsonObject>($"api/admin/orders/{id}");Order=detail["order"].As<Order>();History=detail["history"].As<List<OrderStatusHistory>>();}
}
