using System.Data;
using BookUs.Data;
using BookUs.Models;
using BookUs.Security;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace BookUs.Services;

public sealed class ModerationService(ApplicationDbContext db, CurrentActor actor, IBookService books, PermissionAccess access)
{
    private static readonly string[] Reasons = ["Spam", "Abuse", "Hate", "Spoiler", "Other"];

    public async Task SubmitAsync(int bookId, string kind, long targetId, string reasonCode, string? description)
    {
        var user = await actor.RequireUserAsync();
        if (!Reasons.Contains(reasonCode) || description?.Trim().Length > 1000)
            throw new BusinessException("Chọn lý do hợp lệ; mô tả tối đa 1000 ký tự.");
        long? reviewId = null;
        long? commentId = null;
        if (kind == "review" && await db.BookReviews.AnyAsync(x => x.Id == targetId && x.BookId == bookId && !x.IsHidden && !x.IsDeleted))
            reviewId = targetId;
        else if (kind == "comment" && await db.Comments.AnyAsync(x => x.Id == targetId && !x.IsHidden && !x.IsDeleted &&
            db.BookReviews.Any(r => r.Id == x.ReviewId && r.BookId == bookId && !r.IsHidden && !r.IsDeleted) &&
            (x.ParentCommentId == null || db.Comments.Any(p => p.Id == x.ParentCommentId && !p.IsHidden && !p.IsDeleted))))
            commentId = targetId;
        else throw new BusinessException("Nội dung báo cáo không còn hiển thị.");
        if(commentId is not null&&await db.Comments.AnyAsync(x=>x.Id==commentId&&x.UserId==user.Id))
            throw new BusinessException("Bạn không thể báo cáo bình luận của chính mình.","self_report_not_allowed");
        if (!await db.Books.AnyAsync(x => x.Id == bookId)) throw new BusinessException("Sách không còn hiển thị.");
        db.ModerationReports.Add(new ModerationReport { ReporterUserId = user.Id, ReviewId = reviewId,
            CommentId = commentId, ReasonCode = reasonCode, Description = description?.Trim() });
        await db.SaveChangesAsync();
    }

    public async Task<List<ModerationReport>> MyReportsAsync()
    {
        var user = await actor.RequireUserAsync();
        return await db.ModerationReports.AsNoTracking().Where(x => x.ReporterUserId == user.Id)
            .OrderByDescending(x => x.Id).Take(100).ToListAsync();
    }

    public async Task<List<ModerationReport>> QueueAsync(string? status, string? kind)
    {
        var user = await actor.RequireUserAsync();
        if (!await access.HasAsync(user.Id, Permissions.Queue))
            throw new UnauthorizedAccessException();
        var query = db.ModerationReports.AsNoTracking().AsQueryable();
        if (!string.IsNullOrEmpty(status)) query = query.Where(x => x.Status == status);
        if (kind == "review") query = query.Where(x => x.ReviewId != null);
        if (kind == "comment") query = query.Where(x => x.CommentId != null);
        return await query.OrderByDescending(x => x.Id).Take(100).ToListAsync();
    }

    public async Task DecideAsync(long reportId, int version, string decision, string reason)
    {
        var user = await actor.RequirePermissionAsync(Permissions.Queue);
        var moderator = await access.HasAsync(user.Id, Permissions.Reports);
        var admin = await access.HasAsync(user.Id, Permissions.Escalated);
        if (!moderator && !admin) throw new UnauthorizedAccessException();
        if (string.IsNullOrWhiteSpace(reason) || reason.Trim().Length > 1000)
            throw new BusinessException("Nhập lý do xử lý, tối đa 1000 ký tự.");
        if (decision is not ("close" or "hide" or "delete" or "escalate"))
            throw new BusinessException("Kết quả xử lý không hợp lệ.");
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var report = await db.ModerationReports.SingleOrDefaultAsync(x => x.Id == reportId)
            ?? throw new KeyNotFoundException();
        if (report.Version != version) throw new ConflictException("Báo cáo đã thay đổi; tải lại hàng đợi.","stale_version");
        if (report.Status == "Escalated")
        {
            if (!admin || decision == "escalate") throw new UnauthorizedAccessException();
        }
        else if (report.Status == "Pending")
        {
            if (!moderator) throw new UnauthorizedAccessException();
        }
        else throw new ConflictException("Báo cáo đã được xử lý.","report_already_resolved");
        var from = report.Status;
        if (decision is "hide" or "delete")
        {
            if (report.ReviewId is long reviewId)
            {
                var review = await db.BookReviews.SingleAsync(x => x.Id == reviewId);
                if (decision == "hide") review.IsHidden = true;
                else { review.IsHidden = true; review.IsDeleted = true; review.DeletedAt = DateTime.UtcNow; review.DeletedByUserId = user.Id; }
                await db.SaveChangesAsync();
                await books.RecalculateRatingAsync(review.BookId);
            }
            else if (report.CommentId is long commentId)
            {
                var comment = await db.Comments.SingleAsync(x => x.Id == commentId);
                if (decision == "hide") comment.IsHidden = true;
                else { comment.IsHidden = true; comment.IsDeleted = true; comment.DeletedAt = DateTime.UtcNow; comment.DeletedByUserId = user.Id; }
                comment.UpdatedAt = DateTime.UtcNow;
            }
        }
        report.Status = decision == "escalate" ? "Escalated" : decision == "close" ? "ClosedNoViolation" : "Resolved";
        report.AssignedToUserId = decision == "escalate" ? null : user.Id;
        report.ResolvedAt = decision == "escalate" ? null : DateTime.UtcNow;
        report.Version++;
        db.ModerationActions.Add(new ModerationAction { ReportId = report.Id, ActorUserId = user.Id,
            Action = decision, FromStatus = from, ToStatus = report.Status, Reason = reason.Trim() });
        await db.SaveChangesAsync();
        await tx.CommitAsync();
    }
}
