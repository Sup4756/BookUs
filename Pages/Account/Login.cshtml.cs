using System.ComponentModel.DataAnnotations;
using BookUs.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
namespace BookUs.Pages.Account;

public class LoginModel(SignInManager<ApplicationUser> signIn, UserManager<ApplicationUser> users) : PageModel
{
    [BindProperty] public InputModel Input { get; set; } = new();
    [BindProperty(SupportsGet = true)] public string? ReturnUrl { get; set; }
    public class InputModel
    {
        [Required(ErrorMessage = "Nhập email của bạn."), EmailAddress(ErrorMessage = "Email chưa đúng định dạng.")] public string Email { get; set; } = "";
        [Required(ErrorMessage = "Nhập mật khẩu."), DataType(DataType.Password)] public string Password { get; set; } = "";
    }
    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid) return Page();
        var user = await users.FindByEmailAsync(Input.Email.Trim());
        var result = user is not null && !user.IsLocked
            ? await signIn.PasswordSignInAsync(user, Input.Password, false, true)
            : Microsoft.AspNetCore.Identity.SignInResult.Failed;
        if (!result.Succeeded)
        {
            ModelState.AddModelError("", "Đăng nhập không thành công; kiểm tra thông tin hoặc trạng thái tài khoản.");
            return Page();
        }
        return LocalRedirect(Url.IsLocalUrl(ReturnUrl) ? ReturnUrl! : "/Cart");
    }
}

