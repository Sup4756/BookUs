using System.ComponentModel.DataAnnotations;
using BookUs.Data;
using BookUs.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace BookUs.Pages.Admin.Authors;

public class IndexModel(ApplicationDbContext db) : PageModel
{
    [BindProperty(SupportsGet = true)] public string? Q { get; set; }
    [BindProperty] public AuthorInput Input { get; set; } = new();
    public List<Author> Authors { get; private set; } = [];
    public Dictionary<int, int> BookCounts { get; private set; } = [];
    [TempData] public string? Notice { get; set; }
    [TempData] public string? Error { get; set; }
    public class AuthorInput
    {
        public int? Id { get; set; }
        [Required, StringLength(200)] public string Name { get; set; } = "";
        [StringLength(2000)] public string? Bio { get; set; }
    }
    public async Task OnGetAsync() => await LoadAsync();
    public async Task<IActionResult> OnPostSaveAsync()
    {
        Input.Name = Input.Name?.Trim() ?? "";
        if (Input.Name.Length == 0 || Input.Name.Length > 200) ModelState.AddModelError("Input.Name", "Tên tác giả phải có từ 1 đến 200 ký tự.");
        if (Input.Bio?.Length > 2000) ModelState.AddModelError("Input.Bio", "Tiểu sử tối đa 2000 ký tự.");
        if (await db.Authors.AnyAsync(a => a.Id != Input.Id && a.FullName.ToLower() == Input.Name.ToLower()))
            ModelState.AddModelError("Input.Name", "Tác giả này đã tồn tại.");
        Author? author = null;
        if (Input.Id.HasValue)
        {
            author = await db.Authors.FindAsync(Input.Id.Value);
            if (author is null) ModelState.AddModelError("Input.Id", "Không tìm thấy tác giả.");
        }
        if (!ModelState.IsValid) { await LoadAsync(); return Page(); }
        author ??= new Author();
        if (!Input.Id.HasValue) db.Authors.Add(author);
        author.FullName = Input.Name;
        author.Bio = Input.Bio?.Trim();
        await db.SaveChangesAsync();
        Notice = "Đã lưu tác giả.";
        return RedirectToPage(new { Q });
    }
    public async Task<IActionResult> OnPostDeleteAsync(int id)
    {
        var author = await db.Authors.FindAsync(id);
        if (author is null) Error = "Không tìm thấy tác giả.";
        else if (await db.BookAuthors.AnyAsync(a => a.AuthorId == id)) Error = "Tác giả đang gắn với sách. Hãy đổi tác giả của sách trước.";
        else { db.Authors.Remove(author); await db.SaveChangesAsync(); Notice = "Đã xóa tác giả."; }
        return RedirectToPage(new { Q });
    }
    private async Task LoadAsync()
    {
        var query = db.Authors.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(Q)) query = query.Where(a => a.FullName.ToLower().Contains(Q.Trim().ToLower()));
        Authors = await query.OrderBy(a => a.FullName).ToListAsync();
        BookCounts = await db.BookAuthors.AsNoTracking().GroupBy(a => a.AuthorId).Select(g => new { g.Key, Count = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.Count);
    }
}
