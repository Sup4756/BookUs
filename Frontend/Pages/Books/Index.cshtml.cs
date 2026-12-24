using BookUs.Frontend.Infrastructure;using BookUs.Frontend.Models;using Microsoft.AspNetCore.Mvc;using System.Text.Json.Nodes;
namespace BookUs.Frontend.Pages.Books;
public class IndexModel(ApiClient api):ApiPage(api)
{
    public const int PageSize=12;
    [BindProperty(SupportsGet=true)]public string? Q{get;set;}
    [BindProperty(SupportsGet=true)]public int? CategoryId{get;set;}
    [BindProperty(SupportsGet=true)]public int? AuthorId{get;set;}
    [BindProperty(SupportsGet=true)]public int? PublisherId{get;set;}
    [BindProperty(SupportsGet=true)]public decimal? MinPrice{get;set;}
    [BindProperty(SupportsGet=true)]public decimal? MaxPrice{get;set;}
    [BindProperty(SupportsGet=true)]public decimal? MinRating{get;set;}
    [BindProperty(SupportsGet=true)]public string? Sort{get;set;}
    [BindProperty(SupportsGet=true)]public bool InStock{get;set;}
    [BindProperty(SupportsGet=true)]public int PageIndex{get;set;}=1;
    public List<Book> Books{get;set;}=[];public List<Category> RootCategories{get;set;}=[];public List<Author> Authors{get;set;}=[];public List<Publisher> Publishers{get;set;}=[];
    public Category? SelectedCategory{get;set;}public int TotalCount{get;set;}public int TotalPages=>Math.Max(1,(int)Math.Ceiling((double)TotalCount/PageSize));public int FirstResult=>TotalCount==0?0:(PageIndex-1)*PageSize+1;public int LastResult=>TotalCount==0?0:FirstResult+Books.Count-1;
    public async Task OnGetAsync()
    {
        if(PageIndex<1||((long)PageIndex-1)*PageSize>int.MaxValue)throw new ApiFault(400,"invalid_pagination","Trang không hợp lệ.");
        var query=ApiClient.Query(("q",Q),("categoryId",CategoryId),("authorId",AuthorId),("publisherId",PublisherId),("minPrice",MinPrice),("maxPrice",MaxPrice),("sort",Sort),("inStock",InStock?true:null));
        if(MinRating.HasValue)
        {
            if(MinRating is <0 or >5)throw new ApiFault(400,"invalid_filter","Điểm lọc phải từ 0 đến 5.");
            // shortcut: read the complete small demo result for this optional UI filter; never filter one API page and fake its total.
            var matches=new List<JsonNode>();for(var page=1;;page++){var data=await Api.Get<JsonObject>($"api/books?{query}&page={page}&pageSize=100");matches.AddRange(data["items"]!.AsArray().Where(x=>x!["averageRating"]!.GetValue<decimal>()>=MinRating).Select(x=>x!));if(page*100L>=data["total"]!.GetValue<int>())break;}
            TotalCount=matches.Count;Books=matches.Skip((PageIndex-1)*PageSize).Take(PageSize).Select(x=>ViewDataMapper.Book(x,Api)).ToList();
        }
        else{var data=await Api.Get<JsonObject>($"api/books?{query}&page={PageIndex}&pageSize={PageSize}");TotalCount=data["total"]!.GetValue<int>();Books=data["items"]!.AsArray().Select(x=>ViewDataMapper.Book(x!,Api)).ToList();}
        var categories=await Api.Get<List<Category>>("api/categories");RootCategories=ViewDataMapper.Tree(categories);SelectedCategory=categories.Find(x=>x.Id==CategoryId);
        Authors=await Api.Get<List<Author>>("api/authors");Publishers=await Api.Get<List<Publisher>>("api/publishers");ViewData["RootCategories"]=RootCategories;
    }
}
