using System.Security.Claims;
using BookUs.Data;
using BookUs.Models;
using BookUs.Security;
using BookUs.Services;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

var connection = Environment.GetEnvironmentVariable("BOOKUS_SMOKE_CONNECTION")
    ?? throw new InvalidOperationException("Set BOOKUS_SMOKE_CONNECTION to a dedicated test database.");
if (!connection.Contains("Database=BookUs_Codex_", StringComparison.OrdinalIgnoreCase))
    throw new InvalidOperationException("Refusing to run against a non-test database.");
var services = new ServiceCollection().AddLogging().AddDataProtection().Services;
services.AddHttpContextAccessor();
services.AddDbContext<ApplicationDbContext>(x => x.UseSqlServer(connection));
services.AddIdentity<ApplicationUser, IdentityRole>().AddEntityFrameworkStores<ApplicationDbContext>();
services.AddScoped<CurrentActor>();
services.AddScoped<CartService>();
services.AddScoped<OrderService>();
services.AddScoped<ProfileService>();
services.AddScoped<IBookService, BookService>();
services.AddScoped<ReviewService>();
services.AddScoped<CommunityService>();
services.AddScoped<ModerationService>();
services.AddSingleton<Microsoft.Extensions.Configuration.IConfiguration>(new Microsoft.Extensions.Configuration.ConfigurationBuilder().AddInMemoryCollection(
    new Dictionary<string, string?> { ["Checkout:ShippingFee"] = "25000" }).Build());
using var provider = services.BuildServiceProvider();
string customerId, staffId, moderatorId, adminId;
await using (var scope = provider.CreateAsyncScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    if (!await db.Database.CanConnectAsync() || ((await db.Database.GetPendingMigrationsAsync()).Any() &&
        Environment.GetEnvironmentVariable("BOOKUS_SMOKE_ALLOW_PENDING") != "1"))
        throw new InvalidOperationException("Test database is unavailable or migrations are pending.");
    var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
    foreach (var role in AppRoles.All) if (!await roles.RoleExistsAsync(role)) await roles.CreateAsync(new IdentityRole(role));
    var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
    async Task<string> Make(string role)
    {
        var email = $"smoke-{Guid.NewGuid():N}@example.test";
        var user = new ApplicationUser { UserName = email, Email = email };
        if (!(await users.CreateAsync(user, "Smoke!Password1234")).Succeeded) throw new Exception("User setup failed.");
        await users.AddToRoleAsync(user, role);
        db.PointAccounts.Add(new PointAccount { UserId = user.Id, Balance = 500 });
        await db.SaveChangesAsync();
        return user.Id;
    }
    customerId = await Make(AppRoles.Customer);
    staffId = await Make(AppRoles.Staff);
    moderatorId = await Make(AppRoles.Moderator);
    adminId = await Make(AppRoles.Admin);
}
async Task<T> As<T>(string id, Func<IServiceProvider, Task<T>> action)
{
    await using var scope = provider.CreateAsyncScope();
    var context = new DefaultHttpContext();
    context.Request.Scheme = "https";
    context.User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, id)], "Smoke"));
    scope.ServiceProvider.GetRequiredService<IHttpContextAccessor>().HttpContext = context;
    return await action(scope.ServiceProvider);
}
async Task<(long Id, int BookId, int Before)> Place(long points)
{
    return await As(customerId, async s =>
    {
        var db = s.GetRequiredService<ApplicationDbContext>();
        var book = await db.Books.SingleAsync(x => x.SKU == "VH-0001");
        var before = book.StockQuantity;
        var carts = s.GetRequiredService<CartService>();
        await carts.SetAsync(book.Id, 1, true);
        var orderService = s.GetRequiredService<OrderService>();
        var ticket = await orderService.MakeTicketAsync(await carts.GetAsync());
        var order = await orderService.CreateAsync(new CheckoutInput { ReceiverName = "Smoke", ReceiverPhone = "0900000000", Address = "Test address", Method = "COD", UsedPoints = points, Ticket = ticket });
        if (order.OrderStatus != "Pending" || order.PaymentStatus != "Unpaid") throw new Exception("COD initial state wrong.");
        return (order.Id, book.Id, before);
    });
}
await As(customerId, async s =>
{
    var profiles = s.GetRequiredService<ProfileService>();
    await profiles.SaveProfileAsync(new() { DisplayName = "SQL reader", Email = (await profiles.GetAsync()).User.Email! });
    await profiles.SaveAddressAsync(null, new() { ReceiverName = "SQL reader", ReceiverPhone = "0900000000", Address = "SQL test address" });
    var data = await profiles.GetAsync();
    if (data.Profile?.DisplayName != "SQL reader" || data.Addresses.Count != 1 || !data.Addresses[0].IsDefault)
        throw new Exception("LocalDB profile or address persistence wrong.");
    return true;
});
var completed = await Place(0);
await As(staffId, async s =>
{
    var orders = s.GetRequiredService<OrderService>();
    var db = s.GetRequiredService<ApplicationDbContext>();
    var order = await db.Orders.SingleAsync(x => x.Id == completed.Id);
    await orders.MoveAsync(order.Id, order.Version, "Preparing", false, "Smoke");
    order = await db.Orders.SingleAsync(x => x.Id == completed.Id);
    await orders.MoveAsync(order.Id, order.Version, "Shipping", false, "Smoke");
    order = await db.Orders.SingleAsync(x => x.Id == completed.Id);
    try { await orders.MoveAsync(order.Id, order.Version, "Completed", false, "Smoke"); throw new Exception("COD completed without receipt."); }
    catch (InvalidOperationException) { }
    await orders.MoveAsync(order.Id, order.Version, "Completed", true, "Delivered and collected");
    return true;
});
await As(customerId, async s =>
{
    var db = s.GetRequiredService<ApplicationDbContext>();
    var order = await db.Orders.SingleAsync(x => x.Id == completed.Id);
    if (order.OrderStatus != "Completed" || order.PaymentStatus != "Paid" ||
        await db.PaymentTransactions.CountAsync(x => x.OrderId == order.Id && x.Method == "COD" && x.Status == "Succeeded") != 1 ||
        await db.PointTransactions.CountAsync(x => x.OrderId == order.Id && x.Kind == "Earn") != 1)
        throw new Exception("COD completion ledger wrong.");
    await s.GetRequiredService<ReviewService>().SaveAsync(completed.BookId, 5, "LocalDB review before upgrade");
    return true;
});
var cancelled = await Place(100);
await As(customerId, async s => { await s.GetRequiredService<OrderService>().RequestCancelAsync(cancelled.Id, "Smoke cancellation"); return true; });
await As(staffId, async s =>
{
    var db = s.GetRequiredService<ApplicationDbContext>();
    var request = await db.CancellationRequests.SingleAsync(x => x.OrderId == cancelled.Id);
    await s.GetRequiredService<OrderService>().DecideCancelAsync(request.Id, true, "Accepted");
    return true;
});
await As(customerId, async s =>
{
    var db = s.GetRequiredService<ApplicationDbContext>();
    var order = await db.Orders.SingleAsync(x => x.Id == cancelled.Id);
    var stock = await db.Books.Where(x => x.Id == cancelled.BookId).Select(x => x.StockQuantity).SingleAsync();
    if (order.OrderStatus != "Cancelled" || stock != cancelled.Before ||
        await db.PointTransactions.CountAsync(x => x.OrderId == order.Id && x.Kind == "RestoreRedeem") != 1)
        throw new Exception("Cancellation stock or points wrong.");
    return true;
});
Console.WriteLine("LOCALDB SMOKE PASSED: COD, receipt guard, points, cancellation and stock restoration.");
if (Environment.GetEnvironmentVariable("BOOKUS_SMOKE_COMMUNITY") == "1")
{
    var reviewId = await As(customerId, s => s.GetRequiredService<ApplicationDbContext>().BookReviews
        .Where(x => x.BookId == completed.BookId && x.UserId == customerId).Select(x => x.Id).SingleAsync());
    var parallel = Enumerable.Range(0, 4).Select(_ => As(staffId, async s =>
    {
        await s.GetRequiredService<CommunityService>().SetLikeAsync(completed.BookId, "review", reviewId, true);
        return true;
    }));
    await Task.WhenAll(parallel);
    await As(staffId, async s =>
    {
        var community = s.GetRequiredService<CommunityService>();
        await community.AddCommentAsync(completed.BookId, reviewId, null, "LocalDB root");
        var db = s.GetRequiredService<ApplicationDbContext>();
        if (await db.ReviewLikes.CountAsync(x => x.ReviewId == reviewId && x.UserId == staffId) != 1)
            throw new Exception("Concurrent like duplicated.");
        return true;
    });
    var commentId = await As(staffId, s => s.GetRequiredService<ApplicationDbContext>().Comments
        .Where(x => x.ReviewId == reviewId && x.Content == "LocalDB root").Select(x => x.Id).SingleAsync());
    await As(customerId, async s =>
    {
        await s.GetRequiredService<ModerationService>().SubmitAsync(completed.BookId, "comment", commentId, "Spam", "LocalDB moderation");
        return true;
    });
    var reportId = await As(customerId, s => s.GetRequiredService<ApplicationDbContext>().ModerationReports
        .Where(x => x.CommentId == commentId).Select(x => x.Id).SingleAsync());
    await As(moderatorId, async s => { await s.GetRequiredService<ModerationService>().DecideAsync(reportId, 0, "escalate", "Needs Admin"); return true; });
    await As(adminId, async s => { await s.GetRequiredService<ModerationService>().DecideAsync(reportId, 1, "hide", "Confirmed"); return true; });
    await As(customerId, async s =>
    {
        var db = s.GetRequiredService<ApplicationDbContext>();
        if (!await db.Comments.AnyAsync(x => x.Id == commentId && x.IsHidden) ||
            await db.ModerationActions.CountAsync(x => x.ReportId == reportId) != 2)
            throw new Exception("LocalDB moderation not persisted.");
        return true;
    });
    Console.WriteLine("LOCALDB COMMUNITY PASSED: concurrent like, comment, report, escalation, Admin hide and action log.");
}
await using (var scope = provider.CreateAsyncScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    await db.Database.OpenConnectionAsync();
    await using var command = db.Database.GetDbConnection().CreateCommand();
    command.CommandText = "SELECT COUNT(*) FROM sys.tables WHERE is_ms_shipped = 0 AND name <> '__EFMigrationsHistory'";
    Console.WriteLine($"LOCALDB APP TABLES: {await command.ExecuteScalarAsync()}");
}
