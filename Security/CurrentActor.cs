using BookUs.Models;
using Microsoft.AspNetCore.Identity;
namespace BookUs.Security;

public class CurrentActor(IHttpContextAccessor http, UserManager<ApplicationUser> users)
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
    {
        var user = await RequireUserAsync();
        if (!await users.IsInRoleAsync(user, AppRoles.Admin)) throw new UnauthorizedAccessException();
        return user;
    }
    public async Task<ApplicationUser> RequireOrdersAsync()
    {
        var user = await RequireUserAsync();
        if (!await users.IsInRoleAsync(user, AppRoles.Admin) &&
            !await users.IsInRoleAsync(user, AppRoles.Staff) &&
            !await users.IsInRoleAsync(user, AppRoles.LegacyStaff)) throw new UnauthorizedAccessException();
        return user;
    }
}

