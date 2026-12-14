using System.ComponentModel.DataAnnotations;
using BookUs.Data;
using BookUs.Models;
using BookUs.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace BookUs.Pages.Admin;

[AllowAnonymous]
public class LoginModel(ApplicationDbContext db, IPasswordHasher<AppUser> hasher) : PageModel
{
    [BindProperty] public LoginInput Input { get; set; } = new();
    [BindProperty(SupportsGet = true)] public string? ReturnUrl { get; set; }
    public class LoginInput
    {
        [Required] public string Email { get; set; } = "";
        [Required] public string Password { get; set; } = "";
    }
    public IActionResult OnGet() => User.IsInRole("Admin") || User.IsInRole("Employee")
        ? LocalRedirect(Url.IsLocalUrl(ReturnUrl) ? ReturnUrl! : "/Admin/Index") : Page();
    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid) return Page();
        var email = AccountAuth.NormalizeEmail(Input.Email);
        var user = await db.Users.SingleOrDefaultAsync(u => u.Email == email);
        if (user is null || user.Role is not ("Admin" or "Employee") ||
            hasher.VerifyHashedPassword(user, user.PasswordHash, Input.Password) == PasswordVerificationResult.Failed)
        {
            ModelState.AddModelError("", "Tài khoản hoặc mật khẩu không hợp lệ.");
            return Page();
        }
        await AccountAuth.SignInAsync(HttpContext, user);
        return LocalRedirect(Url.IsLocalUrl(ReturnUrl) ? ReturnUrl! : "/Admin/Index");
    }
}
