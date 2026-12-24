using BookUs.Backend.Contracts;
using BookUs.Models;
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using BookUs.Data;
using BookUs.Security;
using BookUs.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
namespace BookUs.Backend.Controllers;
[ApiController,Route("api")]
public sealed class CommunityController(ApplicationDbContext db,ReviewService reviews,CommunityService community,ModerationService moderation):ControllerBase
{
    public sealed record ReviewInput([Range(1,5)]int Rating,[Required,MaxLength(5000)]string Content);
    public sealed record CommentInput(long ReviewId,long? ReplyToCommentId,[Required,MaxLength(2000)]string Content);
    public sealed record ContentInput([Required,MaxLength(2000)]string Content);
    public sealed record LikeInput(bool Liked);
    public sealed record ReportInput(int BookId,[Required]string Kind,long TargetId,[Required]string ReasonCode,[MaxLength(1000)]string? Description);
    public sealed record Decision(int Version,[Required]string Action,[Required,MaxLength(1000)]string Reason);
    [AllowAnonymous,HttpGet("books/{id:int}/reviews")]
    [ProducesResponseType(typeof(ReviewsResponse),200)]
    public async Task<object> Get(int id,int page=1)
    {
        if(!await db.Books.AnyAsync(x=>x.Id==id))throw new KeyNotFoundException();
        var viewer=User.FindFirstValue("sub");
        var query=db.BookReviews.AsNoTracking().Where(x=>x.BookId==id&&!x.IsHidden&&!x.IsDeleted);var total=await query.CountAsync();
        var items=await query.OrderByDescending(x=>x.Id).Skip(Pagination.Offset(page)).Take(20).Select(x=>new
            {x.Id,x.UserId,x.Rating,x.Content,x.CreatedAt,verifiedPurchase=x.VerifiedOrderItemId>0,
             displayName=db.UserProfiles.Where(p=>p.UserId==x.UserId).Select(p=>p.DisplayName).FirstOrDefault()??"Độc giả",
             likes=db.ReviewLikes.Count(l=>l.ReviewId==x.Id),liked=viewer!=null&&db.ReviewLikes.Any(l=>l.ReviewId==x.Id&&l.UserId==viewer)}).ToListAsync();
        var ids=items.Select(x=>x.Id).ToArray();
        var comments=await db.Comments.AsNoTracking().Where(x=>ids.Contains(x.ReviewId)&&!x.IsHidden&&!x.IsDeleted&&
            (x.ParentCommentId==null||db.Comments.Any(p=>p.Id==x.ParentCommentId&&!p.IsHidden&&!p.IsDeleted)))
            .OrderBy(x=>x.Id).Select(x=>new {x.Id,x.ReviewId,x.UserId,x.ParentCommentId,x.ReplyToUserId,x.Content,x.CreatedAt,
                displayName=db.UserProfiles.Where(p=>p.UserId==x.UserId).Select(p=>p.DisplayName).FirstOrDefault()??"Độc giả",
                likes=db.CommentLikes.Count(l=>l.CommentId==x.Id),liked=viewer!=null&&db.CommentLikes.Any(l=>l.CommentId==x.Id&&l.UserId==viewer)}).ToListAsync();
        return new {total,items,comments,bookLikes=await db.BookLikes.CountAsync(x=>x.BookId==id),bookLiked=viewer!=null&&await db.BookLikes.AnyAsync(x=>x.BookId==id&&x.UserId==viewer)};
    }
    [Authorize,HttpPut("books/{id:int}/review")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Save(int id,ReviewInput input){await reviews.SaveAsync(id,input.Rating,input.Content);return NoContent();}
    [Authorize,HttpGet("books/{id:int}/review")]
    [ProducesResponseType(typeof(OwnReviewResponse),200)]
    public async Task<IActionResult> OwnReview(int id,[FromServices]CurrentActor actor)
    {
        var user=await actor.RequireUserAsync();
        var review=await db.BookReviews.AsNoTracking().Where(x=>x.BookId==id&&x.UserId==user.Id)
            .Select(x=>new {x.Id,x.Rating,x.Content,x.IsHidden,x.IsDeleted,x.CreatedAt,x.UpdatedAt}).SingleOrDefaultAsync();
        if(review is null)
            return new ObjectResult(ApiProblem.Create(HttpContext,404)){StatusCode=404,ContentTypes={"application/problem+json"}};
        return Ok(review);
    }
    [Authorize,HttpDelete("books/{id:int}/review")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(int id){await reviews.DeleteAsync(id);return NoContent();}
    [Authorize,HttpPut("books/{id:int}/likes/{kind}/{targetId:long}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Like(int id,string kind,long targetId,LikeInput input){await community.SetLikeAsync(id,kind,targetId,input.Liked);return NoContent();}
    [Authorize,HttpPost("books/{id:int}/comments")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> AddComment(int id,CommentInput input){await community.AddCommentAsync(id,input.ReviewId,input.ReplyToCommentId,input.Content);return NoContent();}
    [Authorize,HttpPut("books/{id:int}/comments/{commentId:long}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> EditComment(int id,long commentId,ContentInput input){await community.EditCommentAsync(id,commentId,input.Content);return NoContent();}
    [Authorize,HttpDelete("books/{id:int}/comments/{commentId:long}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteComment(int id,long commentId){await community.DeleteCommentAsync(id,commentId);return NoContent();}
    [Authorize,HttpPost("reports")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Report(ReportInput input){await moderation.SubmitAsync(input.BookId,input.Kind,input.TargetId,input.ReasonCode,input.Description);return NoContent();}
    [Authorize,HttpGet("reports")]
    [ProducesResponseType(typeof(ReportResponse[]),200)]
    public async Task<object> MyReports()=>await moderation.MyReportsAsync();
    [Authorize(Policy=Permissions.Queue),HttpGet("moderation/reports")]
    [ProducesResponseType(typeof(ReportResponse[]),200)]
    public async Task<object> Queue(string? status=null,string? kind=null)=>await moderation.QueueAsync(status,kind);
    [Authorize(Policy=Permissions.Queue),HttpGet("moderation/reports/{id:long}")]
    [ProducesResponseType(typeof(ModerationDetailsResponse),200)]
    public async Task<object> ReportDetails(long id)
    {
        var r=await db.ModerationReports.AsNoTracking().SingleOrDefaultAsync(x=>x.Id==id)??throw new KeyNotFoundException();
        var review=r.ReviewId is null?null:await db.BookReviews.AsNoTracking().Where(x=>x.Id==r.ReviewId).Select(x=>new {x.Id,x.Content,x.IsHidden,x.IsDeleted}).SingleAsync();
        var comment=r.CommentId is null?null:await db.Comments.AsNoTracking().Where(x=>x.Id==r.CommentId).Select(x=>new {x.Id,x.Content,x.IsHidden,x.IsDeleted}).SingleAsync();
        return new {report=r,review,comment,actions=await db.ModerationActions.Where(x=>x.ReportId==id).OrderBy(x=>x.Id).ToListAsync()};
    }
    [Authorize(Policy=Permissions.Queue),HttpPost("moderation/reports/{id:long}/decision")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Decide(long id,Decision input){await moderation.DecideAsync(id,input.Version,input.Action,input.Reason);return NoContent();}
}
