using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using BookUs.Helpers;

namespace BookUs.Models;

/// <summary>Mã giảm giá. Code luôn lưu chữ HOA.</summary>
public class Voucher
{
    public int Id { get; set; }

    [Required, MaxLength(30)]
    public string Code { get; set; } = string.Empty;

    [MaxLength(200)]
    public string? Description { get; set; }

    public DiscountType Type { get; set; } = DiscountType.Percent;

    /// <summary>Percent: 10 = 10%. Fixed: số tiền (đ).</summary>
    [Column(TypeName = "decimal(18,2)")]
    public decimal Value { get; set; }

    /// <summary>Trần giảm tối đa (chỉ áp dụng cho loại %).</summary>
    [Column(TypeName = "decimal(18,2)")]
    public decimal? MaxDiscount { get; set; }

    /// <summary>Giá trị tạm tính tối thiểu để dùng mã.</summary>
    [Column(TypeName = "decimal(18,2)")]
    public decimal MinOrderAmount { get; set; }

    /// <summary>Tổng số lượt dùng tối đa. null = không giới hạn.</summary>
    public int? UsageLimit { get; set; }
    public int UsedCount { get; set; }

    public DateTime? StartsAt  { get; set; } // UTC
    public DateTime? ExpiresAt { get; set; } // UTC
    public bool IsActive { get; set; } = true;

    /// <summary>Trả về null nếu mã dùng được cho giá trị tạm tính này, ngược lại là thông báo lỗi.</summary>
    public string? Validate(decimal subtotal, DateTime nowUtc)
    {
        if (!IsActive) return "Mã giảm giá không tồn tại hoặc đã ngừng áp dụng.";
        if (StartsAt.HasValue && nowUtc < StartsAt.Value) return "Mã giảm giá chưa đến thời gian áp dụng.";
        if (ExpiresAt.HasValue && nowUtc > ExpiresAt.Value) return "Mã giảm giá đã hết hạn.";
        if (UsageLimit.HasValue && UsedCount >= UsageLimit.Value) return "Mã giảm giá đã hết lượt sử dụng.";
        if (subtotal < MinOrderAmount) return $"Đơn tối thiểu {MinOrderAmount.Vnd()} mới được dùng mã {Code}.";
        return null;
    }

    /// <summary>Số tiền được giảm cho giá trị tạm tính (làm tròn đến đồng, không vượt quá tạm tính).</summary>
    public decimal CalculateDiscount(decimal subtotal)
    {
        if (subtotal <= 0) return 0;

        decimal discount = Type == DiscountType.Percent
            ? Math.Round(subtotal * Value / 100m, 0, MidpointRounding.AwayFromZero)
            : Value;

        if (Type == DiscountType.Percent && MaxDiscount.HasValue)
            discount = Math.Min(discount, MaxDiscount.Value);

        return Math.Max(0, Math.Min(discount, subtotal));
    }
}
