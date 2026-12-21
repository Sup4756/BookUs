using BookUs.Frontend.Infrastructure;using BookUs.Frontend.Models;using Microsoft.AspNetCore.Mvc;using System.Text.Json.Nodes;
namespace BookUs.Frontend.Pages.Orders;
public class DetailsModel(ApiClient api):ApiPage(api)
{
    public Order Order{get;set;}=new();public List<CancellationRequest> Requests{get;set;}=[];public List<PaymentTransaction> Payments{get;set;}=[];public List<RefundCase> Refunds{get;set;}=[];public List<OrderStatusHistory> History{get;set;}=[];
    public bool VnpayAttemptActive=>Payments.Any(x=>x.Method=="VNPAY"&&x.Status=="Pending"&&x.CreatedAt>DateTime.UtcNow.AddMinutes(-15));
    public async Task OnGetAsync(long id){var data=await Api.Get<JsonObject>($"api/orders/{id}");Order=data["order"].As<Order>();Requests=data["cancellationRequests"].As<List<CancellationRequest>>();Payments=data["transactions"].As<List<PaymentTransaction>>();Refunds=data["refunds"].As<List<RefundCase>>();History=data["history"].As<List<OrderStatusHistory>>();}
    public Task<IActionResult> OnPostCancelAsync(long id,string reason)=>RunAsync(async()=>{await Api.Post($"api/orders/{id}/cancellation-requests",new{reason});},new{id});
    public async Task<IActionResult> OnPostPayAsync(long id)=>Redirect(await PaymentNavigation.Start(Api,id));
}
