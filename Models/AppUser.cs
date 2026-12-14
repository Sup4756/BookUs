using System.ComponentModel.DataAnnotations;

namespace BookUs.Models;

public sealed class AppUser
{
    [Key, MaxLength(450)] public string Id { get; set; } = Guid.NewGuid().ToString("N");
    [Required, MaxLength(256)] public string Email { get; set; } = "";
    [Required] public string PasswordHash { get; set; } = "";
    [Required, MaxLength(20)] public string Role { get; set; } = "Member";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
