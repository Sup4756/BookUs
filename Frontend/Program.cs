using BookUs.Frontend.Infrastructure;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;
using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.HttpOverrides;
using System.Net;

var builder=WebApplication.CreateBuilder(args);
builder.Configuration.AddJsonFile("appsettings.Local.json",true).AddEnvironmentVariables().AddCommandLine(args);
if(builder.Configuration["ReverseProxy:KnownProxy"] is string proxy)
    builder.Services.Configure<ForwardedHeadersOptions>(o=>{o.ForwardedHeaders=ForwardedHeaders.XForwardedFor|ForwardedHeaders.XForwardedProto;o.KnownProxies.Add(IPAddress.Parse(proxy));});
builder.Services.AddHttpContextAccessor();builder.Services.AddMemoryCache();builder.Services.AddSingleton<VisitorStore>();
builder.Services.AddAntiforgery(o=>{o.Cookie.Name="BookUs.Frontend.Antiforgery";o.Cookie.SecurePolicy=CookieSecurePolicy.Always;});
builder.Services.Configure<Microsoft.AspNetCore.Mvc.MvcOptions>(o=>o.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes=true);
builder.Services.AddHttpClient<ApiClient>(client=>{client.BaseAddress=new Uri(builder.Configuration["Backend:BaseUrl"]!);client.Timeout=TimeSpan.FromSeconds(40);})
    .ConfigurePrimaryHttpMessageHandler(()=>new HttpClientHandler{UseCookies=false,AllowAutoRedirect=false});
var protection=builder.Services.AddDataProtection().SetApplicationName("BookUs.Frontend");
if(builder.Configuration["DataProtection:KeyPath"] is string keyPath)protection.PersistKeysToFileSystem(new DirectoryInfo(keyPath));
builder.Services.AddAuthentication("Frontend").AddScheme<AuthenticationSchemeOptions,FrontendAuthentication>("Frontend",_=>{});
builder.Services.AddAuthorization(o=>
{
    foreach(var p in new[]{"Account.Manage","Role.Manage","Catalog.Manage","Inventory.Adjust","Order.Read","Order.Process","Order.Cancel","Payment.Read","Refund.Resolve","Report.ReadQueue","Report.Handle","Report.HandleEscalated","Purchase.Create"})o.AddPolicy(p,policy=>policy.RequireClaim("permission",p));
    o.AddPolicy("CatalogArea",p=>p.RequireAssertion(c=>c.User.HasClaim("permission","Catalog.Manage")||c.User.HasClaim("permission","Inventory.Adjust")));
    o.AddPolicy("OrdersArea",p=>p.RequireAssertion(c=>new[]{"Order.Read","Order.Process","Order.Cancel","Payment.Read","Refund.Resolve"}.Any(x=>c.User.HasClaim("permission",x))));
});
builder.Services.AddRazorPages(o=>
{
    o.Conventions.ConfigureFilter(new BindingValidationFilter());
    foreach(var p in new[]{"/Orders","/Reports"})o.Conventions.AuthorizeFolder(p);
    foreach(var p in new[]{"/Checkout","/Account/Profile","/Learn"})o.Conventions.AuthorizePage(p);
    o.Conventions.AuthorizePage("/Checkout","Purchase.Create");
    o.Conventions.AuthorizeFolder("/Admin");o.Conventions.AuthorizeFolder("/Admin/Books","CatalogArea");o.Conventions.AuthorizePage("/Admin/Books/Create","Catalog.Manage");
    o.Conventions.AuthorizeFolder("/Admin/Categories","Catalog.Manage");o.Conventions.AuthorizeFolder("/Admin/Partners","Catalog.Manage");
    o.Conventions.AuthorizeFolder("/Admin/Accounts","Account.Manage");o.Conventions.AuthorizeFolder("/Admin/Roles","Role.Manage");
    o.Conventions.AuthorizeFolder("/Admin/Orders","OrdersArea");o.Conventions.AuthorizeFolder("/Moderation","Report.ReadQueue");
}).AddCookieTempDataProvider(o=>{o.Cookie.Name="BookUs.Frontend.TempData";o.Cookie.SecurePolicy=CookieSecurePolicy.Always;});
var app=builder.Build();
app.UseForwardedHeaders();
app.Use(async(context,next)=>
{
    try{await next();}
    catch(Exception error) when(!context.Response.HasStarted)
    {
    var fault=error as ApiFault;context.Response.StatusCode=fault?.Status??503;
    context.Response.ContentType="text/html; charset=utf-8";
    await context.Response.WriteAsync("<!doctype html><html lang='vi'><meta charset='utf-8'><link rel='stylesheet' href='/css/ui.css'><main class='ui-panel'><h1>"+System.Net.WebUtility.HtmlEncode(fault?.UserMessage??"Dịch vụ hiện chưa sẵn sàng.")+"</h1><p>"+System.Net.WebUtility.HtmlEncode(fault?.Code??"service_unavailable")+"</p><a href='/Cart'>Xem lại giỏ</a> · <a href='/Account/Login'>Đăng nhập</a> · <a href='/Books'>Danh mục</a></main></html>");
    }
});
app.UseWhen(ctx=>ctx.Request.Path!="/health"&&ctx.Request.Path!="/version",branch=>branch.UseHttpsRedirection());
app.UseStaticFiles();app.UseRouting();app.UseMiddleware<SessionMiddleware>();app.UseAuthentication();app.UseAuthorization();app.MapRazorPages();app.MapGet("/health",()=>new{status="ok"});app.MapGet("/version",()=>new{revision=builder.Configuration["Build:Revision"]??"local"});app.Run();

public sealed class FrontendAuthentication(IOptionsMonitor<AuthenticationSchemeOptions> options,ILoggerFactory logger,UrlEncoder encoder):AuthenticationHandler<AuthenticationSchemeOptions>(options,logger,encoder)
{
    protected override Task<AuthenticateResult> HandleAuthenticateAsync()=>Task.FromResult(Context.User.Identity?.IsAuthenticated==true?AuthenticateResult.Success(new AuthenticationTicket(Context.User,Scheme.Name)):AuthenticateResult.NoResult());
    protected override Task HandleChallengeAsync(AuthenticationProperties properties){Response.Redirect("/Account/Login?returnUrl="+Uri.EscapeDataString(Request.Path+Request.QueryString));return Task.CompletedTask;}
    protected override Task HandleForbiddenAsync(AuthenticationProperties properties){Response.StatusCode=403;return Response.WriteAsync("Không có quyền thực hiện chức năng này.");}
}

public partial class Program { }
