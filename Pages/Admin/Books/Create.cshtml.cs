using System.ComponentModel.DataAnnotations;
using BookUs.Data;
using BookUs.Models;
using BookUs.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace BookUs.Pages.Admin.Books;

public class CreateModel : PageModel
{
    private readonly ApplicationDbContext _db;
    private readonly CatalogManagementService _catalog;

    public CreateModel(ApplicationDbContext db, CatalogManagementService catalog) { _db = db; _catalog = catalog; }

    [BindProperty]
    public BookInput Input { get; set; } = new();
    [BindProperty] public IFormFile? CoverFile { get; set; }

    // Data cho Select / Checkboxes
    public List<Author> Authors { get; set; } = new();
    public List<CategoryOption> CategoryOptions { get; set; } = new();
    public List<Publisher> Publishers { get; set; } = new();

    public class CategoryOption
    {
        public int Id { get; set; }
        public string DisplayName { get; set; } = string.Empty;
    }

    public class BookInput : BookWriteInput { }

    public async Task OnGetAsync()
    {
        await LoadFormDataAsync();
        ViewData["Title"] = "Thêm sách mới";
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if(!ModelState.IsValid){await LoadFormDataAsync();return Page();}
        try
        {
            await _catalog.SaveAsync(null,Input,CoverFile);
            TempData["SuccessMessage"]="Đã lưu sách.";
            return RedirectToPage("./Index");
        }
        catch(KeyNotFoundException){return NotFound();}
        catch(Exception ex) when(ex is InvalidOperationException or IOException or DbUpdateException or ValidationException)
        {
            ModelState.AddModelError(CoverFile is null?"":nameof(CoverFile),ex is DbUpdateException?"Không lưu được sách; kiểm tra dữ liệu liên quan.":ex.Message);
            await LoadFormDataAsync();return Page();
        }
    }

    private async Task LoadFormDataAsync()
    {
        Authors    = await _db.Authors.OrderBy(a => a.FullName).ToListAsync();
        Publishers = await _db.Publishers.OrderBy(p => p.Name).ToListAsync();

        var categories = await _db.Categories.Include(c => c.ParentCategory).ToListAsync();
        CategoryOptions = categories
            .OrderBy(c => c.ParentCategory != null ? c.ParentCategory.Name : c.Name)
            .ThenBy(c => c.Name)
            .Select(c => new CategoryOption
            {
                Id = c.Id,
                DisplayName = c.ParentCategory != null
                    ? $"{c.ParentCategory.Name} › {c.Name}"
                    : c.Name
            })
            .ToList();
    }
}
