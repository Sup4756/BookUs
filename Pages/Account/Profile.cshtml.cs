using BookUs.Models;
using BookUs.Services;
using Microsoft.AspNetCore.Mvc;

namespace BookUs.Pages.Account;

public class ProfileModel(ProfileService profiles) : UiPage
{
    [BindProperty] public ProfileService.ProfileInput Profile { get; set; } = new();
    [BindProperty] public ProfileService.AddressInput Address { get; set; } = new();
    public List<ShippingAddress> Addresses { get; set; } = [];
    public async Task OnGetAsync()
    {
        var data = await profiles.GetAsync();
        Profile = new() { DisplayName = data.Profile?.DisplayName ?? "", Email = data.User.Email ?? "", Phone = data.User.PhoneNumber };
        Addresses = data.Addresses;
    }
    public Task<IActionResult> OnPostProfileAsync() => RunAsync(async () =>
    {
        await profiles.SaveProfileAsync(Profile);
        TempData["Notice"] = "Đã lưu hồ sơ.";
        return RedirectToPage();
    });
    public Task<IActionResult> OnPostAddressAsync(long? id) => RunAsync(async () =>
    {
        await profiles.SaveAddressAsync(id, Address);
        TempData["Notice"] = "Đã lưu địa chỉ.";
        return RedirectToPage();
    });
    public Task<IActionResult> OnPostDeleteAddressAsync(long id) => RunAsync(async () =>
    {
        await profiles.DeleteAddressAsync(id);
        TempData["Notice"] = "Đã xóa địa chỉ.";
        return RedirectToPage();
    });
}
