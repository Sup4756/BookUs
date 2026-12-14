using BookUs.Data;
using BookUs.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace BookUs.Pages.Admin.Collections;

public class IndexModel(ApplicationDbContext db) : PageModel
{
    public List<BookCollection> Collections { get; private set; } = [];
    public List<BookCollectionItem> Items { get; private set; } = [];
    public List<BookFormatGuide> Guides { get; private set; } = [];
    public List<Book> Books { get; private set; } = [];
    public List<Category> Categories { get; private set; } = [];
    [TempData] public string? Notice { get; set; }
    [TempData] public string? Error { get; set; }
    public async Task OnGetAsync()
    {
        Collections = await db.BookCollections.AsNoTracking().OrderBy(c => c.Name).ToListAsync();
        Items = await db.BookCollectionItems.AsNoTracking().ToListAsync();
        Guides = await db.BookFormatGuides.AsNoTracking().ToListAsync();
        Books = await db.Books.IgnoreQueryFilters().AsNoTracking().OrderBy(b => b.Title).ToListAsync();
        Categories = await db.Categories.AsNoTracking().OrderBy(c => c.Name).ToListAsync();
    }
    public async Task<IActionResult> OnPostCollectionAsync(int? id, string name, string? description)
    {
        name = name?.Trim() ?? "";
        if (name.Length is < 1 or > 150 || description?.Length > 500) Error = "Thông tin bộ sưu tập không hợp lệ.";
        else if (await db.BookCollections.AnyAsync(c => c.Id != id && c.Name.ToLower() == name.ToLower())) Error = "Tên bộ sưu tập đã tồn tại.";
        else
        {
            var collection = id.HasValue ? await db.BookCollections.FindAsync(id.Value) : null;
            if (id.HasValue && collection is null) Error = "Không tìm thấy bộ sưu tập.";
            else { collection ??= new BookCollection(); if (!id.HasValue) db.BookCollections.Add(collection); collection.Name = name; collection.Description = description?.Trim(); await db.SaveChangesAsync(); Notice = "Đã lưu bộ sưu tập."; }
        }
        return RedirectToPage();
    }
    public async Task<IActionResult> OnPostDeleteAsync(int id)
    {
        var collection = await db.BookCollections.FindAsync(id);
        if (collection is null) Error = "Không tìm thấy bộ sưu tập.";
        else { db.BookCollectionItems.RemoveRange(db.BookCollectionItems.Where(i => i.CollectionId == id)); db.BookCollections.Remove(collection); await db.SaveChangesAsync(); Notice = "Đã xóa bộ sưu tập."; }
        return RedirectToPage();
    }
    public async Task<IActionResult> OnPostItemAsync(int collectionId, int bookId, bool remove = false)
    {
        var item = await db.BookCollectionItems.FindAsync(bookId, collectionId);
        if (remove && item is not null) db.BookCollectionItems.Remove(item);
        else if (!remove && item is null && await db.BookCollections.AnyAsync(c => c.Id == collectionId) && await db.Books.IgnoreQueryFilters().AnyAsync(b => b.Id == bookId))
            db.BookCollectionItems.Add(new BookCollectionItem { CollectionId = collectionId, BookId = bookId });
        await db.SaveChangesAsync(); return RedirectToPage();
    }
    public async Task<IActionResult> OnPostGuideAsync(int categoryId, string formatName, string dimensions, string? note)
    {
        if (!await db.Categories.AnyAsync(c => c.Id == categoryId) || string.IsNullOrWhiteSpace(formatName) || string.IsNullOrWhiteSpace(dimensions) || formatName.Length > 100 || dimensions.Length > 100 || note?.Length > 300)
            Error = "Thông tin khổ sách không hợp lệ.";
        else { db.BookFormatGuides.Add(new BookFormatGuide { CategoryId = categoryId, FormatName = formatName.Trim(), Dimensions = dimensions.Trim(), Note = note?.Trim() }); await db.SaveChangesAsync(); Notice = "Đã thêm thông tin khổ sách."; }
        return RedirectToPage();
    }
    public async Task<IActionResult> OnPostDeleteGuideAsync(int id)
    {
        var guide = await db.BookFormatGuides.FindAsync(id);
        if (guide is not null) { db.BookFormatGuides.Remove(guide); await db.SaveChangesAsync(); }
        return RedirectToPage();
    }
}
