using BookUs.Frontend.Infrastructure;using BookUs.Frontend.Models;using System.Text.Json.Nodes;
namespace BookUs.Frontend.Pages.Categories;
public class IndexModel(ApiClient api):ApiPage(api)
{
    public List<Category> RootCategories{get;set;}=[];public Dictionary<int,int> BookCounts{get;set;}=[];
    public async Task OnGetAsync(){var cats=await Api.Get<List<Category>>("api/categories");RootCategories=ViewDataMapper.Tree(cats);foreach(var c in cats)BookCounts[c.Id]=(await Api.Get<JsonObject>($"api/books?categoryId={c.Id}&pageSize=1"))["total"]!.GetValue<int>();}
}
