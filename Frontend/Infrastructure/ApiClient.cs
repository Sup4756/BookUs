using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
namespace BookUs.Frontend.Infrastructure;

public sealed class ApiFault(int status,string code,string title,JsonNode? details=null):Exception(title)
{
    public int Status {get;}=status;public string Code {get;}=code;public JsonNode? Details {get;}=details;
    public string UserMessage=>Message+" "+string.Join(" ",Details?["errors"]?.AsObject().SelectMany(x=>x.Value!.AsArray().Select(v=>v!.GetValue<string>()))??[]);
}
public sealed record TokenPair(string AccessToken,string RefreshToken,DateTime ExpiresAt);
public sealed class ApiClient(HttpClient http,IHttpContextAccessor accessor,IConfiguration configuration)
{
    public static readonly JsonSerializerOptions Json=new(JsonSerializerDefaults.Web);
    public VisitorSession State=>(VisitorSession)accessor.HttpContext!.Items["Visitor"]!;
    public bool Has(string permission)=>State.User?.Permissions.Contains(permission)==true;
    public string? UserId=>State.User?.Id;
    public bool CanShop=>UserId is null||Has("Purchase.Create");
    public static string Query(params (string Key,object? Value)[] pairs)=>string.Join("&",pairs.Where(x=>x.Value is not null).Select(x=>Uri.EscapeDataString(x.Key)+"="+Uri.EscapeDataString(x.Value is IFormattable f?f.ToString(null,System.Globalization.CultureInfo.InvariantCulture):x.Value!.ToString()!)));
    public async Task<T> Get<T>(string path)=>(await Send(HttpMethod.Get,path))!.Deserialize<T>(Json)!;
    public Task<JsonNode?> Post(string path,object? body=null)=>Send(HttpMethod.Post,path,body);
    public Task<JsonNode?> Put(string path,object? body=null)=>Send(HttpMethod.Put,path,body);
    public Task<JsonNode?> Delete(string path,object? body=null)=>Send(HttpMethod.Delete,path,body);
    public async Task Login(string email,string password)
    {
        var pair=(await Send(HttpMethod.Post,"api/auth/login",new{email,password},false))!.Deserialize<TokenPair>(Json)!;Set(pair);
        State.User=await Get<CurrentUser>("api/auth/me");if(CanShop)await Get<JsonObject>("api/cart");
    }
    private void Set(TokenPair pair){State.AccessToken=pair.AccessToken;State.RefreshToken=pair.RefreshToken;State.ExpiresAt=pair.ExpiresAt;}
    private async Task<bool> Refresh()
    {
        if(State.RefreshToken is null)return false;
        try {Set((await Send(HttpMethod.Post,"api/auth/refresh",new{refreshToken=State.RefreshToken},false))!.Deserialize<TokenPair>(Json)!);return true;}
        catch(ApiFault e) when(e.Status==401){State.Clear();return false;}
    }
    public async Task<JsonNode?> Send(HttpMethod method,string path,object? body=null,bool renew=true,IFormFile? upload=null)
    {
        if(renew&&State.AccessToken is not null&&State.ExpiresAt<=DateTime.UtcNow.AddSeconds(20))await Refresh();
        async Task<HttpResponseMessage> Request()
        {
            using var request=new HttpRequestMessage(method,path);
            if(State.AccessToken is not null)request.Headers.Authorization=new AuthenticationHeaderValue("Bearer",State.AccessToken);
            if(State.GuestCart is not null)request.Headers.Add("Cookie","BookUs.GuestCart="+State.GuestCart);
            if(upload is not null){var content=new MultipartFormDataContent();content.Add(new StreamContent(upload.OpenReadStream()),"file",Path.GetFileName(upload.FileName));request.Content=content;}
            else if(body is not null)request.Content=JsonContent.Create(body,options:Json);
            var response=await http.SendAsync(request,accessor.HttpContext!.RequestAborted);
            if(response.Headers.TryGetValues("Set-Cookie",out var cookies))foreach(var cookie in cookies){var match=Regex.Match(cookie,@"^BookUs\.GuestCart=([A-Fa-f0-9]{64})(?:;|$)");if(match.Success)State.GuestCart=match.Groups[1].Value;}
            return response;
        }
        var response=await Request();
        if(response.StatusCode==HttpStatusCode.Unauthorized&&renew&&State.RefreshToken is not null){response.Dispose();if(await Refresh())response=await Request();else throw new ApiFault(401,"unauthenticated","Phiên đã hết hiệu lực; vui lòng đăng nhập lại.");}
        using(response)
        {
            if(response.StatusCode==HttpStatusCode.NoContent)return null;
            JsonNode? payload=null;try{payload=JsonNode.Parse(await response.Content.ReadAsStringAsync());}catch(JsonException){}
            if(!response.IsSuccessStatusCode)throw new ApiFault((int)response.StatusCode,payload?["code"]?.GetValue<string>()??"api_error",payload?["title"]?.GetValue<string>()??"Chưa xử lý được yêu cầu.",payload);
            return payload;
        }
    }
    public string? Image(string? path)
    {
        if(string.IsNullOrWhiteSpace(path))return null;
        var origin=new Uri(configuration["Backend:PublicOrigin"]??configuration["Backend:BaseUrl"]!);
        if(Uri.TryCreate(path,UriKind.Absolute,out var absolute))return absolute.Scheme is "https" or "http"?absolute.ToString():null;
        return new Uri(origin,path).ToString();
    }
}
