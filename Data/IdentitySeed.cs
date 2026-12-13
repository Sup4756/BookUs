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
    private static void Check(IdentityResult result)
    {
        if (!result.Succeeded) throw new InvalidOperationException(
            "Không khởi tạo được Identity: " + string.Join(", ", result.Errors.Select(x => x.Code)));
    }
}

