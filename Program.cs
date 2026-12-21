using BookUs.Data;
using BookUs.Models;
using BookUs.Security;
using BookUs.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Authentication;
using Microsoft.EntityFrameworkCore;
using System.Data;

var builder = WebApplication.CreateBuilder(args);
builder.Configuration.AddJsonFile("appsettings.Local.json", optional: true, reloadOnChange: false)
    .AddEnvironmentVariables().AddCommandLine(args);
builder.Services.AddRazorPages(options =>
{
    options.Conventions.AuthorizeFolder("/Admin");
    options.Conventions.AuthorizeFolder("/Admin/Books", BackofficePolicies.Catalog);
    options.Conventions.AuthorizePage("/Admin/Books/Create", Permissions.Catalog);
    options.Conventions.AuthorizeFolder("/Admin/Categories", AppPolicies.Catalog);
    options.Conventions.AuthorizeFolder("/Admin/Partners", AppPolicies.Catalog);
    options.Conventions.AuthorizeFolder("/Admin/DiscountCodes", AppPolicies.Catalog);
    options.Conventions.AuthorizeFolder("/Admin/Accounts", AppPolicies.Accounts);
    options.Conventions.AuthorizeFolder("/Admin/Orders", BackofficePolicies.Orders);
    options.Conventions.AuthorizeFolder("/Orders");
    options.Conventions.AuthorizePage("/Checkout");
    options.Conventions.AuthorizePage("/Account/Profile");
    options.Conventions.AuthorizeFolder("/Reports");
    options.Conventions.AuthorizePage("/ReadingLists/Index");
    options.Conventions.AuthorizePage("/ReadingLists/Following");
    options.Conventions.AuthorizeFolder("/Moderation", AppPolicies.Moderation);
});
builder.Services.AddControllers(options =>
{
    options.Filters.Add(new Microsoft.AspNetCore.Mvc.AutoValidateAntiforgeryTokenAttribute());
    options.Filters.Add<ApiExceptionFilter>();
});
builder.Services.AddHttpContextAccessor();
builder.Services.AddDbContext<ApplicationDbContext>(options =>
{
    if (builder.Configuration.GetValue<bool>("UseSqlite"))
        options.UseSqlite(builder.Configuration.GetConnectionString("SqliteConnection")
            ?? throw new InvalidOperationException("Thiếu cấu hình SQLite."));
    else
        options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("Thiếu cấu hình SQL Server LocalDB."));
});
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
{
    options.User.RequireUniqueEmail = true;
    options.Password.RequiredLength = 12;
    options.Password.RequireDigit = true;
    options.Password.RequireLowercase = true;
    options.Password.RequireUppercase = true;
    options.Password.RequireNonAlphanumeric = true;
    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
    options.Lockout.MaxFailedAccessAttempts = 5;
}).AddEntityFrameworkStores<ApplicationDbContext>().AddDefaultTokenProviders();
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/Denied";
    options.Cookie.HttpOnly = true;
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.Events.OnValidatePrincipal = async context =>
    {
        var users = context.HttpContext.RequestServices.GetRequiredService<UserManager<ApplicationUser>>();
        var user = await users.GetUserAsync(context.Principal!);
        if (user is null || user.IsLocked ||
            context.Principal!.FindFirst("AspNet.Identity.SecurityStamp")?.Value != await users.GetSecurityStampAsync(user))
        {
            context.RejectPrincipal();
            await context.HttpContext.SignOutAsync(IdentityConstants.ApplicationScheme);
        }
    };
});
builder.Services.AddAuthorization(options =>
{
    foreach(var permission in Permissions.All)
        options.AddPolicy(permission,p=>p.RequireAuthenticatedUser().AddRequirements(new PermissionRequirement(permission)));
    options.AddPolicy(AppPolicies.Accounts,p=>p.RequireAuthenticatedUser().AddRequirements(new PermissionRequirement(Permissions.Accounts)));
    options.AddPolicy(BackofficePolicies.Catalog,p=>p.RequireAuthenticatedUser().AddRequirements(new AnyPermissionRequirement(Permissions.Catalog,Permissions.Inventory)));
    options.AddPolicy(BackofficePolicies.Orders,p=>p.RequireAuthenticatedUser().AddRequirements(new AnyPermissionRequirement(Permissions.OrdersRead,Permissions.Orders,Permissions.Cancel,Permissions.Payments,Permissions.Refunds)));
});
builder.Services.AddScoped<Microsoft.AspNetCore.Authorization.IAuthorizationHandler,PermissionHandler>();
builder.Services.AddScoped<Microsoft.AspNetCore.Authorization.IAuthorizationHandler,AnyPermissionHandler>();
builder.Services.AddScoped<CurrentActor>();
builder.Services.AddScoped<PermissionAccess>();
builder.Services.AddScoped<RoleManagementService>();
builder.Services.AddScoped<CatalogManagementService>();
builder.Services.AddScoped<IBookService, BookService>();
builder.Services.AddScoped<CartService>();
builder.Services.AddScoped<OrderService>();
builder.Services.AddScoped<PaymentService>();
builder.Services.AddScoped<ReviewService>();
builder.Services.AddScoped<AccountAdminService>();
builder.Services.AddScoped<ProfileService>();
builder.Services.AddScoped<CommunityService>();
builder.Services.AddScoped<ModerationService>();
builder.Services.AddScoped<ReadingService>();
builder.Services.AddScoped<InventoryService>();
builder.Services.AddScoped<BookCoverUpload>();

var app = builder.Build();
// Database changes are explicit. Normal startup never migrates, resets or reseeds a user's database.
if (builder.Configuration.GetValue<bool>("Database:Initialize"))
{
    await using var scope = app.Services.CreateAsyncScope();
    var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    if (!db.Database.IsSqlServer()) throw new InvalidOperationException("Khởi tạo triển khai chỉ dành cho SQL Server.");
    if (builder.Configuration.GetValue<bool>("Demo:Accounts:Seed") &&
        (!app.Environment.IsDevelopment() || !string.Equals(db.Database.GetDbConnection().Database, "BookUs_Demo", StringComparison.OrdinalIgnoreCase)))
        throw new InvalidOperationException("Tài khoản demo chỉ được seed trong Development trên BookUs_Demo.");
    if (await db.Database.CanConnectAsync())
    {
        await db.Database.OpenConnectionAsync();
        try
        {
            await using var guard = db.Database.GetDbConnection().CreateCommand();
            guard.CommandText = "SELECT CASE WHEN OBJECT_ID(N'[dbo].[Books]', N'U') IS NOT NULL AND OBJECT_ID(N'[dbo].[__EFMigrationsHistory]', N'U') IS NULL THEN 1 ELSE 0 END";
            if (Convert.ToInt32(await guard.ExecuteScalarAsync()) == 1)
                throw new InvalidOperationException("Database catalog cũ chưa có migration history. Giữ nguyên dữ liệu và thực hiện baseline/upgrade riêng; không chạy Initial hoặc xóa DB.");
        }
        finally { await db.Database.CloseConnectionAsync(); }
    }
    await db.Database.MigrateAsync();
    await IdentitySeed.InitializeAsync(scope.ServiceProvider, builder.Configuration);
    if (builder.Configuration.GetValue<bool>("Demo:Accounts:Seed"))
        await DemoAccountSeed.InitializeAsync(scope.ServiceProvider);
    await SeedData.InitializeAsync(db);
    foreach (var id in await db.Users.Select(x => x.Id).ToListAsync())
        if (!await db.PointAccounts.AnyAsync(x => x.UserId == id))
            db.PointAccounts.Add(new PointAccount { UserId = id });
    await db.SaveChangesAsync();
    foreach (var id in await db.Books.IgnoreQueryFilters().Select(x => x.Id).ToListAsync())
        await scope.ServiceProvider.GetRequiredService<IBookService>().RecalculateRatingAsync(id);
    if (builder.Configuration.GetValue<bool>("Demo:Seed"))
    {
        if (!app.Environment.IsDevelopment() || !string.Equals(db.Database.GetDbConnection().Database, "BookUs_Demo", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Demo seed chỉ được chạy trong Development trên database BookUs_Demo.");
        await DemoSeed.InitializeAsync(app.Services, builder.Configuration);
    }
    return;
}
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}
app.UseHttpsRedirection();
app.UseWhen(context => !context.Request.Path.StartsWithSegments("/api") && !context.Request.Path.StartsWithSegments("/payments"),
    pages => pages.UseStatusCodePagesWithReExecute("/Error", "?statusCode={0}"));
// Serve covers added after build as well as files in the build-time static asset manifest.
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.MapStaticAssets();
app.MapRazorPages().WithStaticAssets();
app.MapControllers();
app.Run();

public partial class Program { }
