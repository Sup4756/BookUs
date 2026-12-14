using BookUs.Data;
using BookUs.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace BookUs.Pages.Admin.Users;

[Microsoft.AspNetCore.Authorization.Authorize(Policy = "OwnerOnly")]
public class IndexModel(ApplicationDbContext db) : PageModel
{
    [BindProperty(SupportsGet = true)] public string? Q { get; set; }
    public List<AppUser> Users { get; private set; } = [];
    [TempData] public string? Notice { get; set; }
    [TempData] public string? Error { get; set; }
    public async Task OnGetAsync() => await LoadAsync();
    public async Task<IActionResult> OnPostRoleAsync(string id, string role)
    {
        var user = await db.Users.FindAsync(id);
        if (user is null) Error = "Không tìm thấy tài khoản.";
        else if (role is not ("Admin" or "Employee" or "Member")) Error = "Vai trò không hợp lệ.";
        else if (user.Role == "Admin" && role == "Member" && await db.Users.CountAsync(u => u.Role == "Admin") <= 1)
            Error = "Không thể hạ quyền quản trị viên cuối cùng.";
        else if (user.Id == User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value && role != user.Role)
            Error = "Không thể đổi quyền của tài khoản đang đăng nhập.";
        else { user.Role = role; await db.SaveChangesAsync(); Notice = "Đã cập nhật quyền tài khoản."; }
        return RedirectToPage(new { Q });
    }
    private async Task LoadAsync()
    {
        var query = db.Users.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(Q)) query = query.Where(u => u.Email.ToLower().Contains(Q.Trim().ToLower()));
        Users = await query.OrderBy(u => u.Email).ToListAsync();
    }
}
