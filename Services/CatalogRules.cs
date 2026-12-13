using System.ComponentModel.DataAnnotations;
namespace BookUs.Services;

public static class CatalogRules
{
    public static string? NormalizeIsbn(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Replace("-", "").Replace(" ", "").Trim();

    public static bool IsIsbn13(string? value)
    {
        value = NormalizeIsbn(value);
        if (value is null) return true;
        if (value.Length != 13 || !value.All(char.IsAsciiDigit) ||
            (!value.StartsWith("978") && !value.StartsWith("979"))) return false;
        return value.Select((c, i) => (c - '0') * (i % 2 == 0 ? 1 : 3)).Sum() % 10 == 0;
    }

    public static bool IsCoverPath(string? value) => string.IsNullOrWhiteSpace(value) ||
        (value.StartsWith("/images/books/", StringComparison.Ordinal) &&
         !value.Contains("..") && !value.Contains('\\') && !value.Contains('%') && !value.Contains('?') && !value.Contains('#') &&
         new[] { ".jpg", ".jpeg", ".png", ".webp" }.Contains(Path.GetExtension(value).ToLowerInvariant()));

    public static string NewSku() => "BU-" + Guid.NewGuid().ToString("N").ToUpperInvariant();
}
[AttributeUsage(AttributeTargets.Property)]
public sealed class Isbn13Attribute : ValidationAttribute
{
    public Isbn13Attribute() : base("ISBN phải là ISBN-13 hợp lệ hoặc để trống.") { }
    public override bool IsValid(object? value) => value is null || CatalogRules.IsIsbn13(value as string);
}
[AttributeUsage(AttributeTargets.Property)]
public sealed class CoverPathAttribute : ValidationAttribute
{
    public CoverPathAttribute() : base("Dùng đường dẫn /images/books/ với file JPG, PNG hoặc WebP.") { }
    public override bool IsValid(object? value) => value is null || CatalogRules.IsCoverPath(value as string);
}

