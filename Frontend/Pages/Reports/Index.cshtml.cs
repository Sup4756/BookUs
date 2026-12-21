using BookUs.Frontend.Infrastructure;using BookUs.Frontend.Models;
namespace BookUs.Frontend.Pages.Reports;
public class IndexModel(ApiClient api):ApiPage(api)
{public List<ModerationReport> Reports{get;set;}=[];public async Task OnGetAsync()=>Reports=await Api.Get<List<ModerationReport>>("api/reports");}
