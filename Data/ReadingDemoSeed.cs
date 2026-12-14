using System.Security.Claims;
using BookUs.Models;
using BookUs.Services;
using Microsoft.EntityFrameworkCore;
namespace BookUs.Data;

public static partial class SeedData
{
    // Explicitly opt-in, isolated local demo DB, trusted current account only.
    // No account creation, fake principal, purchase, or automatic moderation.
    public static bool CanSeedReadingDemo(ApplicationDbContext db, IHostEnvironment env, IConfiguration config) =>
        env.IsDevelopment() && config.GetValue<bool>("Module4:EnableDemoSeed") && db.Database.IsSqlite()
        && string.Equals(Path.GetFileName(db.Database.GetDbConnection().DataSource), "bookus-module4-demo.db", StringComparison.OrdinalIgnoreCase);

    public static async Task SeedReadingDemoAsync(ApplicationDbContext db, ClaimsPrincipal user, IHostEnvironment env, IConfiguration config)
    {
        var uid = ReadingAccess.UserId(user);
        if (uid == null || !CanSeedReadingDemo(db, env, config)) throw new InvalidOperationException("Demo chỉ dành cho tài khoản thật trong database demo Development.");
        var ids = await db.Books.OrderBy(x => x.Id).Select(x => x.Id).Take(3).ToListAsync();
        await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        for (var i = 0; i < ids.Count; i++)
        {
            var id = ids[i];
            if (!await db.BookshelfEntries.AnyAsync(x => x.UserId == uid && x.BookId == id))
                db.BookshelfEntries.Add(new BookshelfEntry { UserId = uid, BookId = id, Status = (ReadingStatus)i });
        }
        if (ids.Count > 0)
        {
            var id = ids[0];
            if (!await db.BookReviews.AnyAsync(x => x.UserId == uid && x.BookId == id))
                db.BookReviews.Add(new BookReview { UserId = uid, BookId = id, Rating = 4, Body = "[Demo] Cuốn sách mang đến nhiều góc nhìn thú vị cho người đọc." });
            var bytes = System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes("mtri-demo-quote:" + uid));
            var key = new Guid(bytes.AsSpan(0, 16));
            if (!await db.BookQuotes.AnyAsync(x => x.UserId == uid && x.SubmissionKey == key))
                db.BookQuotes.Add(new BookQuote { UserId = uid, BookId = id, SubmissionKey = key, Body = "[Demo] Đây là nội dung minh họa Quote Card, không phải trích dẫn nguyên văn từ sách." });
        }
        await db.SaveChangesAsync(); await tx.CommitAsync();
    }
}
