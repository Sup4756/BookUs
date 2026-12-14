using System.ComponentModel.DataAnnotations;
using BookUs.Data;
using BookUs.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace BookUs.Pages.Admin.Categories;

public class IndexModel : PageModel
{
    private readonly ApplicationDbContext _db;

    public IndexModel(ApplicationDbContext db) => _db = db;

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

    // Tạo danh mục mới
    public async Task<IActionResult> OnPostCreateAsync()
    {
        if (!ModelState.IsValid || !await ValidParentAsync(null))
            return await InvalidAsync("Input.ParentCategoryId", "Tên danh mục hoặc danh mục cha không hợp lệ.");
        if (string.IsNullOrWhiteSpace(Input.Name))
            return await InvalidAsync("Input.Name", "Vui lòng nhập tên danh mục.");

        var trimmedName = Input.Name.Trim();

        // Kiểm tra trùng tên trong cùng cấp cha
        var exists = await _db.Categories.AnyAsync(c =>
            c.Name.ToLower() == trimmedName.ToLower() &&
            c.ParentCategoryId == Input.ParentCategoryId);

        if (exists)
            return await InvalidAsync("Input.Name", $"Danh mục \"{trimmedName}\" đã tồn tại ở cấp này.");

        var category = new Category
        {
            Name = trimmedName,
            ParentCategoryId = Input.ParentCategoryId
        };

        _db.Categories.Add(category);
        await _db.SaveChangesAsync();

        SuccessMessage = $"Đã thêm thành công danh mục \"{category.Name}\"!";
        return RedirectToPage();
    }

    // Cập nhật danh mục
    public async Task<IActionResult> OnPostEditAsync()
    {
        if (!ModelState.IsValid || !await ValidParentAsync(Input.Id))
            return await InvalidAsync("Input.ParentCategoryId", "Tên danh mục hoặc danh mục cha không hợp lệ; không được tạo chu trình.");
        if (!Input.Id.HasValue) return RedirectToPage();

        var cat = await _db.Categories.FindAsync(Input.Id.Value);
        if (cat == null)
        {
            ErrorMessage = "Không tìm thấy danh mục yêu cầu.";
            return RedirectToPage();
        }

        if (string.IsNullOrWhiteSpace(Input.Name))
            return await InvalidAsync("Input.Name", "Tên danh mục không được để trống.");

        // Không cho phép chọn chính nó làm cha
        if (Input.ParentCategoryId == cat.Id)
            return await InvalidAsync("Input.ParentCategoryId", "Một danh mục không thể làm cha của chính nó.");

        var name = Input.Name.Trim();
        if (await _db.Categories.AnyAsync(c => c.Id != cat.Id && c.Name.ToLower() == name.ToLower() && c.ParentCategoryId == Input.ParentCategoryId))
            return await InvalidAsync("Input.Name", "Tên danh mục đã tồn tại ở cấp này.");

        cat.Name = Input.Name.Trim();
        cat.ParentCategoryId = Input.ParentCategoryId;

        await _db.SaveChangesAsync();
        SuccessMessage = $"Đã cập nhật danh mục \"{cat.Name}\"!";
        return RedirectToPage();
    }

    // Xóa danh mục (Ràng buộc an toàn)
    public async Task<IActionResult> OnPostDeleteAsync(int id)
    {
        var cat = await _db.Categories
            .Include(c => c.Children)
            .FirstOrDefaultAsync(c => c.Id == id);

        if (cat == null)
        {
            ErrorMessage = "Không tìm thấy danh mục.";
            return RedirectToPage();
        }

        // Ràng buộc 1: Có danh mục con
        if (cat.Children.Any())
        {
            ErrorMessage = $"Không thể xóa danh mục \"{cat.Name}\" vì đang có {cat.Children.Count} danh mục con trực thuộc.";
            return RedirectToPage();
        }

        // Ràng buộc 2: Đang có sách thuộc danh mục này
        var bookCount = await _db.BookCategories.IgnoreQueryFilters().CountAsync(bc => bc.CategoryId == id);
        if (bookCount > 0)
        {
            ErrorMessage = $"Không thể xóa danh mục \"{cat.Name}\" vì đang có {bookCount} đầu sách thuộc danh mục này.";
            return RedirectToPage();
        }

        _db.Categories.Remove(cat);
        await _db.SaveChangesAsync();

        SuccessMessage = $"Đã xóa danh mục \"{cat.Name}\" thành công!";
        return RedirectToPage();
    }

    private async Task<bool> ValidParentAsync(int? id)
    {
        var parentId = Input.ParentCategoryId;
        var seen = new HashSet<int>();
        while (parentId.HasValue)
        {
            if (parentId == id || !seen.Add(parentId.Value)) return false;
            var parent = await _db.Categories.FindAsync(parentId.Value);
            if (parent is null) return false;
            parentId = parent.ParentCategoryId;
        }
        return true;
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
