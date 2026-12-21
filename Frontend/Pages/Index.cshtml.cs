using BookUs.Frontend.Infrastructure;
using BookUs.Frontend.Models;
using Microsoft.AspNetCore.Mvc;
using System.Text.Json.Nodes;
namespace BookUs.Frontend.Pages;
public class IndexModel(ApiClient api):ApiPage(api)
{
    [BindProperty(SupportsGet=true)]public int PageIndex {get;set;}=1;
    public int BookCount {get;set;}public int NewestPageCount=>Math.Max(1,(int)Math.Ceiling(BookCount/6d));
    public List<Book> Newest {get;set;}=[];public List<Book> HighlyRated {get;set;}=[];
    public async Task OnGetAsync()
    {
        var data=await Api.Get<JsonObject>("api/books?"+ApiClient.Query(("page",PageIndex),("pageSize",6)));
        BookCount=data["total"]!.GetValue<int>();Newest=data["items"]!.AsArray().Select(x=>ViewDataMapper.Book(x!,Api)).ToList();
        var rating=await Api.Get<JsonObject>("api/books?sort=rating&pageSize=5");HighlyRated=rating["items"]!.AsArray().Where(x=>x!["reviewCount"]!.GetValue<int>()>0).Select(x=>ViewDataMapper.Book(x!,Api)).ToList();
        ViewData["RootCategories"]=ViewDataMapper.Tree(await Api.Get<List<Category>>("api/categories"));
    }
}
