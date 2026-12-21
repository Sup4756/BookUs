using BookUs.Frontend.Infrastructure;using Microsoft.AspNetCore.Mvc;
namespace BookUs.Frontend.Pages.Account;
public class LogoutModel(ApiClient api,VisitorStore store):ApiPage(api)
{
    public IActionResult OnGet()=>RedirectToPage("/Index");
    public async Task<IActionResult> OnPostAsync(){try{if(Api.State.AccessToken is not null)await Api.Post("api/auth/logout");}finally{Api.State.Clear();Api.State.GuestCart=null;store.Rotate(HttpContext);}return RedirectToPage("/Index");}
}
