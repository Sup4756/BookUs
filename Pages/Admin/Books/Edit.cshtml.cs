using System.ComponentModel.DataAnnotations;
using BookUs.Data;
using BookUs.Models;
using BookUs.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace BookUs.Pages.Admin.Books;

public class EditModel : UiPage
{
    private readonly ApplicationDbContext _db;
    private readonly InventoryService _inventory;

    public EditModel(ApplicationDbContext db, InventoryService inventory) { _db = db; _inventory = inventory; }

    [BindProperty]
    public BookEditInput Input { get; set; } = new();

    public int BookId { get; set; }
    public string CurrentTitle { get; set; } = string.Empty;
    public int CurrentStock { get; set; }
    public List<InventoryAdjustment> StockHistory { get; set; } = [];

    // Data cho Select / Checkboxes
    public List<Author> Authors { get; set; } = new();
    public List<CategoryOption> CategoryOptions { get; set; } = new();
    public List<Publisher> Publishers { get; set; } = new();

    public class CategoryOption
    {
        public int Id { get; set; }
        public string DisplayName { get; set; } = string.Empty;
    }

    public class BookEditInput
    {
        public int Id { get; set; }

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
        public int StockQuantity { get; set; }

        [Range(1, 10000, ErrorMessage = "Số trang không hợp lệ")]
        public int? Pages { get; set; }

        [Range(1800, 2100, ErrorMessage = "Năm xuất bản không hợp lệ")]
        public int? PublishYear { get; set; }

        public int? PublisherId { get; set; }

        public bool IsDeleted { get; set; }
        public bool IsForSale { get; set; } = true;

        public List<int> SelectedAuthorIds { get; set; } = new();
        public List<int> SelectedCategoryIds { get; set; } = new();
    }

    public async Task<IActionResult> OnGetAsync(int id)
    {
        var book = await _db.Books
            .IgnoreQueryFilters()
            .Include(b => b.BookAuthors)
            .Include(b => b.BookCategories)
            .FirstOrDefaultAsync(b => b.Id == id);

        if (book == null) return NotFound();

        BookId = book.Id;
        CurrentTitle = book.Title;
        CurrentStock = book.StockQuantity;
        StockHistory = await _db.InventoryAdjustments.Where(x => x.BookId == id).OrderByDescending(x => x.Id).Take(20).ToListAsync();

        Input = new BookEditInput
        {
            Id                  = book.Id,
            Title               = book.Title,
            ISBN                = book.ISBN,
            SKU                 = book.SKU,
            Description         = book.Description,
            CoverImageUrl       = book.CoverImageUrl,
            OriginalPrice       = book.OriginalPrice,
            SalePrice           = book.SalePrice,
            StockQuantity       = book.StockQuantity,
            Pages               = book.Pages,
            PublishYear         = book.PublishYear,
            PublisherId         = book.PublisherId,
            IsDeleted           = book.IsDeleted,
            IsForSale           = book.IsForSale,
            SelectedAuthorIds   = book.BookAuthors.Select(ba => ba.AuthorId).ToList(),
            SelectedCategoryIds = book.BookCategories.Select(bc => bc.CategoryId).ToList()
        };

        await LoadFormDataAsync();
        ViewData["Title"] = $"Sửa sách: {book.Title}";
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(int id)
    {
        var book = await _db.Books
            .IgnoreQueryFilters()
            .Include(b => b.BookAuthors)
            .Include(b => b.BookCategories)
            .FirstOrDefaultAsync(b => b.Id == id);

        if (book == null) return NotFound();

        BookId = book.Id;
        CurrentTitle = book.Title;

        // Ràng buộc giá bán <= giá bìa
        if (Input.SalePrice > Input.OriginalPrice)
        {
            ModelState.AddModelError("Input.SalePrice", "Giá bán không được lớn hơn giá bìa (OriginalPrice).");
        }

        Input.ISBN = CatalogRules.NormalizeIsbn(Input.ISBN);
        if (string.IsNullOrWhiteSpace(Input.Title)) ModelState.AddModelError("Input.Title", "Tên sách không được trống.");
        if (Input.PublisherId.HasValue && !await _db.Publishers.AnyAsync(x => x.Id == Input.PublisherId))
            ModelState.AddModelError("Input.PublisherId", "Nhà xuất bản không hợp lệ.");
        Input.SelectedAuthorIds = Input.SelectedAuthorIds.Distinct().ToList();
        Input.SelectedCategoryIds = Input.SelectedCategoryIds.Distinct().ToList();
        if (await _db.Authors.CountAsync(x => Input.SelectedAuthorIds.Contains(x.Id)) != Input.SelectedAuthorIds.Count ||
            await _db.Categories.CountAsync(x => Input.SelectedCategoryIds.Contains(x.Id)) != Input.SelectedCategoryIds.Count)
            ModelState.AddModelError("", "Tác giả hoặc danh mục không hợp lệ.");
        // Kiểm tra trùng ISBN (ngoại trừ cuốn sách hiện tại)
        if (!string.IsNullOrWhiteSpace(Input.ISBN))
        {
            var isbnExists = await _db.Books
                .IgnoreQueryFilters()
                .AnyAsync(b => b.ISBN == Input.ISBN && b.Id != id);
            if (isbnExists)
                ModelState.AddModelError("Input.ISBN", "Mã ISBN này đã được sử dụng bởi cuốn sách khác.");
        }

        // Kiểm tra trùng SKU (ngoại trừ cuốn sách hiện tại)
        if (!string.IsNullOrWhiteSpace(Input.SKU))
        {
            var skuExists = await _db.Books
                .IgnoreQueryFilters()
                .AnyAsync(b => b.SKU == Input.SKU && b.Id != id);
            if (skuExists)
                ModelState.AddModelError("Input.SKU", "Mã SKU này đã được sử dụng bởi cuốn sách khác.");
        }

        if (!ModelState.IsValid)
        {
            await LoadFormDataAsync();
            return Page();
        }

        // Cập nhật các trường thông tin cơ bản
        book.Title         = Input.Title.Trim();
        book.ISBN          = string.IsNullOrWhiteSpace(Input.ISBN) ? null : Input.ISBN.Trim();
        // SKU is immutable; posted changes are ignored.
        book.Description   = Input.Description?.Trim();
        book.CoverImageUrl = string.IsNullOrWhiteSpace(Input.CoverImageUrl) ? null : Input.CoverImageUrl.Trim();
        book.OriginalPrice = Input.OriginalPrice;
        book.SalePrice     = Input.SalePrice;
        // Stock changes only through AdjustAsync, so a stale edit form cannot overwrite orders.
        book.Pages         = Input.Pages;
        book.PublishYear   = Input.PublishYear;
        book.PublisherId   = Input.PublisherId;
        book.IsDeleted     = Input.IsDeleted;
        book.IsForSale     = Input.IsForSale;

        // Đồng bộ Tác giả (Many-to-Many)
        var existingAuthorIds = book.BookAuthors.Select(ba => ba.AuthorId).ToHashSet();
        var selectedAuthorIds = Input.SelectedAuthorIds.ToHashSet();

        // Xóa những tác giả bị bỏ chọn
        var authorsToRemove = book.BookAuthors.Where(ba => !selectedAuthorIds.Contains(ba.AuthorId)).ToList();
        foreach (var ba in authorsToRemove)
            _db.BookAuthors.Remove(ba);

        // Thêm những tác giả mới được chọn
        foreach (var authorId in selectedAuthorIds.Where(aid => !existingAuthorIds.Contains(aid)))
            _db.BookAuthors.Add(new BookAuthor { BookId = book.Id, AuthorId = authorId });

        // Đồng bộ Danh mục (Many-to-Many)
        var existingCategoryIds = book.BookCategories.Select(bc => bc.CategoryId).ToHashSet();
        var selectedCategoryIds = Input.SelectedCategoryIds.ToHashSet();

        // Xóa những danh mục bị bỏ chọn
        var categoriesToRemove = book.BookCategories.Where(bc => !selectedCategoryIds.Contains(bc.CategoryId)).ToList();
        foreach (var bc in categoriesToRemove)
            _db.BookCategories.Remove(bc);

        // Thêm danh mục mới được chọn
        foreach (var catId in selectedCategoryIds.Where(cid => !existingCategoryIds.Contains(cid)))
            _db.BookCategories.Add(new BookCategory { BookId = book.Id, CategoryId = catId });

        await _db.SaveChangesAsync();

        TempData["SuccessMessage"] = $"Đã cập nhật thành công cuốn sách \"{book.Title}\"!";
        return RedirectToPage("./Index");
    }

    public Task<IActionResult> OnPostAdjustAsync(int id, int delta, string reason) => RunAsync(async () =>
    {
        await _inventory.AdjustAsync(id, delta, reason);
        TempData["SuccessMessage"] = "Đã cập nhật tồn kho.";
        return RedirectToPage(new { id });
    });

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
