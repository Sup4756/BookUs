using System.Data;
using System.Security.Claims;
using System.Text.Json;
using BookUs.Data;
using BookUs.Models;
using BookUs.Security;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
namespace BookUs.Services;

public sealed class RoleManagementService(ApplicationDbContext db,RoleManager<IdentityRole> roles,UserManager<ApplicationUser> users,CurrentActor actor,PermissionAccess access)
{
    private static string Reason(string reason)
    { if(string.IsNullOrWhiteSpace(reason)||reason.Trim().Length>500)throw new BusinessException("Cần lý do tối đa 500 ký tự.");return reason.Trim(); }
    private void Audit(string who,string action,string target,string reason,object details)=>db.SecurityAudits.Add(new SecurityAudit
        {ActorUserId=who,Action=action,TargetId=target,Reason=reason,Details=JsonSerializer.Serialize(details)});
    public async Task<IdentityRole> SaveAsync(string? id,string name,string? version,string[] permissions,string reason)
    {
        var admin=await actor.RequirePermissionAsync(Permissions.Roles);reason=Reason(reason);name=name.Trim();
        if(name.Length is <1 or >100 || name.Any(char.IsControl) || name==AppRoles.LegacyStaff || permissions.Except(Permissions.All).Any())
            throw new BusinessException("Tên role hoặc permission không hợp lệ.");
        await using var tx=await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var role=id is null?new IdentityRole(name):await roles.FindByIdAsync(id)??throw new KeyNotFoundException();
        if(id is not null && role.ConcurrencyStamp!=version)throw new ConflictException("Role đã thay đổi; tải lại.","stale_version");
        if(id is not null && AppRoles.All.Contains(role.Name) && name!=role.Name)throw new BusinessException("Không đổi tên role hệ thống.");
        var duplicate=await roles.FindByNameAsync(name);
        if(duplicate is not null && duplicate.Id!=role.Id)throw new BusinessException("Tên role đã tồn tại.");
        var claims=id is null?[]:(await roles.GetClaimsAsync(role)).ToArray();
        var old=claims.Any(c=>c.Type==Permissions.Marker)?claims.Where(c=>c.Type=="permission").Select(c=>c.Value).ToArray():Permissions.Defaults(role.Name??"");
        if(id is null)PermissionAccess.Check(await roles.CreateAsync(role));
        else {role.Name=name;PermissionAccess.Check(await roles.UpdateAsync(role));}
        foreach(var claim in (await roles.GetClaimsAsync(role)).Where(c=>c.Type=="permission"||c.Type==Permissions.Marker))
            PermissionAccess.Check(await roles.RemoveClaimAsync(role,claim));
        foreach(var permission in permissions.Distinct())PermissionAccess.Check(await roles.AddClaimAsync(role,new Claim("permission",permission)));
        PermissionAccess.Check(await roles.AddClaimAsync(role,new Claim(Permissions.Marker,"true")));
        await access.EnsureAdministratorAsync();
        Audit(admin.Id,id is null?"Role.Create":"Role.Update",role.Id,reason,new {name,oldPermissions=old,permissions});
        await db.SaveChangesAsync();await tx.CommitAsync();return role;
    }
    public async Task DeleteAsync(string id,string version,string reason)
    {
        var admin=await actor.RequirePermissionAsync(Permissions.Roles);reason=Reason(reason);
        await using var tx=await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var role=await roles.FindByIdAsync(id)??throw new KeyNotFoundException();
        if(role.ConcurrencyStamp!=version)throw new ConflictException("Role đã thay đổi; tải lại.","stale_version");
        if(AppRoles.All.Contains(role.Name)||role.Name==AppRoles.LegacyStaff)throw new BusinessException("Không xóa role hệ thống.");
        if(await db.UserRoles.AnyAsync(x=>x.RoleId==id))throw new BusinessException("Thu hồi membership trước khi xóa role.");
        // Existing schema uses NO ACTION rather than Identity's default cascade.
        await db.RoleClaims.Where(x=>x.RoleId==id).ExecuteDeleteAsync();
        PermissionAccess.Check(await roles.DeleteAsync(role));await access.EnsureAdministratorAsync();
        Audit(admin.Id,"Role.Delete",id,reason,new {role.Name});await db.SaveChangesAsync();await tx.CommitAsync();
    }
    public async Task SetUserAsync(string targetId,string[] names,bool? locked,string reason,bool rolesRequested=true)
    {
        var admin=await actor.RequirePermissionAsync(rolesRequested?Permissions.Roles:Permissions.Accounts);reason=Reason(reason);
        if(locked.HasValue)await actor.RequirePermissionAsync(Permissions.Accounts);
        if(names.Contains(AppRoles.LegacyStaff)||names.Distinct().Count()!=names.Length)throw new BusinessException("Vai trò không hợp lệ.");
        await using var tx=await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var target=await users.FindByIdAsync(targetId)??throw new KeyNotFoundException();
        var old=await users.GetRolesAsync(target);var oldLocked=target.IsLocked;
        if(rolesRequested)
        {
            if(await db.Roles.CountAsync(x=>names.Contains(x.Name!))!=names.Length)throw new BusinessException("Role không tồn tại.");
            PermissionAccess.Check(await users.RemoveFromRolesAsync(target,old.Except(names)));
            PermissionAccess.Check(await users.AddToRolesAsync(target,names.Except(old)));
        }
        if(locked.HasValue){target.IsLocked=locked.Value;PermissionAccess.Check(await users.UpdateAsync(target));}
        PermissionAccess.Check(await users.UpdateSecurityStampAsync(target));await access.EnsureAdministratorAsync();
        Audit(admin.Id,"User.RolesOrLock",targetId,reason,new {oldRoles=old,roles=rolesRequested?names:old.ToArray(),oldLocked,locked=target.IsLocked});
        db.AdminAuditLogs.Add(new AdminAuditLog {ActorUserId=admin.Id,TargetUserId=targetId,Action="ChangeRolesOrLock",Reason=reason,
            OldValueJson=JsonSerializer.Serialize(new {roles=old,locked=oldLocked}),NewValueJson=JsonSerializer.Serialize(new {roles=rolesRequested?names:old.ToArray(),locked=target.IsLocked})});
        await db.SaveChangesAsync();await tx.CommitAsync();
    }
}
