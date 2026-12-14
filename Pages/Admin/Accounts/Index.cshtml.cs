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
    [BindProperty(SupportsGet=true)] public int PageNumber { get; set; } = 1;
    [BindProperty(SupportsGet=true)] public string? Role { get; set; }
    [BindProperty(SupportsGet=true)] public string? LockState { get; set; }
    public int TotalPages { get; set; }
    public List<(ApplicationUser User, IList<string> Roles)> Accounts { get; set; } = [];
    public List<AdminAuditLog> Audit { get; set; } = [];
    public Dictionary<string, string> AccountNames { get; set; } = [];
    public async Task OnGetAsync()
    {
        var query = db.Users.AsQueryable();
        if (!string.IsNullOrWhiteSpace(Q)) query = query.Where(x => x.Email!.Contains(Q));
        if (LockState == "locked") query = query.Where(x => x.IsLocked);
        if (LockState == "active") query = query.Where(x => !x.IsLocked);
        if (AppRoles.All.Contains(Role)) query = query.Where(x => db.UserRoles.Any(ur => ur.UserId == x.Id && db.Roles.Any(r => r.Id == ur.RoleId && r.Name == Role)));
        TotalPages = Math.Max(1, (int)Math.Ceiling(await query.CountAsync() / 20.0));
        PageNumber = Math.Clamp(PageNumber, 1, TotalPages);
        foreach (var user in await query.OrderBy(x => x.Email).Skip((PageNumber - 1) * 20).Take(20).ToListAsync())
        {
            var roles = await users.GetRolesAsync(user);
            if (roles.Remove(AppRoles.LegacyStaff)) roles.Add(AppRoles.Staff);
            Accounts.Add((user, roles));
        }
        Audit = await db.AdminAuditLogs.OrderByDescending(x => x.Id).Take(100).ToListAsync();
        var ids = Audit.Select(x => x.ActorUserId).Concat(Audit.Select(x => x.TargetUserId)).Distinct().ToArray();
        AccountNames = await db.Users.Where(x => ids.Contains(x.Id))
            .ToDictionaryAsync(x => x.Id, x => x.Email ?? x.UserName ?? "Tài khoản");
    }
    public Task<IActionResult> OnPostAsync(string id, string[] roles, bool locked, string reason) => RunAsync(async () =>
    {
        await admin.ChangeAsync(id, roles, locked, reason); return RedirectToPage(new { Q, Role, LockState, PageNumber });
    }, new { Q, Role, LockState, PageNumber });
}

