using System.ComponentModel.DataAnnotations;

namespace BookUs.Models;

public class UserProfile
{
    [Key] public string UserId { get; set; } = "";
    [Required, MaxLength(100)] public string DisplayName { get; set; } = "";
    public ApplicationUser User { get; set; } = null!;
}

public class ShippingAddress
{
    public long Id { get; set; }
    [Required] public string UserId { get; set; } = "";
    [Required, MaxLength(100)] public string ReceiverName { get; set; } = "";
    [Required, MaxLength(30)] public string ReceiverPhone { get; set; } = "";
    [Required, MaxLength(1000)] public string Address { get; set; } = "";
    public bool IsDefault { get; set; }
    public ApplicationUser User { get; set; } = null!;
}
