using BookUs.Services;
using System.Security.Claims;
using BookUs.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
namespace BookUs.Security;

public static class Permissions
{
    public const string Catalog="Catalog.Manage", Inventory="Inventory.Adjust", Accounts="Account.Manage", Roles="Role.Manage";
    public const string OrdersRead="Order.Read", Orders="Order.Process", Cancel="Order.Cancel", Payments="Payment.Read", Refunds="Refund.Resolve";
    public const string Queue="Report.ReadQueue", Reports="Report.Handle", Escalated="Report.HandleEscalated";
    public const string Purchase="Purchase.Create";
    public const string Marker="bookus:permissions-initialized";
    public static readonly string[] All=[Catalog,Inventory,Accounts,Roles,OrdersRead,Orders,Cancel,Payments,Refunds,Queue,Reports,Escalated,Purchase];
    public static string[] Defaults(string role)=>role switch
    {
        AppRoles.Admin=>All.Where(x=>x!=Reports&&x!=Purchase).ToArray(),
        AppRoles.Customer=>[Purchase],
        AppRoles.Staff or AppRoles.LegacyStaff=>[OrdersRead,Orders,Cancel,Payments,Refunds],
        AppRoles.Moderator=>[Queue,Reports], _=>[]
    };
}
public sealed class PermissionAccess(ApplicationDbContext db)
{
    public async Task<string[]> ForUserAsync(string userId)
    {
        var roles=await db.UserRoles.Where(x=>x.UserId==userId).Join(db.Roles,x=>x.RoleId,r=>r.Id,(x,r)=>new {r.Id,r.Name}).ToListAsync();
        var ids=roles.Select(x=>x.Id).ToArray();
        var claims=await db.RoleClaims.AsNoTracking().Where(x=>ids.Contains(x.RoleId)).ToListAsync();
        return roles.SelectMany(r=>claims.Any(c=>c.RoleId==r.Id && c.ClaimType==Permissions.Marker)
            ? claims.Where(c=>c.RoleId==r.Id && c.ClaimType=="permission" && Permissions.All.Contains(c.ClaimValue)).Select(c=>c.ClaimValue!)
            : Permissions.Defaults(r.Name??"")).Distinct().Order().ToArray();
    }
    public async Task<bool> HasAsync(string userId,string permission)=>(await ForUserAsync(userId)).Contains(permission);
    public async Task EnsureAdministratorAsync()
    {
        var now=DateTimeOffset.UtcNow;
        var candidates=await db.Users.Where(x=>!x.IsLocked).Select(x=>new {x.Id,x.LockoutEnd}).ToListAsync();
        foreach(var candidate in candidates.Where(x=>x.LockoutEnd is null||x.LockoutEnd<=now))
            if(await HasAsync(candidate.Id,Permissions.Roles)) return;
        throw new BusinessException("Phải giữ ít nhất một tài khoản khả dụng có quyền quản lý role.");
    }
    public static async Task SeedDefaultsAsync(IServiceProvider services)
    {
        var roles=services.GetRequiredService<RoleManager<IdentityRole>>();
        foreach(var name in AppRoles.All)
        {
            var role=await roles.FindByNameAsync(name);
            if(role is null || (await roles.GetClaimsAsync(role)).Any(c=>c.Type==Permissions.Marker)) continue;
            foreach(var permission in Permissions.Defaults(name))
                Check(await roles.AddClaimAsync(role,new Claim("permission",permission)));
            Check(await roles.AddClaimAsync(role,new Claim(Permissions.Marker,"true")));
        }
    }
    public static void Check(IdentityResult result)
    {
        if(result.Succeeded)return;
        if(result.Errors.Any(x=>x.Code is "DuplicateUserName" or "DuplicateEmail"))
            throw new BusinessException("Đã tồn tại tài khoản gắn với email này","email_exists");
        throw new BusinessException("Không lưu được dữ liệu Identity: "+string.Join(", ",result.Errors.Select(x=>x.Code)));
    }
}
public sealed record PermissionRequirement(string Permission):IAuthorizationRequirement;
public static class BackofficePolicies
{
    public const string Catalog="Backoffice.Catalog", Orders="Backoffice.Orders";
}
public sealed record AnyPermissionRequirement(params string[] Permissions):IAuthorizationRequirement;
public sealed class AnyPermissionHandler(PermissionAccess access,CurrentActor actor):AuthorizationHandler<AnyPermissionRequirement>
{
    protected override async Task HandleRequirementAsync(AuthorizationHandlerContext context,AnyPermissionRequirement requirement)
    {
        if(context.User.Identity?.IsAuthenticated!=true)return;
        try {var user=await actor.RequireUserAsync();if((await access.ForUserAsync(user.Id)).Intersect(requirement.Permissions).Any())context.Succeed(requirement);}
        catch(UnauthorizedAccessException) { }
    }
}
public sealed class PermissionHandler(PermissionAccess access,CurrentActor actor):AuthorizationHandler<PermissionRequirement>
{
    protected override async Task HandleRequirementAsync(AuthorizationHandlerContext context,PermissionRequirement requirement)
    {
        if(context.User.Identity?.IsAuthenticated!=true)return;
        try { var user=await actor.RequireUserAsync(); if(await access.HasAsync(user.Id,requirement.Permission))context.Succeed(requirement); }
        catch(UnauthorizedAccessException) { }
    }
}
