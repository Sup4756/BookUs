using BookUs.Frontend.Infrastructure;using BookUs.Frontend.Models;using Microsoft.AspNetCore.Mvc;using System.Text.Json.Nodes;
namespace BookUs.Frontend.Pages.Books;
public class DetailsModel(ApiClient api):ApiPage(api)
{
    public Book Book{get;set;}=new();public List<Book> RelatedBooks{get;set;}=[];public List<BookReview> Reviews{get;set;}=[];public List<Comment> Comments{get;set;}=[];
    public Dictionary<string,string> Names{get;set;}=[];public Dictionary<long,int> ReviewLikeCounts{get;set;}=[];public Dictionary<long,int> CommentLikeCounts{get;set;}=[];
    public HashSet<long> LikedReviews{get;set;}=[];public HashSet<long> LikedComments{get;set;}=[];
    public int BookLikes{get;set;}public bool BookLiked{get;set;}
    public string? ViewerId=>Api.UserId;public BookReview? OwnReview{get;set;}public bool CanReview{get;set;}
    [BindProperty]public int Qty{get;set;}=1;
    [BindProperty(SupportsGet=true)]public int ReviewPage{get;set;}=1;public int ReviewPages{get;set;}=1;
    public async Task OnGetAsync(int id)
    {
        Book=ViewDataMapper.Book(await Api.Get<JsonObject>($"api/books/{id}"),Api);
        var result=await Api.Get<JsonObject>($"api/books/{id}/reviews?page={ReviewPage}");ReviewPages=Math.Max(1,(int)Math.Ceiling(result["total"]!.GetValue<int>()/20d));Reviews=result["items"].As<List<BookReview>>();Comments=result["comments"].As<List<Comment>>();
        BookLikes=result["bookLikes"]!.GetValue<int>();BookLiked=result["bookLiked"]!.GetValue<bool>();
        foreach(var r in result["items"]!.AsArray()){Names[r!["userId"]!.GetValue<string>()]=r["displayName"]!.GetValue<string>();ReviewLikeCounts[r["id"]!.GetValue<long>()]=r["likes"]!.GetValue<int>();if(r["liked"]!.GetValue<bool>())LikedReviews.Add(r["id"]!.GetValue<long>());}
        foreach(var c in result["comments"]!.AsArray()){CommentLikeCounts[c!["id"]!.GetValue<long>()]=c["likes"]!.GetValue<int>();Names[c["userId"]!.GetValue<string>()]=c["displayName"]!.GetValue<string>();if(c["liked"]!.GetValue<bool>())LikedComments.Add(c["id"]!.GetValue<long>());}
        if(ViewerId is not null)
        {
            try{OwnReview=await Api.Get<BookReview>($"api/books/{id}/review");OwnReview.UserId=ViewerId;CanReview=true;}catch(ApiFault e)when(e.Status==404){}
            // Eligibility is only presentation; the review API independently enforces the completed purchase.
            for(var page=1;!CanReview;page++)
            {
                var orders=await Api.Get<PageData<Order>>($"api/orders?page={page}");
                foreach(var order in orders.Items.Where(o=>o.OrderStatus=="Completed"))if((await Api.Get<JsonObject>($"api/orders/{order.Id}"))["order"]!["items"]!.AsArray().Any(x=>x!["bookId"]!.GetValue<int>()==id)){CanReview=true;break;}
                if(page*20L>=orders.Total)break;
            }
        }
    }
    public async Task<IActionResult> OnPostAddToCartAsync(int id){if(!Api.CanShop)return Forbid();return await RunAsync(async()=>{await Api.Put("api/cart/items",new{bookId=id,quantity=Qty,add=true});},new{id});}
    public async Task<IActionResult> OnPostBuyNowAsync(int id)
    {
        if(!Api.CanShop)return Forbid();
        try{var cart=await Api.Get<CartView>("api/cart");if(!cart.Items.Any(x=>x.BookId==id))await Api.Put("api/cart/items",new{bookId=id,quantity=Qty,add=false});return RedirectToPage("/Cart");}
        catch(ApiFault e)when(e.Status is 400 or 409){TempData["Error"]=e.Message;return RedirectToPage(new{id});}
    }
    private async Task<IActionResult> ReviewAction(Func<Task> action,object route,string fragment="reader-reviews")
    {var result=await RunAsync(action,route);if(result is RedirectToPageResult redirect)redirect.Fragment=fragment;return result;}
    public Task<IActionResult> OnPostReviewAsync(int id,int rating,string content)=>ReviewAction(async()=>{await Api.Put($"api/books/{id}/review",new{rating,content});},new{id});
    public Task<IActionResult> OnPostDeleteReviewAsync(int id)=>ReviewAction(async()=>{await Api.Delete($"api/books/{id}/review");},new{id});
    public Task<IActionResult> OnPostLikeAsync(int id,string kind,long targetId,bool liked)=>ReviewAction(async()=>{await Api.Put($"api/books/{id}/likes/{kind}/{targetId}",new{liked});},new{id,reviewPage=ReviewPage},kind=="comment"?$"comment-{targetId}":kind=="review"?$"review-{targetId}":"book-likes");
    public Task<IActionResult> OnPostCommentAsync(int id,long reviewId,long? replyToCommentId,string content)=>ReviewAction(async()=>{await Api.Post($"api/books/{id}/comments",new{reviewId,replyToCommentId,content});},new{id,reviewPage=ReviewPage},$"review-{reviewId}");
    public Task<IActionResult> OnPostEditCommentAsync(int id,long commentId,string content)=>ReviewAction(async()=>{await Api.Put($"api/books/{id}/comments/{commentId}",new{content});},new{id,reviewPage=ReviewPage},$"comment-{commentId}");
    public Task<IActionResult> OnPostDeleteCommentAsync(int id,long commentId)=>ReviewAction(async()=>{await Api.Delete($"api/books/{id}/comments/{commentId}");},new{id,reviewPage=ReviewPage});
    public Task<IActionResult> OnPostReportAsync(int id,string kind,long targetId,string reasonCode,string? description)=>ReviewAction(async()=>{await Api.Post("api/reports",new{bookId=id,kind,targetId,reasonCode,description});},new{id});
}
