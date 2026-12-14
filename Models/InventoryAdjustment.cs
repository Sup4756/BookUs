using System.ComponentModel.DataAnnotations;

namespace BookUs.Models;

public class InventoryAdjustment
{
    public long Id { get; set; }
    public int BookId { get; set; }
    public string ActorUserId { get; set; } = "";
    public int BeforeQuantity { get; set; }
    public int Delta { get; set; }
    public int AfterQuantity { get; set; }
    [Required, MaxLength(500)] public string Reason { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
