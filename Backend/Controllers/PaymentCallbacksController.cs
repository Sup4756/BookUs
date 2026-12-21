using BookUs.Backend.Contracts;
using BookUs.Models;
using System.Globalization;
using System.Text.Json.Serialization;
using BookUs.Data;
using BookUs.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
namespace BookUs.Backend.Controllers;
[ApiController,AllowAnonymous,Route("api/payments/vnpay")]
public sealed class PaymentCallbacksController(PaymentService payments,ApplicationDbContext db,IConfiguration config):ControllerBase
{
    public sealed record IpnResponse([property:JsonPropertyName("RspCode")]string RspCode,[property:JsonPropertyName("Message")]string Message);
    [HttpGet("ipn")]
    public async Task<IpnResponse> Ipn()
    {
        if(Request.Query.Any(x=>x.Value.Count!=1))return new("97","Invalid signature");
        try {var code=await payments.ReceiveAsync(Request.Query.ToDictionary(x=>x.Key,x=>x.Value.ToString(),StringComparer.Ordinal));return new(code,code is "00" or "02"?"Confirm received":"Not confirmed");}
        catch(Exception e) when(e is InvalidOperationException or DbUpdateException or System.Data.Common.DbException){return new("99","Retry later");}
    }
    [HttpGet("return")]
    [ProducesResponseType(typeof(PaymentReturnResponse),200)]
    public async Task<object> Return()
    {
        if(Request.Query.Any(x=>x.Value.Count!=1))throw new BusinessException("Kết quả trả về không hợp lệ.");
        var values=Request.Query.ToDictionary(x=>x.Key,x=>x.Value.ToString(),StringComparer.Ordinal);
        if(!VnpayProtocol.Verify(values,config["Vnpay:HashSecret"]??"")||values.GetValueOrDefault("vnp_TmnCode")!=config["Vnpay:TmnCode"])
            throw new BusinessException("Không xác minh được kết quả trả về.");
        var reference=values.GetValueOrDefault("vnp_TxnRef");var payment=await db.PaymentTransactions.AsNoTracking().SingleOrDefaultAsync(x=>x.MerchantReference==reference&&x.Method=="VNPAY")??throw new KeyNotFoundException();
        if(!long.TryParse(values.GetValueOrDefault("vnp_Amount"),NumberStyles.None,CultureInfo.InvariantCulture,out var amount)||amount!=payment.Amount*100)
            throw new BusinessException("Số tiền không khớp.");
        // Browser return cannot carry a bearer header; expose no owner/order data and never settle payment here.
        return new {verified=true,message="Dùng API đơn hàng sau đăng nhập để xem trạng thái đã được IPN xác nhận."};
    }
}
