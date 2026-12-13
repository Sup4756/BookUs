using Microsoft.AspNetCore.Identity;
namespace BookUs.Models;

public class ApplicationUser : IdentityUser
{
    public bool IsLocked { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

