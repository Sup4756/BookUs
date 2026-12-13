using BookUs.Data;
using BookUs.Security;
using BookUs.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
namespace BookUs.Controllers;

[ApiController]
[Route("payments/vnpay")]
public class PaymentsController(PaymentService payments, ApplicationDbContext db, CurrentActor actor, ILogger<PaymentsController> logger) : ControllerBase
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
        var user = await actor.RequireUserAsync();
        var reference = Request.Query["vnp_TxnRef"].ToString();
        var orderId = await db.PaymentTransactions.Where(x => x.MerchantReference == reference)
            .Join(db.Orders.Where(x => x.UserId == user.Id), p => p.OrderId, o => o.Id, (p, o) => (long?)o.Id).SingleOrDefaultAsync();
        if (orderId is null) return NotFound();
        return RedirectToPage("/Orders/Details", new { id = orderId.Value });
    }
}

