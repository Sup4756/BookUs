using BookUs.Models;
using BookUs.Services;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BookUs.Pages.Account;

public class ProfileModel(ProfileService profiles) : UiPage
{
    [BindProperty] public ProfileService.ProfileInput Profile { get; set; } = new();
    [BindProperty] public ProfileService.AddressInput Address { get; set; } = new();
    public List<ShippingAddress> Addresses { get; set; } = [];
    public long? EditingAddressId { get; set; }
    public Task OnGetAsync() => LoadAsync(false);
    private async Task LoadAsync(bool preserveProfile)
    {
        var data = await profiles.GetAsync();
        if (!preserveProfile)
            Profile = new() { DisplayName = data.Profile?.DisplayName ?? "", Email = data.User.Email ?? "", Phone = data.User.PhoneNumber };
        Addresses = data.Addresses;
    }
    public Task<IActionResult> OnPostProfileAsync() =>
        SaveAsync(() => profiles.SaveProfileAsync(Profile), "Đã lưu hồ sơ.", true);
    public Task<IActionResult> OnPostAddressAsync(long? id)
    {
        EditingAddressId = id;
        return SaveAsync(() => profiles.SaveAddressAsync(id, Address), "Đã lưu địa chỉ.", false);
    }
    private async Task<IActionResult> SaveAsync(Func<Task> save, string message, bool profileForm)
    {
        var inactive = profileForm ? "Address." : "Profile.";
        foreach (var key in ModelState.Keys.Where(x => x.StartsWith(inactive, StringComparison.Ordinal)).ToArray())
            ModelState.Remove(key);
        try
        {
            await save();
            TempData["Notice"] = message;
            return RedirectToPage();
        }
        catch (UnauthorizedAccessException) { return Forbid(); }
        catch (Exception ex) when (ex is ValidationException or InvalidOperationException)
        { ModelState.AddModelError("", ex.Message); }
        catch (DbUpdateException)
        { ModelState.AddModelError("", "Chưa lưu được thông tin. Vui lòng kiểm tra dữ liệu hoặc tải lại trang."); }
        await LoadAsync(profileForm);
        return Page();
    }
    public Task<IActionResult> OnPostDeleteAddressAsync(long id) => RunAsync(async () =>
    {
        await profiles.DeleteAddressAsync(id);
        TempData["Notice"] = "Đã xóa địa chỉ.";
        return RedirectToPage();
    });
}
