using System.ComponentModel.DataAnnotations;
using BookUs.Data;
using BookUs.Models;
using BookUs.Security;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
namespace BookUs.Pages.Account;

public class RegisterModel(ApplicationDbContext db, UserManager<ApplicationUser> users, SignInManager<ApplicationUser> signIn) : PageModel
{
    [BindProperty] public InputModel Input { get; set; } = new();
    [BindProperty(SupportsGet = true)] public string? ReturnUrl { get; set; }
    public class InputModel
    {
        [Required, EmailAddress, MaxLength(256)] public string Email { get; set; } = "";
        [Required, MinLength(12), MaxLength(128), DataType(DataType.Password)] public string Password { get; set; } = "";
        [Required, Compare(nameof(Password)), DataType(DataType.Password)] public string ConfirmPassword { get; set; } = "";
    }
    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid) return Page();
        await using var tx = await db.Database.BeginTransactionAsync();
        var user = new ApplicationUser { UserName = Input.Email.Trim(), Email = Input.Email.Trim() };
        var result = await users.CreateAsync(user, Input.Password);
        if (!result.Succeeded)
        {
            ModelState.AddModelError("", "Không tạo được tài khoản. Email phải chưa được dùng; mật khẩu cần ít nhất 12 ký tự gồm chữ hoa, thường, số và ký tự đặc biệt.");
            return Page();
        }
        result = await users.AddToRoleAsync(user, AppRoles.Customer);
        if (!result.Succeeded) throw new InvalidOperationException("Vai trò chưa được khởi tạo.");
        db.PointAccounts.Add(new PointAccount { UserId = user.Id });
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        await signIn.SignInAsync(user, false);
        return LocalRedirect(Url.IsLocalUrl(ReturnUrl) ? ReturnUrl! : "/Cart");
    }
}

