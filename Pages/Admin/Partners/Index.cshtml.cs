using System.ComponentModel.DataAnnotations;
using BookUs.Data;
using BookUs.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BookUs.Pages.Admin.Partners;

public class IndexModel(ApplicationDbContext db) : UiPage
{
    public List<Author> Authors { get; private set; } = [];
    public List<Publisher> Publishers { get; private set; } = [];
    [BindProperty] public Entry Input { get; set; } = new();
    [BindProperty] public string Editor { get; set; } = "";
    [BindProperty(SupportsGet = true)] public string? Tab { get; set; } = "authors";
    public bool ShowPublishers => Tab == "publishers";
    public class Entry
    {
        public int? Id { get; set; }
        [Required, MaxLength(200)] public string Name { get; set; } = "";
        [MaxLength(2000)] public string? Bio { get; set; }
    }
    public async Task OnGetAsync(int? editId = null)
    {
        Tab = ShowPublishers ? "publishers" : "authors";
        if (ShowPublishers) Publishers = await db.Publishers.OrderBy(x => x.Name).ToListAsync();
        else Authors = await db.Authors.OrderBy(x => x.FullName).ToListAsync();
        if (editId.HasValue)
        {
            if (ShowPublishers && Publishers.FirstOrDefault(x => x.Id == editId) is { } publisher)
                Input = new() { Id = publisher.Id, Name = publisher.Name };
            else if (!ShowPublishers && Authors.FirstOrDefault(x => x.Id == editId) is { } author)
                Input = new() { Id = author.Id, Name = author.FullName, Bio = author.Bio };
        }
    }
    public Task<IActionResult> OnPostAuthorAsync() => RunFormAsync(async () =>
    {
        var name = Input.Name?.Trim() ?? "";
        if (!ModelState.IsValid || name.Length == 0 || await db.Authors.AnyAsync(x => x.FullName == name && x.Id != Input.Id))
            throw new InvalidOperationException("Tên tác giả không hợp lệ hoặc đã tồn tại.");
        var item = Input.Id.HasValue ? await db.Authors.FindAsync(Input.Id.Value) : new Author();
        if (item is null) return NotFound();
        item.FullName = name;
        item.Bio = Input.Bio?.Trim();
        if (!Input.Id.HasValue) db.Authors.Add(item);
        await db.SaveChangesAsync();
        TempData["Notice"] = "Đã lưu tác giả.";
        return RedirectToPage(new { tab = "authors" });
    });
    public Task<IActionResult> OnPostPublisherAsync() => RunFormAsync(async () =>
    {
        var name = Input.Name?.Trim() ?? "";
        if (!ModelState.IsValid || name.Length == 0 || await db.Publishers.AnyAsync(x => x.Name == name && x.Id != Input.Id))
            throw new InvalidOperationException("Tên nhà xuất bản không hợp lệ hoặc đã tồn tại.");
        var item = Input.Id.HasValue ? await db.Publishers.FindAsync(Input.Id.Value) : new Publisher();
        if (item is null) return NotFound();
        item.Name = name;
        if (!Input.Id.HasValue) db.Publishers.Add(item);
        await db.SaveChangesAsync();
        TempData["Notice"] = "Đã lưu nhà xuất bản.";
        return RedirectToPage(new { tab = "publishers" });
    });
    public Task<IActionResult> OnPostDeleteAuthorAsync(int id) => RunAsync(async () =>
    {
        if (await db.BookAuthors.AnyAsync(x => x.AuthorId == id)) throw new InvalidOperationException("Tác giả đang gắn với sách.");
        var item = await db.Authors.FindAsync(id);
        if (item is null) return NotFound();
        db.Authors.Remove(item);
        await db.SaveChangesAsync();
        TempData["Notice"] = "Đã xóa tác giả.";
        return RedirectToPage(new { tab = "authors" });
    });
    public Task<IActionResult> OnPostDeletePublisherAsync(int id) => RunAsync(async () =>
    {
        if (await db.Books.IgnoreQueryFilters().AnyAsync(x => x.PublisherId == id)) throw new InvalidOperationException("Nhà xuất bản đang gắn với sách.");
        var item = await db.Publishers.FindAsync(id);
        if (item is null) return NotFound();
        db.Publishers.Remove(item);
        await db.SaveChangesAsync();
        TempData["Notice"] = "Đã xóa nhà xuất bản.";
        return RedirectToPage(new { tab = "publishers" });
    });

    private async Task<IActionResult> RunFormAsync(Func<Task<IActionResult>> action)
    {
        try { return await action(); }
        catch (Exception ex) when (ex is InvalidOperationException or DbUpdateException)
        {
            Tab = Editor == "publisher" ? "publishers" : "authors";
            ModelState.AddModelError("Input.Name", ex is DbUpdateException ? "Không lưu được; kiểm tra dữ liệu liên quan." : ex.Message);
            await OnGetAsync();
            return Page();
        }
    }
}
