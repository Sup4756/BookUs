using BookUs.Models;
using BookUs.Security;
using Microsoft.AspNetCore.Identity;
namespace BookUs.Data;

public static class IdentitySeed
{
    public static async Task InitializeAsync(IServiceProvider services, IConfiguration configuration)
    {
        var roles = services.GetRequiredService<RoleManager<IdentityRole>>();
        var users = services.GetRequiredService<UserManager<ApplicationUser>>();
        await MigrateLegacyStaffRoleAsync(roles, users);
        foreach (var role in AppRoles.All)
            if (!await roles.RoleExistsAsync(role))
                Check(await roles.CreateAsync(new IdentityRole(role)));
        var email = configuration["Bootstrap:AdminEmail"];
        var password = configuration["Bootstrap:AdminPassword"];
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password)) return;
        var user = await users.FindByEmailAsync(email);
        if (user is null)
        {
            user = new ApplicationUser { UserName = email, Email = email };
            Check(await users.CreateAsync(user, password));
            Check(await users.AddToRoleAsync(user, AppRoles.Admin));
        }
        // Never promote an existing public account from configuration or reset its password.
        else if (!await users.IsInRoleAsync(user, AppRoles.Admin))
            throw new InvalidOperationException("Email bootstrap đã thuộc tài khoản khác; chọn email quản trị riêng.");
    }

    private static async Task MigrateLegacyStaffRoleAsync(
        RoleManager<IdentityRole> roles, UserManager<ApplicationUser> users)
    {
        var legacy = await roles.FindByNameAsync(AppRoles.LegacyStaff);
        if (legacy is null) return;

        var staff = await roles.FindByNameAsync(AppRoles.Staff);
        if (staff is null)
        {
            Check(await roles.SetRoleNameAsync(legacy, AppRoles.Staff));
            Check(await roles.UpdateAsync(legacy));
            return;
        }

        var legacyClaims = await roles.GetClaimsAsync(legacy);
        var staffClaims = await roles.GetClaimsAsync(staff);
        foreach (var claim in legacyClaims.Where(x => !staffClaims.Any(y =>
                     y.Type == x.Type && y.Value == x.Value && y.ValueType == x.ValueType && y.Issuer == x.Issuer)))
            Check(await roles.AddClaimAsync(staff, claim));
        foreach (var claim in legacyClaims)
            Check(await roles.RemoveClaimAsync(legacy, claim));

        foreach (var user in await users.GetUsersInRoleAsync(AppRoles.LegacyStaff))
        {
            if (!await users.IsInRoleAsync(user, AppRoles.Staff))
                Check(await users.AddToRoleAsync(user, AppRoles.Staff));
            Check(await users.RemoveFromRoleAsync(user, AppRoles.LegacyStaff));
        }

        Check(await roles.DeleteAsync(legacy));
    }

    private static void Check(IdentityResult result)
    {
        if (!result.Succeeded) throw new InvalidOperationException(
            "Không khởi tạo được Identity: " + string.Join(", ", result.Errors.Select(x => x.Code)));
    }
}

