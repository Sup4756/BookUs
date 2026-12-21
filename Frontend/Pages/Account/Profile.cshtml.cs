using BookUs.Frontend.Infrastructure;using BookUs.Frontend.Models;using Microsoft.AspNetCore.Mvc;using System.Text.Json.Nodes;
namespace BookUs.Frontend.Pages.Account;
public class ProfileModel(ApiClient api):ApiPage(api)
{
    public sealed class ProfileInput{public string DisplayName{get;set;}="";public string Email{get;set;}="";public string? Phone{get;set;}}
    public sealed class AddressForm{public string ReceiverName{get;set;}="";public string ReceiverPhone{get;set;}="";public string Address{get;set;}="";public bool IsDefault{get;set;}}
    [BindProperty]public ProfileInput Profile{get;set;}=new();[BindProperty]public AddressForm Address{get;set;}=new();public long? EditingAddressId{get;set;}
    public List<ShippingAddress> Addresses{get;set;}=[];
    public async Task OnGetAsync(){var p=await Api.Get<JsonObject>("api/profile");Profile=p.As<ProfileInput>();Addresses=p["addresses"].As<List<ShippingAddress>>();}
    public Task<IActionResult> OnPostProfileAsync()=>RunAsync(async()=>{await Api.Put("api/profile",Profile);});
    public Task<IActionResult> OnPostAddressAsync(long? id)=>RunAsync(async()=>{if(id.HasValue)await Api.Put($"api/profile/addresses/{id}",Address);else await Api.Post("api/profile/addresses",Address);});
    public Task<IActionResult> OnPostDeleteAddressAsync(long id)=>RunAsync(async()=>{await Api.Delete($"api/profile/addresses/{id}");});
}
