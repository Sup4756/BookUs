using BookUs.Frontend.Infrastructure;using BookUs.Frontend.Models;using Microsoft.AspNetCore.Mvc;
namespace BookUs.Frontend.Pages.Admin.Roles;
public class IndexModel(ApiClient api):ApiPage(api)
{
    public List<RoleDto> Roles{get;set;}=[];public string[] Permissions{get;set;}=[];
    public async Task OnGetAsync(){Roles=await Api.Get<List<RoleDto>>("api/admin/roles");Permissions=await Api.Get<string[]>("api/admin/permissions");}
    public Task<IActionResult> OnPostSaveAsync(string? id,string name,string? version,string[] permissions,string reason)=>RunAsync(async()=>{if(string.IsNullOrEmpty(id))await Api.Post("api/admin/roles",new{name,permissions,reason});else await Api.Put("api/admin/roles/"+Uri.EscapeDataString(id),new{name,version,permissions,reason});});
    public Task<IActionResult> OnPostDeleteAsync(string id,string version,string reason)=>RunAsync(async()=>{await Api.Delete("api/admin/roles/"+Uri.EscapeDataString(id),new{version,reason});});
    public Task<IActionResult> OnPostMembershipAsync(string userId,string[] roles,string reason)=>RunAsync(async()=>{await Api.Put("api/admin/users/"+Uri.EscapeDataString(userId)+"/roles",new{roles,reason});});
}
