using BookUs.Frontend.Infrastructure;using BookUs.Frontend.Models;using Microsoft.AspNetCore.Mvc;using System.Text.Json.Nodes;
namespace BookUs.Frontend.Pages.Admin.Accounts;
public class IndexModel(ApiClient api):ApiPage(api)
{
    public record Row(UserDto User,List<string> Roles);
    [BindProperty(SupportsGet=true)]public string? Q{get;set;}[BindProperty(SupportsGet=true)]public string? Role{get;set;}[BindProperty(SupportsGet=true)]public string? LockState{get;set;}[BindProperty(SupportsGet=true)]public int PageNumber{get;set;}=1;
    public bool CanManageRoles=>Api.Has("Role.Manage");public List<string> AvailableRoles{get;set;}=[];public List<Row> Accounts{get;set;}=[];public int TotalPages{get;set;}=1;
    public List<AdminAuditLog> Audit{get;set;}=[];public Dictionary<string,string> AccountNames{get;set;}=[];
    public async Task OnGetAsync()
    {
        var all=new List<Row>();for(var page=1;;page++){var data=await Api.Get<PageData<UserDto>>("api/admin/users?"+ApiClient.Query(("q",Q),("page",page)));foreach(var user in data.Items){var detail=await Api.Get<JsonObject>("api/admin/users/"+Uri.EscapeDataString(user.Id));var roles=detail["roles"]!.AsArray().Select(x=>x!["name"]!.GetValue<string>()).ToList();all.Add(new(user,roles));AccountNames[user.Id]=user.Email;}if(page*20L>=data.Total)break;}
        AvailableRoles=CanManageRoles?(await Api.Get<List<RoleDto>>("api/admin/roles")).Select(x=>x.Name).ToList():all.SelectMany(x=>x.Roles).Distinct().ToList();
        var filtered=all.Where(x=>(string.IsNullOrEmpty(Role)||x.Roles.Contains(Role))&&(LockState switch{"locked"=>x.User.IsLocked,"active"=>!x.User.IsLocked,_=>true})).ToList();TotalPages=Math.Max(1,(int)Math.Ceiling(filtered.Count/20d));PageNumber=Math.Clamp(PageNumber,1,TotalPages);Accounts=filtered.Skip((PageNumber-1)*20).Take(20).ToList();Audit=await Api.Get<List<AdminAuditLog>>("api/admin/account-audit");
    }
    public Task<IActionResult> OnPostRolesAsync(string id,string[] roles,string reason)=>RunAsync(async()=>{await Api.Put("api/admin/users/"+Uri.EscapeDataString(id)+"/roles",new{roles,reason});});
    public Task<IActionResult> OnPostLockAsync(string id,bool locked,string reason)=>RunAsync(async()=>{await Api.Put("api/admin/users/"+Uri.EscapeDataString(id)+"/lock",new{locked,reason});});
}
