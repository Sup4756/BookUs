using System.Net;
using System.Security.Claims;
using System.Text.RegularExpressions;
using BookUs.Data;
using BookUs.Models;
using BookUs.Security;
using BookUs.Services;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

public static class ChecksRunner
{
public static async Task Main()
{
var passed = 0;
void Check(bool condition, string name)
{
    if (!condition) throw new Exception("FAILED: " + name);
    passed++; Console.WriteLine("PASS " + name);
}
async Task Reject(Func<Task> action, string name)
{
    try { await action(); } catch (Exception ex) when (ex is InvalidOperationException or UnauthorizedAccessException or DbUpdateException)
    { Check(true, name); return; }
    throw new Exception("FAILED (accepted): " + name);
}
using var factory = new ChecksFactory();
var app = factory.Services;
string customerId, otherId, adminId, staffId;
string password = "Checks!" + Guid.NewGuid().ToString("N") + "aA1";
await using (var scope = app.CreateAsyncScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    await db.Database.EnsureCreatedAsync();
    var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
    foreach (var role in AppRoles.All) await roles.CreateAsync(new IdentityRole(role));
    var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
    async Task<string> MakeUser(string email, string role)
    {
        var u = new ApplicationUser { UserName = email, Email = email };
        var result = await users.CreateAsync(u, password); if (!result.Succeeded) throw new Exception("Fixture identity failed.");
        await users.AddToRoleAsync(u, role);
        db.PointAccounts.Add(new PointAccount { UserId = u.Id, Balance = 1000 });
        await db.SaveChangesAsync(); return u.Id;
    }
    customerId = await MakeUser("customer@example.test", AppRoles.Customer);
    otherId = await MakeUser("other@example.test", AppRoles.Customer);
    adminId = await MakeUser("admin@example.test", AppRoles.Admin);
    staffId = await MakeUser("staff@example.test", AppRoles.OrderStaff);
    await SeedData.InitializeAsync(db); await SeedData.InitializeAsync(db);
    Check(await db.Books.IgnoreQueryFilters().CountAsync() == 9, "seed repeat: 9 books, no duplicates");
    Check(await db.BookAuthors.IgnoreQueryFilters().CountAsync() == 9, "seed repeat: author links intact");
    Check(await db.Books.IgnoreQueryFilters().CountAsync(x => x.ISBN != null) == 1, "invalid ISBN fixtures cleared without inventing ISBN");
    Check(await db.Books.IgnoreQueryFilters().AnyAsync(x => x.IsDeleted && x.SKU == "KT-0002"), "hidden seed book retained");
    var missingLink = await db.BookAuthors.OrderBy(x => x.BookId).FirstAsync(); db.BookAuthors.Remove(missingLink); await db.SaveChangesAsync();
    await SeedData.InitializeAsync(db);
    Check(await db.BookAuthors.IgnoreQueryFilters().CountAsync() == 9, "seed repairs missing relation when Categories already exists");
    var book = await db.Books.SingleAsync(x => x.SKU == "VH-0001");
    book.CoverImageUrl = "/images/books/owner-edition.png";
    book.ISBN = "9780132350884";
    await db.SaveChangesAsync();
    await SeedData.InitializeAsync(db);
    Check(book.CoverImageUrl == "/images/books/owner-edition.png" && book.ISBN == "9780132350884",
        "seed keeps existing supplied cover path and ISBN");
    Check(!string.IsNullOrWhiteSpace(book.Description), "seed retains catalog descriptions");
    book.CoverImageUrl = "/images/books/ve-di-tuoi-tho.jpg";
    book.SalePrice = 200000; book.OriginalPrice = 200000; book.StockQuantity = 50;
    await db.SaveChangesAsync();
}
async Task<T> As<T>(string? userId, Func<IServiceProvider, Task<T>> action)
{
    await using var scope = app.CreateAsyncScope();
    var accessor = scope.ServiceProvider.GetRequiredService<IHttpContextAccessor>();
    var context = new DefaultHttpContext();
    context.Request.Scheme = "https";
    context.Request.Headers.Cookie = "BookUs.GuestCart=" + new string('A', 64);
    if (userId is not null)
        context.User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, userId)], "Checks"));
    accessor.HttpContext = context;
    try { return await action(scope.ServiceProvider); }
    finally { accessor.HttpContext = null; }
}
async Task Do(string? userId, Func<IServiceProvider, Task> action) =>
    await As(userId, async s => { await action(s); return true; });
async Task<(Order Order, CheckoutInput Input)> Place(string method = "COD", long points = 0)
{
    return await As(customerId, async s =>
    {
        var db = s.GetRequiredService<ApplicationDbContext>();
        var bookId = await db.Books.Where(x => x.SKU == "VH-0001").Select(x => x.Id).SingleAsync();
        var carts = s.GetRequiredService<CartService>();
        await carts.SetAsync(bookId, 1, false);
        var cart = await carts.GetAsync();
        var service = s.GetRequiredService<OrderService>();
        var input = new CheckoutInput { ReceiverName = "Test buyer", ReceiverPhone = "0900000000",
            Address = "Test address", Method = method, UsedPoints = points, Ticket = await service.MakeTicketAsync(cart) };
        return (await service.CreateAsync(input), input);
    });
}
Check(CatalogRules.IsIsbn13("978-0-13-235088-4"), "ISBN-13 normalization/checksum");
Check(!CatalogRules.IsIsbn13("9786041234561") && !CatalogRules.IsIsbn13("1234567890"), "invalid ISBN and ISBN-10 rejected");
Check(CatalogRules.IsIsbn13(null), "ISBN optional");
Check(!CatalogRules.IsCoverPath("/images/books/../../file.jpg"), "cover path traversal rejected");
Check(PaymentRules.Discount(200000, 500, 1000) == 50000 && PaymentRules.Earn(200000, 50000) == 15, "point formula");
await Reject(() => Task.Run(() => PaymentRules.Discount(200000, 1001, 2000)), "point discount capped at 50%");
await Reject(() => Do(null, async s => await s.GetRequiredService<OrderService>().CreateAsync(new CheckoutInput
{ ReceiverName = "x", ReceiverPhone = "x", Address = "x", Ticket = "invalid" })), "guest cannot checkout");

await Do(null, async s =>
{
    var id = await s.GetRequiredService<ApplicationDbContext>().Books.Where(x => x.SKU == "VH-0001").Select(x => x.Id).SingleAsync();
    await s.GetRequiredService<CartService>().SetAsync(id, 2, true);
});
await Do(customerId, async s =>
{
    var cart = await s.GetRequiredService<CartService>().GetAsync();
    Check(cart.UserId == customerId && cart.Items.Single().Quantity == 2, "guest cart retained after sign-in");
    await s.GetRequiredService<CartService>().GetAsync();
    Check(cart.Items.Single().Quantity == 2, "guest merge not applied twice");
});

await Do(customerId, async s =>
{
    var db = s.GetRequiredService<ApplicationDbContext>();
    var cart = await s.GetRequiredService<CartService>().GetAsync();
    var orderService = s.GetRequiredService<OrderService>();
    var ticket = await orderService.MakeTicketAsync(cart);
    var book = cart.Items.Single().Book;
    var originalStock = book.StockQuantity;
    book.StockQuantity = 0; await db.SaveChangesAsync();
    await Reject(() => orderService.CreateAsync(new CheckoutInput
    { ReceiverName = "x", ReceiverPhone = "x", Address = "x", UsedPoints = 100, Ticket = ticket }), "stock rechecked inside checkout");
    db.ChangeTracker.Clear();
    Check(!await db.Orders.AnyAsync() && await db.PointAccounts.Where(x => x.UserId == customerId).Select(x => x.Balance).SingleAsync() == 1000,
        "failed checkout leaves no order or lost points");
    await db.Books.Where(x => x.Id == book.Id).ExecuteUpdateAsync(x => x.SetProperty(b => b.StockQuantity, originalStock));
});

var (cod, codInput) = await Place("COD", 500);
Check(cod.PaymentStatus == "Unpaid" && cod.TotalAmount == 175000, "COD created unpaid with redeemed points");
await Do(customerId, async s =>
{
    var service = s.GetRequiredService<OrderService>();
    var again = await service.CreateAsync(codInput);
    Check(again.Id == cod.Id, "checkout retry returns same order");
    var db = s.GetRequiredService<ApplicationDbContext>();
    Check(await db.Orders.CountAsync() == 1 && await db.PointTransactions.CountAsync(x => x.Kind == "Redeem") == 1, "retry does not duplicate order/points");
    codInput.Address = "Changed";
    await Reject(() => service.CreateAsync(codInput), "same checkout key with changed content rejected");
});
await Reject(() => Do(customerId, s => s.GetRequiredService<OrderService>().MoveAsync(cod.Id, 0, "Preparing", false, "")), "customer cannot process orders");
await Reject(() => Do(otherId, s => s.GetRequiredService<OrderService>().RequestCancelAsync(cod.Id, "Not mine")), "cannot cancel another user's order");
await Do(staffId, async s =>
{
    var service = s.GetRequiredService<OrderService>();
    await service.MoveAsync(cod.Id, 0, "Preparing", false, "");
    await service.MoveAsync(cod.Id, 1, "Shipping", false, "");
    await Reject(() => service.MoveAsync(cod.Id, 2, "Completed", false, ""), "COD cannot complete without explicit receipt");
});
await Do(staffId, s => s.GetRequiredService<OrderService>().MoveAsync(cod.Id, 2, "Completed", true, "Received in demo"));
await Do(customerId, async s =>
{
    var db = s.GetRequiredService<ApplicationDbContext>();
    Check(await db.Orders.AnyAsync(x => x.Id == cod.Id && x.OrderStatus == "Completed" && x.PaymentStatus == "Paid"), "COD completion recorded as paid");
    Check(await db.PointTransactions.CountAsync(x => x.OrderId == cod.Id && x.Kind == "Earn" && x.Delta == 15) == 1, "earned points once");
    var bookId = cod.Items.Single().BookId;
    await s.GetRequiredService<ReviewService>().SaveAsync(bookId, 4, "<script>display as text</script>");
    Check(await db.Books.Where(x => x.Id == bookId).Select(x => x.AverageRating).SingleAsync() == 4m, "review recalculates rating");
    var review = await db.BookReviews.SingleAsync(x => x.BookId == bookId);
    review.IsHidden = true; await db.SaveChangesAsync();
    await s.GetRequiredService<IBookService>().RecalculateRatingAsync(bookId);
    Check(await db.Books.Where(x => x.Id == bookId).Select(x => x.ReviewCount).SingleAsync() == 0, "hidden review excluded from rating");
    await s.GetRequiredService<ReviewService>().SaveAsync(bookId, 5, "Updated");
    Check(review.IsHidden, "editing review does not bypass moderation");
});
await Reject(() => Do(otherId, s => s.GetRequiredService<ReviewService>().SaveAsync(cod.Items.Single().BookId, 5, "Unverified")), "review requires completed purchased book");
await Reject(() => Do(staffId, s => s.GetRequiredService<OrderService>().MoveAsync(cod.Id, 2, "Completed", true, "")), "repeat completion rejected without duplicate award");

var (cancelOrder, _) = await Place("COD", 100);
await Do(customerId, s => s.GetRequiredService<OrderService>().RequestCancelAsync(cancelOrder.Id, "Need cancellation"));
long cancelId = await As(customerId, s => s.GetRequiredService<ApplicationDbContext>().CancellationRequests.Where(x => x.OrderId == cancelOrder.Id).Select(x => x.Id).SingleAsync());
await Do(staffId, async s =>
{
    var service = s.GetRequiredService<OrderService>();
    await service.DecideCancelAsync(cancelId, true, "Accepted");
    await service.DecideCancelAsync(cancelId, true, "Repeated");
    Check(await s.GetRequiredService<ApplicationDbContext>().PointTransactions.CountAsync(x => x.OrderId == cancelOrder.Id && x.Kind == "RestoreRedeem") == 1, "cancel restores points once");
});

var (staffCancelled, _) = await Place("COD");
await Do(staffId, async s =>
{
    var service = s.GetRequiredService<OrderService>();
    await service.MoveAsync(staffCancelled.Id, 0, "Cancelled", false, "Staff cancellation before shipping");
    Check(await s.GetRequiredService<ApplicationDbContext>().Orders.AnyAsync(x => x.Id == staffCancelled.Id && x.OrderStatus == "Cancelled"),
        "staff can cancel before shipping without impersonating customer");
});
await Reject(() => Do(staffId, s => s.GetRequiredService<OrderService>().MoveAsync(cod.Id, 3, "Cancelled", false, "Too late")),
    "staff cannot cancel completed order");

Dictionary<string, string> Callback(string reference, string number, long amount = 22500000)
{
    var values = new Dictionary<string, string> { ["vnp_TmnCode"] = "CHECKS",
        ["vnp_TxnRef"] = reference, ["vnp_Amount"] = amount.ToString(System.Globalization.CultureInfo.InvariantCulture),
        ["vnp_ResponseCode"] = "00", ["vnp_TransactionStatus"] = "00", ["vnp_TransactionNo"] = number };
    values["vnp_SecureHash"] = VnpayProtocol.Sign(values, ChecksFactory.Secret);
    return values;
}
var (vnp, _) = await Place("VNPAY");
var refs = await As(customerId, async s =>
{
    var service = s.GetRequiredService<PaymentService>();
    await service.StartAsync(vnp.Id, "127.0.0.1"); await service.StartAsync(vnp.Id, "127.0.0.1");
    return await s.GetRequiredService<ApplicationDbContext>().PaymentTransactions.Where(x => x.OrderId == vnp.Id).OrderBy(x => x.Id).Select(x => x.MerchantReference).ToArrayAsync();
});
await Reject(() => Do(staffId, s => s.GetRequiredService<OrderService>().MoveAsync(vnp.Id, 2, "Preparing", false, "")), "unpaid VNPAY cannot prepare");
await Do(null, async s =>
{
    var service = s.GetRequiredService<PaymentService>();
    var bad = Callback(refs[0], "1001"); bad["vnp_Amount"] = "100";
    Check(await service.ReceiveAsync(bad) == "97", "tampered VNPAY signature rejected");
    Check(await service.ReceiveAsync(Callback(refs[0], "1001", 100)) == "04", "signed wrong amount rejected");
    var good = Callback(refs[0], "1001");
    Check(await service.ReceiveAsync(good) == "00", "valid IPN marks payment received");
    Check(await service.ReceiveAsync(good) == "02", "duplicate IPN acknowledged without duplicate receipt");
    Check(await service.ReceiveAsync(Callback(refs[1], "1002")) == "00", "second real receipt recorded");
    var db = s.GetRequiredService<ApplicationDbContext>();
    Check(await db.RefundCases.CountAsync(x => x.OrderId == vnp.Id) == 1, "extra receipt opens refund case");
});
await Do(staffId, async s =>
{
    var db = s.GetRequiredService<ApplicationDbContext>();
    var refundId = await db.RefundCases.Where(x => x.OrderId == vnp.Id).Select(x => x.Id).SingleAsync();
    await s.GetRequiredService<PaymentService>().ResolveRefundAsync(refundId, "Sandbox-check", "Evidence in isolated test");
    Check(await db.Orders.Where(x => x.Id == vnp.Id).Select(x => x.PaymentStatus).SingleAsync() == "Paid", "refunding excess does not mark whole live order refunded");
});
var (late, _) = await Place("VNPAY", 100);
var lateRef = await As(customerId, async s =>
{
    await s.GetRequiredService<PaymentService>().StartAsync(late.Id, "127.0.0.1");
    await s.GetRequiredService<OrderService>().RequestCancelAsync(late.Id, "Cancel before pay confirmation");
    return await s.GetRequiredService<ApplicationDbContext>().PaymentTransactions.Where(x => x.OrderId == late.Id).Select(x => x.MerchantReference).SingleAsync();
});
await Do(staffId, async s =>
{
    var req = await s.GetRequiredService<ApplicationDbContext>().CancellationRequests.Where(x => x.OrderId == late.Id).Select(x => x.Id).SingleAsync();
    await s.GetRequiredService<OrderService>().DecideCancelAsync(req, true, "Accepted");
});
await Do(null, async s =>
{
    Check(await s.GetRequiredService<PaymentService>().ReceiveAsync(Callback(lateRef, "1003", 21500000)) == "00", "late valid IPN recorded");
    var db = s.GetRequiredService<ApplicationDbContext>();
    Check(await db.Orders.AnyAsync(x => x.Id == late.Id && x.OrderStatus == "Cancelled" && x.PaymentStatus == "RefundRequired"), "late IPN never revives cancelled order");
});

await Reject(() => Do(customerId, s => s.GetRequiredService<AccountAdminService>().ChangeAsync(otherId, [AppRoles.Admin], false, "Not allowed")), "customer cannot assign roles");
await Reject(() => Do(adminId, s => s.GetRequiredService<AccountAdminService>().ChangeAsync(adminId, [AppRoles.Customer], false, "Remove last admin")), "last admin protected");

HttpClient Client() => factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false, BaseAddress = new Uri("https://localhost") });
async Task<string> Token(HttpClient c, string path)
{
    var html = await c.GetStringAsync(path);
    var match = Regex.Match(html, "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"");
    if (!match.Success) throw new Exception("Missing antiforgery field: " + path);
    return WebUtility.HtmlDecode(match.Groups[1].Value);
}
async Task Login(HttpClient c, string email)
{
    var token = await Token(c, "/Account/Login");
    var response = await c.PostAsync("/Account/Login", new FormUrlEncodedContent(new Dictionary<string,string>
    { ["Input.Email"]=email, ["Input.Password"]=password, ["__RequestVerificationToken"]=token }));
    Check(response.StatusCode == HttpStatusCode.Redirect, "HTTP login " + email);
}
using var guestClient = Client();
Check((await guestClient.GetAsync("/Admin/Books")).StatusCode == HttpStatusCode.Redirect, "HTTP guest blocked from Admin");
Check((await guestClient.PostAsync("/api/orders", new StringContent("{}", System.Text.Encoding.UTF8, "application/json"))).StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Redirect, "HTTP unauthenticated API blocked");
using var customerClient = Client(); await Login(customerClient, "customer@example.test");
var denied = await customerClient.GetAsync("/Admin/Books");
Check(denied.StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.Redirect, "HTTP customer denied catalog management");
Check((await customerClient.PostAsync("/api/orders", new StringContent("{}", System.Text.Encoding.UTF8, "application/json"))).StatusCode == HttpStatusCode.BadRequest, "HTTP authenticated API requires antiforgery");
Check((await customerClient.GetAsync("/api/orders/" + cod.Id)).StatusCode == HttpStatusCode.OK, "HTTP owner can read own order");
using var otherClient = Client(); await Login(otherClient, "other@example.test");
Check((await otherClient.GetAsync("/api/orders/" + cod.Id)).StatusCode == HttpStatusCode.NotFound, "HTTP another user's order hidden");
var home = await guestClient.GetStringAsync("/");
Check(home.Contains("Chưa có ảnh bìa") && home.Contains("data-cover-fallback"), "missing covers render fallback");
Check(!home.Contains("<script>display as text</script>"), "review input not injected into home");
using var adminClient = Client(); await Login(adminClient, "admin@example.test");
var categoriesHtml = await adminClient.GetStringAsync("/Admin/Categories");
Check(!categoriesHtml.Contains("populateEditForm(1, '"), "category names no longer interpolated into JS");
var categoryToken = await Token(adminClient, "/Admin/Categories");
var maliciousName = "O'Reilly \"<script>alert(1)</script>";
var createCategory = await adminClient.PostAsync("/Admin/Categories?handler=Create", new FormUrlEncodedContent(new Dictionary<string,string>
{ ["Input.Name"] = maliciousName, ["__RequestVerificationToken"] = categoryToken }));
Check(createCategory.StatusCode == HttpStatusCode.Redirect, "category form accepts quoted names as data");
categoriesHtml = await adminClient.GetStringAsync("/Admin/Categories");
Check(!categoriesHtml.Contains("<script>alert(1)</script>") && categoriesHtml.Contains("&lt;script&gt;"),
    "category names HTML-encoded in text and data attributes");
var categoryIds = await As(adminId, async s =>
{
    var db = s.GetRequiredService<ApplicationDbContext>();
    return (Root: await db.Categories.Where(x => x.Name == "Văn học").Select(x => x.Id).SingleAsync(),
        Child: await db.Categories.Where(x => x.Name == "Tiểu thuyết").Select(x => x.Id).SingleAsync());
});
categoryToken = await Token(adminClient, "/Admin/Categories");
await adminClient.PostAsync("/Admin/Categories?handler=Edit", new FormUrlEncodedContent(new Dictionary<string,string>
{ ["Input.Id"] = categoryIds.Root.ToString(), ["Input.Name"] = "Văn học", ["Input.ParentCategoryId"] = categoryIds.Child.ToString(), ["__RequestVerificationToken"] = categoryToken }));
await Do(adminId, async s => Check(await s.GetRequiredService<ApplicationDbContext>().Categories
    .AnyAsync(x => x.Id == categoryIds.Root && x.ParentCategoryId == null), "category parent cycle rejected at backend"));
categoryToken = await Token(adminClient, "/Admin/Categories");
await adminClient.PostAsync("/Admin/Categories?handler=Create", new FormUrlEncodedContent(new Dictionary<string,string>
{ ["Input.Name"] = new string('x', 101), ["__RequestVerificationToken"] = categoryToken }));
await Do(adminId, async s => Check(!await s.GetRequiredService<ApplicationDbContext>().Categories
    .AnyAsync(x => x.Name == new string('x', 101)), "category maxlength enforced at backend"));
var staticName = "__resource_check_" + Guid.NewGuid().ToString("N") + ".txt";
var staticPath = Path.Combine(Path.GetFullPath("../../../../wwwroot", AppContext.BaseDirectory), staticName);
try
{
    await File.WriteAllTextAsync(staticPath, "runtime-static-file-check");
    Check(await guestClient.GetStringAsync("/" + staticName) == "runtime-static-file-check", "new static file served after build without manifest rebuild");
}
finally { File.Delete(staticPath); }
using var staffClient = Client(); await Login(staffClient, "staff@example.test");
Check((await staffClient.GetAsync("/Admin/Orders")).StatusCode == HttpStatusCode.OK, "HTTP staff can process orders");
Check((await staffClient.GetAsync("/Admin/Accounts")).StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.Redirect, "HTTP staff cannot manage roles");
await Do(adminId, s => s.GetRequiredService<AccountAdminService>().ChangeAsync(otherId, [AppRoles.Customer], true, "Lock for checks"));
var lockedResponse = await otherClient.GetAsync("/Orders");
Check(lockedResponse.StatusCode == HttpStatusCode.Redirect, "locked account's existing cookie rejected");
await Do(adminId, s => s.GetRequiredService<AccountAdminService>().ChangeAsync(otherId, [AppRoles.OrderStaff], false, "Role change check"));
Check((await otherClient.GetAsync("/Orders")).StatusCode == HttpStatusCode.Redirect, "old cookie invalid after role change");
await using (var sql = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>()
    .UseSqlServer("Server=(localdb)\\MSSQLLocalDB;Database=NeverConnect;Trusted_Connection=True").Options))
{
    var script = sql.GetService<IMigrator>().GenerateScript(options: MigrationsSqlGenerationOptions.Idempotent);
    Check(script.Contains("CREATE TABLE [Orders]") && script.Contains("CREATE TABLE [AspNetUsers]"), "SQL Server migration script generated without connection");
    Check(!sql.Database.HasPendingModelChanges(), "SQL Server migration snapshot matches model");
}
Console.WriteLine("CHECKS PASSED: " + passed + ". SQLite memory and in-process HTTP only; no LocalDB/VNPAY network transaction.");

}
}

public sealed class ChecksFactory : WebApplicationFactory<global::Program>
{
    public const string Secret = "Isolated-test-key-not-a-merchant-secret";
    private readonly SqliteConnection connection = new("Data Source=:memory:");
    public ChecksFactory() { connection.Open(); }
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseContentRoot(Path.GetFullPath("../../../../", AppContext.BaseDirectory));
        builder.UseEnvironment("Development");
        builder.ConfigureAppConfiguration((context, cfg) => cfg.AddInMemoryCollection(new Dictionary<string,string?>
        {
            ["Database:Initialize"]="false", ["Vnpay:TmnCode"]="CHECKS", ["Vnpay:HashSecret"]=Secret,
            ["Vnpay:ReturnUrl"]="https://localhost/payments/vnpay/return", ["Logging:LogLevel:Default"]="Warning"
        }));
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<ApplicationDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<ApplicationDbContext>>();
            services.AddDbContext<ApplicationDbContext>(options => options.UseSqlite(connection));
            services.AddDataProtection().UseEphemeralDataProtectionProvider();
        });
    }
    protected override void Dispose(bool disposing) { base.Dispose(disposing); if (disposing) connection.Dispose(); }
}

