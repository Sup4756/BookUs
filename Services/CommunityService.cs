using BookUs.Data;
using BookUs.Models;
using BookUs.Security;
using Microsoft.EntityFrameworkCore;

namespace BookUs.Services;

public sealed class CommunityService(ApplicationDbContext db, CurrentActor actor)
{
    public async Task SetLikeAsync(int bookId, string kind, long targetId, bool liked)
    {
        var user = await actor.RequireUserAsync();
        if (kind == "book")
        {
            if (targetId != bookId || !await db.Books.AnyAsync(x => x.Id == bookId)) throw new InvalidOperationException("Sách không còn hiển thị.");
            if (!liked) { await db.BookLikes.Where(x => x.BookId == bookId && x.UserId == user.Id).ExecuteDeleteAsync(); return; }
            if (await db.BookLikes.AnyAsync(x => x.BookId == bookId && x.UserId == user.Id)) return;
            var like = new BookLike { BookId = bookId, UserId = user.Id };
            db.BookLikes.Add(like);
            await SaveLikeAsync(() => db.BookLikes.AnyAsync(x => x.BookId == bookId && x.UserId == user.Id), like);
            return;
        }
        if (kind == "review")
        {
            if (!await db.BookReviews.AnyAsync(x => x.Id == targetId && x.BookId == bookId && !x.IsHidden && !x.IsDeleted &&
                db.Books.Any(b => b.Id == x.BookId))) throw new InvalidOperationException("Đánh giá không còn hiển thị.");
            if (!liked) { await db.ReviewLikes.Where(x => x.ReviewId == targetId && x.UserId == user.Id).ExecuteDeleteAsync(); return; }
            if (await db.ReviewLikes.AnyAsync(x => x.ReviewId == targetId && x.UserId == user.Id)) return;
            var like = new ReviewLike { ReviewId = targetId, UserId = user.Id };
            db.ReviewLikes.Add(like);
            await SaveLikeAsync(() => db.ReviewLikes.AnyAsync(x => x.ReviewId == targetId && x.UserId == user.Id), like);
            return;
        }
        if (kind == "comment")
        {
            if (!await db.Comments.AnyAsync(x => x.Id == targetId && !x.IsHidden && !x.IsDeleted &&
                db.BookReviews.Any(r => r.Id == x.ReviewId && r.BookId == bookId && !r.IsHidden && !r.IsDeleted) &&
                db.Books.Any(b => b.Id == bookId) &&
                (x.ParentCommentId == null || db.Comments.Any(p => p.Id == x.ParentCommentId && !p.IsHidden && !p.IsDeleted))))
                throw new InvalidOperationException("Bình luận không còn hiển thị.");
            if (!liked) { await db.CommentLikes.Where(x => x.CommentId == targetId && x.UserId == user.Id).ExecuteDeleteAsync(); return; }
            if (await db.CommentLikes.AnyAsync(x => x.CommentId == targetId && x.UserId == user.Id)) return;
            var like = new CommentLike { CommentId = targetId, UserId = user.Id };
            db.CommentLikes.Add(like);
            await SaveLikeAsync(() => db.CommentLikes.AnyAsync(x => x.CommentId == targetId && x.UserId == user.Id), like);
            return;
        }
        throw new InvalidOperationException("Loại lượt thích không hợp lệ.");
    }

    private async Task SaveLikeAsync(Func<Task<bool>> exists, object like)
    {
        try { await db.SaveChangesAsync(); }
        catch (DbUpdateException)
        {
            db.Entry(like).State = EntityState.Detached;
            if (!await exists()) throw;
        }
    }

    public async Task AddCommentAsync(int bookId, long reviewId, long? replyToCommentId, string content)
    {
        var user = await actor.RequireUserAsync();
        content = ValidateContent(content);
        if (!await db.BookReviews.AnyAsync(x => x.Id == reviewId && x.BookId == bookId && !x.IsHidden && !x.IsDeleted) ||
            !await db.Books.AnyAsync(x => x.Id == bookId)) throw new InvalidOperationException("Đánh giá không còn hiển thị.");
        long? parentId = null;
        string? replyToUserId = null;
        if (replyToCommentId is not null)
        {
            var target = await db.Comments.SingleOrDefaultAsync(x => x.Id == replyToCommentId && x.ReviewId == reviewId && !x.IsHidden && !x.IsDeleted)
                ?? throw new InvalidOperationException("Bình luận được trả lời không còn hiển thị.");
            parentId = target.ParentCommentId ?? target.Id;
            var rootVisible = await db.Comments.AnyAsync(x => x.Id == parentId && x.ReviewId == reviewId && x.ParentCommentId == null && !x.IsHidden && !x.IsDeleted);
            if (!rootVisible) throw new InvalidOperationException("Bình luận gốc không còn hiển thị.");
            replyToUserId = target.UserId;
        }
        db.Comments.Add(new BookComment { UserId = user.Id, ReviewId = reviewId, ParentCommentId = parentId,
            ReplyToUserId = replyToUserId, Content = content });
        await db.SaveChangesAsync();
    }

    public async Task EditCommentAsync(int bookId, long commentId, string content)
    {
        var user = await actor.RequireUserAsync();
        content = ValidateContent(content);
        var comment = await db.Comments.SingleOrDefaultAsync(x => x.Id == commentId && x.UserId == user.Id)
            ?? throw new UnauthorizedAccessException();
        if (comment.IsDeleted || !await db.BookReviews.AnyAsync(x => x.Id == comment.ReviewId && x.BookId == bookId && !x.IsDeleted))
            throw new InvalidOperationException("Bình luận không còn có thể sửa.");
        comment.Content = content;
        comment.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
    }

    public async Task DeleteCommentAsync(int bookId, long commentId)
    {
        var user = await actor.RequireUserAsync();
        var comment = await db.Comments.SingleOrDefaultAsync(x => x.Id == commentId && x.UserId == user.Id)
            ?? throw new UnauthorizedAccessException();
        if (!await db.BookReviews.AnyAsync(x => x.Id == comment.ReviewId && x.BookId == bookId))
            throw new UnauthorizedAccessException();
        if (comment.IsDeleted) return;
        comment.IsDeleted = true;
        comment.DeletedByUserId = user.Id;
        comment.DeletedAt = DateTime.UtcNow;
        comment.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
    }

    private static string ValidateContent(string content)
    {
        if (string.IsNullOrWhiteSpace(content) || content.Trim().Length > 2000)
            throw new InvalidOperationException("Nhập nội dung bình luận, tối đa 2000 ký tự.");
        return content.Trim();
    }
}
