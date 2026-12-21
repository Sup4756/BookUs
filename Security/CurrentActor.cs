using BookUs.Models;
using Microsoft.AspNetCore.Identity;
namespace BookUs.Security;

public class CurrentActor(IHttpContextAccessor http, UserManager<ApplicationUser> users, PermissionAccess access)
{
    public async Task<ApplicationUser> RequireUserAsync()
    {
        var principal = http.HttpContext?.User;
        if (principal?.Identity?.IsAuthenticated != true) throw new UnauthorizedAccessException();
        var user = await users.GetUserAsync(principal);
        if (user is null || user.IsLocked) throw new UnauthorizedAccessException();
        return user;
    }
    public async Task<ApplicationUser> RequireAdminAsync()
        => await RequirePermissionAsync(Permissions.Accounts);
    public async Task<ApplicationUser> RequireOrdersAsync()
        => await RequirePermissionAsync(Permissions.Orders);
    public async Task<ApplicationUser> RequirePermissionAsync(string permission)
    {
        var user = await RequireUserAsync();
        if (!await access.HasAsync(user.Id, permission)) throw new UnauthorizedAccessException();
        return user;
    }
}

