using BookUs.Frontend.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
namespace BookUs.Frontend.Pages;
public abstract class ApiPage(ApiClient api):PageModel
{
    protected ApiClient Api {get;}=api;
    protected async Task<IActionResult> RunAsync(Func<Task> action,object? route=null)
    {
        try {await action();TempData["Notice"]="Đã lưu thay đổi.";}
        catch(ApiFault e) when(e.Status is 400 or 409)
        {
            var fields=e.Details?["errors"]?.AsObject().SelectMany(x=>x.Value!.AsArray().Select(v=>v!.GetValue<string>()))??[];
            TempData["Error"]=e.Message+" ("+e.Code+") "+string.Join(" ",fields);
        }
        catch(ApiFault e) when(e.Status==401){return Challenge();}
        return RedirectToPage(null,route);
    }
}
