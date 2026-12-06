namespace BookUs.Services;

/// <summary>Nghiệp vụ giỏ hàng. Mọi hàm nhận customerToken (xem <see cref="ICustomerTokenProvider"/>).</summary>
public interface ICartService
{
    /// <summary>Giỏ hiện tại kèm giá/tồn kho mới nhất và tiền đã tính. Chưa có giỏ → giỏ trống.</summary>
    Task<CartView> GetCartAsync(string customerToken);

    /// <summary>Tổng số cuốn trong giỏ (cho badge trên header).</summary>
    Task<int> GetItemCountAsync(string customerToken);

    /// <summary>Thêm sách vào giỏ (cộng dồn nếu đã có). Chặn: số lượng &lt; 1, sách không tồn tại/đã xóa, hết hàng, vượt tồn kho.</summary>
    Task<ServiceResult> AddAsync(string customerToken, int bookId, int quantity);

    /// <summary>Đặt số lượng mới (tuyệt đối) cho một dòng. Chặn: &lt; 1, vượt tồn kho, dòng không có trong giỏ.</summary>
    Task<ServiceResult> UpdateQuantityAsync(string customerToken, int bookId, int quantity);

    Task<ServiceResult> RemoveAsync(string customerToken, int bookId);
    Task<ServiceResult> ClearAsync(string customerToken);

    /// <summary>Áp mã giảm giá cho giỏ. Chặn: tính năng tắt, mã trống/không tồn tại/hết hạn/hết lượt/chưa đủ đơn tối thiểu.</summary>
    Task<ServiceResult> ApplyVoucherAsync(string customerToken, string? code);
    Task<ServiceResult> RemoveVoucherAsync(string customerToken);
}
