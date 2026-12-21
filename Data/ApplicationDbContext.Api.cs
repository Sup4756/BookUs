using BookUs.Models;
using Microsoft.EntityFrameworkCore;
namespace BookUs.Data;
public partial class ApplicationDbContext
{
    public DbSet<ApiSession> ApiSessions => Set<ApiSession>();
    public DbSet<ApiRefreshToken> ApiRefreshTokens => Set<ApiRefreshToken>();
    public DbSet<SecurityAudit> SecurityAudits => Set<SecurityAudit>();
    private static void ConfigureApi(ModelBuilder m)
    {
        m.Entity<ApiSession>().HasOne<ApplicationUser>().WithMany().HasForeignKey(x=>x.UserId).OnDelete(DeleteBehavior.NoAction);
        m.Entity<ApiSession>().HasIndex(x=>x.UserId);
        m.Entity<ApiRefreshToken>().HasIndex(x=>x.TokenHash).IsUnique();
        m.Entity<ApiRefreshToken>().HasOne(x=>x.Session).WithMany().HasForeignKey(x=>x.SessionId).OnDelete(DeleteBehavior.NoAction);
        m.Entity<SecurityAudit>().HasOne<ApplicationUser>().WithMany().HasForeignKey(x=>x.ActorUserId).OnDelete(DeleteBehavior.NoAction);
        m.Entity<CartItem>().Property(x=>x.LastSeenUnitPrice).HasPrecision(18,2);
    }
}
