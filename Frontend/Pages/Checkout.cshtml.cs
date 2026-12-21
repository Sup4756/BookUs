using BookUs.Frontend.Infrastructure;using BookUs.Frontend.Models;using Microsoft.AspNetCore.Mvc;using System.Text.Json.Nodes;using Microsoft.AspNetCore.WebUtilities;
namespace BookUs.Frontend.Pages;
public class CheckoutModel(ApiClient api):ApiPage(api)
{
    [BindProperty]public CheckoutInput Input{get;set;}=new();public CartView Cart{get;set;}=new();public QuoteView Quote{get;set;}=null!;public List<ShippingAddress> SavedAddresses{get;set;}=[];
    public async Task<IActionResult> OnGetAsync()
    {
        Cart=await Api.Get<CartView>("api/cart");if(Cart.Items.Count==0||Cart.NeedsAcknowledgement)return RedirectToPage("/Cart");
        try{Quote=(await Api.Post("api/checkout/quote",new{})).As<QuoteView>();}catch(ApiFault e)when(e.Status==409){TempData["Error"]=e.Message;return RedirectToPage("/Cart");}
        Input.Ticket=Quote.Ticket;var profile=await Api.Get<JsonObject>("api/profile");SavedAddresses=profile["addresses"].As<List<ShippingAddress>>();Input.ReceiverEmail=profile["email"]?.GetValue<string>();
        var address=SavedAddresses.FirstOrDefault(x=>x.IsDefault)??SavedAddresses.FirstOrDefault();if(address is not null){Input.ReceiverName=address.ReceiverName;Input.ReceiverPhone=address.ReceiverPhone;Input.Address=address.Address;}
        return Page();
    }
    public async Task<IActionResult> OnPostAsync()
    {
        try
        {
            var order=await Api.Post("api/orders",Input);var id=order!["id"]!.GetValue<long>();
            if(Input.Method=="VNPAY")
            {
                try{return Redirect(await PaymentNavigation.Start(Api,id));}
                catch(ApiFault e){TempData["Error"]="Đã tạo đơn; "+e.Message;}
            }
            return RedirectToPage("/Orders/Details",new{id});
        }
        catch(ApiFault e)when(e.Status is 400 or 409){TempData["Error"]=e.Message+" ("+e.Code+")";return RedirectToPage("/Cart");}
    }
}
public static class PaymentNavigation
{
    public static async Task<string> Start(ApiClient api,long orderId)
    {
        var result=await api.Post($"api/orders/{orderId}/payment");var url=result!["paymentUrl"]!.GetValue<string>();
        var uri=new Uri(url);if(uri.Scheme!="https")throw new ApiFault(400,"payment_url_invalid","Đường dẫn thanh toán chưa hợp lệ.");
        var reference=QueryHelpers.ParseQuery(uri.Query)["vnp_TxnRef"].ToString();api.State.PaymentOrders[reference]=orderId;return url;
    }
}
