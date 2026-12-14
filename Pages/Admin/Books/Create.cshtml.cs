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
    private readonly BookCoverUpload _covers;

    public CreateModel(ApplicationDbContext db, BookCoverUpload covers) { _db = db; _covers = covers; }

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

    public class BookInput
    {
        [Required(ErrorMessage = "Vui lòng nhập tên sách")]
        [MaxLength(500, ErrorMessage = "Tên sách tối đa 500 ký tự")]
        public string Title { get; set; } = string.Empty;

        [MaxLength(32), Isbn13]
        public string? ISBN { get; set; }

        [MaxLength(50, ErrorMessage = "Mã SKU tối đa 50 ký tự")]
        public string? SKU { get; set; }

        [MaxLength(5000)] public string? Description { get; set; }

        [MaxLength(500), CoverPath]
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
        [MaxLength(1000)] public string? AuthorNames { get; set; }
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

        Input.ISBN = CatalogRules.NormalizeIsbn(Input.ISBN);
        if (string.IsNullOrWhiteSpace(Input.Title)) ModelState.AddModelError("Input.Title", "Tên sách không được trống.");
        if (Input.PublisherId.HasValue && !await _db.Publishers.AnyAsync(x => x.Id == Input.PublisherId))
            ModelState.AddModelError("Input.PublisherId", "Nhà xuất bản không hợp lệ.");
        Input.SelectedAuthorIds = Input.SelectedAuthorIds.Distinct().ToList();
        if (AuthorNames.Parse(Input.AuthorNames).Any(x => x.Length > 200))
            ModelState.AddModelError("Input.AuthorNames", "Mỗi tên tác giả tối đa 200 ký tự.");
        Input.SelectedCategoryIds = Input.SelectedCategoryIds.Distinct().ToList();
        if (await _db.Authors.CountAsync(x => Input.SelectedAuthorIds.Contains(x.Id)) != Input.SelectedAuthorIds.Count ||
            await _db.Categories.CountAsync(x => Input.SelectedCategoryIds.Contains(x.Id)) != Input.SelectedCategoryIds.Count)
            ModelState.AddModelError("", "Tác giả hoặc danh mục không hợp lệ.");
        // Kiểm tra trùng mã ISBN
        if (!string.IsNullOrWhiteSpace(Input.ISBN))
        {
            var isbnExists = await _db.Books.IgnoreQueryFilters().AnyAsync(b => b.ISBN == Input.ISBN);
            if (isbnExists)
                ModelState.AddModelError("Input.ISBN", "Mã ISBN này đã tồn tại trong hệ thống (ràng buộc Unique Index).");
        }


        if (!ModelState.IsValid)
        {
            await LoadFormDataAsync();
            return Page();
        }

        string? newCover = null;
        try
        {
        if (CoverFile is not null) newCover = await _covers.SaveAsync(CoverFile);
        await using var transaction = await _db.Database.BeginTransactionAsync();
        var authorIds = Input.SelectedAuthorIds.Concat(await AuthorNames.ResolveAsync(_db, Input.AuthorNames)).Distinct().ToArray();
        // Tạo Book entity
        var book = new Book
        {
            Title         = Input.Title.Trim(),
            ISBN          = string.IsNullOrWhiteSpace(Input.ISBN) ? null : Input.ISBN.Trim(),
            SKU           = CatalogRules.NewSku(),
            Description   = Input.Description?.Trim(),
            CoverImageUrl = newCover ?? (string.IsNullOrWhiteSpace(Input.CoverImageUrl) ? null : Input.CoverImageUrl.Trim()),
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
        if (authorIds.Length > 0)
        {
            foreach (var authorId in authorIds)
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
        catch (Exception ex) when (ex is InvalidOperationException or IOException or DbUpdateException)
        {
            _covers.DeleteNew(newCover);
            ModelState.AddModelError(CoverFile is null ? "" : nameof(CoverFile), ex is DbUpdateException ? "Không lưu được sách; kiểm tra dữ liệu trùng và thử lại." : ex.Message);
            await LoadFormDataAsync();
            return Page();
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
