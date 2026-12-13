using BookUs.Data;
using BookUs.Security;
using BookUs.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
namespace BookUs.Controllers;

[Authorize]
[ApiController]
[Route("api/orders")]
public class OrdersController(OrderService orders, ApplicationDbContext db, CurrentActor actor) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Create(CheckoutInput input)
    {
        var order = await orders.CreateAsync(input);
        return Ok(new { order.Id, order.Code, order.OrderStatus, order.PaymentStatus, order.TotalAmount });
    }
    [HttpGet("{id:long}")]
    public async Task<IActionResult> Get(long id)
    {
        var user = await actor.RequireUserAsync();
        var order = await db.Orders.AsNoTracking().Where(x => x.Id == id && x.UserId == user.Id)
            .Select(x => new { x.Id, x.Code, x.OrderStatus, x.PaymentStatus, x.TotalAmount }).SingleOrDefaultAsync();
        return order is null ? NotFound() : Ok(order);
    }
    [Authorize(Policy=AppPolicies.Orders)]
    [HttpPost("{id:long}/status")]
    public async Task<IActionResult> Move(long id, MoveInput input)
    { await orders.MoveAsync(id, input.Version, input.Next, input.ConfirmCod, input.Reason ?? ""); return NoContent(); }
    public sealed record MoveInput(int Version, string Next, bool ConfirmCod, string? Reason);
}

