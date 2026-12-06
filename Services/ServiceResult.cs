namespace BookUs.Services;

/// <summary>Kết quả của một thao tác giỏ hàng / đơn hàng: thành công hay không + thông báo hiển thị cho khách.</summary>
public record ServiceResult(bool Success, string Message)
{
    public static ServiceResult Ok(string message) => new(true, message);
    public static ServiceResult Fail(string message) => new(false, message);
}
