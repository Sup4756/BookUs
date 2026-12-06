using System.Diagnostics.CodeAnalysis;

namespace BookUs.Services;

/// <summary>
/// Hệ thống chưa có đăng nhập (Module 1), nên mỗi trình duyệt được cấp một "CustomerToken" ngẫu nhiên
/// lưu trong cookie. Giỏ hàng và đơn hàng gắn với token này.
/// Khi có tài khoản: thêm UserId và gộp giỏ/đơn theo user.
/// </summary>
public interface ICustomerTokenProvider
{
    /// <summary>Đọc token hiện có (không tạo mới, không ghi cookie). Null nếu khách chưa có token.</summary>
    string? Peek();

    /// <summary>Lấy token hiện có hoặc tạo mới + ghi cookie. Chỉ gọi trong request có thể ghi response.</summary>
    string GetOrCreate();
}

public class CustomerTokenProvider : ICustomerTokenProvider
{
    public const string CookieName = "bookus_cid";
    private const string ItemKey = "BookUs.CustomerToken";

    private readonly IHttpContextAccessor _accessor;

    public CustomerTokenProvider(IHttpContextAccessor accessor) => _accessor = accessor;

    public string? Peek()
    {
        var ctx = _accessor.HttpContext;
        if (ctx == null) return null;

        // Token vừa được tạo trong chính request này (cookie chưa quay về từ trình duyệt)
        if (ctx.Items.TryGetValue(ItemKey, out var cached) && cached is string fromItems)
            return fromItems;

        var cookie = ctx.Request.Cookies[CookieName];
        return IsValid(cookie) ? cookie : null;
    }

    public string GetOrCreate()
    {
        var existing = Peek();
        if (existing != null) return existing;

        var ctx = _accessor.HttpContext
                  ?? throw new InvalidOperationException("Không có HttpContext để tạo CustomerToken.");

        var token = Guid.NewGuid().ToString("N");
        ctx.Response.Cookies.Append(CookieName, token, new CookieOptions
        {
            HttpOnly = true,
            IsEssential = true,
            SameSite = SameSiteMode.Lax,
            Secure = ctx.Request.IsHttps,
            Expires = DateTimeOffset.UtcNow.AddDays(365)
        });
        ctx.Items[ItemKey] = token;
        return token;
    }

    /// <summary>Chỉ chấp nhận token dạng chữ-số/gạch ngang, 16–64 ký tự (khớp cột MaxLength(64)).</summary>
    public static bool IsValid([NotNullWhen(true)] string? value) =>
        !string.IsNullOrEmpty(value)
        && value.Length is >= 16 and <= 64
        && value.All(c => char.IsAsciiLetterOrDigit(c) || c == '-');
}
