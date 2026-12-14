using BookUs.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using BookUs.Models;
using BookUs.Services;

var builder = WebApplication.CreateBuilder(args);

if (builder.Environment.IsDevelopment())
    builder.Services.AddDataProtection().PersistKeysToFileSystem(
        new DirectoryInfo(Path.Combine(builder.Environment.ContentRootPath, ".data-protection-keys")));

// ===== Services =====
builder.Services.AddRazorPages(options =>
{
    options.Conventions.AuthorizeFolder("/Admin", "AdminOnly");
    options.Conventions.AllowAnonymousToPage("/Admin/Login");
    options.Conventions.AuthorizeFolder("/Reading");
});
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.Events.OnRedirectToLogin = context =>
        {
            var path = context.Request.Path;
            context.Response.Redirect(path.StartsWithSegments("/Admin")
                ? "/admin/login.html?ReturnUrl=" + Uri.EscapeDataString(context.Request.Path + context.Request.QueryString)
                : context.RedirectUri);
            return Task.CompletedTask;
        };
        options.AccessDeniedPath = "/Account/Denied";
        options.ExpireTimeSpan = TimeSpan.FromDays(7);
        options.SlidingExpiration = true;
        options.Cookie.Name = "BookUs.Auth";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Lax;
    });
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("AdminOnly", policy => policy.RequireRole("Admin", "Employee"));
    options.AddPolicy("OwnerOnly", policy => policy.RequireRole("Admin"));
});
builder.Services.AddScoped<IPasswordHasher<AppUser>, PasswordHasher<AppUser>>();

// EF Core: Tự động dùng SQLite (mặc định cho dev, không cần cài đặt SQL Server) hoặc SQL Server
var useSqlite = builder.Configuration.GetValue<bool>("UseSqlite", true);
builder.Services.AddDbContext<ApplicationDbContext>(options =>
{
    if (useSqlite)
        options.UseSqlite(builder.Configuration.GetConnectionString("SqliteConnection") ?? "Data Source=bookus.db");
    else
        options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection"));
});

// Business Services (Module 2)
builder.Services.AddScoped<BookUs.Services.IBookService, BookUs.Services.BookService>();

var app = builder.Build();

// ===== Seed Database =====
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    try
    {
        var context = services.GetRequiredService<ApplicationDbContext>();
        await SeedData.InitializeAsync(context);
        await AccountSchema.EnsureAsync(context);
        await CommerceSchema.EnsureAsync(context);
        await AccountSchema.EnsureAdminAsync(context, services.GetRequiredService<IPasswordHasher<AppUser>>(), builder.Configuration);
        if (app.Environment.IsDevelopment())
            await AccountSchema.EnsureDemoAccountsAsync(context, services.GetRequiredService<IPasswordHasher<AppUser>>());
        await ReadingSchema.EnsureAsync(context);
    }
    catch (Exception ex)
    {
        var logger = services.GetRequiredService<ILogger<Program>>();
        logger.LogError(ex, "Lỗi khi seed dữ liệu.");
        throw;
    }
}

// ===== Middleware Pipeline =====
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
// Uploaded covers are created after build and are not in the static asset manifest.
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.MapStaticAssets();
app.MapRazorPages().WithStaticAssets();

app.Run();
