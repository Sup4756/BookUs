using System.Data;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using BookUs.Data;
using BookUs.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
namespace BookUs.Backend;

public sealed record TokenResponse(string AccessToken,string RefreshToken,DateTime ExpiresAt,string TokenType="Bearer");
public sealed class TokenService(ApplicationDbContext db,UserManager<ApplicationUser> users,SignInManager<ApplicationUser> signIn,IConfiguration config)
{
    private static string Hash(string value)=>Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
    public async Task<bool> ValidSessionAsync(ClaimsPrincipal principal)
    {
        var id=principal.FindFirstValue(JwtRegisteredClaimNames.Sub);var sid=principal.FindFirstValue("sid");
        var now=DateTime.UtcNow;var session=await db.ApiSessions.AsNoTracking().SingleOrDefaultAsync(x=>x.Id==sid && x.UserId==id);
        if(session is null||session.RevokedAt is not null||session.ExpiresAt<=now)return false;
        var user=await users.FindByIdAsync(session.UserId);
        return user is not null && !user.IsLocked && !await users.IsLockedOutAsync(user) && user.SecurityStamp==session.SecurityStamp;
    }
    public async Task<TokenResponse> LoginAsync(string email,string password)
    {
        var user=await users.FindByEmailAsync(email.Trim());
        if(user is null||user.IsLocked||!(await signIn.CheckPasswordSignInAsync(user,password,true)).Succeeded)throw new UnauthorizedAccessException();
        var session=new ApiSession {UserId=user.Id,SecurityStamp=user.SecurityStamp??"",ExpiresAt=DateTime.UtcNow.AddDays(Math.Clamp(config.GetValue<int>("Jwt:RefreshDays",14),1,30))};
        db.ApiSessions.Add(session);var response=Issue(session);await db.SaveChangesAsync();return response;
    }
    private TokenResponse Issue(ApiSession session)
    {
        var refresh=Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        db.ApiRefreshTokens.Add(new ApiRefreshToken {Session=session,TokenHash=Hash(refresh),ExpiresAt=session.ExpiresAt});
        var expires=DateTime.UtcNow.AddMinutes(Math.Clamp(config.GetValue<int>("Jwt:AccessMinutes",10),1,30));
        var token=new JwtSecurityToken(config["Jwt:Issuer"],config["Jwt:Audience"],
            [new Claim(JwtRegisteredClaimNames.Sub,session.UserId),new Claim("sid",session.Id),new Claim(JwtRegisteredClaimNames.Jti,Guid.NewGuid().ToString("N"))],
            DateTime.UtcNow,expires,new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(config["Jwt:SigningKey"]!)),SecurityAlgorithms.HmacSha256));
        return new TokenResponse(new JwtSecurityTokenHandler().WriteToken(token),refresh,expires);
    }
    public async Task<TokenResponse> RefreshAsync(string refresh)
    {
        if(refresh.Length!=64)throw new UnauthorizedAccessException();
        await using var tx=await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);var hash=Hash(refresh);
        var record=await db.ApiRefreshTokens.Include(x=>x.Session).SingleOrDefaultAsync(x=>x.TokenHash==hash);
        if(record is null)throw new UnauthorizedAccessException();
        if(record.UsedAt is not null)
        {
            record.Session.RevokedAt=DateTime.UtcNow;await db.SaveChangesAsync();await tx.CommitAsync();throw new UnauthorizedAccessException();
        }
        var principal=new ClaimsPrincipal(new ClaimsIdentity([new Claim(JwtRegisteredClaimNames.Sub,record.Session.UserId),new Claim("sid",record.SessionId)]));
        if(record.ExpiresAt<=DateTime.UtcNow || !await ValidSessionAsync(principal))throw new UnauthorizedAccessException();
        record.UsedAt=DateTime.UtcNow;var result=Issue(record.Session);await db.SaveChangesAsync();await tx.CommitAsync();return result;
    }
    public async Task LogoutAsync(ClaimsPrincipal principal,bool all)
    {
        var id=principal.FindFirstValue(JwtRegisteredClaimNames.Sub);var sid=principal.FindFirstValue("sid");
        await db.ApiSessions.Where(x=>x.UserId==id && (all||x.Id==sid) && x.RevokedAt==null)
            .ExecuteUpdateAsync(x=>x.SetProperty(s=>s.RevokedAt,DateTime.UtcNow));
    }
}
