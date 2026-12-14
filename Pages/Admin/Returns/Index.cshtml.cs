using BookUs.Data;
using BookUs.Models;
using BookUs.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace BookUs.Pages.Admin.Returns;

public class IndexModel(ApplicationDbContext db) : PageModel
{
    public List<ReturnRequest> Requests { get; private set; } = [];
    public Dictionary<int, SaleOrderItem> Items { get; private set; } = [];
    public Dictionary<int, string> Titles { get; private set; } = [];
    [TempData] public string? Notice { get; set; }
    [TempData] public string? Error { get; set; }
    public async Task OnGetAsync()
    {
        Requests = await db.ReturnRequests.AsNoTracking().OrderByDescending(r => r.Id).ToListAsync();
        Items = await db.SaleOrderItems.AsNoTracking().ToDictionaryAsync(i => i.Id);
        Titles = await db.Books.IgnoreQueryFilters().AsNoTracking().ToDictionaryAsync(b => b.Id, b => b.Title);
    }
    public async Task<IActionResult> OnPostActionAsync(int id, string action)
    {
        try { await OrderWorkflow.ProcessReturnAsync(db, id, action); Notice = "Đã cập nhật yêu cầu đổi/trả."; }
        catch (InvalidOperationException ex) { Error = ex.Message; }
        return RedirectToPage();
    }
}
