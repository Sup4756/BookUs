using System.ComponentModel.DataAnnotations;
using BookUs.Data;
using BookUs.Models;
using BookUs.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace BookUs.Pages.Account;

public class RegisterModel(ApplicationDbContext db, IPasswordHasher<AppUser> hasher) : PageModel
{
    [BindProperty] public RegisterInput Input { get; set; } = new();
    [BindProperty(SupportsGet = true)] public string? ReturnUrl { get; set; }

    public IActionResult OnGet() => User.Identity?.IsAuthenticated == true
        ? LocalRedirect(AccountAuth.LandingUrl(Url, ReturnUrl, User.IsInRole("Admin"))) : Page();

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid) return Page();
        var email = AccountAuth.NormalizeEmail(Input.Email);
        if (await db.Users.AnyAsync(x => x.Email == email))
        {
            ModelState.AddModelError("Input.Email", "Email này đã được đăng ký.");
            return Page();
        }

        var user = new AppUser { Email = email };
        user.PasswordHash = hasher.HashPassword(user, Input.Password);
        db.Users.Add(user);
        try { await db.SaveChangesAsync(); }
        catch (DbUpdateException)
        {
            ModelState.AddModelError("Input.Email", "Không thể tạo tài khoản với email này.");
            return Page();
        }
        await AccountAuth.SignInAsync(HttpContext, user);
        return LocalRedirect(AccountAuth.LandingUrl(Url, ReturnUrl, false));
    }

    public class RegisterInput
    {
        [Required(ErrorMessage = "Vui lòng nhập email."), EmailAddress(ErrorMessage = "Email không hợp lệ."), MaxLength(256)]
        public string Email { get; set; } = "";
        [Required(ErrorMessage = "Vui lòng nhập mật khẩu."), MinLength(8, ErrorMessage = "Mật khẩu cần ít nhất 8 ký tự."), MaxLength(128)]
        public string Password { get; set; } = "";
        [Compare(nameof(Password), ErrorMessage = "Mật khẩu xác nhận không khớp.")]
        public string ConfirmPassword { get; set; } = "";
    }
}
