using BookUs.Frontend.Infrastructure;using BookUs.Frontend.Models;using Microsoft.AspNetCore.Mvc;using System.Text.Json.Nodes;
namespace BookUs.Frontend.Pages.Admin.Books;
public class BookInput
{
    public int Id{get;set;}public string SKU{get;set;}="";
    public string Title{get;set;}="";public string? ISBN{get;set;}public string? Description{get;set;}public string? CoverImageUrl{get;set;}public decimal OriginalPrice{get;set;}public decimal SalePrice{get;set;}public int StockQuantity{get;set;}public int? Pages{get;set;}public int? PublishYear{get;set;}public int? PublisherId{get;set;}public List<int> SelectedAuthorIds{get;set;}=[];public List<int> SelectedCategoryIds{get;set;}=[];public string? AuthorNames{get;set;}public bool IsDeleted{get;set;}public bool IsForSale{get;set;}=true;
}
public class BookForm(ApiClient api):ApiPage(api)
{
    public record CategoryOption(int Id,string DisplayName);
    [BindProperty]public BookInput Input{get;set;}=new();[BindProperty]public IFormFile? CoverFile{get;set;}
    public List<Author> Authors{get;set;}=[];public List<CategoryOption> CategoryOptions{get;set;}=[];public List<Publisher> Publishers{get;set;}=[];
    protected async Task LoadForm(){Authors=await Api.Get<List<Author>>("api/authors");Publishers=await Api.Get<List<Publisher>>("api/publishers");CategoryOptions=(await Api.Get<List<Category>>("api/categories")).Select(x=>new CategoryOption(x.Id,x.Name)).ToList();}
    protected async Task Upload(int id){if(CoverFile is not null)await Api.Send(HttpMethod.Post,$"api/admin/books/{id}/cover",upload:CoverFile);}
}
public class CreateModel(ApiClient api):BookForm(api)
{
    public Task OnGetAsync()=>LoadForm();
    public async Task<IActionResult> OnPostAsync()
    {
        int id;
        try{id=(await Api.Post("api/admin/books",Input))!["id"]!.GetValue<int>();}
        catch(ApiFault e)when(e.Status==400){ModelState.AddModelError("",e.UserMessage);await LoadForm();return Page();}
        try{await Upload(id);}catch(ApiFault e){TempData["Error"]="Sách đã được tạo; ảnh bìa chưa lưu: "+e.Message;}
        return RedirectToPage("Edit",new{id});
    }
}
