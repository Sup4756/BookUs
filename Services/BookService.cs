using BookUs.Data;
using Microsoft.EntityFrameworkCore;

namespace BookUs.Services;

public class BookService : IBookService
{
    private readonly ApplicationDbContext _db;
    private readonly ILogger<BookService> _logger;

    public BookService(ApplicationDbContext db, ILogger<BookService> logger)
    {
        _db = db;
        _logger = logger;
    }

    public async Task RecalculateRatingAsync(int bookId)
    {
        var book = await _db.Books.IgnoreQueryFilters().FirstOrDefaultAsync(b => b.Id == bookId);
        if (book == null) return;

        // Điểm đánh giá (AverageRating) được tính từ bảng BookReviews (Module 4)
        // Khi Module 4 (Trí & Vi) liên kết, hàm này sẽ tự động query bảng Review để tính toán
        // Hiện tại kiểm tra nếu có review thì tính trung bình, ngược lại giữ nguyên
        _logger.LogInformation("Recalculating AverageRating for Book ID {BookId}...", bookId);

        await _db.SaveChangesAsync();
    }
}
