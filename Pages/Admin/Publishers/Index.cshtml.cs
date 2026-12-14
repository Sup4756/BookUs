using System.ComponentModel.DataAnnotations;
using BookUs.Data;
using BookUs.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace BookUs.Pages.Admin.Publishers;

public class IndexModel(ApplicationDbContext db) : PageModel
{
    [BindProperty(SupportsGet = true)] public string? Q { get; set; }
    [BindProperty] public PublisherInput Input { get; set; } = new();
    public List<Publisher> Publishers { get; private set; } = [];
    public Dictionary<int, int> BookCounts { get; private set; } = [];
    [TempData] public string? Notice { get; set; }
    [TempData] public string? Error { get; set; }
    public class PublisherInput
    {
        public int? Id { get; set; }
        [Required, StringLength(200)] public string Name { get; set; } = "";
    }
    public async Task OnGetAsync() => await LoadAsync();
    public async Task<IActionResult> OnPostSaveAsync()
    {
        Input.Name = Input.Name?.Trim() ?? "";
        if (Input.Name.Length == 0 || Input.Name.Length > 200) ModelState.AddModelError("Input.Name", "Tên nhà xuất bản phải có từ 1 đến 200 ký tự.");
        if (await db.Publishers.AnyAsync(p => p.Id != Input.Id && p.Name.ToLower() == Input.Name.ToLower()))
            ModelState.AddModelError("Input.Name", "Nhà xuất bản này đã tồn tại.");
        Publisher? publisher = null;
        if (Input.Id.HasValue)
        {
            publisher = await db.Publishers.FindAsync(Input.Id.Value);
            if (publisher is null) ModelState.AddModelError("Input.Id", "Không tìm thấy nhà xuất bản.");
        }
        if (!ModelState.IsValid) { await LoadAsync(); return Page(); }
        publisher ??= new Publisher();
        if (!Input.Id.HasValue) db.Publishers.Add(publisher);
        publisher.Name = Input.Name;
        await db.SaveChangesAsync();
        Notice = "Đã lưu nhà xuất bản.";
        return RedirectToPage(new { Q });
    }
    public async Task<IActionResult> OnPostDeleteAsync(int id)
    {
        var publisher = await db.Publishers.FindAsync(id);
        if (publisher is null) Error = "Không tìm thấy nhà xuất bản.";
        else if (await db.Books.IgnoreQueryFilters().AnyAsync(b => b.PublisherId == id))
            Error = "Nhà xuất bản đang gắn với sách. Hãy đổi nhà xuất bản của sách trước.";
        else { db.Publishers.Remove(publisher); await db.SaveChangesAsync(); Notice = "Đã xóa nhà xuất bản."; }
        return RedirectToPage(new { Q });
    }
    private async Task LoadAsync()
    {
        var query = db.Publishers.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(Q)) query = query.Where(p => p.Name.ToLower().Contains(Q.Trim().ToLower()));
        Publishers = await query.OrderBy(p => p.Name).ToListAsync();
        BookCounts = await db.Books.IgnoreQueryFilters().AsNoTracking().Where(b => b.PublisherId != null).GroupBy(b => b.PublisherId!.Value).Select(g => new { g.Key, Count = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.Count);
    }
}
