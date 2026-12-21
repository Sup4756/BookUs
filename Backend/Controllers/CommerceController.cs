using BookUs.Backend.Contracts;
using BookUs.Models;
using System.ComponentModel.DataAnnotations;
using BookUs.Data;
using BookUs.Security;
using BookUs.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
namespace BookUs.Backend.Controllers;

[ApiController,Route("api")]
public sealed class CommerceController(ApplicationDbContext db,CartService carts,OrderService orders,PaymentService payments,CurrentActor actor,IConfiguration config):ControllerBase
{
    public sealed record CartInput([Range(1,int.MaxValue)]int BookId,[Range(0,1000000)]int Quantity,bool Add=false);
    public sealed record QuoteInput([Range(0,long.MaxValue)]long UsedPoints=0,[MaxLength(32)]string? DiscountCode=null);
    public sealed record Cancellation([Required,MaxLength(500)]string Reason);
    public sealed record Move(int Version,[Required]string Next,bool ConfirmCod,[MaxLength(500)]string? Reason);
    public sealed record CancelDecision(bool Accept,[Required,MaxLength(500)]string Reason);
    public sealed record RefundInput([Required,MaxLength(200)]string Reference,[Required,MaxLength(1000)]string Note);
    public sealed record Acknowledgement([Required,MaxLength(200000)]string ReviewToken);
    [AllowAnonymous,HttpGet("cart")]
    [ProducesResponseType(typeof(CartResponse),200)]
    public async Task<object> Cart()
    {
        var cart=await carts.GetAsync();
        return new {cart.Id,items=cart.Items.Select(x=>new {x.BookId,x.Book.Title,x.Quantity,unitPrice=x.Book.SalePrice,x.LastSeenUnitPrice,
            stock=x.Book.StockQuantity,x.LastSeenStockQuantity,priceChanged=x.LastSeenUnitPrice.HasValue&&x.LastSeenUnitPrice!=x.Book.SalePrice,
            stockChanged=x.LastSeenStockQuantity.HasValue&&x.LastSeenStockQuantity!=x.Book.StockQuantity,available=!x.Book.IsDeleted&&x.Book.IsForSale&&x.Quantity<=x.Book.StockQuantity,
            observationMissing=x.LastSeenUnitPrice is null||x.LastSeenStockQuantity is null}),
            subtotal=cart.Items.Sum(x=>x.Book.SalePrice*x.Quantity),needsAcknowledgement=CartRules.Issues(cart).Length>0,reviewToken=carts.CreateReviewToken(cart)};
    }
    [AllowAnonymous,HttpPut("cart/items")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> SetCart(CartInput input){await carts.SetAsync(input.BookId,input.Quantity,input.Add);return NoContent();}
    [AllowAnonymous,HttpDelete("cart/items/{bookId:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> RemoveCart(int bookId){await carts.SetAsync(bookId,0,false);return NoContent();}
    [AllowAnonymous,HttpPost("cart/acknowledge")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Acknowledge(Acknowledgement input){await carts.AcknowledgeAsync(input.ReviewToken);return NoContent();}
    [Authorize,HttpPost("checkout/quote")]
    [ProducesResponseType(typeof(CheckoutQuoteResponse),200)]
    public async Task<object> Quote(QuoteInput input)
    {
        var cart=await carts.GetAsync();CartRules.RequireReady(cart);
        var user=await actor.RequireUserAsync();var subtotal=cart.Items.Sum(x=>x.Book.SalePrice*x.Quantity);
        var balance=await db.PointAccounts.Where(x=>x.UserId==user.Id).Select(x=>x.Balance).SingleAsync();
        var pointDiscount=PaymentRules.Discount(subtotal,input.UsedPoints,balance);
        var couponDiscount=Math.Min(await orders.QuoteDiscountAsync(input.DiscountCode,subtotal),subtotal-pointDiscount);
        var shippingFee=config.GetValue<decimal>("Checkout:ShippingFee",25000m);
        return new {ticket=await orders.MakeTicketAsync(cart),subtotal,shippingFee,pointDiscount,couponDiscount,total=subtotal+shippingFee-pointDiscount-couponDiscount,
            eta=new {minDays=config.GetValue<int>("Delivery:MinDays",3),maxDays=config.GetValue<int>("Delivery:MaxDays",5)}};
    }
    [Authorize,HttpPost("orders")]
    [ProducesResponseType(typeof(OrderCreatedResponse),200)]
    public async Task<object> Create(CheckoutInput input)
    {
        if(input.Method is not ("COD" or "VNPAY"))throw new BusinessException("API hỗ trợ COD hoặc VNPAY; VNPAYDEMO chỉ giữ ở giao diện cũ.");
        var order=await orders.CreateAsync(input);
        return new {order.Id,order.Code,order.OrderStatus,order.PaymentStatus,order.TotalAmount,order.Version,order.EstimatedDeliveryFromUtc,order.EstimatedDeliveryToUtc};
    }
    [Authorize,HttpGet("orders")]
    [ProducesResponseType(typeof(ItemsResponse<OrderSummary>),200)]
    public async Task<object> MyOrders(int page=1)
    {
        var user=await actor.RequireUserAsync();var query=db.Orders.AsNoTracking().Where(x=>x.UserId==user.Id);
        return new {total=await query.CountAsync(),items=await query.OrderByDescending(x=>x.Id).Skip(Pagination.Offset(page)).Take(20)
            .Select(x=>new {x.Id,x.Code,x.OrderStatus,x.PaymentStatus,x.PaymentMethod,x.TotalAmount,x.CreatedAt,x.Version,x.EstimatedDeliveryFromUtc,x.EstimatedDeliveryToUtc}).ToListAsync()};
    }
    [Authorize,HttpGet("orders/{id:long}")]
    [ProducesResponseType(typeof(OrderDetailsResponse),200)]
    public async Task<object> Detail(long id)
    {var user=await actor.RequireUserAsync();if(!await db.Orders.AnyAsync(x=>x.Id==id&&x.UserId==user.Id))throw new KeyNotFoundException();return await Details(id);}
    private async Task<object> Details(long id)
    {
        var order=await db.Orders.AsNoTracking().Where(x=>x.Id==id).Select(x=>new
            {x.Id,x.UserId,x.Code,x.OrderStatus,x.PaymentStatus,x.PaymentMethod,x.TotalAmount,x.Subtotal,x.ShippingFee,x.PointDiscountAmount,x.CouponDiscountAmount,x.DiscountCode,x.Version,x.CreatedAt,
             x.ReceiverName,x.ReceiverPhone,x.ReceiverEmail,x.AddressSnapshot,x.Note,x.EstimatedDeliveryFromUtc,x.EstimatedDeliveryToUtc,
             items=x.Items.Select(i=>new {i.BookId,i.TitleSnapshot,i.SkuSnapshot,i.UnitPriceSnapshot,i.Quantity})}).SingleOrDefaultAsync()??throw new KeyNotFoundException();
        return new {order,history=await db.OrderStatusHistories.AsNoTracking().Where(x=>x.OrderId==id).OrderBy(x=>x.Id).ToListAsync(),
            cancellationRequests=await db.CancellationRequests.AsNoTracking().Where(x=>x.OrderId==id).ToListAsync(),
            transactions=await db.PaymentTransactions.AsNoTracking().Where(x=>x.OrderId==id).Select(x=>new {x.Id,x.Method,x.Status,x.Amount,x.Currency,x.CreatedAt,x.VerifiedAt,x.MerchantReference}).ToListAsync(),
            refunds=await db.RefundCases.AsNoTracking().Where(x=>x.OrderId==id).ToListAsync()};
    }
    [Authorize,HttpPost("orders/{id:long}/cancellation-requests")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Cancel(long id,Cancellation input){await orders.RequestCancelAsync(id,input.Reason);return NoContent();}
    [Authorize,HttpPost("orders/{id:long}/payment")]
    [ProducesResponseType(typeof(PaymentUrlResponse),200)]
    public async Task<object> Pay(long id)=>new {paymentUrl=await payments.StartAsync(id,HttpContext.Connection.RemoteIpAddress?.ToString()??"127.0.0.1")};
    [Authorize(Policy=Permissions.OrdersRead),HttpGet("admin/orders")]
    [ProducesResponseType(typeof(ItemsResponse<StaffOrderSummary>),200)]
    public async Task<object> Queue(string? q=null,string? status=null,DateTime? date=null,int page=1)
    {
        var query=db.Orders.AsNoTracking();if(!string.IsNullOrWhiteSpace(q))query=query.Where(x=>x.Code.Contains(q));
        if(!string.IsNullOrWhiteSpace(status))query=query.Where(x=>x.OrderStatus==status);
        if(date is not null){var day=DateTime.SpecifyKind(date.Value.Date,DateTimeKind.Utc);query=query.Where(x=>x.CreatedAt>=day&&x.CreatedAt<day.AddDays(1));}
        return new {total=await query.CountAsync(),items=await query.OrderByDescending(x=>x.Id).Skip(Pagination.Offset(page)).Take(20)
            .Select(x=>new {x.Id,x.Code,x.UserId,x.OrderStatus,x.PaymentStatus,x.PaymentMethod,x.TotalAmount,x.CreatedAt,x.Version}).ToListAsync()};
    }
    [Authorize(Policy=Permissions.OrdersRead),HttpGet("admin/orders/{id:long}")]
    [ProducesResponseType(typeof(OrderDetailsResponse),200)]
    public Task<object> StaffDetail(long id)=>Details(id);
    [Authorize(Policy=Permissions.Orders),HttpPost("admin/orders/{id:long}/status")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Status(long id,Move input){await orders.MoveAsync(id,input.Version,input.Next,input.ConfirmCod,input.Reason??"");return NoContent();}
    [Authorize(Policy=Permissions.Cancel),HttpPost("admin/orders/{id:long}/cancel")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> StaffCancel(long id,Move input){await orders.MoveAsync(id,input.Version,"Cancelled",false,input.Reason??"");return NoContent();}
    [Authorize(Policy=Permissions.Cancel),HttpGet("admin/cancellation-requests")]
    [ProducesResponseType(typeof(CancellationRequest[]),200)]
    public async Task<object> CancellationQueue(string status="Pending")=>await db.CancellationRequests.AsNoTracking().Where(x=>x.Status==status).OrderByDescending(x=>x.Id).Take(100).ToListAsync();
    [Authorize(Policy=Permissions.Cancel),HttpPost("admin/cancellation-requests/{id:long}/decision")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> CancelDecisionAction(long id,CancelDecision input){await orders.DecideCancelAsync(id,input.Accept,input.Reason);return NoContent();}
    [Authorize(Policy=Permissions.Payments),HttpGet("admin/payments")]
    [ProducesResponseType(typeof(ItemsResponse<PaymentSummary>),200)]
    public async Task<object> Transactions(string? q=null,string? method=null,string? status=null,DateTime? date=null,int page=1)
    {
        var query=db.PaymentTransactions.AsNoTracking();
        if(!string.IsNullOrWhiteSpace(q))query=query.Where(x=>x.MerchantReference.Contains(q)||db.Orders.Any(o=>o.Id==x.OrderId&&o.Code.Contains(q)));
        if(!string.IsNullOrWhiteSpace(method))query=query.Where(x=>x.Method==method);if(!string.IsNullOrWhiteSpace(status))query=query.Where(x=>x.Status==status);
        if(date is not null){var day=DateTime.SpecifyKind(date.Value.Date,DateTimeKind.Utc);query=query.Where(x=>x.CreatedAt>=day&&x.CreatedAt<day.AddDays(1));}
        return new {total=await query.CountAsync(),items=await query.OrderByDescending(x=>x.Id).Skip(Pagination.Offset(page)).Take(20).Select(x=>new {x.Id,x.OrderId,x.Method,x.Status,x.Amount,x.Currency,x.MerchantReference,x.ProviderTransactionNo,x.CreatedAt,x.VerifiedAt}).ToListAsync()};
    }
    [Authorize(Policy=Permissions.Refunds),HttpGet("admin/refunds")]
    [ProducesResponseType(typeof(RefundCase[]),200)]
    public async Task<object> Refunds()=>await db.RefundCases.AsNoTracking().OrderByDescending(x=>x.Id).Take(100).ToListAsync();
    [Authorize(Policy=Permissions.Refunds),HttpPost("admin/refunds/{id:long}/resolve")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Resolve(long id,RefundInput input){await payments.ResolveRefundAsync(id,input.Reference,input.Note);return NoContent();}
}
