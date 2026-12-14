using System.ComponentModel.DataAnnotations;
namespace BookUs.Models;

public class DiscountCode
{
    public int Id { get; set; }
    [Required, MaxLength(32)] public string Code { get; set; } = "";
    [Range(1, 100)] public int Percent { get; set; }
    [Range(0, 9999999999)] public decimal MinimumSubtotal { get; set; }
    [Range(1, 9999999999)] public decimal MaximumDiscount { get; set; }
    public bool IsActive { get; set; } = true;
}
