using System.ComponentModel.DataAnnotations;
using BookUs.Data;
using BookUs.Services;
using BookUs.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace BookUs.Pages.Admin.Categories;

public class IndexModel : PageModel
{
    private readonly ApplicationDbContext _db;

    private readonly CatalogManagementService _catalog;
    public IndexModel(ApplicationDbContext db,CatalogManagementService catalog) { _db=db;_catalog=catalog; }

    public List<Category> RootCategories { get; set; } = new();
    public List<Category> AllCategories { get; set; } = new();
    public Dictionary<int, int> BookCounts { get; set; } = new();

    [BindProperty]
    public CategoryInput Input { get; set; } = new();

    [TempData] public string? SuccessMessage { get; set; }
    [TempData] public string? ErrorMessage   { get; set; }

    public class CategoryInput
    {
        public int? Id { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập tên danh mục")]
        [MaxLength(100, ErrorMessage = "Tên danh mục tối đa 100 ký tự")]
        public string Name { get; set; } = string.Empty;

        public int? ParentCategoryId { get; set; }
    }

    public async Task<IActionResult> OnGetAsync(int? editId)
    {
        await LoadDataAsync();
        ViewData["Title"] = "Quản lý danh mục";
        if (editId.HasValue)
        {
            var category = AllCategories.SingleOrDefault(x => x.Id == editId.Value);
            if (category is null) return NotFound();
            Input = new() { Id = category.Id, Name = category.Name, ParentCategoryId = category.ParentCategoryId };
        }
        return Page();
    }

    public Task<IActionResult> OnPostCreateAsync()=>SaveAsync(null);
    public Task<IActionResult> OnPostEditAsync()=>Input.Id.HasValue?SaveAsync(Input.Id):Task.FromResult<IActionResult>(RedirectToPage());
    private async Task<IActionResult> SaveAsync(int? id)
    {
        if(!ModelState.IsValid)return await InvalidAsync("Input.Name","Tên danh mục không hợp lệ.");
        try {await _catalog.SaveCategoryAsync(id,Input.Name,Input.ParentCategoryId);SuccessMessage="Đã lưu danh mục.";return RedirectToPage();}
        catch(Exception ex) when(ex is InvalidOperationException or DbUpdateException or KeyNotFoundException)
        {return await InvalidAsync("Input.Name",ex is DbUpdateException?"Dữ liệu đã thay đổi.":ex.Message);}
    }
    public async Task<IActionResult> OnPostDeleteAsync(int id)
    {
        try {await _catalog.DeleteCategoryAsync(id);SuccessMessage="Đã xóa danh mục.";}
        catch(Exception ex) when(ex is InvalidOperationException or DbUpdateException or KeyNotFoundException){ErrorMessage=ex is DbUpdateException?"Danh mục còn liên kết.":ex.Message;}
        return RedirectToPage();
    }

    private async Task LoadDataAsync()
    {
        RootCategories = await _db.Categories
            .Include(c => c.Children)
            .Where(c => c.ParentCategoryId == null)
            .OrderBy(c => c.Name)
            .ToListAsync();

        AllCategories = await _db.Categories
            .OrderBy(c => c.Name)
            .ToListAsync();

        // Đếm số sách theo CategoryId
        BookCounts = await _db.BookCategories
            .GroupBy(bc => bc.CategoryId)
            .Select(g => new { CategoryId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.CategoryId, x => x.Count);
    }

    private async Task<IActionResult> InvalidAsync(string field, string message)
    {
        ModelState.AddModelError(field, message);
        await LoadDataAsync();
        ViewData["Title"] = "Quản lý danh mục";
        return Page();
    }
}
