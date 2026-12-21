using BookUs.Backend.Contracts;
using BookUs.Models;
using System.ComponentModel.DataAnnotations;
using BookUs.Data;
using BookUs.Security;
using BookUs.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
namespace BookUs.Backend.Controllers;

[ApiController,Route("api/admin")]
public sealed class AccessController(ApplicationDbContext db,RoleManagementService management):ControllerBase
{
    public sealed record RoleDto(string Id,string? Name,string? Version,bool IsSystem,string[] Permissions);
    public sealed record RoleInput([Required,MaxLength(100)]string Name,[Required]string[] Permissions,[Required,MaxLength(500)]string Reason,string? Version);
    public sealed record ReasonInput([Required,MaxLength(500)]string Reason,[Required]string Version);
    public sealed record Membership([Required]string[] Roles,[Required,MaxLength(500)]string Reason);
    public sealed record LockInput(bool Locked,[Required,MaxLength(500)]string Reason);
    [Authorize(Policy=Permissions.Roles),HttpGet("permissions")]
    [ProducesResponseType(typeof(string[]),200)]
    public object Catalog()=>Permissions.All;
    [Authorize(Policy=Permissions.Roles),HttpGet("roles")]
    public async Task<RoleDto[]> Roles()
    {
        var roles=await db.Roles.AsNoTracking().OrderBy(x=>x.Name).ToListAsync();var claims=await db.RoleClaims.AsNoTracking().ToListAsync();
        return roles.Select(r=>new RoleDto(r.Id,r.Name,r.ConcurrencyStamp,AppRoles.All.Contains(r.Name),claims.Any(c=>c.RoleId==r.Id&&c.ClaimType==Permissions.Marker)?claims.Where(c=>c.RoleId==r.Id&&c.ClaimType=="permission").Select(c=>c.ClaimValue!).ToArray():Permissions.Defaults(r.Name??""))).ToArray();
    }
    [Authorize(Policy=Permissions.Roles),HttpGet("roles/{id}")]
    public async Task<RoleDto> Role(string id)=>(await Roles()).SingleOrDefault(x=>x.Id==id)??throw new KeyNotFoundException();
    [Authorize(Policy=Permissions.Roles),HttpPost("roles")]
    [ProducesResponseType(typeof(RoleSavedResponse),200)]
    public async Task<object> Create(RoleInput input){var role=await management.SaveAsync(null,input.Name,null,input.Permissions,input.Reason);return new {role.Id,role.Name,version=role.ConcurrencyStamp};}
    [Authorize(Policy=Permissions.Roles),HttpPut("roles/{id}")]
    [ProducesResponseType(typeof(RoleSavedResponse),200)]
    public async Task<object> Update(string id,RoleInput input){var role=await management.SaveAsync(id,input.Name,input.Version,input.Permissions,input.Reason);return new {role.Id,role.Name,version=role.ConcurrencyStamp};}
    [Authorize(Policy=Permissions.Roles),HttpDelete("roles/{id}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(string id,[FromBody]ReasonInput input){await management.DeleteAsync(id,input.Version,input.Reason);return NoContent();}
    [Authorize(Policy=Permissions.Accounts),HttpGet("users")]
    [ProducesResponseType(typeof(PageResponse<UserSummary>),200)]
    public async Task<object> Users(string? q=null,int page=1)
    {
        Pagination.Offset(page);var query=db.Users.AsNoTracking();if(!string.IsNullOrWhiteSpace(q))query=query.Where(x=>x.Email!.Contains(q));
        var total=await query.CountAsync();var data=await query.OrderBy(x=>x.Email).Skip(Pagination.Offset(page)).Take(20).Select(x=>new {x.Id,x.Email,x.IsLocked}).ToListAsync();
        return new {page,pageSize=20,total,items=data};
    }
    [Authorize(Policy=Permissions.Roles),HttpPut("users/{id}/roles")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Memberships(string id,Membership input){await management.SetUserAsync(id,input.Roles,null,input.Reason);return NoContent();}
    [Authorize(Policy=Permissions.Accounts),HttpPut("users/{id}/lock")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Lock(string id,LockInput input){await management.SetUserAsync(id,[],input.Locked,input.Reason,false);return NoContent();}
    [Authorize(Policy=Permissions.Accounts),HttpGet("users/{id}")]
    [ProducesResponseType(typeof(UserDetailsResponse),200)]
    public async Task<object> UserDetails(string id)
    {
        var user=await db.Users.AsNoTracking().Where(x=>x.Id==id).Select(x=>new {x.Id,x.Email,x.IsLocked}).SingleOrDefaultAsync()??throw new KeyNotFoundException();
        return new {user,roles=await db.UserRoles.Where(x=>x.UserId==id).Join(db.Roles,x=>x.RoleId,r=>r.Id,(x,r)=>new {r.Id,r.Name}).ToListAsync()};
    }
    [Authorize(Policy=Permissions.Accounts),HttpGet("account-audit")]
    [ProducesResponseType(typeof(AdminAuditLog[]),200)]
    public async Task<object> AccountAudit(string? userId=null,int page=1)=>await db.AdminAuditLogs.AsNoTracking().Where(x=>userId==null||x.TargetUserId==userId)
        .OrderByDescending(x=>x.Id).Skip(Pagination.Offset(page,50)).Take(50).Select(x=>new {x.Id,x.ActorUserId,x.TargetUserId,x.Action,x.Reason,x.CreatedAt,x.OldValueJson,x.NewValueJson}).ToListAsync();
    [Authorize(Policy=Permissions.Roles),HttpGet("security-audit")]
    [ProducesResponseType(typeof(SecurityAudit[]),200)]
    public async Task<object> Audit(int page=1)=>await db.SecurityAudits.AsNoTracking().OrderByDescending(x=>x.Id).Skip(Pagination.Offset(page,50)).Take(50)
        .Select(x=>new {x.Id,x.ActorUserId,x.Action,x.TargetId,x.Reason,x.Details,x.CreatedAt}).ToListAsync();
}
