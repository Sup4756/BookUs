using System.Security.Claims;
using System.Security.Cryptography;
using Microsoft.Extensions.Caching.Memory;
namespace BookUs.Frontend.Infrastructure;

public sealed class VisitorSession
{
    public SemaphoreSlim Gate {get;}=new(1,1);
    public string? AccessToken {get;set;}
    public string? RefreshToken {get;set;}
    public DateTime ExpiresAt {get;set;}
    public string? GuestCart {get;set;}
    public CurrentUser? User {get;set;}
    public Dictionary<string,long> PaymentOrders{get;}=[];
    public void Clear(){AccessToken=null;RefreshToken=null;User=null;PaymentOrders.Clear();}
}
public sealed record CurrentUser(string Id,string Email,string[] Roles,string[] Permissions);
public sealed class VisitorStore(IMemoryCache cache)
{
    public const string Cookie="BookUs.Frontend.Session";
    public (string,VisitorSession) Resolve(HttpContext context)
    {
        var id=context.Request.Cookies[Cookie];
        if(id is not null&&id.Length==64&&id.All(char.IsAsciiHexDigit)&&cache.TryGetValue<VisitorSession>(id,out var saved))return(id,saved!);
        id=Convert.ToHexString(RandomNumberGenerator.GetBytes(32));var state=new VisitorSession();Save(context,id,state);return(id,state);
    }
    private void Save(HttpContext context,string id,VisitorSession state)
    {
        cache.Set(id,state,new MemoryCacheEntryOptions{SlidingExpiration=TimeSpan.FromDays(14)});
        context.Response.Cookies.Append(Cookie,id,new CookieOptions{HttpOnly=true,Secure=true,SameSite=SameSiteMode.Lax,IsEssential=true,MaxAge=TimeSpan.FromDays(14)});
    }
    public void Rotate(HttpContext context)
    {
        var old=(string)context.Items["VisitorId"]!;var state=(VisitorSession)context.Items["Visitor"]!;cache.Remove(old);
        var id=Convert.ToHexString(RandomNumberGenerator.GetBytes(32));context.Items["VisitorId"]=id;Save(context,id,state);
    }
}
public sealed class SessionMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context,VisitorStore store,ApiClient api)
    {
        if(context.Request.Path=="/health"){await next(context);return;}
        // Every rendered page includes session-dependent navigation or account data.
        context.Response.Headers.CacheControl="no-store";
        var(id,state)=store.Resolve(context);await state.Gate.WaitAsync(context.RequestAborted);
        try
        {
            context.Items["Visitor"]=state;context.Items["VisitorId"]=id;
            if(state.AccessToken is not null)
            {
                try {state.User=await api.Get<CurrentUser>("api/auth/me");}
                catch(ApiFault e) when(e.Status==401){state.Clear();}
            }
            if(state.User is not null)context.User=new ClaimsPrincipal(new ClaimsIdentity([new(ClaimTypes.NameIdentifier,state.User.Id),new(ClaimTypes.Name,state.User.Email),..state.User.Permissions.Select(p=>new Claim("permission",p))],"Frontend"));
            await next(context);
        }
        finally {state.Gate.Release();}
    }
}
