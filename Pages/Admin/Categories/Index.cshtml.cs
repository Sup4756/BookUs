using System.ComponentModel.DataAnnotations;
using BookUs.Data;
using BookUs.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace BookUs.Pages.Admin.Categories;

public class IndexModel(ApplicationDbContext db) : PageModel
{
    public List<Category> Categories { get; private set; } = [];
    public List<Category> RootCategories { get; private set; } = [];
    public Dictionary<int, int> BookCounts { get; private set; } = [];
    public Dictionary<int, string> ParentNames { get; private set; } = [];
    [BindProperty(SupportsGet = true)] public string? Search { get; set; }
    [BindProperty] public CategoryInput Input { get; set; } = new();
    [TempData] public string? SuccessMessage { get; set; }
    [TempData] public string? ErrorMessage { get; set; }

    public class CategoryInput
    {
        public int? Id { get; set; }
        [Required(ErrorMessage = "Vui lòng nhập tên danh mục.")]
        [StringLength(100, ErrorMessage = "Tên danh mục tối đa 100 ký tự.")]
        public string Name { get; set; } = "";
        public int? ParentCategoryId { get; set; }
    }

    public async Task OnGetAsync() => await LoadDataAsync();

    public async Task<IActionResult> OnPostCreateAsync()
    {
        if (!await ValidateInputAsync()) return await InvalidAsync();
        var category = new Category { Name = Input.Name.Trim(), ParentCategoryId = Input.ParentCategoryId };
        db.Categories.Add(category);
        await db.SaveChangesAsync();
        SuccessMessage = $"Đã thêm danh mục “{category.Name}”.";
        return RedirectToPage(new { Search });
    }

    public async Task<IActionResult> OnPostEditAsync()
    {
        var category = Input.Id.HasValue ? await db.Categories.FindAsync(Input.Id.Value) : null;
        if (category is null) { ErrorMessage = "Không tìm thấy danh mục."; return RedirectToPage(new { Search }); }
        if (!await ValidateInputAsync(category.Id)) return await InvalidAsync();
        category.Name = Input.Name.Trim();
        category.ParentCategoryId = Input.ParentCategoryId;
        await db.SaveChangesAsync();
        SuccessMessage = $"Đã cập nhật danh mục “{category.Name}”.";
        return RedirectToPage(new { Search });
    }

    public async Task<IActionResult> OnPostDeleteAsync(int id)
    {
        var category = await db.Categories.FindAsync(id);
        if (category is null) { ErrorMessage = "Không tìm thấy danh mục."; return RedirectToPage(new { Search }); }
        if (await db.Categories.AnyAsync(c => c.ParentCategoryId == id))
            ErrorMessage = "Hãy chuyển hoặc xóa các danh mục con trước.";
        else if (await db.BookCategories.AnyAsync(b => b.CategoryId == id))
            ErrorMessage = "Danh mục đang có sách. Hãy chuyển sách sang danh mục khác trước.";
        else
        {
            db.Categories.Remove(category);
            await db.SaveChangesAsync();
            SuccessMessage = $"Đã xóa danh mục “{category.Name}”.";
        }
        return RedirectToPage(new { Search });
    }

    private async Task<bool> ValidateInputAsync(int? editId = null)
    {
        Input.Name = Input.Name?.Trim() ?? "";
        if (Input.Name.Length == 0) ModelState.AddModelError("Input.Name", "Vui lòng nhập tên danh mục.");
        if (Input.Name.Length > 100) ModelState.AddModelError("Input.Name", "Tên danh mục tối đa 100 ký tự.");
        if (Input.ParentCategoryId.HasValue)
        {
            var parent = await db.Categories.FindAsync(Input.ParentCategoryId.Value);
            if (parent is null || parent.ParentCategoryId.HasValue || parent.Id == editId)
                ModelState.AddModelError("Input.ParentCategoryId", "Danh mục cha phải là danh mục gốc khác với danh mục đang sửa.");
            if (editId.HasValue && await db.Categories.AnyAsync(c => c.ParentCategoryId == editId.Value))
                ModelState.AddModelError("Input.ParentCategoryId", "Hãy chuyển các danh mục con trước khi đặt danh mục này làm con.");
        }
        if (Input.Name.Length is > 0 and <= 100 && await db.Categories.AnyAsync(c => c.Id != editId && c.ParentCategoryId == Input.ParentCategoryId && c.Name.ToLower() == Input.Name.ToLower()))
            ModelState.AddModelError("Input.Name", "Tên danh mục đã có ở cùng cấp.");
        return ModelState.IsValid;
    }

    private async Task<IActionResult> InvalidAsync()
    {
        await LoadDataAsync();
        return Page();
    }

    private async Task LoadDataAsync()
    {
        var all = await db.Categories.AsNoTracking().OrderBy(c => c.Name).ToListAsync();
        RootCategories = all.Where(c => c.ParentCategoryId is null).ToList();
        ParentNames = all.ToDictionary(c => c.Id, c => c.Name);
        var query = Search?.Trim();
        Categories = string.IsNullOrEmpty(query) ? all : all.Where(c => c.Name.Contains(query, StringComparison.OrdinalIgnoreCase) || (c.ParentCategoryId.HasValue && ParentNames[c.ParentCategoryId.Value].Contains(query, StringComparison.OrdinalIgnoreCase))).ToList();
        BookCounts = await db.BookCategories.AsNoTracking().GroupBy(x => x.CategoryId).Select(g => new { g.Key, Count = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.Count);
    }
}
