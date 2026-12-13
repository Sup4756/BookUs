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

        var ratings = await _db.BookReviews
            .Where(r => r.BookId == bookId && !r.IsHidden && !r.IsDeleted)
            .Select(r => r.Rating).ToListAsync();
        var average = ratings.Count == 0 ? 0m : Math.Round((decimal)ratings.Average(), 2, MidpointRounding.AwayFromZero);
        await _db.Books.IgnoreQueryFilters().Where(b => b.Id == bookId)
            .ExecuteUpdateAsync(s => s.SetProperty(b => b.AverageRating, average)
                .SetProperty(b => b.ReviewCount, ratings.Count));
        book.AverageRating = average;
        book.ReviewCount = ratings.Count;
        _db.Entry(book).State = EntityState.Unchanged;
    }
}
