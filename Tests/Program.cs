using System.Net;
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using System.Text.Json;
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
    try { await action(); } catch (Exception ex) when (ex is InvalidOperationException or UnauthorizedAccessException or DbUpdateException or System.ComponentModel.DataAnnotations.ValidationException)
    { Check(true, name); return; }
    throw new Exception("FAILED (accepted): " + name);
}
using var factory = new ChecksFactory();
var app = factory.Services;
string customerId, otherId, adminId, staffId, moderatorId;
string password = "Checks!" + Guid.NewGuid().ToString("N") + "aA1";
await using (var scope = app.CreateAsyncScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    await db.Database.EnsureCreatedAsync();
    var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
    var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
    var bootstrapConfig = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
    {
        ["Bootstrap:AdminEmail"] = "bootstrap@example.test",
        ["Bootstrap:AdminPassword"] = password
    }).Build();
    var legacyRole = new IdentityRole("OrderStaff");
    if (!(await roles.CreateAsync(legacyRole)).Succeeded ||
        !(await roles.AddClaimAsync(legacyRole, new Claim("permission", "legacy-staff"))).Succeeded)
        throw new Exception("Legacy role fixture failed.");
    var legacyUser = new ApplicationUser { UserName = "legacy-staff@example.test", Email = "legacy-staff@example.test" };
    if (!(await users.CreateAsync(legacyUser, password)).Succeeded ||
        !(await users.AddToRoleAsync(legacyUser, "OrderStaff")).Succeeded)
        throw new Exception("Legacy staff fixture failed.");
    await IdentitySeed.InitializeAsync(scope.ServiceProvider, bootstrapConfig);
    var bootstrapUser = await users.FindByEmailAsync("bootstrap@example.test") ?? throw new Exception("Bootstrap account missing.");
    var bootstrapId = bootstrapUser.Id;
    var bootstrapHash = bootstrapUser.PasswordHash;
    await IdentitySeed.InitializeAsync(scope.ServiceProvider, bootstrapConfig);
    Check((await db.Roles.OrderBy(x => x.Name).Select(x => x.Name).ToArrayAsync())
        .SequenceEqual(AppRoles.All.OrderBy(x => x)), "Identity seed creates exactly the four roles and is idempotent");
    Check((await users.GetRolesAsync(legacyUser)).SequenceEqual([AppRoles.Staff]) && !await roles.RoleExistsAsync("OrderStaff"),
        "existing OrderStaff role is renamed to Staff without losing membership");
    Check((await roles.GetClaimsAsync(await roles.FindByNameAsync(AppRoles.Staff) ?? throw new Exception("Staff role missing.")))
        .Any(x => x.Type == "permission" && x.Value == "legacy-staff"), "staff role rename preserves existing role claims");
    Check((await users.FindByEmailAsync("bootstrap@example.test"))?.Id == bootstrapId &&
        (await users.FindByEmailAsync("bootstrap@example.test"))?.PasswordHash == bootstrapHash,
        "Identity seed does not replace an existing bootstrap account or password");
    bootstrapUser.IsLocked = true;
    if (!(await users.UpdateAsync(bootstrapUser)).Succeeded) throw new Exception("Bootstrap fixture update failed.");
    var weakConfig = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
    {
        ["Bootstrap:AdminEmail"] = "weak@example.test", ["Bootstrap:AdminPassword"] = "weak-password"
    }).Build();
    await Reject(() => IdentitySeed.InitializeAsync(scope.ServiceProvider, weakConfig), "weak bootstrap password rejected by Identity");
    Check(await users.FindByEmailAsync("weak@example.test") is null, "weak bootstrap account is not persisted");
    var demoUser = await DemoSeed.EnsureAccountAsync(users, "demo-staff@example.test", AppRoles.Staff, password);
    var demoHash = demoUser.PasswordHash;
    var sameDemoUser = await DemoSeed.EnsureAccountAsync(users, "demo-staff@example.test", AppRoles.Staff, "different-password-unused");
    Check(sameDemoUser.Id == demoUser.Id && sameDemoUser.PasswordHash == demoHash &&
        (await users.GetRolesAsync(sameDemoUser)).SequenceEqual([AppRoles.Staff]),
        "demo seed reuses existing account without replacing its password or role");
    await Reject(() => DemoSeed.EnsureAccountAsync(users, "demo-weak@example.test", AppRoles.Moderator, "weak-password"),
        "demo seed rejects a weak password through Identity");
    Check(await users.FindByEmailAsync("demo-weak@example.test") is null, "weak demo account is not persisted");
    await Reject(() => DemoSeed.EnsureAccountAsync(users, "demo-invalid-role@example.test", AppRoles.LegacyStaff, password),
        "demo seed cannot create a fifth legacy role");
    async Task<string> MakeUser(string email, string role)
    {
        var u = new ApplicationUser { UserName = email, Email = email };
        var result = await users.CreateAsync(u, password); if (!result.Succeeded) throw new Exception("Fixture identity failed.");
        await users.AddToRoleAsync(u, role);
        db.PointAccounts.Add(new PointAccount { UserId = u.Id, Balance = 1000 });
        await db.SaveChangesAsync(); return u.Id;
    }
    customerId = await MakeUser("customer@example.test", AppRoles.Customer);
    await Reject(() => DemoSeed.EnsureAccountAsync(users, "customer@example.test", AppRoles.Staff, password),
        "demo seed refuses to change an existing account's role");
    var demoCustomer = await users.FindByIdAsync(customerId) ?? throw new Exception("Customer fixture missing.");
    Check((await users.GetRolesAsync(demoCustomer)).SequenceEqual([AppRoles.Customer]),
        "demo seed leaves an existing Customer unchanged");
    otherId = await MakeUser("other@example.test", AppRoles.Customer);
    adminId = await MakeUser("admin@example.test", AppRoles.Admin);
    staffId = await MakeUser("staff@example.test", AppRoles.Staff);
    moderatorId = await MakeUser("moderator@example.test", AppRoles.Moderator);
    await Reject(() => IdentitySeed.InitializeAsync(scope.ServiceProvider,
        new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Bootstrap:AdminEmail"] = "customer@example.test", ["Bootstrap:AdminPassword"] = password
        }).Build()), "bootstrap does not promote an existing Customer");
    var unchangedCustomer = await users.FindByIdAsync(customerId) ?? throw new Exception("Customer fixture missing.");
    Check((await users.GetRolesAsync(unchangedCustomer)).SequenceEqual([AppRoles.Customer]),
        "existing Customer roles are unchanged by bootstrap conflict");

    var duplicateLegacyRole = new IdentityRole("OrderStaff");
    if (!(await roles.CreateAsync(duplicateLegacyRole)).Succeeded ||
        !(await roles.AddClaimAsync(duplicateLegacyRole, new Claim("permission", "second-legacy-staff"))).Succeeded)
        throw new Exception("Duplicate legacy role fixture failed.");
    var duplicateLegacyUser = new ApplicationUser { UserName = "legacy-staff-2@example.test", Email = "legacy-staff-2@example.test" };
    if (!(await users.CreateAsync(duplicateLegacyUser, password)).Succeeded ||
        !(await users.AddToRoleAsync(duplicateLegacyUser, "OrderStaff")).Succeeded)
        throw new Exception("Duplicate legacy staff fixture failed.");
    await IdentitySeed.InitializeAsync(scope.ServiceProvider, bootstrapConfig);
    var staffRole = await roles.FindByNameAsync(AppRoles.Staff) ?? throw new Exception("Staff role missing.");
    Check((await users.GetRolesAsync(duplicateLegacyUser)).SequenceEqual([AppRoles.Staff]) && !await roles.RoleExistsAsync("OrderStaff"),
        "legacy OrderStaff memberships migrate to Staff without duplicate roles");
    Check((await roles.GetClaimsAsync(staffRole)).Any(x => x.Type == "permission" && x.Value == "second-legacy-staff"),
        "legacy role claims are preserved when memberships are merged");
    var existingStaff = await users.FindByIdAsync(staffId) ?? throw new Exception("Staff fixture missing.");
    Check((await users.GetRolesAsync(existingStaff)).SequenceEqual([AppRoles.Staff]),
        "existing Staff membership remains intact after role migration");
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
async Task<(Order Order, CheckoutInput Input)> Place(string method = "COD", long points = 0, string? discountCode = null)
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
            Address = "Test address", Method = method, UsedPoints = points, DiscountCode = discountCode, Ticket = await service.MakeTicketAsync(cart) };
        return (await service.CreateAsync(input), input);
    });
}
await Do(customerId, async s =>
{
    var profiles = s.GetRequiredService<ProfileService>();
    await profiles.SaveProfileAsync(new() { DisplayName = "Reader", Email = "customer@example.test", Phone = "0900000000" });
    await profiles.SaveAddressAsync(null, new() { ReceiverName = "Reader", ReceiverPhone = "0900000000", Address = "First address" });
    var data = await profiles.GetAsync();
    Check(data.Profile?.DisplayName == "Reader" && data.Addresses.Single().IsDefault, "owner saves profile and first default address");
    await profiles.SaveAddressAsync(null, new() { ReceiverName = "Reader", ReceiverPhone = "0900000000", Address = "Second address", IsDefault = true });
    data = await profiles.GetAsync();
    Check(data.Addresses.Count == 2 && data.Addresses.Count(x => x.IsDefault) == 1 && data.Addresses.Single(x => x.IsDefault).Address == "Second address", "default address unique");
});
var ownedAddressId = await As(customerId, async s => (await s.GetRequiredService<ProfileService>().GetAsync()).Addresses.First().Id);
await Reject(() => Do(otherId, async s => await s.GetRequiredService<ProfileService>().DeleteAddressAsync(ownedAddressId)), "another user cannot delete address");
await Reject(() => Do(otherId, async s => await s.GetRequiredService<ProfileService>().SaveAddressAsync(ownedAddressId, new() { ReceiverName = "Other", ReceiverPhone = "0900000000", Address = "Tampered" })), "another user cannot edit address");
await Reject(() => Do(customerId, async s => await s.GetRequiredService<ProfileService>().SaveProfileAsync(new() { DisplayName = " ", Email = "customer@example.test" })), "blank display name rejected");
await Reject(() => Do(customerId, async s => await s.GetRequiredService<ProfileService>().SaveProfileAsync(new() { DisplayName = "Reader", Email = "other@example.test" })), "duplicate email rejected");
Check(CatalogRules.IsIsbn13("978-0-13-235088-4"), "ISBN-13 normalization/checksum");
Check(!CatalogRules.IsIsbn13("9786041234561") && !CatalogRules.IsIsbn13("1234567890"), "invalid ISBN and ISBN-10 rejected");
Check(CatalogRules.IsIsbn13(null), "ISBN optional");
Check(!CatalogRules.IsCoverPath("/images/books/../../file.jpg"), "cover path traversal rejected");
Check(PaymentRules.Discount(200000, 500, 1000) == 50000 && PaymentRules.Earn(200000, 50000) == 15, "point formula");
await Reject(() => Task.Run(() => PaymentRules.Discount(200000, 1001, 2000)), "point discount capped at 50%");
await Do(adminId, async s =>
{
    var db = s.GetRequiredService<ApplicationDbContext>();
    db.DiscountCodes.Add(new DiscountCode { Code = "SALE20", Percent = 20, MinimumSubtotal = 50000, MaximumDiscount = 20000 });
    await db.SaveChangesAsync();
});
await Do(customerId, async s =>
{
    var service = s.GetRequiredService<OrderService>();
    Check(await service.QuoteDiscountAsync(" sale20 ", 50000) == 10000 &&
        await service.QuoteDiscountAsync("SALE20", 200000) == 20000,
        "coupon requires 50k and caps 20 percent at 20k");
    await Reject(() => service.QuoteDiscountAsync("SALE20", 49999), "coupon minimum is enforced");
    await Reject(() => service.QuoteDiscountAsync("UNKNOWN", 200000), "unknown coupon rejected");
});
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
var communityBookId = cod.Items.Single().BookId;
var communityReviewId = await As(customerId, async s =>
{
    var db = s.GetRequiredService<ApplicationDbContext>();
    var review = await db.BookReviews.SingleAsync(x => x.BookId == communityBookId);
    review.IsHidden = false; await db.SaveChangesAsync();
    await s.GetRequiredService<IBookService>().RecalculateRatingAsync(communityBookId);
    return review.Id;
});
await Do(otherId, async s =>
{
    var community = s.GetRequiredService<CommunityService>();
    await community.SetLikeAsync(communityBookId, "book", communityBookId, true);
    await community.SetLikeAsync(communityBookId, "book", communityBookId, true);
    await community.SetLikeAsync(communityBookId, "review", communityReviewId, true);
    await community.AddCommentAsync(communityBookId, communityReviewId, null, "Root comment");
    var db = s.GetRequiredService<ApplicationDbContext>();
    Check(await db.BookLikes.CountAsync(x => x.BookId == communityBookId && x.UserId == otherId) == 1, "repeat book like has one active row");
    Check(await db.ReviewLikes.CountAsync(x => x.ReviewId == communityReviewId) == 1, "review like persisted");
});
var rootCommentId = await As(otherId, s => s.GetRequiredService<ApplicationDbContext>().Comments.Where(x => x.ReviewId == communityReviewId && x.ParentCommentId == null).Select(x => x.Id).SingleAsync());
await Do(customerId, async s =>
{
    var community = s.GetRequiredService<CommunityService>();
    await community.AddCommentAsync(communityBookId, communityReviewId, rootCommentId, "Reply");
    var db = s.GetRequiredService<ApplicationDbContext>();
    var reply = await db.Comments.SingleAsync(x => x.ParentCommentId == rootCommentId);
    await community.AddCommentAsync(communityBookId, communityReviewId, reply.Id, "Reply to reply");
    Check(await db.Comments.CountAsync(x => x.ParentCommentId == rootCommentId) == 2 &&
        !await db.Comments.AnyAsync(x => x.ParentCommentId == reply.Id), "reply stays one level below root");
    await community.SetLikeAsync(communityBookId, "comment", rootCommentId, true);
    Check(await db.CommentLikes.CountAsync(x => x.CommentId == rootCommentId) == 1, "comment like persisted");
});
await Reject(() => Do(customerId, s => s.GetRequiredService<CommunityService>().EditCommentAsync(communityBookId, rootCommentId, "Tampered")), "cannot edit another user's comment");
await Reject(() => Do(customerId, s => s.GetRequiredService<CommunityService>().DeleteCommentAsync(communityBookId, rootCommentId)), "cannot delete another user's comment");
await Reject(() => Do(customerId, s => s.GetRequiredService<CommunityService>().AddCommentAsync(communityBookId, communityReviewId, rootCommentId, "  ")), "blank reply rejected");
await Do(otherId, s => s.GetRequiredService<CommunityService>().DeleteCommentAsync(communityBookId, rootCommentId));
await Reject(() => Do(customerId, s => s.GetRequiredService<CommunityService>().AddCommentAsync(communityBookId, communityReviewId, rootCommentId, "Late reply")), "reply to deleted root rejected");
await Reject(() => Do(customerId, s => s.GetRequiredService<CommunityService>().SetLikeAsync(communityBookId, "comment", rootCommentId, true)), "like deleted root rejected");
await Do(otherId, async s =>
{
    var community = s.GetRequiredService<CommunityService>();
    await community.SetLikeAsync(communityBookId, "book", communityBookId, false);
    Check(!await s.GetRequiredService<ApplicationDbContext>().BookLikes.AnyAsync(x => x.BookId == communityBookId && x.UserId == otherId), "unlike removes active row");
});
await Reject(() => Do(customerId, s => s.GetRequiredService<ModerationService>().SubmitAsync(communityBookId, "comment", rootCommentId, "Spam", null)), "deleted comment cannot be reported");
await Reject(() => Do(otherId, s => s.GetRequiredService<ModerationService>().SubmitAsync(communityBookId, "review", communityReviewId, "Invalid", null)), "report reason validated");
await Do(otherId, s => s.GetRequiredService<ModerationService>().SubmitAsync(communityBookId, "review", communityReviewId, "Spam", "Please review"));
var reportId = await As(otherId, async s =>
{
    var reports = await s.GetRequiredService<ModerationService>().MyReportsAsync();
    Check(reports.Count == 1 && reports[0].Status == "Pending", "reporter sees own pending report");
    return reports[0].Id;
});
await Do(customerId, async s => Check((await s.GetRequiredService<ModerationService>().MyReportsAsync()).Count == 0, "other user cannot see report"));
await Reject(() => Do(staffId, async s => await s.GetRequiredService<ModerationService>().QueueAsync(null, null)), "Staff cannot read moderation queue");
await Reject(() => Do(customerId, s => s.GetRequiredService<ModerationService>().DecideAsync(reportId, 0, "hide", "No right")), "customer cannot moderate");
await Reject(() => Do(adminId, s => s.GetRequiredService<ModerationService>().DecideAsync(reportId, 0, "hide", "Not escalated")), "Admin alone cannot process normal report");
await Do(moderatorId, async s =>
{
    var moderation = s.GetRequiredService<ModerationService>();
    Check((await moderation.QueueAsync("Pending", "review")).Any(x => x.Id == reportId), "Moderator filters pending review reports");
    await moderation.DecideAsync(reportId, 0, "escalate", "Needs Admin decision");
    var db = s.GetRequiredService<ApplicationDbContext>();
    Check(await db.ModerationReports.AnyAsync(x => x.Id == reportId && x.Status == "Escalated") &&
        await db.ModerationActions.CountAsync(x => x.ReportId == reportId) == 1, "escalation logged without hiding content");
});
await Reject(() => Do(moderatorId, s => s.GetRequiredService<ModerationService>().DecideAsync(reportId, 1, "hide", "No right")), "Moderator cannot decide escalated report");
await Do(adminId, async s =>
{
    await s.GetRequiredService<ModerationService>().DecideAsync(reportId, 1, "hide", "Severe violation");
    var db = s.GetRequiredService<ApplicationDbContext>();
    Check(await db.BookReviews.AnyAsync(x => x.Id == communityReviewId && x.IsHidden) &&
        await db.ModerationReports.AnyAsync(x => x.Id == reportId && x.Status == "Resolved") &&
        await db.ModerationActions.CountAsync(x => x.ReportId == reportId) == 2, "Admin hides escalated review with audit trail");
    Check(await db.Books.Where(x => x.Id == communityBookId).Select(x => x.ReviewCount).SingleAsync() == 0, "hidden review removed from public rating");
});
await Reject(() => Do(otherId, s => s.GetRequiredService<CommunityService>().SetLikeAsync(communityBookId, "review", communityReviewId, true)), "hidden review cannot be liked");
await Do(customerId, async s =>
{
    var db = s.GetRequiredService<ApplicationDbContext>();
    var review = await db.BookReviews.SingleAsync(x => x.Id == communityReviewId);
    review.IsHidden = false;
    await db.SaveChangesAsync();
    await s.GetRequiredService<IBookService>().RecalculateRatingAsync(communityBookId);
    await s.GetRequiredService<CommunityService>().AddCommentAsync(communityBookId, communityReviewId, null, "Reportable comment");
});
var reportedCommentId = await As(customerId, s => s.GetRequiredService<ApplicationDbContext>().Comments.Where(x => x.Content == "Reportable comment").Select(x => x.Id).SingleAsync());
await Do(otherId, s => s.GetRequiredService<ModerationService>().SubmitAsync(communityBookId, "comment", reportedCommentId, "Abuse", null));
var commentReportId = await As(otherId, s => s.GetRequiredService<ApplicationDbContext>().ModerationReports.Where(x => x.CommentId == reportedCommentId).Select(x => x.Id).SingleAsync());
await Do(moderatorId, async s =>
{
    await s.GetRequiredService<ModerationService>().DecideAsync(commentReportId, 0, "hide", "Normal violation");
    var db = s.GetRequiredService<ApplicationDbContext>();
    Check(await db.Comments.AnyAsync(x => x.Id == reportedCommentId && x.IsHidden) &&
        await db.ModerationActions.CountAsync(x => x.ReportId == commentReportId) == 1, "Moderator hides ordinary comment with audit trail");
});
await Reject(() => Do(customerId, s => s.GetRequiredService<CommunityService>().AddCommentAsync(communityBookId, communityReviewId, reportedCommentId, "Reply after hide")), "cannot reply to moderated comment");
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
    await service.StartAsync(vnp.Id, "127.0.0.1");
    await Reject(() => service.StartAsync(vnp.Id, "127.0.0.1"), "active VNPAY attempt blocks duplicate payment link");
    var data = s.GetRequiredService<ApplicationDbContext>();
    var first = await data.PaymentTransactions.SingleAsync(x => x.OrderId == vnp.Id);
    first.CreatedAt = DateTime.UtcNow.AddMinutes(-16);
    await data.SaveChangesAsync();
    await service.StartAsync(vnp.Id, "127.0.0.1");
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
await Reject(() => Do(staffId, s => s.GetRequiredService<AccountAdminService>().ChangeAsync(otherId, [AppRoles.Customer], false, "Not allowed")), "Staff cannot assign roles or lock accounts");
await Reject(() => Do(moderatorId, s => s.GetRequiredService<AccountAdminService>().ChangeAsync(otherId, [AppRoles.Customer], false, "Not allowed")), "Moderator cannot assign roles or lock accounts");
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
var legacyRuntimeId = await As(null, async s =>
{
    var roles = s.GetRequiredService<RoleManager<IdentityRole>>();
    if (!await roles.RoleExistsAsync(AppRoles.LegacyStaff) &&
        !(await roles.CreateAsync(new IdentityRole(AppRoles.LegacyStaff))).Succeeded)
        throw new Exception("Legacy runtime role fixture failed.");
    var users = s.GetRequiredService<UserManager<ApplicationUser>>();
    var user = new ApplicationUser { UserName = "legacy-runtime@example.test", Email = "legacy-runtime@example.test" };
    if (!(await users.CreateAsync(user, password)).Succeeded ||
        !(await users.AddToRoleAsync(user, AppRoles.LegacyStaff)).Succeeded)
        throw new Exception("Legacy runtime user fixture failed.");
    return user.Id;
});
await As(legacyRuntimeId, async s =>
{
    var user = await s.GetRequiredService<CurrentActor>().RequireOrdersAsync();
    Check(user.Id == legacyRuntimeId, "legacy OrderStaff is treated as Staff by backend during upgrade window");
    return true;
});
using var guestClient = Client();
Check((await guestClient.GetAsync("/Books")).StatusCode == HttpStatusCode.OK, "HTTP guest can browse public books");
var catalogFirst = await guestClient.GetStringAsync("/Books?sort=priceAsc&inStock=true");
var catalogSecond = await guestClient.GetStringAsync("/Books?sort=priceAsc&inStock=true&pageIndex=2");
string[] CatalogTitles(string html) => Regex.Matches(html, "class=\"book-card__link\" href=\"([^\"]+)")
    .Select(match => match.Groups[1].Value).ToArray();
var firstCatalogBooks = CatalogTitles(catalogFirst);
var secondCatalogBooks = CatalogTitles(catalogSecond);
Check(firstCatalogBooks.Length == 4 && secondCatalogBooks.Length > 0 &&
    !firstCatalogBooks.Intersect(secondCatalogBooks).Any() &&
    catalogFirst.Contains("sort=priceAsc") && catalogFirst.Contains("inStock=True", StringComparison.OrdinalIgnoreCase),
    "public catalog uses four stable results per page and keeps the current sort and stock filter");
var firstHome = await guestClient.GetStringAsync("/");
var secondHome = await guestClient.GetStringAsync("/?pageIndex=2");
string[] ShelfLinks(string html) => Regex.Matches(html, "class=\"shelf-cover\" href=\"([^\"]+)")
    .Select(match => match.Groups[1].Value).ToArray();
Check(ShelfLinks(firstHome).Length == 6 && ShelfLinks(secondHome).Length > 0 &&
    !ShelfLinks(firstHome).Intersect(ShelfLinks(secondHome)).Any() && firstHome.Contains("pageIndex=2#sach-moi"),
    "home shelf paginates books and lands on the newest shelf");
Check((await guestClient.GetAsync("/Cart")).StatusCode == HttpStatusCode.OK, "HTTP guest can manage a guest cart");
using (var registrationClient = Client())
{
    var registrationToken = await Token(registrationClient, "/Account/Register");
    var email = "new-reader@example.test";
    var registrationPassword = "Register!" + Guid.NewGuid().ToString("N") + "aA1";
    var response = await registrationClient.PostAsync("/Account/Register", new FormUrlEncodedContent(new Dictionary<string, string>
    {
        ["Input.Email"] = email, ["Input.Password"] = registrationPassword,
        ["Input.ConfirmPassword"] = registrationPassword, ["__RequestVerificationToken"] = registrationToken
    }));
    Check(response.StatusCode == HttpStatusCode.Redirect, "HTTP registration creates a Customer account");
    Check(await As(null, async s =>
    {
        var users = s.GetRequiredService<UserManager<ApplicationUser>>();
        var user = await users.FindByEmailAsync(email);
        return user is not null && (await users.GetRolesAsync(user)).SequenceEqual([AppRoles.Customer]);
    }), "registered account receives only the Customer role");
    var duplicateToken = await Token(guestClient, "/Account/Register");
    var duplicate = await guestClient.PostAsync("/Account/Register", new FormUrlEncodedContent(new Dictionary<string, string>
    {
        ["Input.Email"] = email, ["Input.Password"] = registrationPassword,
        ["Input.ConfirmPassword"] = registrationPassword, ["__RequestVerificationToken"] = duplicateToken
    }));
    Check(duplicate.StatusCode == HttpStatusCode.OK &&
        WebUtility.HtmlDecode(await duplicate.Content.ReadAsStringAsync()).Contains("Email này đã được sử dụng"),
        "registration identifies duplicate email under the email field");
    var weakToken = await Token(guestClient, "/Account/Register");
    var weak = await guestClient.PostAsync("/Account/Register", new FormUrlEncodedContent(new Dictionary<string, string>
    {
        ["Input.Email"] = "weak-reader@example.test", ["Input.Password"] = "alllowercase1234",
        ["Input.ConfirmPassword"] = "alllowercase1234", ["__RequestVerificationToken"] = weakToken
    }));
    var weakHtml = WebUtility.HtmlDecode(await weak.Content.ReadAsStringAsync());
    Check(weak.StatusCode == HttpStatusCode.OK && weakHtml.Contains("Mật khẩu cần ít nhất một chữ hoa") &&
        weakHtml.Contains("Mật khẩu cần ít nhất một ký tự đặc biệt") &&
        !await As(null, s => s.GetRequiredService<ApplicationDbContext>().Users.AnyAsync(x => x.Email == "weak-reader@example.test")),
        "registration shows all unmet password requirements without creating an account");
}
Check((await guestClient.GetAsync("/Admin/Books")).StatusCode == HttpStatusCode.Redirect, "HTTP guest blocked from Admin");
Check((await guestClient.GetAsync("/Account/Profile")).StatusCode == HttpStatusCode.Redirect, "HTTP guest blocked from profile");
Check((await guestClient.GetAsync("/Moderation/Queue")).StatusCode == HttpStatusCode.Redirect, "HTTP guest blocked from moderation");
Check((await guestClient.PostAsync("/api/orders", new StringContent("{}", System.Text.Encoding.UTF8, "application/json"))).StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Redirect, "HTTP unauthenticated API blocked");
using var customerClient = Client(); await Login(customerClient, "customer@example.test");
var learnConfig = app.GetRequiredService<IConfiguration>();
var demoBookId = await As(customerId, s => s.GetRequiredService<ApplicationDbContext>().Books
    .Where(book => book.SKU == "VH-0001").Select(book => book.Id).SingleAsync());
Check((await guestClient.GetStringAsync("/")).Contains("href=\"/Learn\"") &&
    !(await guestClient.GetStringAsync($"/Books/Details/{demoBookId}")).Contains("/Books/Study/"),
    "main menu links to PDF learning independently from book details");
Check((await guestClient.GetAsync("/Learn")).StatusCode == HttpStatusCode.Redirect,
    "PDF learning entry requires BookUs sign-in");
Check((await customerClient.GetStringAsync("/Learn")).Contains("https://nodetrail.example.test/"),
    "signed-in customers can open configured NodeTrail web");
learnConfig["NodeTrail:WebUrl"] = "http://insecure.example.test/";
Check(!(await customerClient.GetStringAsync("/Learn")).Contains("insecure.example.test"),
    "PDF learning rejects insecure remote URLs");
await Do(customerId, async s =>
{
    var db = s.GetRequiredService<ApplicationDbContext>();
    var bookId = await db.Books.Where(x => x.SKU == "VH-0001").Select(x => x.Id).SingleAsync();
    await s.GetRequiredService<CartService>().SetAsync(bookId, 1, false);
});
Check((await customerClient.GetStringAsync("/Checkout")).Contains("data-coupon-code=\"SALE20\""),
    "checkout lists active coupons for customers");
Check((await customerClient.GetStringAsync("/Checkout?handler=CouponQuote&code=SALE20")).Contains("20000"),
    "checkout coupon preview returns server-calculated discount");
Check((await customerClient.GetAsync("/Account/Profile")).StatusCode == HttpStatusCode.OK, "HTTP owner can open profile");
Check((await customerClient.GetAsync("/Orders")).StatusCode == HttpStatusCode.OK, "HTTP Customer can see own order list");
Check((await customerClient.GetAsync("/Moderation/Queue")).StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.Redirect, "HTTP customer denied moderation queue");
Check((await customerClient.GetAsync("/Admin/DiscountCodes")).StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.Redirect,
    "HTTP customer denied discount administration");
Check((await customerClient.GetAsync("/Reports/Index")).StatusCode == HttpStatusCode.OK, "HTTP customer opens own reports");
foreach (var path in new[] { "/Admin/Books", "/Admin/Categories", "/Admin/Accounts", "/Admin/Orders" })
    Check((await customerClient.GetAsync(path)).StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.Redirect,
        "HTTP Customer denied " + path);
Check((await customerClient.PostAsync("/api/orders", new StringContent("{}", System.Text.Encoding.UTF8, "application/json"))).StatusCode == HttpStatusCode.BadRequest, "HTTP authenticated API requires antiforgery");
Check((await customerClient.GetAsync("/api/orders/" + cod.Id)).StatusCode == HttpStatusCode.OK, "HTTP owner can read own order");
Check((await customerClient.GetAsync("/Orders/Details/" + cod.Id)).StatusCode == HttpStatusCode.OK, "HTTP Customer can open own order details");
var (checkoutVnp, checkoutInput) = await Place("VNPAY");
var (couponOrder, _) = await Place("COD", 0, " sale20 ");
Check(couponOrder.DiscountCode == "SALE20" && couponOrder.CouponDiscountAmount == 20000 &&
    couponOrder.TotalAmount == couponOrder.Subtotal + couponOrder.ShippingFee - 20000,
    "checkout saves coupon snapshot and discounted total");
var (demoOrder, _) = await Place("VNPAYDEMO");
await As(customerId, async s =>
{
    var demoPayments = s.GetRequiredService<PaymentService>();
    var first = await demoPayments.StartDemoAsync(demoOrder.Id);
    var repeated = await demoPayments.StartDemoAsync(demoOrder.Id);
    Check(first.Id == repeated.Id, "Demo payment start is idempotent");
    await Reject(() => demoPayments.CompleteDemoAsync(demoOrder.Id), "Demo payment cannot complete before five seconds");
    var db = s.GetRequiredService<ApplicationDbContext>();
    first.CreatedAt = DateTime.UtcNow.AddSeconds(-6);
    await db.SaveChangesAsync();
    await demoPayments.CompleteDemoAsync(demoOrder.Id);
    Check(await db.Orders.AnyAsync(x => x.Id == demoOrder.Id && x.PaymentMethod == "VNPAYDEMO" && x.PaymentStatus == "Paid") &&
        await db.PaymentTransactions.AnyAsync(x => x.Id == first.Id && x.Method == "VNPAYDEMO" && x.Status == "Succeeded" && x.ResponseCode == "DEMO"),
        "Demo payment records a separately labeled simulated receipt");
    return true;
});
await As(otherId, async s => { await Reject(() => s.GetRequiredService<PaymentService>().StartDemoAsync(demoOrder.Id),
    "Other customer cannot open Demo payment"); return true; });
var (httpDemoOrder, httpDemoInput) = await Place("VNPAYDEMO");
var demoToken = await Token(customerClient, "/Orders/Details/" + httpDemoOrder.Id);
var demoCheckout = await customerClient.PostAsync("/Checkout", new FormUrlEncodedContent(new Dictionary<string, string>
{
    ["Input.ReceiverName"] = httpDemoInput.ReceiverName, ["Input.ReceiverPhone"] = httpDemoInput.ReceiverPhone,
    ["Input.Address"] = httpDemoInput.Address, ["Input.Method"] = "VNPAYDEMO", ["Input.UsedPoints"] = "0",
    ["Input.Ticket"] = httpDemoInput.Ticket, ["__RequestVerificationToken"] = demoToken
}));
Check(demoCheckout.StatusCode == HttpStatusCode.Redirect &&
    demoCheckout.Headers.Location?.ToString().Contains($"/Orders/DemoPayment/{httpDemoOrder.Id}") == true,
    "HTTP Demo checkout opens QR page");
Check((await customerClient.GetStringAsync($"/Orders/DemoPayment/{httpDemoOrder.Id}")).Contains("Mã QR chỉ minh họa"),
    "Demo QR page states no real money is transferred");
using var demoOtherClient = Client(); await Login(demoOtherClient, "other@example.test");
Check((await demoOtherClient.GetAsync($"/Orders/DemoPayment/{httpDemoOrder.Id}")).StatusCode == HttpStatusCode.NotFound,
    "Another customer cannot view Demo QR page");
var checkoutToken = await Token(customerClient, "/Orders/Details/" + checkoutVnp.Id);
var checkoutResponse = await customerClient.PostAsync("/Checkout", new FormUrlEncodedContent(new Dictionary<string, string>
{
    ["Input.ReceiverName"] = checkoutInput.ReceiverName, ["Input.ReceiverPhone"] = checkoutInput.ReceiverPhone,
    ["Input.Address"] = checkoutInput.Address, ["Input.Method"] = "VNPAY", ["Input.UsedPoints"] = "0",
    ["Input.Ticket"] = checkoutInput.Ticket, ["__RequestVerificationToken"] = checkoutToken
}));
Check(checkoutResponse.StatusCode == HttpStatusCode.Redirect &&
    checkoutResponse.Headers.Location?.Host == "sandbox.vnpayment.vn", "HTTP VNPAY checkout opens sandbox directly");
var checkoutReference = await As(customerId, async s => await s.GetRequiredService<ApplicationDbContext>().PaymentTransactions
    .Where(x => x.OrderId == checkoutVnp.Id).Select(x => x.MerchantReference).SingleAsync());
var returnValues = Callback(checkoutReference, "2001", checked((long)(checkoutVnp.TotalAmount * 100)));
string ReturnPath(Dictionary<string, string> values) => "/payments/vnpay/return?" + VnpayProtocol.Canonical(values) +
    "&vnp_SecureHash=" + values["vnp_SecureHash"];
var returnResponse = await customerClient.GetAsync(ReturnPath(returnValues));
Check(returnResponse.StatusCode == HttpStatusCode.Redirect &&
    returnResponse.Headers.Location?.ToString().Contains($"/Orders/Details/{checkoutVnp.Id}") == true,
    "verified VNPAY return redirects owner to order");
var pendingDetail = await customerClient.GetStringAsync("/Orders/Details/" + checkoutVnp.Id);
Check(WebUtility.HtmlDecode(pendingDetail).Contains("đang chờ xác nhận thanh toán tự động") &&
    await As(customerId, async s => await s.GetRequiredService<ApplicationDbContext>().Orders
        .AnyAsync(x => x.Id == checkoutVnp.Id && x.PaymentStatus == "Pending")),
    "return page explains pending IPN without marking order paid");
Check(WebUtility.HtmlDecode(pendingDetail).Contains("Giao dịch VNPAY đang chờ xác nhận") &&
    !pendingDetail.Contains("handler=Pay"), "pending VNPAY order does not invite an immediate duplicate payment");
var tamperedReturn = new Dictionary<string, string>(returnValues) { ["vnp_Amount"] = "100" };
Check((await customerClient.GetAsync(ReturnPath(tamperedReturn))).StatusCode == HttpStatusCode.Redirect &&
    WebUtility.HtmlDecode(await customerClient.GetStringAsync("/Orders/Details/" + checkoutVnp.Id)).Contains("Không xác thực được kết quả"),
    "tampered return shows warning without changing payment");
await Do(null, async s => Check(await s.GetRequiredService<PaymentService>().ReceiveAsync(returnValues) == "00", "verified IPN settles checkout order"));
await customerClient.GetAsync(ReturnPath(returnValues));
Check(WebUtility.HtmlDecode(await customerClient.GetStringAsync("/Orders/Details/" + checkoutVnp.Id)).Contains("đã xác nhận thanh toán VNPAY"),
    "return page confirms payment only after IPN");
using var otherClient = Client(); await Login(otherClient, "other@example.test");
Check((await otherClient.GetAsync("/api/orders/" + cod.Id)).StatusCode == HttpStatusCode.NotFound, "HTTP another user's order hidden");
Check((await otherClient.GetAsync("/Orders/Details/" + cod.Id)).StatusCode == HttpStatusCode.NotFound, "HTTP direct order URL cannot expose another Customer's order");
var home = await guestClient.GetStringAsync("/");
Check(home.Contains("Chưa có ảnh bìa") && home.Contains("data-cover-fallback"), "missing covers render fallback");
Check(!home.Contains("<script>display as text</script>"), "review input not injected into home");
using var adminClient = Client(); await Login(adminClient, "admin@example.test");
Check((await adminClient.GetAsync("/Admin/Books")).StatusCode == HttpStatusCode.OK, "HTTP Admin opens catalog administration");
Check((await adminClient.GetAsync("/Admin/DiscountCodes")).StatusCode == HttpStatusCode.OK,
    "HTTP Admin opens discount administration");
async Task PostCoupon(string handler, int? id = null, int percent = 20)
{
    var token = await Token(adminClient, "/Admin/DiscountCodes");
    var response = await adminClient.PostAsync("/Admin/DiscountCodes?handler=" + handler, new FormUrlEncodedContent(new Dictionary<string, string>
    {
        ["__RequestVerificationToken"] = token, [handler == "Save" ? "Input.Id" : "id"] = id?.ToString() ?? "",
        ["Input.Code"] = "READ20", ["Input.Percent"] = percent.ToString(), ["Input.MinimumSubtotal"] = "50000",
        ["Input.MaximumDiscount"] = "20000", ["Input.IsActive"] = "true"
    }));
    Check(response.StatusCode == HttpStatusCode.Redirect, $"Admin coupon {handler} returns to the list");
}
await PostCoupon("Save");
var couponId = await As(adminId, s => s.GetRequiredService<ApplicationDbContext>().DiscountCodes.Where(c => c.Code == "READ20").Select(c => c.Id).SingleAsync());
await PostCoupon("Save", couponId, 15);
Check(await As(customerId, s => s.GetRequiredService<OrderService>().QuoteDiscountAsync("READ20", 50000)) == 7500, "edited coupon applies the new rate");
await PostCoupon("Toggle", couponId);
await Reject(() => As(customerId, s => s.GetRequiredService<OrderService>().QuoteDiscountAsync("READ20", 50000)), "hidden coupon unavailable at checkout");
await PostCoupon("Delete", couponId);
Check(!await As(adminId, s => s.GetRequiredService<ApplicationDbContext>().DiscountCodes.AnyAsync(c => c.Id == couponId)), "unused coupon deleted");
var usedCodeId = await As(adminId, s => s.GetRequiredService<ApplicationDbContext>().DiscountCodes.Where(c => c.Code == "SALE20").Select(c => c.Id).SingleAsync());
await PostCoupon("Delete", usedCodeId);
Check(await As(adminId, s => s.GetRequiredService<ApplicationDbContext>().DiscountCodes.AnyAsync(c => c.Id == usedCodeId)), "used coupon retained for order history");
Check((await adminClient.GetAsync("/Admin/Accounts")).StatusCode == HttpStatusCode.OK, "HTTP Admin opens account administration");
Check((await adminClient.GetAsync("/Admin/Orders")).StatusCode == HttpStatusCode.OK, "HTTP Admin opens order queue");
Check((await customerClient.GetAsync("/Admin/Dashboard")).StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.Redirect,
    "HTTP Customer denied dashboard");
Check((await adminClient.GetAsync("/Admin")).Headers.Location?.ToString().Contains("Dashboard") == true,
    "Admin root opens dashboard");
var defaultDashboardHtml = await adminClient.GetStringAsync("/Admin/Dashboard");
Check(!defaultDashboardHtml.Contains("input-validation-error") &&
    Regex.Matches(defaultDashboardHtml, "class=\"dashboard-chart__day\"").Count == 7,
    "dashboard opens with a valid seven-day default without query parameters");
await Do(adminId, async s =>
{
    var db = s.GetRequiredService<ApplicationDbContext>();
    var day = new DateTime(2020, 1, 1, 5, 0, 0, DateTimeKind.Utc);
    var bookId = await db.Books.Where(x => x.SKU == "VH-0001").Select(x => x.Id).SingleAsync();
    var cases = new[]
    {
        new Order { Code = "DASH-PENDING", UserId = customerId, ReceiverName = "Test", ReceiverPhone = "0900000000", AddressSnapshot = "Test", PaymentMethod = "COD", OrderStatus = "Pending", PaymentStatus = "Unpaid", Subtotal = 100000, TotalAmount = 100000, CreatedAt = day },
        new Order { Code = "DASH-PAID", UserId = customerId, ReceiverName = "Test", ReceiverPhone = "0900000000", AddressSnapshot = "Test", PaymentMethod = "COD", OrderStatus = "Completed", PaymentStatus = "Paid", Subtotal = 120000, TotalAmount = 120000, CreatedAt = day },
        new Order { Code = "DASH-CANCEL", UserId = customerId, ReceiverName = "Test", ReceiverPhone = "0900000000", AddressSnapshot = "Test", PaymentMethod = "COD", OrderStatus = "Cancelled", PaymentStatus = "Unpaid", Subtotal = 80000, TotalAmount = 80000, CreatedAt = day },
        new Order { Code = "DASH-DEMO", UserId = customerId, ReceiverName = "Test", ReceiverPhone = "0900000000", AddressSnapshot = "Test", PaymentMethod = "VNPAYDEMO", OrderStatus = "Completed", PaymentStatus = "Paid", Subtotal = 90000, TotalAmount = 90000, CreatedAt = day },
        new Order { Code = "DASH-REFUND", UserId = customerId, ReceiverName = "Test", ReceiverPhone = "0900000000", AddressSnapshot = "Test", PaymentMethod = "COD", OrderStatus = "Completed", PaymentStatus = "Paid", Subtotal = 110000, TotalAmount = 110000, CreatedAt = day }
    };
    db.Orders.AddRange(cases);
    await db.SaveChangesAsync();
    foreach (var order in cases.Where(x => x.OrderStatus == "Completed"))
    {
        db.OrderStatusHistories.Add(new OrderStatusHistory { OrderId = order.Id, ActorUserId = adminId, FromStatus = "Shipping", ToStatus = "Completed", CreatedAt = day.AddHours(1) });
        db.OrderItems.Add(new OrderItem { OrderId = order.Id, BookId = bookId, Quantity = 2, TitleSnapshot = "Sách dashboard", SkuSnapshot = "VH-0001", UnitPriceSnapshot = 1 });
    }
    var receipt = new PaymentTransaction { OrderId = cases[4].Id, Method = "COD", MerchantReference = "DASH-RECEIPT", Amount = 110000, Status = "Succeeded" };
    db.PaymentTransactions.Add(receipt);
    await db.SaveChangesAsync();
    db.RefundCases.Add(new RefundCase { OrderId = cases[4].Id, PaymentTransactionId = receipt.Id, Amount = 10000, Reason = "Điều chỉnh hoàn tiền", Status = "Resolved" });
    await db.SaveChangesAsync();
});
var dashboardHtml = WebUtility.HtmlDecode(await adminClient.GetStringAsync("/Admin/Dashboard?period=range&from=2020-01-01&to=2020-01-01"));
Check(dashboardHtml.Contains("Tổng số đơn</span><strong>5</strong>") && dashboardHtml.Contains("Đơn chờ xử lý</span><strong>1</strong>"),
    "dashboard counts only orders created during selected period");
Check(Regex.IsMatch(dashboardHtml, "220[.,]000đ") && dashboardHtml.Contains("Doanh thu đơn hoàn tất"),
    "dashboard real completed revenue is 120k plus 110k minus 10k refund");
Check(Regex.IsMatch(dashboardHtml, "90[.,]000đ") && dashboardHtml.Contains("Mô phỏng"),
    "dashboard isolates 90k simulated VNPAY revenue");
Check(dashboardHtml.Contains("DASH-PENDING") && dashboardHtml.Contains("DASH-CANCEL") && dashboardHtml.Contains("Sách dashboard"),
    "dashboard shows recent orders and bestsellers without counting cancelled revenue");
Check(dashboardHtml.Contains("#25573f 0.0000% 60.0000%") && dashboardHtml.Contains("#9b552e 80.0000% 100.0000%"),
    "dashboard status chart proportions use order counts from the selected period");
Check((await adminClient.GetAsync("/Moderation/Queue")).StatusCode == HttpStatusCode.NotFound, "hidden moderation queue returns 404 for Admin");
var coverToken = await Token(adminClient, "/Admin/Books/Create");
var coverBytes = Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO+/lXcAAAAASUVORK5CYII=");
var existingAuthor = await As(adminId, async s => await s.GetRequiredService<ApplicationDbContext>().Authors.Select(x => new { x.Id, x.FullName }).FirstAsync());
using (var upload = new MultipartFormDataContent())
{
    upload.Add(new StringContent("Sách kiểm tra ảnh bìa"), "Input.Title");
    upload.Add(new StringContent("100000"), "Input.OriginalPrice");
    upload.Add(new StringContent("80000"), "Input.SalePrice");
    upload.Add(new StringContent("2"), "Input.StockQuantity");
    upload.Add(new StringContent($"  {existingAuthor.FullName.ToUpperInvariant()}  "), "Input.AuthorNames");
    upload.Add(new StringContent(coverToken), "__RequestVerificationToken");
    var image = new ByteArrayContent(coverBytes);
    image.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("image/png");
    upload.Add(image, "CoverFile", "cover.png");
    Check((await adminClient.PostAsync("/Admin/Books/Create", upload)).StatusCode == HttpStatusCode.Redirect,
        "Admin uploads cover when saving a new book");
}
var uploadedBook = await As(adminId, async s => await s.GetRequiredService<ApplicationDbContext>().Books
    .Where(x => x.Title == "Sách kiểm tra ảnh bìa").Select(x => new { x.Id, x.CoverImageUrl, x.SKU }).SingleAsync());
Check(await As(adminId, async s => await s.GetRequiredService<ApplicationDbContext>().BookAuthors.AnyAsync(x => x.BookId == uploadedBook.Id && x.AuthorId == existingAuthor.Id)),
    "typed existing author reuses the author record");
try
{
    Check(uploadedBook.CoverImageUrl?.StartsWith("/images/books/upload-") == true && !string.IsNullOrWhiteSpace(uploadedBook.SKU) &&
        (await guestClient.GetAsync(uploadedBook.CoverImageUrl)).StatusCode == HttpStatusCode.OK,
        "uploaded cover is public and new book has a generated SKU");
    coverToken = await Token(adminClient, $"/Admin/Books/Edit/{uploadedBook.Id}");
    var editCover = await adminClient.PostAsync($"/Admin/Books/Edit/{uploadedBook.Id}", new FormUrlEncodedContent(new Dictionary<string, string>
    {
        ["Input.Title"] = "Sách kiểm tra ảnh bìa", ["Input.OriginalPrice"] = "100000", ["Input.SalePrice"] = "80000",
        ["Input.StockQuantity"] = "2", ["Input.IsForSale"] = "true", ["__RequestVerificationToken"] = coverToken
    }));
    Check(editCover.StatusCode == HttpStatusCode.Redirect && await As(adminId, async s => await s.GetRequiredService<ApplicationDbContext>().Books
        .AnyAsync(x => x.Id == uploadedBook.Id && x.CoverImageUrl == uploadedBook.CoverImageUrl && x.SKU == uploadedBook.SKU)),
        "editing without another upload keeps the old cover and SKU");
}
finally
{
    if (uploadedBook.CoverImageUrl is not null)
        File.Delete(Path.Combine(ChecksFactory.ContentRoot, "wwwroot", uploadedBook.CoverImageUrl.TrimStart('/').Replace('/', Path.DirectorySeparatorChar)));
}
coverToken = await Token(adminClient, "/Admin/Books/Create");
var newAuthorName = "Tác Giả Mới Kiểm Tra";
using (var created = new MultipartFormDataContent())
{
    created.Add(new StringContent("Sách tác giả mới"), "Input.Title");
    created.Add(new StringContent("100000"), "Input.OriginalPrice");
    created.Add(new StringContent("80000"), "Input.SalePrice");
    created.Add(new StringContent("  Tác  Giả Mới Kiểm Tra  "), "Input.AuthorNames");
    created.Add(new StringContent(coverToken), "__RequestVerificationToken");
    Check((await adminClient.PostAsync("/Admin/Books/Create", created)).StatusCode == HttpStatusCode.Redirect,
        "typed new author and book save together");
}
Check(await As(adminId, async s => await s.GetRequiredService<ApplicationDbContext>().BookAuthors
    .AnyAsync(x => x.Book.Title == "Sách tác giả mới" && x.Author.FullName == newAuthorName)),
    "new author is linked to the new book");
Check(System.Net.WebUtility.HtmlDecode(await adminClient.GetStringAsync("/Admin/Partners")).Contains(newAuthorName),
    "new author appears in author management");
coverToken = await Token(adminClient, "/Admin/Books/Create");
using (var invalid = new MultipartFormDataContent())
{
    invalid.Add(new StringContent("Ảnh không hợp lệ"), "Input.Title");
    invalid.Add(new StringContent("100000"), "Input.OriginalPrice");
    invalid.Add(new StringContent("80000"), "Input.SalePrice");
    invalid.Add(new StringContent(coverToken), "__RequestVerificationToken");
    invalid.Add(new ByteArrayContent(new byte[20]), "CoverFile", "fake.png");
    var response = await adminClient.PostAsync("/Admin/Books/Create", invalid);
    Check(response.StatusCode == HttpStatusCode.OK && !await As(adminId, async s => await s.GetRequiredService<ApplicationDbContext>().Books.AnyAsync(x => x.Title == "Ảnh không hợp lệ")),
        "invalid image bytes keep the create form open without saving a book");
}
var accountsHtml = await adminClient.GetStringAsync("/Admin/Accounts");
var legacyRowStart = accountsHtml.IndexOf("<summary>legacy-runtime@example.test", StringComparison.Ordinal);
var legacyRowEnd = legacyRowStart < 0 ? -1 : accountsHtml.IndexOf("</form>", legacyRowStart, StringComparison.Ordinal);
var legacyRow = legacyRowStart >= 0 && legacyRowEnd > legacyRowStart ? accountsHtml[legacyRowStart..legacyRowEnd] : "";
Check(Regex.IsMatch(legacyRow, "<input(?=[^>]*value=\"Staff\")(?=[^>]*checked)[^>]*>") &&
    !legacyRow.Contains("value=\"OrderStaff\"", StringComparison.Ordinal),
    "Admin account UI presents the legacy role as canonical Staff only");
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
var staticPath = Path.Combine(ChecksFactory.ContentRoot, "wwwroot", staticName);
try
{
    await File.WriteAllTextAsync(staticPath, "runtime-static-file-check");
    Check(await guestClient.GetStringAsync("/" + staticName) == "runtime-static-file-check", "new static file served after build without manifest rebuild");
}
finally { File.Delete(staticPath); }
using var staffClient = Client(); await Login(staffClient, "staff@example.test");
Check((await staffClient.GetAsync("/Moderation/Queue")).StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.Redirect, "HTTP staff denied moderation queue");
Check((await staffClient.GetAsync("/Admin/Orders")).StatusCode == HttpStatusCode.OK, "HTTP staff can process orders");
Check((await staffClient.GetAsync("/Admin/Accounts")).StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.Redirect, "HTTP staff cannot manage roles");
Check((await staffClient.GetAsync("/Admin/Books")).StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.Redirect, "HTTP Staff cannot manage books");
Check((await staffClient.GetAsync("/Admin/Categories")).StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.Redirect, "HTTP Staff cannot manage categories");
using var moderatorClient = Client(); await Login(moderatorClient, "moderator@example.test");
Check((await moderatorClient.GetAsync("/Moderation/Queue")).StatusCode == HttpStatusCode.NotFound, "hidden moderation queue returns 404 for Moderator");
Check((await moderatorClient.GetAsync("/Admin/Orders")).StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.Redirect, "HTTP Moderator cannot process orders");
Check((await moderatorClient.GetAsync("/Admin/Accounts")).StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.Redirect, "HTTP Moderator cannot manage accounts");
Check((await moderatorClient.GetAsync("/Admin/Books")).StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.Redirect, "HTTP Moderator cannot manage books");
await Reject(() => Do(moderatorId, s => s.GetRequiredService<OrderService>().MoveAsync(cod.Id, 0, "Preparing", false, "No")), "Moderator cannot update orders through the service");
using var legacyStaffClient = Client(); await Login(legacyStaffClient, "legacy-runtime@example.test");
Check((await legacyStaffClient.GetAsync("/Admin/Orders")).StatusCode == HttpStatusCode.OK,
    "HTTP legacy OrderStaff keeps order access until explicit identity initialization");
Check((await legacyStaffClient.GetAsync("/Admin/Accounts")).StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.Redirect,
    "HTTP legacy OrderStaff cannot manage accounts");
await Do(adminId, s => s.GetRequiredService<AccountAdminService>().ChangeAsync(otherId, [AppRoles.Customer], true, "Lock for checks"));
var lockedResponse = await otherClient.GetAsync("/Orders");
Check(lockedResponse.StatusCode == HttpStatusCode.Redirect, "locked account's existing cookie rejected");
await Do(adminId, s => s.GetRequiredService<AccountAdminService>().ChangeAsync(otherId, [AppRoles.Staff], false, "Role change check"));
var roleChangedUserRoles = await As(null, async s =>
{
    var users = s.GetRequiredService<UserManager<ApplicationUser>>();
    var user = await users.FindByIdAsync(otherId);
    return user is null ? Array.Empty<string>() : (await users.GetRolesAsync(user)).ToArray();
});
Check(roleChangedUserRoles.SequenceEqual([AppRoles.Staff]),
    "Admin role assignment persists the selected Staff role");
await Do(adminId, s => s.GetRequiredService<AccountAdminService>().ChangeAsync(legacyRuntimeId, [AppRoles.Staff], false, "Normalize legacy role"));
var normalizedLegacyRoles = await As(null, async s =>
{
    var users = s.GetRequiredService<UserManager<ApplicationUser>>();
    var user = await users.FindByIdAsync(legacyRuntimeId);
    return user is null ? Array.Empty<string>() : (await users.GetRolesAsync(user)).ToArray();
});
Check(normalizedLegacyRoles.SequenceEqual([AppRoles.Staff]), "Admin can normalize a legacy assignment to canonical Staff");
await Reject(() => Do(adminId, s => s.GetRequiredService<AccountAdminService>().ChangeAsync(legacyRuntimeId, [AppRoles.LegacyStaff], false, "Legacy role forbidden")),
    "Admin cannot assign the legacy role as a fifth role");
Check((await otherClient.GetAsync("/Orders")).StatusCode == HttpStatusCode.Redirect, "old cookie invalid after role change");
await Reject(() => Do(customerId, s => s.GetRequiredService<ReadingService>().SetFollowAsync(customerId, true)), "reader cannot follow self");
await Reject(() => Do(staffId, s => s.GetRequiredService<InventoryService>().AdjustAsync(communityBookId, 1, "Unauthorized")), "Staff cannot adjust stock");
var stockBefore = await As(adminId, s => s.GetRequiredService<ApplicationDbContext>().Books.Where(x => x.Id == communityBookId).Select(x => x.StockQuantity).SingleAsync());
await Do(adminId, s => s.GetRequiredService<InventoryService>().AdjustAsync(communityBookId, 2, "Nhập thêm"));
await Reject(() => Do(adminId, s => s.GetRequiredService<InventoryService>().AdjustAsync(communityBookId, -stockBefore - 3, "Vượt tồn")), "stock adjustment cannot go below zero");
Check(await As(adminId, s => s.GetRequiredService<ApplicationDbContext>().Books.Where(x => x.Id == communityBookId).Select(x => x.StockQuantity).SingleAsync()) == stockBefore + 2,
    "rejected stock adjustment leaves quantity unchanged");
Check(await As(adminId, s => s.GetRequiredService<ApplicationDbContext>().InventoryAdjustments.CountAsync(x => x.BookId == communityBookId)) == 1,
    "stock adjustment stores one audit row");
await Do(customerId, async s =>
{
    var reading = s.GetRequiredService<ReadingService>();
    await reading.SetFollowAsync(otherId, true);
    await reading.SetFollowAsync(otherId, true);
    Check(await s.GetRequiredService<ApplicationDbContext>().UserFollows.CountAsync(x => x.FollowerUserId == customerId && x.FollowedUserId == otherId) == 1, "repeat follow has one row");
    await reading.SetFollowAsync(otherId, false);
    Check(!await s.GetRequiredService<ApplicationDbContext>().UserFollows.AnyAsync(x => x.FollowerUserId == customerId && x.FollowedUserId == otherId), "unfollow removes relation");
});
var privateListId = await As(customerId, async s =>
{
    var reading = s.GetRequiredService<ReadingService>();
    var list = await reading.SaveListAsync(null, "Riêng tư", false);
    await reading.SetBookAsync(list.Id, communityBookId, true);
    await reading.SetBookAsync(list.Id, communityBookId, true);
    Check(await s.GetRequiredService<ApplicationDbContext>().ReadingListItems.CountAsync(x => x.ReadingListId == list.Id) == 1, "repeat list add has one book");
    return list.Id;
});
await Reject(() => Do(adminId, async s => { await s.GetRequiredService<ReadingService>().GetListAsync(privateListId); }), "Admin cannot read private list");
await Reject(() => Do(moderatorId, async s => { await s.GetRequiredService<ReadingService>().GetListAsync(privateListId); }), "Moderator cannot read private list");
Check((await guestClient.GetAsync($"/ReadingLists/Details/{privateListId}")).StatusCode == HttpStatusCode.NotFound, "guest direct URL cannot read private list");
Check((await adminClient.GetAsync($"/ReadingLists/Details/{privateListId}")).StatusCode == HttpStatusCode.NotFound, "Admin direct URL cannot read private list");
await Reject(() => Do(otherId, s => s.GetRequiredService<ReadingService>().SetBookAsync(privateListId, communityBookId, false)), "another reader cannot edit list");
await Do(customerId, async s => { await s.GetRequiredService<ReadingService>().SaveListAsync(privateListId, "Công khai", true); });
Check((await As(null, s => s.GetRequiredService<ReadingService>().GetListAsync(privateListId))).IsPublic, "guest can read public list");
Check((await guestClient.GetAsync($"/ReadingLists/Details/{privateListId}")).StatusCode == HttpStatusCode.OK, "guest direct URL can read public list");
await Do(adminId, async s =>
{
    var db = s.GetRequiredService<ApplicationDbContext>();
    var pagingOrders = new List<Order>();
    for (var i = 0; i < 105; i++)
    {
        var email = $"paging-{i:000}@example.test";
        db.Users.Add(new ApplicationUser { Id = Guid.NewGuid().ToString(), UserName = email, NormalizedUserName = email.ToUpperInvariant(), Email = email, NormalizedEmail = email.ToUpperInvariant() });
        var order = new Order { Code = $"PAGING-{i:000}", UserId = customerId, ReceiverName = "Kiểm tra phân trang", ReceiverPhone = "0900000000",
            AddressSnapshot = "Địa chỉ kiểm tra", Subtotal = 1000, TotalAmount = 1000 };
        db.Orders.Add(order);
        pagingOrders.Add(order);
    }
    await db.SaveChangesAsync();
    foreach (var order in pagingOrders)
        db.PaymentTransactions.Add(new PaymentTransaction { OrderId = order.Id, MerchantReference = order.Code, Method = "COD", Amount = 1000 });
    await db.SaveChangesAsync();
});
Check((await adminClient.GetStringAsync("/Admin/Accounts?pageNumber=6")).Contains("Trang 6 /"), "accounts paginate past 100 rows");
Check((await adminClient.GetStringAsync("/Admin/Orders?orderPage=6")).Contains("Đơn hàng: trang 6 /"), "orders paginate past 100 rows");
Check((await adminClient.GetStringAsync("/Admin/Orders?paymentPage=6")).Contains("Giao dịch: trang 6 /"), "payments paginate past 100 rows");
var badCheckoutPhone = new CheckoutInput { ReceiverName = "Bạn đọc", ReceiverPhone = "abc090", Address = "Địa chỉ", Ticket = "ticket" };
var phoneErrors = new List<ValidationResult>();
Validator.TryValidateObject(badCheckoutPhone, new ValidationContext(badCheckoutPhone), phoneErrors, true);
Check(phoneErrors.Any(x => x.MemberNames.Contains(nameof(CheckoutInput.ReceiverPhone))), "checkout rejects letters in phone number");
await Do(adminId, async s =>
{
    var db = s.GetRequiredService<ApplicationDbContext>();
    db.Books.AddRange(Enumerable.Range(1, 16).Select(i => new Book
    {
        Title = $"Sách phân trang {i:00}", SKU = $"PAGE-{i:00}", OriginalPrice = 50000,
        SalePrice = 50000, StockQuantity = 5
    }));
    await db.SaveChangesAsync();
    var review = await db.BookReviews.SingleAsync(x => x.Id == communityReviewId);
    review.IsHidden = false;
    await db.SaveChangesAsync();
    await s.GetRequiredService<IBookService>().RecalculateRatingAsync(communityBookId);
});
await Do(otherId, s => s.GetRequiredService<CommunityService>().AddCommentAsync(communityBookId, communityReviewId, null, "Bình luận hiện trong tab"));
var reviewPage = WebUtility.HtmlDecode(await customerClient.GetStringAsync($"/Books/Details/{communityBookId}"));
Check(Regex.IsMatch(reviewPage, "id=\"tab-reviews\"[\\s\\S]*id=\"reader-reviews\"[\\s\\S]*Bình luận hiện trong tab") &&
    reviewPage.Contains("Gửi bình luận"), "reviews tab includes comments and reply form");
var commentToken = await Token(customerClient, $"/Books/Details/{communityBookId}");
var commentResponse = await customerClient.PostAsync($"/Books/Details/{communityBookId}?handler=Comment", new FormUrlEncodedContent(new Dictionary<string, string>
{
    ["reviewId"] = communityReviewId.ToString(), ["content"] = "Bình luận qua trang sách", ["__RequestVerificationToken"] = commentToken
}));
Check(commentResponse.StatusCode == HttpStatusCode.Redirect && commentResponse.Headers.Location?.ToString().Contains("#tab-reviews") == true &&
    await As(customerId, s => s.GetRequiredService<ApplicationDbContext>().Comments.AnyAsync(x => x.Content == "Bình luận qua trang sách")),
    "user can post a comment and return to the reviews tab");
var booksPage = await adminClient.GetStringAsync("/Admin/Books?q=ph%C3%A2n%20trang");
var firstBookIds = Regex.Matches(booksPage, "data-book-id=\"(\\d+)\"").Select(x => int.Parse(x.Groups[1].Value)).ToArray();
Check(firstBookIds.Length == 10 && booksPage.Contains("Đang hiển thị") && booksPage.Contains("/ 16 sách") && booksPage.Contains("Xem thêm"),
    "book administration initially renders ten filtered results");
var nextBookRows = await adminClient.GetStringAsync($"/Admin/Books?handler=More&q=ph%C3%A2n%20trang&beforeId={firstBookIds[^1]}");
var nextBookIds = Regex.Matches(nextBookRows, "data-book-id=\"(\\d+)\"").Select(x => int.Parse(x.Groups[1].Value)).ToArray();
Check(nextBookIds.Length == 6 && firstBookIds.Concat(nextBookIds).Distinct().Count() == 16 &&
    firstBookIds[^1] > nextBookIds[0] && nextBookRows.Contains("Sửa") && nextBookRows.Contains("Tồn kho"),
    "load more returns the next distinct books with row actions");
var editFixture = await As(adminId, s => s.GetRequiredService<ApplicationDbContext>().Books
    .Include(x => x.BookAuthors).ThenInclude(x => x.Author).Include(x => x.BookCategories)
    .FirstAsync(x => x.SKU == "VH-0001"));
var editPage = await adminClient.GetStringAsync($"/Admin/Books/Edit/{editFixture.Id}");
var authorField = Regex.Match(editPage, "<input[^>]*id=\"Input_AuthorNames\"[^>]*>").Value;
Check(WebUtility.HtmlDecode(authorField).Contains($"value=\"{editFixture.BookAuthors.First().Author.FullName}\"") &&
    editPage.Contains($"src=\"{editFixture.CoverImageUrl}\"") &&
    editFixture.BookCategories.Any(x => Regex.IsMatch(editPage, $"<input[^>]*name=\"Input.SelectedCategoryIds\"[^>]*value=\"{x.CategoryId}\"[^>]*checked")),
    "edit form preloads author, cover and selected categories");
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
    public static string ContentRoot
    {
        get
        {
            var directory = Directory.GetCurrentDirectory();
            return File.Exists(Path.Combine(directory, "BookUs.csproj")) ? directory : Path.GetFullPath("..", directory);
        }
    }
    private readonly SqliteConnection connection = new("Data Source=:memory:");
    public ChecksFactory() { connection.Open(); }
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseContentRoot(ContentRoot);
        builder.UseEnvironment("Development");
        builder.ConfigureAppConfiguration((context, cfg) => cfg.AddInMemoryCollection(new Dictionary<string,string?>
        {
            ["Database:Initialize"]="false", ["Vnpay:TmnCode"]="CHECKS", ["Vnpay:HashSecret"]=Secret,
            ["Vnpay:ReturnUrl"]="https://localhost/payments/vnpay/return", ["Logging:LogLevel:Default"]="Warning",
            ["NodeTrail:WebUrl"]="https://nodetrail.example.test/"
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
