using System.Data;
using BookUs.Data;
using BookUs.Models;
using BookUs.Security;
using Microsoft.EntityFrameworkCore;
namespace BookUs.Services;

public class ReviewService(ApplicationDbContext db, CurrentActor actor, IBookService books)
{
    public async Task SaveAsync(int bookId, int rating, string content)
    {
        var user = await actor.RequireUserAsync();
        if (rating is < 1 or > 5 || string.IsNullOrWhiteSpace(content) || content.Trim().Length > 5000)
            throw new InvalidOperationException("Chọn 1–5 sao và nhập nội dung (tối đa 5000 ký tự).");
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        if (!await db.Books.AnyAsync(x => x.Id == bookId)) throw new InvalidOperationException("Sách không còn hiển thị.");
        var item = await db.OrderItems.Where(x => x.BookId == bookId && x.Order.UserId == user.Id && x.Order.OrderStatus == "Completed")
            .Select(x => x.Id).FirstOrDefaultAsync();
        if (item == 0) throw new InvalidOperationException("Cần có đơn Hoàn tất chứa sách này để viết đánh giá.");
        var review = await db.BookReviews.SingleOrDefaultAsync(x => x.BookId == bookId && x.UserId == user.Id);
        if (review is null)
        {
            review = new BookReview { BookId = bookId, UserId = user.Id, VerifiedOrderItemId = item };
            db.BookReviews.Add(review);
        }
        review.Rating = rating; review.Content = content.Trim(); review.IsDeleted = false;
        review.DeletedAt = null; review.DeletedByUserId = null; review.UpdatedAt = DateTime.UtcNow;
        // IsHidden is retained so editing/restoring cannot bypass moderation.
        await db.SaveChangesAsync();
        await books.RecalculateRatingAsync(bookId);
        await tx.CommitAsync();
    }

    public async Task DeleteAsync(int bookId)
    {
        var user = await actor.RequireUserAsync();
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var review = await db.BookReviews.SingleOrDefaultAsync(x => x.BookId == bookId && x.UserId == user.Id)
            ?? throw new InvalidOperationException("Bạn chưa có đánh giá để xóa.");
        review.IsDeleted = true; review.DeletedByUserId = user.Id; review.DeletedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
        await books.RecalculateRatingAsync(bookId);
        await tx.CommitAsync();
    }
}

