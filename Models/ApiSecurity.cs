using System.ComponentModel.DataAnnotations;
namespace BookUs.Models;

public sealed class ApiSession
{
    [MaxLength(32)] public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string UserId { get; set; } = "";
    [MaxLength(256)] public string SecurityStamp { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime ExpiresAt { get; set; }
    public DateTime? RevokedAt { get; set; }
}
public sealed class ApiRefreshToken
{
    public long Id { get; set; }
    [MaxLength(64)] public string TokenHash { get; set; } = "";
    [MaxLength(32)] public string SessionId { get; set; } = "";
    public ApiSession Session { get; set; } = null!;
    public DateTime ExpiresAt { get; set; }
    public DateTime? UsedAt { get; set; }
}
public sealed class SecurityAudit
{
    public long Id { get; set; }
    public string ActorUserId { get; set; } = "";
    [MaxLength(64)] public string Action { get; set; } = "";
    [MaxLength(256)] public string TargetId { get; set; } = "";
    [MaxLength(500)] public string Reason { get; set; } = "";
    [MaxLength(8000)] public string Details { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
