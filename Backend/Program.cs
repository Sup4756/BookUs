using System.IdentityModel.Tokens.Jwt;
using System.Text;
using BookUs.Data;
using BookUs.Models;
using BookUs.Security;
using BookUs.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.AspNetCore.HttpOverrides;
using System.Net;
namespace BookUs.Backend;

public class ApiProgram
{
    public static async Task Main(string[] args)
    {
        var builder=WebApplication.CreateBuilder(args);
        builder.Configuration.AddJsonFile(Path.GetFullPath(Path.Combine(builder.Environment.ContentRootPath,"../appsettings.Local.json")),true)
            .AddJsonFile("appsettings.Local.json",true).AddEnvironmentVariables().AddCommandLine(args);
        if(builder.Configuration["ReverseProxy:KnownProxy"] is string proxy)
            builder.Services.Configure<ForwardedHeadersOptions>(o=>{o.ForwardedHeaders=ForwardedHeaders.XForwardedFor|ForwardedHeaders.XForwardedProto;o.KnownProxies.Add(IPAddress.Parse(proxy));});
        var sharedMedia=Path.GetFullPath(Path.Combine(builder.Environment.ContentRootPath,"../wwwroot"));
        builder.Environment.WebRootPath=builder.Configuration["Media:RootPath"]??
            (Directory.Exists(sharedMedia)?sharedMedia:Path.Combine(builder.Environment.ContentRootPath,"wwwroot"));
        Directory.CreateDirectory(Path.Combine(builder.Environment.WebRootPath,"images"));
        builder.Services.AddDbContext<ApplicationDbContext>(o=>
        {
            if(builder.Configuration.GetValue<bool>("UseSqlite"))o.UseSqlite(builder.Configuration.GetConnectionString("SqliteConnection"));
            else o.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection"));
        });
        builder.Services.AddIdentityCore<ApplicationUser>(o=>
        {
            o.User.RequireUniqueEmail=true;o.Password.RequiredLength=12;o.Password.RequireDigit=true;o.Password.RequireLowercase=true;
            o.Password.RequireUppercase=true;o.Password.RequireNonAlphanumeric=true;o.Lockout.MaxFailedAccessAttempts=5;
            o.Lockout.DefaultLockoutTimeSpan=TimeSpan.FromMinutes(15);o.ClaimsIdentity.UserIdClaimType=JwtRegisteredClaimNames.Sub;
        }).AddRoles<IdentityRole>().AddEntityFrameworkStores<ApplicationDbContext>().AddSignInManager().AddDefaultTokenProviders();
        var key=builder.Configuration["Jwt:SigningKey"];
        if(string.IsNullOrWhiteSpace(key)||Encoding.UTF8.GetByteCount(key)<32||key.StartsWith('<'))
            throw new InvalidOperationException("Cấu hình Jwt:SigningKey riêng, tối thiểu 32 byte. Không lưu key trong Git.");
        builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(o=>
        {
            o.MapInboundClaims=false;o.IncludeErrorDetails=false;
            o.TokenValidationParameters=new TokenValidationParameters
            {
                ValidateIssuer=true,ValidIssuer=builder.Configuration["Jwt:Issuer"],ValidateAudience=true,ValidAudience=builder.Configuration["Jwt:Audience"],
                ValidateLifetime=true,ValidateIssuerSigningKey=true,IssuerSigningKey=new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)),
                ValidAlgorithms=[SecurityAlgorithms.HmacSha256],ClockSkew=TimeSpan.FromSeconds(15),NameClaimType=JwtRegisteredClaimNames.Sub
            };
            o.Events=new JwtBearerEvents
            {
                OnTokenValidated=async ctx=>
                {
                    var valid=await ctx.HttpContext.RequestServices.GetRequiredService<TokenService>().ValidSessionAsync(ctx.Principal!);
                    if(!valid)ctx.Fail("Phiên không còn hợp lệ.");
                },
                OnChallenge=async ctx=>
                {
                    ctx.HandleResponse();await ApiProblem.Create(ctx.HttpContext,401).WriteAsync(ctx.HttpContext);
                },
                OnForbidden=async ctx=>
                {
                    await ApiProblem.Create(ctx.HttpContext,403).WriteAsync(ctx.HttpContext);
                }
            };
        });
        builder.Services.AddAuthorization(o=>
        {
            foreach(var p in Permissions.All)o.AddPolicy(p,x=>x.RequireAuthenticatedUser().AddRequirements(new PermissionRequirement(p)));
            o.AddPolicy(BackofficePolicies.Catalog,p=>p.RequireAuthenticatedUser().AddRequirements(new AnyPermissionRequirement(Permissions.Catalog,Permissions.Inventory)));
        });
        builder.Services.AddScoped<IAuthorizationHandler,PermissionHandler>();
        builder.Services.AddScoped<IAuthorizationHandler,AnyPermissionHandler>();
        builder.Services.AddHttpContextAccessor();
        var protection=builder.Services.AddDataProtection().SetApplicationName("BookUs.Api");
        if(builder.Configuration["DataProtection:KeyPath"] is string keys)protection.PersistKeysToFileSystem(new DirectoryInfo(keys));
        builder.Services.AddScoped<CurrentActor>();builder.Services.AddScoped<PermissionAccess>();builder.Services.AddScoped<RoleManagementService>();
        builder.Services.AddScoped<TokenService>();builder.Services.AddScoped<CatalogManagementService>();
        builder.Services.AddScoped<IBookService,BookService>();builder.Services.AddScoped<CartService>();builder.Services.AddScoped<OrderService>();
        builder.Services.AddScoped<PaymentService>();builder.Services.AddScoped<ReviewService>();builder.Services.AddScoped<CommunityService>();
        builder.Services.AddScoped<ModerationService>();builder.Services.AddScoped<ProfileService>();builder.Services.AddScoped<InventoryService>();
        builder.Services.AddScoped<ReadingService>();builder.Services.AddScoped<BookCoverUpload>();builder.Services.AddScoped<AccountAdminService>();
        builder.Services.AddControllers().AddJsonOptions(o=>o.JsonSerializerOptions.Converters.Add(new UtcDateTimeConverter()))
            .ConfigureApiBehaviorOptions(o=>o.InvalidModelStateResponseFactory=context=>
            {
                var errors=context.ModelState.Where(x=>x.Value?.Errors.Count>0).ToDictionary(x=>x.Key,x=>x.Value!.Errors.Select(e=>string.IsNullOrEmpty(e.ErrorMessage)?"Giá trị không hợp lệ.":e.ErrorMessage).ToArray());
                return new Microsoft.AspNetCore.Mvc.ObjectResult(ApiProblem.Create(context.HttpContext,400,code:"validation_failed",errors:errors)){StatusCode=400,ContentTypes={"application/problem+json"}};
            });
        builder.Services.Configure<Microsoft.AspNetCore.Mvc.ApiBehaviorOptions>(o=>o.SuppressMapClientErrors=true);
        builder.Services.AddOpenApi(ApiOpenApi.Configure);builder.Services.AddProblemDetails();
        builder.WebHost.ConfigureKestrel(o=>o.Limits.MaxRequestBodySize=6*1024*1024);
        var app=builder.Build();
        if(builder.Configuration.GetValue<bool>("Database:Migrate")||builder.Configuration.GetValue<bool>("Database:CheckMigrations"))
        {
            try
            {
                await using var scope=app.Services.CreateAsyncScope();var db=scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                if(!db.Database.IsSqlServer()||!await db.Database.CanConnectAsync()||!(await db.Database.GetAppliedMigrationsAsync()).Any())
                    throw new InvalidOperationException("Restore the existing BookUs_Demo with migration history first.");
                var pending=(await db.Database.GetPendingMigrationsAsync()).ToArray();
                if(builder.Configuration.GetValue<bool>("Database:CheckMigrations")&&pending.Length>0)
                {Console.Error.WriteLine("Pending migrations require a verified backup and manual upgrade: "+string.Join(", ",pending));Environment.ExitCode=1;return;}
                if(builder.Configuration.GetValue<bool>("Database:Migrate"))await db.Database.MigrateAsync();
                Console.WriteLine("Database migration check complete. No seed or reset performed.");
            }
            catch(Exception){Console.Error.WriteLine("Database command failed. Check the restored database, connection and migration history; no seed/reset was requested.");Environment.ExitCode=1;}
            return;
        }
        if(builder.Configuration.GetValue<bool>("Database:Initialize"))
        {
            await using var scope=app.Services.CreateAsyncScope();var db=scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            if(!db.Database.IsSqlServer())throw new InvalidOperationException("Initialize chỉ áp dụng SQL Server.");
            if(await db.Database.CanConnectAsync())
            {
                await db.Database.OpenConnectionAsync();
                try
                {
                    await using var guard=db.Database.GetDbConnection().CreateCommand();
                    guard.CommandText="SELECT CASE WHEN OBJECT_ID(N'dbo.Books',N'U') IS NOT NULL AND OBJECT_ID(N'dbo.__EFMigrationsHistory',N'U') IS NULL THEN 1 ELSE 0 END";
                    if(Convert.ToInt32(await guard.ExecuteScalarAsync())==1)throw new InvalidOperationException("DB catalog không có migration history; dừng để bảo toàn dữ liệu.");
                }
                finally {await db.Database.CloseConnectionAsync();}
            }
            await db.Database.MigrateAsync();await IdentitySeed.InitializeAsync(scope.ServiceProvider,builder.Configuration);
            foreach(var id in await db.Users.Select(x=>x.Id).ToListAsync())
                if(!await db.PointAccounts.AnyAsync(x=>x.UserId==id))db.PointAccounts.Add(new PointAccount {UserId=id});
            await db.SaveChangesAsync();
            await PermissionAccess.SeedDefaultsAsync(scope.ServiceProvider);return;
        }
        app.UseForwardedHeaders();
        app.UseMiddleware<ApiErrors>();
        app.UseStatusCodePages(context=>ApiProblem.Create(context.HttpContext,context.HttpContext.Response.StatusCode).WriteAsync(context.HttpContext));
        app.Use(async(ctx,next)=>
        {
            ctx.Response.Headers["X-Content-Type-Options"]="nosniff";
            if(ctx.Request.Path.StartsWithSegments("/api/auth"))ctx.Response.Headers.CacheControl="no-store";
            if(!ctx.Request.IsHttps&&ctx.Request.Path is not {Value:"/health" or "/health/ready" or "/version"}){await ApiProblem.Create(ctx,400,"HTTPS required","https_required").WriteAsync(ctx);return;}
            await next();
        });
        if(!app.Environment.IsDevelopment())app.UseHsts();
        app.UseAuthentication();app.UseAuthorization();
        app.UseStaticFiles(new StaticFileOptions {FileProvider=new Microsoft.Extensions.FileProviders.PhysicalFileProvider(Path.Combine(app.Environment.WebRootPath,"images")),RequestPath="/images"});
        if(app.Environment.IsDevelopment())app.MapOpenApi();
        app.MapGet("/health",()=>TypedResults.Ok(new BookUs.Backend.Contracts.HealthResponse("ok")));
        app.MapGet("/version",()=>Results.Ok(new {revision=builder.Configuration["Build:Revision"]??"local"}));
        app.MapGet("/health/ready",async(ApplicationDbContext db)=>
        {
            try {await db.Books.AsNoTracking().AnyAsync();return Results.Ok(new {status="ok"});}
            catch(Exception){return Results.StatusCode(503);}
        });
        app.MapControllers();
        app.Run();
    }
}
