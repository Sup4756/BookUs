using BookUs.Data;
using BookUs.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace BookUs.Services;

public static class AccountSchema
{
    // Existing installations use EnsureCreated, so they need this additive table upgrade.
    public static async Task EnsureAsync(ApplicationDbContext db)
    {
        if (db.Database.IsSqlite())
        {
            await db.Database.ExecuteSqlRawAsync("""
                CREATE TABLE IF NOT EXISTS "Users" (
                    "Id" TEXT NOT NULL PRIMARY KEY,
                    "Email" TEXT NOT NULL,
                    "PasswordHash" TEXT NOT NULL,
                    "Role" TEXT NOT NULL,
                    "CreatedAt" TEXT NOT NULL
                );
                """);
            await db.Database.ExecuteSqlRawAsync("CREATE UNIQUE INDEX IF NOT EXISTS \"IX_Users_Email\" ON \"Users\" (\"Email\");");
        }
        else if (db.Database.IsSqlServer())
        {
            await db.Database.ExecuteSqlRawAsync("""
                IF OBJECT_ID(N'dbo.Users', N'U') IS NULL
                CREATE TABLE dbo.Users (
                    Id nvarchar(450) NOT NULL PRIMARY KEY,
                    Email nvarchar(256) NOT NULL,
                    PasswordHash nvarchar(max) NOT NULL,
                    Role nvarchar(20) NOT NULL,
                    CreatedAt datetime2 NOT NULL
                );
                IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Users_Email' AND object_id = OBJECT_ID(N'dbo.Users'))
                CREATE UNIQUE INDEX IX_Users_Email ON dbo.Users (Email);
                """);
        }
    }

    public static async Task EnsureAdminAsync(ApplicationDbContext db, IPasswordHasher<AppUser> hasher, IConfiguration config)
    {
        var emailSetting = config["Auth:AdminEmail"];
        var password = config["Auth:AdminPassword"];
        if (string.IsNullOrWhiteSpace(emailSetting) && string.IsNullOrWhiteSpace(password)) return;
        if (string.IsNullOrWhiteSpace(emailSetting) || string.IsNullOrWhiteSpace(password) || password.Length < 8)
            throw new InvalidOperationException("Auth:AdminEmail và Auth:AdminPassword (ít nhất 8 ký tự) phải được cấu hình cùng nhau.");

        var email = AccountAuth.NormalizeEmail(emailSetting);
        var admin = await db.Users.SingleOrDefaultAsync(x => x.Email == email);
        if (admin == null)
        {
            admin = new AppUser { Email = email };
            db.Users.Add(admin);
        }
        admin.Role = "Admin";
        admin.PasswordHash = hasher.HashPassword(admin, password);
        await db.SaveChangesAsync();
    }

    public static async Task EnsureDemoAccountsAsync(ApplicationDbContext db, IPasswordHasher<AppUser> hasher)
    {
        foreach (var (name, role) in new[] { ("admin", "Admin"), ("user", "Member") })
        {
            if (await db.Users.AnyAsync(x => x.Email == name)) continue;
            var account = new AppUser { Email = name, Role = role };
            account.PasswordHash = hasher.HashPassword(account, "abc");
            db.Users.Add(account);
        }
        await db.SaveChangesAsync();
    }
}
