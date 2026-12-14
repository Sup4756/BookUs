using BookUs.Data;
using BookUs.Security;
using BookUs.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Globalization;
namespace BookUs.Controllers;

[ApiController]
[Route("payments/vnpay")]
public class PaymentsController(PaymentService payments, ApplicationDbContext db, CurrentActor actor, IConfiguration config, ILogger<PaymentsController> logger) : Controller
{
    [AllowAnonymous]
    [HttpGet("ipn")]
    public async Task<IActionResult> Ipn()
    {
        if (Request.Query.Any(x => x.Value.Count != 1)) return Ok(new { RspCode = "97", Message = "Invalid signature" });
        try
        {
            var code = await payments.ReceiveAsync(Request.Query.ToDictionary(x => x.Key, x => x.Value.ToString(), StringComparer.Ordinal));
            return Ok(new { RspCode = code, Message = code is "00" or "02" ? "Confirm received" : "Not confirmed" });
        }
        catch (Exception ex) when (ex is InvalidOperationException or Microsoft.EntityFrameworkCore.DbUpdateException or System.Data.Common.DbException)
        {
            logger.LogWarning("IPN could not be applied; no signature or payload is logged.");
            return Ok(new { RspCode = "99", Message = "Retry later" });
        }
    }
    [Authorize]
    [HttpGet("return")]
    public async Task<IActionResult> Return()
    {
        if (Request.Query.Any(x => x.Value.Count != 1)) return BadRequest();
        var user = await actor.RequireUserAsync();
        var reference = Request.Query["vnp_TxnRef"].ToString();
        var payment = await db.PaymentTransactions.Where(x => x.MerchantReference == reference && x.Method == "VNPAY")
            .Join(db.Orders.Where(x => x.UserId == user.Id), p => p.OrderId, o => o.Id,
                (p, o) => new { OrderId = o.Id, p.Amount, o.PaymentStatus }).SingleOrDefaultAsync();
        if (payment is null) return NotFound();
        var values = Request.Query.ToDictionary(x => x.Key, x => x.Value.ToString(), StringComparer.Ordinal);
        var verified = VnpayProtocol.Verify(values, config["Vnpay:HashSecret"] ?? "") &&
            values.GetValueOrDefault("vnp_TmnCode") == config["Vnpay:TmnCode"] &&
            long.TryParse(values.GetValueOrDefault("vnp_Amount"), NumberStyles.None, CultureInfo.InvariantCulture, out var returnedAmount) &&
            returnedAmount == payment.Amount * 100;
        if (!verified)
            TempData["Error"] = "Không xác thực được kết quả trả về từ VNPAY. Trạng thái đơn chưa thay đổi.";
        else if (payment.PaymentStatus == "Paid")
            TempData["Notice"] = "BookUs đã xác nhận thanh toán VNPAY cho đơn này.";
        else if (payment.PaymentStatus is "RefundRequired" or "Refunded")
            TempData["Notice"] = "Đơn đã hủy sau khi thanh toán. Vui lòng xem trạng thái hoàn tiền trong chi tiết đơn.";
        else if (values.GetValueOrDefault("vnp_ResponseCode") == "00" && values.GetValueOrDefault("vnp_TransactionStatus") == "00")
            TempData["Notice"] = "VNPAY đã chuyển bạn về BookUs. Đơn đang chờ xác nhận thanh toán tự động; vui lòng tải lại sau ít phút.";
        else
            TempData["Error"] = "Giao dịch VNPAY chưa thành công. Vui lòng xem trạng thái trong chi tiết đơn trước khi thử lại.";
        return RedirectToPage("/Orders/Details", new { id = payment.OrderId });
    }
}

