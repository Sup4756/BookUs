using BookUs.Frontend.Infrastructure;using BookUs.Frontend.Models;using Microsoft.AspNetCore.Mvc;using System.Text.Json.Nodes;
namespace BookUs.Frontend.Pages.Admin.Books;
public class IndexModel(ApiClient api):ApiPage(api)
{
    [BindProperty(SupportsGet=true)]public string? Q{get;set;}[BindProperty(SupportsGet=true)]public int? CategoryId{get;set;}[BindProperty(SupportsGet=true)]public string? Status{get;set;}="all";
    public List<Book> Books{get;set;}=[];public List<Category> Categories{get;set;}=[];public int TotalCount{get;set;}public int TotalBooks{get;set;}public int TotalOutOfStock{get;set;}public int TotalLowStock{get;set;}public int TotalDeleted{get;set;}
    public string? SuccessMessage=>TempData["Notice"] as string;public string? ErrorMessage=>TempData["Error"] as string;
    private async Task Load()
    {
        // shortcut: complete authorized result for the small demo catalog; add server filters before a large catalog.
        var all=new List<Book>();for(var page=1;;page++){var data=await Api.Get<PageData<Book>>("api/admin/books?"+ApiClient.Query(("q",Q),("page",page)));all.AddRange(data.Items);if(page*20L>=data.Total)break;}
        var authors=await Api.Get<List<Author>>("api/authors");var publishers=await Api.Get<List<Publisher>>("api/publishers");
        foreach(var book in all)
        {
            var detail=await Api.Get<JsonObject>($"api/admin/books/{book.Id}");book.CoverImageUrl=Api.Image(detail["coverImageUrl"]?.GetValue<string>());book.OriginalPrice=detail["originalPrice"]!.GetValue<decimal>();
            var ids=detail["selectedAuthorIds"].As<List<int>>();book.BookAuthors=authors.Where(x=>ids.Contains(x.Id)).Select(x=>new BookAuthor{AuthorId=x.Id,Author=x}).ToList();
            book.BookCategories=detail["selectedCategoryIds"].As<List<int>>().Select(id=>new BookCategory{CategoryId=id}).ToList();book.Publisher=publishers.Find(x=>x.Id==detail["publisherId"]?.GetValue<int>());
        }
        TotalBooks=all.Count(x=>!x.IsDeleted&&x.IsForSale);TotalDeleted=all.Count(x=>x.IsDeleted);TotalOutOfStock=all.Count(x=>!x.IsDeleted&&x.IsForSale&&x.StockQuantity==0);TotalLowStock=all.Count(x=>!x.IsDeleted&&x.IsForSale&&x.StockQuantity is >0 and <=10);
        Books=all.Where(x=>!CategoryId.HasValue||x.BookCategories.Any(c=>c.CategoryId==CategoryId)).Where(x=>Status switch{"active"=>!x.IsDeleted&&x.IsForSale&&x.StockQuantity>0,"out"=>!x.IsDeleted&&x.IsForSale&&x.StockQuantity==0,"low"=>!x.IsDeleted&&x.IsForSale&&x.StockQuantity is >0 and <=10,"deleted"=>x.IsDeleted,"paused"=>!x.IsDeleted&&!x.IsForSale,_=>true}).OrderByDescending(x=>x.Id).ToList();TotalCount=Books.Count;Categories=await Api.Get<List<Category>>("api/categories");
    }
    public async Task OnGetAsync(){await Load();Books=Books.Take(10).ToList();}
    public async Task<IActionResult> OnGetMoreAsync(int beforeId){if(beforeId<=0)return BadRequest();await Load();return Partial("_BookRows",Books.Where(x=>x.Id<beforeId).Take(10).ToList());}
    private async Task Visibility(int id,bool deleted){var current=await Api.Get<JsonObject>($"api/admin/books/{id}");await Api.Put($"api/admin/books/{id}/visibility",new{isDeleted=deleted,isForSale=current["isForSale"]!.GetValue<bool>()});}
    public Task<IActionResult> OnPostSoftDeleteAsync(int id)=>RunAsync(()=>Visibility(id,true),new{Q,Status});
    public Task<IActionResult> OnPostRestoreAsync(int id)=>RunAsync(()=>Visibility(id,false),new{Q,Status});
    public Task<IActionResult> OnPostDeletePermanentAsync(int id)=>RunAsync(async()=>{await Api.Put($"api/admin/books/{id}/visibility",new{isDeleted=true,isForSale=false});},new{Q,Status});
}
