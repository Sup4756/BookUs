using BookUs.Frontend.Infrastructure;using Microsoft.AspNetCore.Mvc;
namespace BookUs.Frontend.Pages.Account;
public class LoginModel(ApiClient api,VisitorStore store):ApiPage(api)
{
    public sealed class Credentials{public string Email{get;set;}="";public string Password{get;set;}="";}
    [BindProperty]public Credentials Input{get;set;}=new();[BindProperty(SupportsGet=true)]public string? ReturnUrl{get;set;}
    public void OnGet(){}
    public async Task<IActionResult> OnPostAsync()
    {
        try{await Api.Login(Input.Email,Input.Password);store.Rotate(HttpContext);return LocalRedirect(Url.IsLocalUrl(ReturnUrl)?ReturnUrl!:(Api.CanShop?"/Cart":"/"));}
        catch(ApiFault e)when(e.Status is 400 or 401){ModelState.AddModelError("",e.UserMessage);return Page();}
    }
}
