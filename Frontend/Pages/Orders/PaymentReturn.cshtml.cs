using BookUs.Frontend.Infrastructure;using BookUs.Frontend.Models;using Microsoft.AspNetCore.Mvc;using System.Text.Json.Nodes;
namespace BookUs.Frontend.Pages.Orders;
public class PaymentReturnModel(ApiClient api):ApiPage(api)
{
    public bool Verified{get;set;}public string Message{get;set;}="";public Order? Order{get;set;}
    public async Task OnGetAsync(long? orderId=null)
    {
        var query=string.Join("&",Request.Query.Where(x=>x.Key.StartsWith("vnp_",StringComparison.Ordinal)).SelectMany(x=>x.Value.Select(v=>Uri.EscapeDataString(x.Key)+"="+Uri.EscapeDataString(v??""))));
        var result=await Api.Get<JsonObject>("api/payments/vnpay/return?"+query);Verified=result["verified"]!.GetValue<bool>();Message=result["message"]!.GetValue<string>();
        var reference=Request.Query["vnp_TxnRef"].ToString();if(!orderId.HasValue&&Api.State.PaymentOrders.TryGetValue(reference,out var saved))orderId=saved;
        if(orderId.HasValue)Order=(await Api.Get<JsonObject>($"api/orders/{orderId}"))["order"].As<Order>();
    }
}
