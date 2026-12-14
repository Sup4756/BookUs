using BookUs.Models;
using BookUs.Security;
using Microsoft.AspNetCore.Identity;

namespace BookUs.Data;

public static class DemoAccountSeed
{
    public static async Task InitializeAsync(IServiceProvider services)
    {
        var users = services.GetRequiredService<UserManager<ApplicationUser>>();
        foreach (var (email, role) in new[] { ("admin@gmail.com", AppRoles.Admin), ("user@gmail.com", AppRoles.Customer) })
        {
            var user = await users.FindByEmailAsync(email);
            if (user is null)
            {
                user = new ApplicationUser { UserName = email, Email = email, EmailConfirmed = true };
                user.PasswordHash = users.PasswordHasher.HashPassword(user, "abc");
                Check(await users.CreateAsync(user));
                Check(await users.AddToRoleAsync(user, role));
            }
            else
            {
                var roles = await users.GetRolesAsync(user);
                if (roles.Count != 1 || roles[0] != role)
                    throw new InvalidOperationException($"Email demo {email} đã có quyền khác; không tự đổi quyền.");
                if (!await users.CheckPasswordAsync(user, "abc") || user.IsLocked || user.LockoutEnd > DateTimeOffset.UtcNow || !user.EmailConfirmed)
                {
                    user.PasswordHash = users.PasswordHasher.HashPassword(user, "abc");
                    user.IsLocked = false;
                    user.LockoutEnd = null;
                    user.AccessFailedCount = 0;
                    user.EmailConfirmed = true;
                    user.SecurityStamp = Guid.NewGuid().ToString();
                    Check(await users.UpdateAsync(user));
                }
            }
        }
    }

    private static void Check(IdentityResult result)
    {
        if (!result.Succeeded)
            throw new InvalidOperationException("Không seed được tài khoản demo: " + string.Join(", ", result.Errors.Select(x => x.Code)));
    }
}
