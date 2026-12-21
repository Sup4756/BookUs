using BookUs.Frontend.Infrastructure;using Microsoft.AspNetCore.Mvc;
namespace BookUs.Frontend.Pages.Admin;
public class IndexModel(ApiClient api):ApiPage(api)
{
    public IActionResult OnGet()
    {
        foreach(var pair in new[]{("Catalog.Manage","/Admin/Books/Index"),("Inventory.Adjust","/Admin/Books/Index"),("Role.Manage","/Admin/Roles/Index"),("Account.Manage","/Admin/Accounts/Index"),("Report.ReadQueue","/Moderation/Queue"),("Order.Read","/Admin/Orders/Index"),("Order.Process","/Admin/Orders/Index"),("Order.Cancel","/Admin/Orders/Index"),("Payment.Read","/Admin/Orders/Index"),("Refund.Resolve","/Admin/Orders/Index")})if(Api.Has(pair.Item1))return RedirectToPage(pair.Item2);
        return Forbid();
    }
}
