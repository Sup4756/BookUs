using BookUs.Data;
using BookUs.Options;
using BookUs.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// ===== Services =====
builder.Services.AddRazorPages();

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
builder.Services.AddScoped<IBookService, BookService>();

// Business Services (Module 3: Giỏ hàng, Đặt hàng COD, Voucher)
// Cấu hình cửa hàng (phí ship, ngưỡng miễn phí ship, bật/tắt voucher) đọc từ appsettings.json mục "Shop".
builder.Services.Configure<ShopOptions>(builder.Configuration.GetSection(ShopOptions.SectionName));
builder.Services.AddHttpContextAccessor();                       // để CustomerTokenProvider đọc/ghi cookie
builder.Services.AddScoped<ICustomerTokenProvider, CustomerTokenProvider>();
builder.Services.AddScoped<ICartService, CartService>();
builder.Services.AddScoped<IOrderService, OrderService>();

var app = builder.Build();

// ===== Seed Database =====
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    try
    {
        var context = services.GetRequiredService<ApplicationDbContext>();
        await SeedData.InitializeAsync(context);
    }
    catch (Exception ex)
    {
        var logger = services.GetRequiredService<ILogger<Program>>();
        logger.LogError(ex,
            "Lỗi khi khởi tạo/seed dữ liệu. Nếu bạn đang dùng file bookus.db tạo từ phiên bản cũ " +
            "(chưa có bảng giỏ hàng/đơn hàng), hãy xóa file bookus.db rồi chạy lại để tạo CSDL mới.");
    }
}

// ===== Middleware Pipeline =====
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();
app.UseAuthorization();
app.MapStaticAssets();
app.MapRazorPages().WithStaticAssets();

app.Run();

// Cho phép dự án test (WebApplicationFactory<Program>) khởi chạy ứng dụng thật.
public partial class Program { }
