using BookUs.Frontend.Infrastructure;using BookUs.Frontend.Models;using Microsoft.AspNetCore.Mvc;using System.Text.Json.Nodes;
namespace BookUs.Frontend.Pages.Admin.Orders;
public class IndexModel(ApiClient api):ApiPage(api)
{
    [BindProperty(SupportsGet=true)]public string? Q{get;set;}[BindProperty(SupportsGet=true)]public string? Status{get;set;}[BindProperty(SupportsGet=true)]public DateTime? Date{get;set;}[BindProperty(SupportsGet=true)]public string? Transaction{get;set;}[BindProperty(SupportsGet=true)]public string? PaymentMethod{get;set;}[BindProperty(SupportsGet=true)]public string? PaymentStatus{get;set;}
    [BindProperty(SupportsGet=true)]public int OrderPage{get;set;}=1;[BindProperty(SupportsGet=true)]public int PaymentPage{get;set;}=1;
    public int OrderPages{get;set;}=1;public int PaymentPages{get;set;}=1;public bool CanProcess=>Api.Has("Order.Process");public bool CanCancel=>Api.Has("Order.Cancel");
    public List<Order> Orders{get;set;}=[];public List<CancellationRequest> Requests{get;set;}=[];public List<PaymentTransaction> Payments{get;set;}=[];public List<RefundCase> Refunds{get;set;}=[];public Dictionary<long,string> OrderCodes{get;set;}=[];
    public async Task OnGetAsync()
    {
        if(Api.Has("Order.Read")){var data=await Api.Get<PageData<Order>>("api/admin/orders?"+ApiClient.Query(("q",Q),("status",Status),("date",Date?.ToString("yyyy-MM-dd")),("page",OrderPage)));OrderPages=Math.Max(1,(int)Math.Ceiling(data.Total/20d));foreach(var summary in data.Items){var detail=(await Api.Get<JsonObject>($"api/admin/orders/{summary.Id}"))["order"].As<Order>();Orders.Add(detail);OrderCodes[detail.Id]=detail.Code;}}
        if(CanCancel)Requests=await Api.Get<List<CancellationRequest>>("api/admin/cancellation-requests");
        if(Api.Has("Refund.Resolve"))Refunds=await Api.Get<List<RefundCase>>("api/admin/refunds");
        if(Api.Has("Payment.Read"))
        {
            var filter=ApiClient.Query(("q",!string.IsNullOrWhiteSpace(Q)?Q:Transaction),("method",PaymentMethod),("status",PaymentStatus),("date",Date?.ToString("yyyy-MM-dd")));
            if(!string.IsNullOrWhiteSpace(Q)&&!string.IsNullOrWhiteSpace(Transaction))
            {
                if(PaymentPage<1||((long)PaymentPage-1)*20>int.MaxValue)throw new ApiFault(400,"invalid_pagination","Trang không hợp lệ.");
                var all=new List<PaymentTransaction>();for(var page=1;;page++){var data=await Api.Get<PageData<PaymentTransaction>>($"api/admin/payments?{filter}&page={page}");all.AddRange(data.Items);if(page*20L>=data.Total)break;}
                var matches=all.Where(x=>x.MerchantReference.Contains(Transaction,StringComparison.OrdinalIgnoreCase)||x.ProviderTransactionNo?.Contains(Transaction,StringComparison.OrdinalIgnoreCase)==true).ToList();PaymentPages=Math.Max(1,(int)Math.Ceiling(matches.Count/20d));Payments=matches.Skip((PaymentPage-1)*20).Take(20).ToList();
            }
            else{var data=await Api.Get<PageData<PaymentTransaction>>($"api/admin/payments?{filter}&page={PaymentPage}");Payments=data.Items;PaymentPages=Math.Max(1,(int)Math.Ceiling(data.Total/20d));}
        }
    }
    public Task<IActionResult> OnPostMoveAsync(long id,int version,string next,bool confirmCod,string? reason)=>RunAsync(async()=>{await Api.Post($"api/admin/orders/{id}/"+(next=="Cancelled"?"cancel":"status"),new{version,next,confirmCod,reason=reason??""});});
    public Task<IActionResult> OnPostCancelAsync(long requestId,bool accept,string reason)=>RunAsync(async()=>{await Api.Post($"api/admin/cancellation-requests/{requestId}/decision",new{accept,reason});});
    public Task<IActionResult> OnPostRefundAsync(long refundId,string reference,string note)=>RunAsync(async()=>{await Api.Post($"api/admin/refunds/{refundId}/resolve",new{reference,note});});
}
