using BookUs.Frontend.Infrastructure;using BookUs.Frontend.Models;using Microsoft.AspNetCore.Mvc;
namespace BookUs.Frontend.Pages.Admin.Partners;
public class IndexModel(ApiClient api):ApiPage(api)
{
    public class PartnerInput{public int? Id{get;set;}public string Name{get;set;}="";public string? Bio{get;set;}}
    [BindProperty]public PartnerInput Input{get;set;}=new();[BindProperty(SupportsGet=true)]public string? Tab{get;set;}[BindProperty]public string? Editor{get;set;}
    public bool ShowPublishers=>Tab=="publishers";public List<Author> Authors{get;set;}=[];public List<Publisher> Publishers{get;set;}=[];
    public async Task OnGetAsync(){Authors=await Api.Get<List<Author>>("api/authors");Publishers=await Api.Get<List<Publisher>>("api/publishers");}
    private Task<IActionResult> Save(string kind)=>RunAsync(async()=>{if(Input.Id.HasValue)await Api.Put($"api/admin/partners/{kind}/{Input.Id}",Input);else await Api.Post($"api/admin/partners/{kind}",Input);},new{tab=kind});
    public Task<IActionResult> OnPostAuthorAsync()=>Save("authors");public Task<IActionResult> OnPostPublisherAsync()=>Save("publishers");
    public Task<IActionResult> OnPostDeleteAuthorAsync(int id)=>RunAsync(async()=>{await Api.Delete($"api/admin/partners/authors/{id}");},new{tab="authors"});
    public Task<IActionResult> OnPostDeletePublisherAsync(int id)=>RunAsync(async()=>{await Api.Delete($"api/admin/partners/publishers/{id}");},new{tab="publishers"});
}
