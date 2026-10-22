namespace BookUs.Services;

public interface IBookService
{
    /// <summary>
    /// Tính toán lại điểm trung bình (AverageRating) và lượt đánh giá (ReviewCount) cho cuốn sách
    /// Tự động cập nhật vào thực thể Book khi có bài đánh giá mới được thêm/sửa/xóa (Quy tắc BR2.3)
    /// </summary>
    Task RecalculateRatingAsync(int bookId);
}
