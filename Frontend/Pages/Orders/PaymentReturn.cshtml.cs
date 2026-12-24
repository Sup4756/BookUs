using BookUs.Frontend.Infrastructure;
using BookUs.Frontend.Models;
using Microsoft.AspNetCore.Mvc;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace BookUs.Frontend.Pages.Orders;

public class PaymentReturnModel(ApiClient api) : ApiPage(api)
{
    public Order? Order { get; private set; }
    public PaymentTransaction? Payment { get; private set; }
    public string State { get; private set; } = "unavailable";
    public bool CanRetry { get; private set; }
    public string? Notice => TempData["PaymentReturnNotice"] as string;
    public string Title => State switch
    {
        "success" => "Thanh toán thành công",
        "failed" => "Thanh toán chưa thành công",
        "cancelled" => "Thanh toán đã bị hủy",
        "pending" => "Đang xác nhận thanh toán",
        "refund" => "Thông tin hoàn tiền",
        _ => "Chưa thể xem kết quả thanh toán"
    };
    public string Description => State switch
    {
        "success" => "BookUs đã ghi nhận thanh toán của bạn. Cảm ơn bạn đã chọn những cuốn sách yêu thích cùng chúng mình.",
        "failed" => "BookUs chưa ghi nhận thanh toán thành công cho lần giao dịch này. Bạn có thể xem đơn hàng và thử lại khi được phép.",
        "cancelled" => "Lần thanh toán này đã dừng. Bạn có thể xem lại đơn hàng trước khi quyết định thanh toán tiếp.",
        "pending" => "Kết quả đang được cập nhật. Bạn chưa cần thanh toán lại; BookUs sẽ kiểm tra thêm trong ít giây tới.",
        "refund" => "Đơn hàng có cập nhật về hoàn tiền. Vui lòng xem chi tiết đơn để theo dõi kết quả xử lý.",
        _ => "Thông tin hiện chưa tải được hoặc liên kết không còn phù hợp. Bạn có thể kiểm tra trong danh sách đơn hàng của mình."
    };
    public string StatusLabel => State switch
    {
        "success" => "Đã thanh toán", "failed" => "Chưa thanh toán", "cancelled" => "Đã hủy thanh toán",
        "pending" => "Chờ xác nhận", "refund" => "Theo dõi hoàn tiền", _ => "Chưa có thông tin"
    };
    public DateTime? DisplayTime => Payment?.VerifiedAt ?? Payment?.CreatedAt ?? Order?.CreatedAt;
    public string TimeLabel => Payment?.VerifiedAt is not null ? "Cập nhật lúc" : "Tạo lúc";

    public async Task OnGetAsync(long? orderId = null)
    {
        Response.Headers.CacheControl = "no-store";
        var callback = Request.Query.Where(x => x.Key.StartsWith("vnp_", StringComparison.Ordinal)).ToArray();
        var reference = Request.Query["vnp_TxnRef"].ToString();
        try
        {
            if (callback.Length > 0)
            {
                var query = string.Join("&", callback.SelectMany(x => x.Value.Select(v => Uri.EscapeDataString(x.Key) + "=" + Uri.EscapeDataString(v ?? ""))));
                var verified = await Api.Get<JsonObject>("api/payments/vnpay/return?" + query);
                if (verified["verified"]?.GetValue<bool>() != true) return;
                if (!orderId.HasValue && Api.State.PaymentOrders.TryGetValue(reference, out var saved)) orderId = saved;
                if (string.IsNullOrEmpty(reference)) return;
            }
            // Signed callbacks are verified above; plain own-order links only read the authenticated API.
            if (orderId.HasValue) await LoadAsync(orderId.Value, callback.Length > 0 ? reference : null);
        }
        catch (Exception error) when (IsReadFailure(error)) { Unavailable(); }
    }

    public async Task<IActionResult> OnGetStatusAsync(long orderId, string? reference)
    {
        Response.Headers.CacheControl = "no-store";
        try { await LoadAsync(orderId, reference); }
        catch (Exception error) when (IsReadFailure(error))
        {
            Unavailable();
            if (error is ApiFault { Status: 401 }) return new JsonResult(new { state = State }) { StatusCode = 401 };
        }
        return new JsonResult(new { state = State, canRetry = CanRetry });
    }

    public async Task<IActionResult> OnPostRetryAsync(long orderId)
    {
        try
        {
            await LoadAsync(orderId, null);
            if (CanRetry) return Redirect(await PaymentNavigation.Start(Api, orderId));
        }
        catch (Exception error) when (IsReadFailure(error)) { }
        TempData["PaymentReturnNotice"] = "Đơn hàng hiện chưa thể thanh toán lại. Vui lòng kiểm tra chi tiết đơn trước khi tiếp tục.";
        return RedirectToPage(new { orderId });
    }

    private async Task LoadAsync(long orderId, string? reference)
    {
        var data = await Api.Get<JsonObject>($"api/orders/{orderId}");
        var order = data["order"].As<Order>();
        var payments = data["transactions"].As<List<PaymentTransaction>>().Where(x => x.Method == "VNPAY").ToList();
        var payment = string.IsNullOrEmpty(reference)
            ? payments.OrderByDescending(x => x.Id).FirstOrDefault()
            : payments.FirstOrDefault(x => x.MerchantReference == reference);
        if (order.PaymentMethod != "VNPAY" || (!string.IsNullOrEmpty(reference) && payment is null)) { Unavailable(); return; }
        Order = order; Payment = payment;
        State = order.PaymentStatus switch
        {
            "Paid" => "success",
            "RefundRequired" or "Refunded" => "refund",
            _ when order.OrderStatus == "Cancelled" || payment?.Status == "Cancelled" => "cancelled",
            _ when payment?.Status == "Failed" => "failed",
            _ when payment?.Status == "Pending" || order.PaymentStatus == "Pending" => "pending",
            _ => "unavailable"
        };
        CanRetry = Api.Has("Purchase.Create") && !data["cancellationRequests"].As<List<CancellationRequest>>().Any(x=>x.Status=="Pending")
            && order.OrderStatus == "Pending" && order.PaymentStatus is not ("Paid" or "RefundRequired" or "Refunded")
            && !payments.Any(x => x.Status == "Pending" && x.CreatedAt > DateTime.UtcNow.AddMinutes(-15));
    }

    private void Unavailable() { Order = null; Payment = null; State = "unavailable"; CanRetry = false; }
    private static bool IsReadFailure(Exception error) => error is ApiFault or HttpRequestException or TaskCanceledException or JsonException;
}
