using System.Data;
using System.Text.Json;
using BookUs.Data;
using BookUs.Models;
using BookUs.Security;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
namespace BookUs.Services;

public class AccountAdminService(ApplicationDbContext db, UserManager<ApplicationUser> users, CurrentActor actor)
{
    public async Task ChangeAsync(string targetId, string[] requestedRoles, bool locked, string reason)
    {
        var admin = await actor.RequireAdminAsync();
        if (string.IsNullOrWhiteSpace(reason) || reason.Length > 500 ||
            requestedRoles.Length == 0 || requestedRoles.Except(AppRoles.All).Any())
            throw new InvalidOperationException("Chọn vai trò cố định và nhập lý do (tối đa 500 ký tự).");
        var roles = requestedRoles.Distinct().ToArray();
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var target = await users.FindByIdAsync(targetId) ?? throw new InvalidOperationException("Không tìm thấy tài khoản.");
        var oldRoles = await users.GetRolesAsync(target);
        if (!target.IsLocked && oldRoles.Contains(AppRoles.Admin) && (locked || !roles.Contains(AppRoles.Admin)))
        {
            var adminRoleId = await db.Roles.Where(x => x.Name == AppRoles.Admin).Select(x => x.Id).SingleAsync();
            var activeAdmins = await db.UserRoles.Where(x => x.RoleId == adminRoleId)
                .Join(db.Users.Where(x => !x.IsLocked), x => x.UserId, x => x.Id, (r, u) => u.Id).CountAsync();
            if (activeAdmins <= 1) throw new InvalidOperationException("Không thể khóa hoặc bỏ vai trò Admin khả dụng cuối cùng.");
        }
        var oldLocked = target.IsLocked;
        Check(await users.RemoveFromRolesAsync(target, oldRoles.Except(roles)));
        Check(await users.AddToRolesAsync(target, roles.Except(oldRoles)));
        target.IsLocked = locked;
        Check(await users.UpdateSecurityStampAsync(target));
        db.AdminAuditLogs.Add(new AdminAuditLog
        {
            ActorUserId = admin.Id, TargetUserId = target.Id, Action = "ChangeRolesOrLock",
            Reason = reason.Trim(), OldValueJson = JsonSerializer.Serialize(new { roles = oldRoles, locked = oldLocked }),
            NewValueJson = JsonSerializer.Serialize(new { roles, locked })
        });
        await db.SaveChangesAsync();
        await tx.CommitAsync();
    }
    private static void Check(IdentityResult result)
    {
        if (!result.Succeeded) throw new InvalidOperationException("Không cập nhật được tài khoản; vui lòng tải lại và thử lại.");
    }
}

