using BookUs.Frontend.Infrastructure;using BookUs.Frontend.Models;using Microsoft.AspNetCore.Mvc;using System.Text.Json.Nodes;
namespace BookUs.Frontend.Pages.Admin.Categories;
public class IndexModel(ApiClient api):ApiPage(api)
{
    public class CategoryInput{public int? Id{get;set;}public string Name{get;set;}="";public int? ParentCategoryId{get;set;}}
    [BindProperty]public CategoryInput Input{get;set;}=new();public List<Category> RootCategories{get;set;}=[];public List<Category> AllCategories{get;set;}=[];public Dictionary<int,int> BookCounts{get;set;}=[];
    public string? SuccessMessage=>TempData["Notice"] as string;public string? ErrorMessage=>TempData["Error"] as string;
    public async Task OnGetAsync(int? editId){AllCategories=await Api.Get<List<Category>>("api/categories");RootCategories=ViewDataMapper.Tree(AllCategories);foreach(var c in AllCategories)BookCounts[c.Id]=(await Api.Get<JsonObject>($"api/books?categoryId={c.Id}&pageSize=1"))["total"]!.GetValue<int>();if(editId.HasValue){var c=AllCategories.Single(x=>x.Id==editId);Input=new(){Id=c.Id,Name=c.Name,ParentCategoryId=c.ParentCategoryId};}}
    public Task<IActionResult> OnPostCreateAsync()=>RunAsync(async()=>{await Api.Post("api/admin/categories",Input);});
    public Task<IActionResult> OnPostEditAsync()=>RunAsync(async()=>{await Api.Put($"api/admin/categories/{Input.Id}",Input);});
    public Task<IActionResult> OnPostDeleteAsync(int id)=>RunAsync(async()=>{await Api.Delete($"api/admin/categories/{id}");});
}
