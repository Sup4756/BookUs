using BookUs.Frontend.Infrastructure;using Microsoft.AspNetCore.Mvc;
namespace BookUs.Frontend.Pages.Account;
public class RegisterModel(ApiClient api,VisitorStore store):ApiPage(api)
{
    public sealed class Registration{public string Email{get;set;}="";public string Password{get;set;}="";public string ConfirmPassword{get;set;}="";}
    [BindProperty]public Registration Input{get;set;}=new();[BindProperty(SupportsGet=true)]public string? ReturnUrl{get;set;}public void OnGet(){}
    public async Task<IActionResult> OnPostAsync()
    {
        try{await Api.Post("api/auth/register",new{Input.Email,Input.Password,Input.ConfirmPassword});await Api.Login(Input.Email,Input.Password);store.Rotate(HttpContext);return LocalRedirect(Url.IsLocalUrl(ReturnUrl)?ReturnUrl!:"/Cart");}
        catch(ApiFault e)when(e.Status==400){ModelState.AddModelError("",e.UserMessage);return Page();}
    }
}
