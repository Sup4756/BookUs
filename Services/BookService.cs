using BookUs.Data;
using BookUs.Models;
using Microsoft.EntityFrameworkCore;
namespace BookUs.Services;
public class BookService(ApplicationDbContext db) : IBookService
{
    public async Task RecalculateRatingAsync(int bookId)
    {
        var book = await db.Books.IgnoreQueryFilters().FirstOrDefaultAsync(b => b.Id == bookId);
        if (book == null) return;
        var values = await db.BookReviews.Where(r => r.BookId == bookId && !r.IsDeleted && r.Status == ModerationStatus.Approved).Select(r => r.Rating).ToListAsync();
        book.ReviewCount = values.Count;
        book.AverageRating = values.Count == 0 ? 0 : Math.Round((decimal)values.Average(), 2);
        await db.SaveChangesAsync();
    }
}
