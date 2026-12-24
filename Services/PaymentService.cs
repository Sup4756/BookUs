using System.Data;
using System.Globalization;
using BookUs.Data;
using BookUs.Models;
using BookUs.Security;
using Microsoft.EntityFrameworkCore;
namespace BookUs.Services;

public class PaymentService(ApplicationDbContext db, CurrentActor actor, IConfiguration config)
{
    public async Task<PaymentTransaction> StartDemoAsync(long orderId)
    {
        var user = await actor.RequirePermissionAsync(Permissions.Purchase);
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var order = await db.Orders.SingleOrDefaultAsync(x => x.Id == orderId && x.UserId == user.Id)
            ?? throw new UnauthorizedAccessException();
        if (order.OrderStatus != "Pending" || order.PaymentMethod != "VNPAYDEMO" || order.PaymentStatus == "Paid")
            throw new BusinessException("Đơn không còn cho phép thanh toán Demo.");
        await RequireNoPendingCancellationAsync(orderId);
        var payment = await db.PaymentTransactions.SingleOrDefaultAsync(x => x.OrderId == orderId && x.Method == "VNPAYDEMO" && x.Status == "Pending");
        if (payment is null)
        {
            payment = new PaymentTransaction
            {
                OrderId = order.Id, MerchantReference = "DEMO-" + Guid.NewGuid().ToString("N"),
                Method = "VNPAYDEMO", Amount = order.TotalAmount
            };
            db.PaymentTransactions.Add(payment);
            order.PaymentStatus = "Pending";
            order.Version++;
            await db.SaveChangesAsync();
        }
        await tx.CommitAsync();
        return payment;
    }

    public async Task CompleteDemoAsync(long orderId)
    {
        var user = await actor.RequirePermissionAsync(Permissions.Purchase);
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var order = await db.Orders.SingleOrDefaultAsync(x => x.Id == orderId && x.UserId == user.Id)
            ?? throw new UnauthorizedAccessException();
        if (order.PaymentMethod != "VNPAYDEMO" || order.OrderStatus != "Pending")
            throw new BusinessException("Đơn không còn cho phép thanh toán Demo.");
        if (order.PaymentStatus == "Paid") return;
        var payment = await db.PaymentTransactions.SingleOrDefaultAsync(x => x.OrderId == orderId && x.Method == "VNPAYDEMO" && x.Status == "Pending")
            ?? throw new BusinessException("Chưa có phiên thanh toán Demo.");
        if (payment.CreatedAt > DateTime.UtcNow.AddSeconds(-5))
            throw new BusinessException("Vui lòng đợi đủ 5 giây để hoàn tất mô phỏng thanh toán.");
        payment.Status = "Succeeded";
        payment.ResponseCode = "DEMO";
        payment.VerifiedAt = DateTime.UtcNow;
        payment.Version++;
        order.PaymentStatus = "Paid";
        order.UpdatedAt = DateTime.UtcNow;
        order.Version++;
        await db.SaveChangesAsync();
        await tx.CommitAsync();
    }

    private (string Merchant, string Secret, string ReturnUrl) Settings()
    {
        var merchant = config["Vnpay:TmnCode"];
        var secret = config["Vnpay:HashSecret"];
        var returnUrl = config["Vnpay:ReturnUrl"];
        if (string.IsNullOrWhiteSpace(merchant) || string.IsNullOrWhiteSpace(secret) ||
            !Uri.TryCreate(returnUrl, UriKind.Absolute, out var uri) || uri.Scheme != "https")
            throw new BusinessException("VNPAY Sandbox chưa được cấu hình. Không có giao dịch nào được giả lập thành công.");
        return (merchant, secret, returnUrl);
    }

    public async Task<string> StartAsync(long orderId, string ip)
    {
        var user = await actor.RequirePermissionAsync(Permissions.Purchase);
        var settings = Settings();
        var configuredUrl = config["Vnpay:PaymentUrl"] ?? "https://sandbox.vnpayment.vn/paymentv2/vpcpay.html";
        if (!Uri.TryCreate(configuredUrl, UriKind.Absolute, out var paymentUrl) || paymentUrl.Scheme != "https" ||
            !paymentUrl.IsDefaultPort || paymentUrl.UserInfo.Length != 0 || paymentUrl.Query.Length != 0 || paymentUrl.Fragment.Length != 0 ||
            paymentUrl.Host is not ("sandbox.vnpayment.vn" or "sandbox.vnpaytest.vn") || paymentUrl.AbsolutePath != "/paymentv2/vpcpay.html")
            throw new BusinessException("Vnpay:PaymentUrl phải là URL HTTPS của cổng VNPAY Sandbox được hỗ trợ.");
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var order = await db.Orders.SingleOrDefaultAsync(x => x.Id == orderId && x.UserId == user.Id)
            ?? throw new UnauthorizedAccessException();
        if (order.OrderStatus != "Pending" || order.PaymentMethod != "VNPAY" || order.PaymentStatus is "Paid" or "RefundRequired" or "Refunded")
            throw new ConflictException("Đơn không còn cho phép thanh toán.","payment_not_available");
        await RequireNoPendingCancellationAsync(orderId);
        if (order.TotalAmount < 5000 || order.TotalAmount != decimal.Truncate(order.TotalAmount) || order.TotalAmount > 9999999999m)
            throw new BusinessException("Số tiền đơn không phù hợp giới hạn giao dịch VNPAY Sandbox; không tự ghi nhận đã trả tiền.");
        var nowUtc = DateTime.UtcNow;
        if (await db.PaymentTransactions.AnyAsync(x => x.OrderId == order.Id && x.Method == "VNPAY" &&
            x.Status == "Pending" && x.CreatedAt > nowUtc.AddMinutes(-15)))
            throw new ConflictException("Giao dịch VNPAY trước vẫn đang chờ xác nhận. Vui lòng đợi kết quả hoặc thử lại sau 15 phút.","payment_attempt_pending");
        var payment = new PaymentTransaction
        {
            OrderId = order.Id, MerchantReference = Guid.NewGuid().ToString("N"), Method = "VNPAY", Amount = order.TotalAmount,
            CreatedAt = nowUtc
        };
        db.PaymentTransactions.Add(payment);
        order.PaymentStatus = "Pending";
        order.Version++;
        order.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
        var now = new DateTimeOffset(nowUtc, TimeSpan.Zero).ToOffset(TimeSpan.FromHours(7));
        var values = new Dictionary<string, string>
        {
            ["vnp_Version"] = "2.1.0", ["vnp_Command"] = "pay", ["vnp_TmnCode"] = settings.Merchant,
            ["vnp_Amount"] = checked((long)(order.TotalAmount * 100)).ToString(CultureInfo.InvariantCulture),
            ["vnp_CurrCode"] = "VND", ["vnp_TxnRef"] = payment.MerchantReference,
            ["vnp_OrderInfo"] = "Thanh toan BookUs " + order.Code, ["vnp_OrderType"] = "other",
            ["vnp_Locale"] = "vn", ["vnp_ReturnUrl"] = settings.ReturnUrl, ["vnp_IpAddr"] = ip,
            ["vnp_CreateDate"] = now.ToString("yyyyMMddHHmmss"), ["vnp_ExpireDate"] = now.AddMinutes(15).ToString("yyyyMMddHHmmss")
        };
        var url = paymentUrl.AbsoluteUri + "?" + VnpayProtocol.Canonical(values) +
            "&vnp_SecureHash=" + VnpayProtocol.Sign(values, settings.Secret);
        await tx.CommitAsync();
        return url;
    }

    public async Task<string> ReceiveAsync(IReadOnlyDictionary<string, string> values)
    {
        var settings = Settings();
        if (!VnpayProtocol.Verify(values, settings.Secret) ||
            values.GetValueOrDefault("vnp_TmnCode") != settings.Merchant) return "97";
        if (!values.TryGetValue("vnp_TxnRef", out var reference) || reference.Length > 64) return "01";
        if (!values.TryGetValue("vnp_Amount", out var amountText) || amountText.Length > 12 ||
            !long.TryParse(amountText, NumberStyles.None, CultureInfo.InvariantCulture, out var amount)) return "04";
        var responseCode = values.GetValueOrDefault("vnp_ResponseCode", "");
        var transactionStatus = values.GetValueOrDefault("vnp_TransactionStatus", "");
        if (responseCode.Length != 2 || !responseCode.All(char.IsAsciiDigit) ||
            transactionStatus.Length != 2 || !transactionStatus.All(char.IsAsciiDigit)) return "99";
        var success = responseCode == "00" && transactionStatus == "00";
        var providerNo = values.GetValueOrDefault("vnp_TransactionNo");
        if (success && (string.IsNullOrWhiteSpace(providerNo) || providerNo.Length > 100 ||
                        !providerNo.All(char.IsAsciiDigit) || providerNo == "0")) return "99";
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var payment = await db.PaymentTransactions.SingleOrDefaultAsync(x => x.MerchantReference == reference && x.Method == "VNPAY");
        if (payment is null) return "01";
        if (payment.Amount * 100 != amount || payment.Currency != "VND") return "04";
        var order = await db.Orders.SingleAsync(x => x.Id == payment.OrderId);
        if (order.PaymentMethod != "VNPAY" || order.TotalAmount != payment.Amount) return "04";
        if (payment.Status == "Succeeded") return payment.ProviderTransactionNo == providerNo && success ? "02" : "99";
        if (!success && payment.Status is "Failed" or "Cancelled") return "02";
        if (success && await db.PaymentTransactions.AnyAsync(x => x.Method == "VNPAY" &&
            x.ProviderTransactionNo == providerNo && x.Id != payment.Id)) return "02";
        payment.Status = success ? "Succeeded" : responseCode == "24" ? "Cancelled" : "Failed";
        payment.ResponseCode = responseCode;
        payment.ProviderTransactionNo = success ? providerNo : null;
        payment.VerifiedAt = DateTime.UtcNow;
        payment.Version++;
        if (success)
        {
            var alreadyReceived = await db.PaymentTransactions.AnyAsync(x => x.OrderId == order.Id && x.Id != payment.Id && x.Status == "Succeeded");
            if (order.OrderStatus == "Cancelled" || alreadyReceived)
            {
                db.RefundCases.Add(new RefundCase
                {
                    OrderId = order.Id, PaymentTransactionId = payment.Id, Amount = payment.Amount,
                    Reason = order.OrderStatus == "Cancelled" ? "Thanh toán đến sau khi hủy" : "Khoản thu trùng cần hoàn riêng"
                });
                if (order.OrderStatus == "Cancelled") order.PaymentStatus = "RefundRequired";
            }
            else order.PaymentStatus = "Paid";
        }
        else if (order.PaymentStatus is not ("Paid" or "RefundRequired" or "Refunded"))
        {
            var pending = await db.PaymentTransactions.AnyAsync(x => x.OrderId == order.Id && x.Id != payment.Id && x.Status == "Pending");
            order.PaymentStatus = pending ? "Pending" : "Unpaid";
        }
        order.Version++;
        order.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return "00";
    }

    private async Task RequireNoPendingCancellationAsync(long orderId)
    {
        if(await db.CancellationRequests.AnyAsync(x=>x.OrderId==orderId&&x.Status=="Pending"))
            throw new ConflictException("Yêu cầu hủy đang chờ xử lý; chưa thể tạo thanh toán mới.","cancellation_pending");
    }

    public async Task ResolveRefundAsync(long refundId, string reference, string note)
    {
        var staff = await actor.RequirePermissionAsync(Permissions.Refunds);
        if (string.IsNullOrWhiteSpace(reference) || reference.Length > 200 || string.IsNullOrWhiteSpace(note) || note.Length > 1000)
            throw new BusinessException("Nhập căn cứ xử lý Sandbox và ghi chú; không tự xác nhận hoàn tiền production.");
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var refund = await db.RefundCases.SingleOrDefaultAsync(x => x.Id == refundId)??throw new KeyNotFoundException();
        if (refund.Status == "Resolved") return;
        var payment = await db.PaymentTransactions.SingleAsync(x => x.Id == refund.PaymentTransactionId);
        var order = await db.Orders.SingleAsync(x => x.Id == refund.OrderId);
        if (payment.Status != "Succeeded" || refund.Amount > payment.Amount || refund.Amount <= 0)
            throw new BusinessException("Không có khoản thu hợp lệ tương ứng.");
        if (order.OrderStatus != "Cancelled" && !await db.PaymentTransactions.AnyAsync(x => x.OrderId == order.Id && x.Id != payment.Id && x.Status == "Succeeded"))
            throw new BusinessException("Chỉ xử lý khoản thu thừa hoặc tiền của đơn đã hủy.");
        refund.Status = "Resolved";
        refund.HandledByUserId = staff.Id;
        refund.HandledAt = DateTime.UtcNow;
        refund.ResolutionReference = reference.Trim();
        refund.ResolutionNote = note.Trim();
        await db.SaveChangesAsync();
        if (order.OrderStatus == "Cancelled")
        {
            var pending = await db.RefundCases.AnyAsync(x => x.OrderId == order.Id && x.Status != "Resolved");
            order.PaymentStatus = pending ? "RefundRequired" : "Refunded";
            order.Version++;
            await db.SaveChangesAsync();
        }
        // Resolving an excess receipt never changes the paid state of a live order.
        await tx.CommitAsync();
    }
}

