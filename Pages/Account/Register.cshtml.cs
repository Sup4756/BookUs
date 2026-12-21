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
        [Required(ErrorMessage = "Nhập email của bạn."), EmailAddress(ErrorMessage = "Email chưa đúng định dạng."), MaxLength(256)] public string Email { get; set; } = "";
        [Required(ErrorMessage = "Nhập mật khẩu."), MinLength(12, ErrorMessage = "Mật khẩu cần ít nhất 12 ký tự."), MaxLength(128), DataType(DataType.Password)] public string Password { get; set; } = "";
        [Required(ErrorMessage = "Nhập lại mật khẩu."), Compare(nameof(Password), ErrorMessage = "Mật khẩu nhập lại chưa khớp."), DataType(DataType.Password)] public string ConfirmPassword { get; set; } = "";
    }
    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid) return Page();
        await using var tx = await db.Database.BeginTransactionAsync();
        var user = new ApplicationUser { UserName = Input.Email.Trim(), Email = Input.Email.Trim() };
        var result = await users.CreateAsync(user, Input.Password);
        if (!result.Succeeded)
        {
            var errors = result.Errors.Select(error => error.Code switch
                {
                    "DuplicateEmail" or "DuplicateUserName" => ("Input.Email", "Email này đã được sử dụng. Hãy đăng nhập hoặc chọn email khác."),
                    "InvalidEmail" or "InvalidUserName" => ("Input.Email", "Email chưa đúng định dạng."),
                    "PasswordTooShort" => ("Input.Password", "Mật khẩu cần ít nhất 12 ký tự."),
                    "PasswordRequiresUpper" => ("Input.Password", "Mật khẩu cần ít nhất một chữ hoa."),
                    "PasswordRequiresLower" => ("Input.Password", "Mật khẩu cần ít nhất một chữ thường."),
                    "PasswordRequiresDigit" => ("Input.Password", "Mật khẩu cần ít nhất một chữ số."),
                    "PasswordRequiresNonAlphanumeric" => ("Input.Password", "Mật khẩu cần ít nhất một ký tự đặc biệt."),
                    _ => ("", "Chưa tạo được tài khoản. Vui lòng thử lại.")
                });
            foreach (var group in errors.Distinct().GroupBy(x => x.Item1))
                ModelState.AddModelError(group.Key, string.Join(" ", group.Select(x => x.Item2)));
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

