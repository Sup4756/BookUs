using BookUs.Frontend.Infrastructure;using BookUs.Frontend.Models;using Microsoft.AspNetCore.Mvc;using System.Text.Json.Nodes;
namespace BookUs.Frontend.Pages.Admin.Books;
public class EditModel(ApiClient api):BookForm(api)
{
    public int BookId{get;set;}public string CurrentTitle=>Input.Title;public int CurrentStock{get;set;}public List<InventoryAdjustment> StockHistory{get;set;}=[];public Dictionary<string,string> StockActors{get;set;}=[];
    public bool CanManageCatalog=>Api.Has("Catalog.Manage");public bool CanAdjustInventory=>Api.Has("Inventory.Adjust");
    public async Task OnGetAsync(int id){BookId=id;Input=await Api.Get<BookInput>($"api/admin/books/{id}");CurrentStock=Input.StockQuantity;await LoadForm();if(CanAdjustInventory)StockHistory=await Api.Get<List<InventoryAdjustment>>($"api/admin/books/{id}/inventory");}
    public async Task<IActionResult> OnPostAsync(int id)
    {
        try{await Api.Put($"api/admin/books/{id}",Input);try{await Upload(id);}catch(ApiFault e){TempData["Error"]="Thông tin đã lưu; ảnh chưa lưu: "+e.Message;}return RedirectToPage(new{id});}
        catch(ApiFault e)when(e.Status is 400 or 409){ModelState.AddModelError("",e.UserMessage);BookId=id;CurrentStock=(await Api.Get<BookInput>($"api/admin/books/{id}")).StockQuantity;await LoadForm();return Page();}
    }
    public Task<IActionResult> OnPostAdjustAsync(int id,int delta,string reason)=>RunAsync(async()=>{await Api.Post($"api/admin/books/{id}/inventory",new{delta,reason});},new{id});
}
