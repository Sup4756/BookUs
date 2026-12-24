using System.Net;
using BookUs.Backend;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.AspNetCore.Builder;

internal static class DeploymentRunner
{
public static async Task Main()
{

// No SQL Server, main database, payment, AI or external HTTP calls.
Environment.SetEnvironmentVariable("Jwt__SigningKey",Convert.ToHexString(System.Security.Cryptography.RandomNumberGenerator.GetBytes(48)));
Environment.SetEnvironmentVariable("UseSqlite","true");
Environment.SetEnvironmentVariable("ConnectionStrings__SqliteConnection","Data Source=:memory:");
Environment.SetEnvironmentVariable("Database__Initialize","false");
Environment.SetEnvironmentVariable("Database__Migrate","false");
Environment.SetEnvironmentVariable("Database__CheckMigrations","false");
Environment.SetEnvironmentVariable("ReverseProxy__KnownProxy","172.30.0.10");
Environment.SetEnvironmentVariable("Build__Revision","deployment-check");
Environment.SetEnvironmentVariable("Media__RootPath",Path.Combine(Path.GetTempPath(),"bookus-deployment-check-"+Guid.NewGuid().ToString("N")));
Environment.SetEnvironmentVariable("DataProtection__KeyPath",Path.Combine(Path.GetTempPath(),"bookus-deployment-keys-"+Guid.NewGuid().ToString("N")));
var count=0;
void Check(bool condition,string name){if(!condition)throw new Exception(name);Console.WriteLine("PASS "+name);count++;}
using var api=new WebApplicationFactory<ApiProgram>().WithWebHostBuilder(b=>{b.UseContentRoot(Path.GetFullPath("Backend"));b.ConfigureServices(s=>s.AddSingleton<IStartupFilter>(new RemoteAddress("203.0.113.5")));});
using var client=api.CreateClient(new WebApplicationFactoryClientOptions{BaseAddress=new Uri("http://localhost"),AllowAutoRedirect=false});
Check((await client.GetAsync("/health")).StatusCode==HttpStatusCode.OK,"Container liveness is reachable over internal HTTP");
Check((await client.GetAsync("/api/books")).StatusCode==HttpStatusCode.BadRequest,"Direct plain HTTP cannot reach API business endpoints");
using var spoof=new HttpRequestMessage(HttpMethod.Get,"/api/auth/me");spoof.Headers.Add("X-Forwarded-Proto","https");
Check((await client.SendAsync(spoof)).StatusCode==HttpStatusCode.BadRequest,"Untrusted forwarded HTTPS cannot bypass the API HTTPS guard");
using var secure=api.CreateClient(new WebApplicationFactoryClientOptions{BaseAddress=new Uri("https://localhost"),AllowAutoRedirect=false});
Check((await secure.GetAsync("/api/auth/me")).StatusCode==HttpStatusCode.Unauthorized,"HTTPS still requires JWT on protected routes");
Check((await secure.GetAsync("/version")).IsSuccessStatusCode,"Image revision endpoint is available");
Check((await client.GetAsync("/health/ready")).StatusCode==HttpStatusCode.ServiceUnavailable,"Readiness rejects an absent catalog rather than claiming the database is ready");
using var trusted=new WebApplicationFactory<ApiProgram>().WithWebHostBuilder(b=>{b.UseContentRoot(Path.GetFullPath("Backend"));b.ConfigureServices(s=>s.AddSingleton<IStartupFilter>(new RemoteAddress("172.30.0.10")));});
using var trustedClient=trusted.CreateClient(new WebApplicationFactoryClientOptions{BaseAddress=new Uri("http://localhost"),AllowAutoRedirect=false});
using var forwarded=new HttpRequestMessage(HttpMethod.Get,"/api/auth/me");forwarded.Headers.Add("X-Forwarded-Proto","https");
Check((await trustedClient.SendAsync(forwarded)).StatusCode==HttpStatusCode.Unauthorized,"Trusted TLS proxy reaches JWT protection instead of bypassing it");
using var fe=new WebApplicationFactory<Program>().WithWebHostBuilder(b=>b.UseContentRoot(Path.GetFullPath("Frontend")));
using var front=fe.CreateClient(new WebApplicationFactoryClientOptions{BaseAddress=new Uri("http://localhost"),AllowAutoRedirect=false});
Check((await front.GetAsync("/health")).StatusCode==HttpStatusCode.OK,"Frontend container health does not redirect to HTTPS");
Check((await front.GetAsync("/version")).IsSuccessStatusCode,"Frontend image revision endpoint is available");
Console.WriteLine($"DEPLOYMENT CHECKS PASSED: {count}");
}
}

internal sealed class RemoteAddress(string ip):IStartupFilter
{
    public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next)=>app=>
    {app.Use((context,nextRequest)=>{context.Connection.RemoteIpAddress=IPAddress.Parse(ip);return nextRequest(context);});next(app);};
}
