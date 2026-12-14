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
    private readonly IWebHostEnvironment _env;

    public CreateModel(ApplicationDbContext db, IWebHostEnvironment env) { _db = db; _env = env; }

    [BindProperty] public IFormFile? CoverFile { get; set; }

    [BindProperty]
    public BookInput Input { get; set; } = new();

    // Data cho Select / Checkboxes
    public List<Author> Authors { get; set; } = new();
    public List<CategoryOption> CategoryOptions { get; set; } = new();
    public List<Publisher> Publishers { get; set; } = new();

    public class CategoryOption
    {
        public int Id { get; set; }
        public string DisplayName { get; set; } = string.Empty;
    }

    public class BookInput
    {
        [Required(ErrorMessage = "Vui lòng nhập tên sách")]
        [MaxLength(500, ErrorMessage = "Tên sách tối đa 500 ký tự")]
        public string Title { get; set; } = string.Empty;

        [MaxLength(13, ErrorMessage = "Mã ISBN tối đa 13 ký tự")]
        [RegularExpression(@"^[0-9]{10,13}$", ErrorMessage = "ISBN phải gồm 10 đến 13 chữ số")]
        public string? ISBN { get; set; }

        [MaxLength(50, ErrorMessage = "Mã SKU tối đa 50 ký tự")]
        public string? SKU { get; set; }

        public string? Description { get; set; }

        [MaxLength(500)]
        public string? CoverImageUrl { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập giá bìa")]
        [Range(1000, 100000000, ErrorMessage = "Giá bìa tối thiểu 1.000đ")]
        public decimal OriginalPrice { get; set; }

        [Required(ErrorMessage = "Vui lòng nhập giá bán")]
        [Range(0, 100000000, ErrorMessage = "Giá bán không hợp lệ")]
        public decimal SalePrice { get; set; }

        [Range(0, 1000000, ErrorMessage = "Số lượng tồn kho không hợp lệ")]
        public int StockQuantity { get; set; } = 10;

        [Range(1, 10000, ErrorMessage = "Số trang không hợp lệ")]
        public int? Pages { get; set; }

        [Range(1800, 2100, ErrorMessage = "Năm xuất bản không hợp lệ")]
        public int? PublishYear { get; set; } = DateTime.UtcNow.Year;

        public int? PublisherId { get; set; }

        public List<int> SelectedAuthorIds { get; set; } = new();
        public List<int> SelectedCategoryIds { get; set; } = new();
    }

    public async Task OnGetAsync()
    {
        await LoadFormDataAsync();
        ViewData["Title"] = "Thêm sách mới";
    }

    public async Task<IActionResult> OnPostAsync()
    {
        // Kiểm tra ràng buộc nghiệp vụ: Giá bán <= Giá gốc
        if (Input.SalePrice > Input.OriginalPrice)
        {
            ModelState.AddModelError("Input.SalePrice", "Giá bán không được lớn hơn giá bìa (OriginalPrice).");
        }

        // Kiểm tra trùng mã ISBN
        if (!string.IsNullOrWhiteSpace(Input.ISBN))
        {
            var isbnExists = await _db.Books.IgnoreQueryFilters().AnyAsync(b => b.ISBN == Input.ISBN);
            if (isbnExists)
                ModelState.AddModelError("Input.ISBN", "Mã ISBN này đã tồn tại trong hệ thống (ràng buộc Unique Index).");
        }

        // Kiểm tra trùng mã SKU
        if (!string.IsNullOrWhiteSpace(Input.SKU))
        {
            var skuExists = await _db.Books.IgnoreQueryFilters().AnyAsync(b => b.SKU == Input.SKU);
            if (skuExists)
                ModelState.AddModelError("Input.SKU", "Mã SKU này đã tồn tại trong hệ thống (ràng buộc Unique Index).");
        }

        if (!ModelState.IsValid)
        {
            await LoadFormDataAsync();
            return Page();
        }

        string? uploadedUrl = null;
        if (CoverFile != null)
        {
            try
            {
                var result = await BookCoverUpload.SaveAsync(CoverFile, _env);
                if (result.Error != null) ModelState.AddModelError(nameof(CoverFile), result.Error);
                else uploadedUrl = result.Url;
            }
            catch (IOException) { ModelState.AddModelError(nameof(CoverFile), "Không lưu được ảnh. Vui lòng thử lại."); }
            catch (UnauthorizedAccessException) { ModelState.AddModelError(nameof(CoverFile), "Thư mục ảnh chưa có quyền ghi."); }
            if (!ModelState.IsValid) { await LoadFormDataAsync(); return Page(); }
        }
        try
        {
        await using var transaction = await _db.Database.BeginTransactionAsync();
        // Tạo Book entity
        var book = new Book
        {
            Title         = Input.Title.Trim(),
            ISBN          = string.IsNullOrWhiteSpace(Input.ISBN) ? null : Input.ISBN.Trim(),
            SKU           = string.IsNullOrWhiteSpace(Input.SKU) ? null : Input.SKU.Trim(),
            Description   = Input.Description?.Trim(),
            CoverImageUrl = uploadedUrl ?? (string.IsNullOrWhiteSpace(Input.CoverImageUrl) ? null : Input.CoverImageUrl.Trim()),
            OriginalPrice = Input.OriginalPrice,
            SalePrice     = Input.SalePrice,
            StockQuantity = Input.StockQuantity,
            Pages         = Input.Pages,
            PublishYear   = Input.PublishYear,
            PublisherId   = Input.PublisherId,
            CreatedAt     = DateTime.UtcNow,
            IsDeleted     = false,
            AverageRating = 0,
            ReviewCount   = 0
        };

        _db.Books.Add(book);
        await _db.SaveChangesAsync();

        // Gán Tác giả (Many-to-Many)
        if (Input.SelectedAuthorIds.Any())
        {
            foreach (var authorId in Input.SelectedAuthorIds)
            {
                _db.BookAuthors.Add(new BookAuthor { BookId = book.Id, AuthorId = authorId });
            }
        }

        // Gán Danh mục (Many-to-Many)
        if (Input.SelectedCategoryIds.Any())
        {
            foreach (var catId in Input.SelectedCategoryIds)
            {
                _db.BookCategories.Add(new BookCategory { BookId = book.Id, CategoryId = catId });
            }
        }

        await _db.SaveChangesAsync();

        await transaction.CommitAsync();
        TempData["SuccessMessage"] = $"Đã thêm thành công cuốn sách \"{book.Title}\"!";
        return RedirectToPage("./Index");
        }
        catch
        {
            BookCoverUpload.RemoveNewUpload(uploadedUrl, _env);
            throw;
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
