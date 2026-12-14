using System.ComponentModel.DataAnnotations;
using BookUs.Data;
using BookUs.Models;
using BookUs.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace BookUs.Pages.Account;

public class LoginModel(ApplicationDbContext db, IPasswordHasher<AppUser> hasher) : PageModel
{
    [BindProperty] public LoginInput Input { get; set; } = new();
    [BindProperty(SupportsGet = true)] public string? ReturnUrl { get; set; }

    public IActionResult OnGet() => User.Identity?.IsAuthenticated == true
        ? LocalRedirect(AccountAuth.LandingUrl(Url, ReturnUrl, User.IsInRole("Admin"))) : Page();

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid) return Page();
        var email = AccountAuth.NormalizeEmail(Input.Email);
        var user = await db.Users.SingleOrDefaultAsync(x => x.Email == email);
        if (user == null || hasher.VerifyHashedPassword(user, user.PasswordHash, Input.Password) == PasswordVerificationResult.Failed)
        {
            ModelState.AddModelError(string.Empty, "Tên tài khoản, email hoặc mật khẩu không đúng.");
            return Page();
        }
        await AccountAuth.SignInAsync(HttpContext, user, Input.RememberMe);
        return LocalRedirect(AccountAuth.LandingUrl(Url, ReturnUrl, user.Role is "Admin" or "Employee"));
    }

    public class LoginInput
    {
        [Required(ErrorMessage = "Vui lòng nhập tên tài khoản hoặc email."), MaxLength(256)]
        public string Email { get; set; } = "";
        [Required(ErrorMessage = "Vui lòng nhập mật khẩu.")]
        public string Password { get; set; } = "";
        public bool RememberMe { get; set; }
    }
}
