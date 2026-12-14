using BookUs.Data;
using BookUs.Models;
using BookUs.Security;
using BookUs.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
namespace BookUs.Pages.Admin.Accounts;
public class IndexModel(ApplicationDbContext db, UserManager<ApplicationUser> users, AccountAdminService admin) : UiPage
{
    [BindProperty(SupportsGet=true)] public string? Q { get; set; }
    public List<(ApplicationUser User, IList<string> Roles)> Accounts { get; set; } = [];
    public List<AdminAuditLog> Audit { get; set; } = [];
    public async Task OnGetAsync()
    {
        var query = db.Users.AsQueryable();
        if (!string.IsNullOrWhiteSpace(Q)) query = query.Where(x => x.Email!.Contains(Q));
        foreach (var user in await query.OrderBy(x => x.Email).Take(100).ToListAsync())
        {
            var roles = await users.GetRolesAsync(user);
            if (roles.Remove(AppRoles.LegacyStaff)) roles.Add(AppRoles.Staff);
            Accounts.Add((user, roles));
        }
        Audit = await db.AdminAuditLogs.OrderByDescending(x => x.Id).Take(100).ToListAsync();
    }
    public Task<IActionResult> OnPostAsync(string id, string[] roles, bool locked, string reason) => RunAsync(async () =>
    {
        await admin.ChangeAsync(id, roles, locked, reason); return RedirectToPage();
    });
}

