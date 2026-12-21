using System.ComponentModel.DataAnnotations;
using BookUs.Data;
using BookUs.Models;
using BookUs.Services;
using BookUs.Security;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace BookUs.Pages.Admin.Books;

public class EditModel : UiPage
{
    private readonly ApplicationDbContext _db;
    private readonly InventoryService _inventory;
    private readonly CatalogManagementService _catalog;
    private readonly CurrentActor _actor;
    private readonly PermissionAccess _access;
    public bool CanAdjustInventory {get;private set;}
    public bool CanManageCatalog {get;private set;}

    public EditModel(ApplicationDbContext db, InventoryService inventory, CatalogManagementService catalog,CurrentActor actor,PermissionAccess access) { _db = db; _inventory = inventory; _catalog = catalog;_actor=actor;_access=access; }

    [BindProperty]
    public BookEditInput Input { get; set; } = new();
    [BindProperty] public IFormFile? CoverFile { get; set; }

    public int BookId { get; set; }
    public string CurrentTitle { get; set; } = string.Empty;
    public int CurrentStock { get; set; }
    public List<InventoryAdjustment> StockHistory { get; set; } = [];
    public Dictionary<string, string> StockActors { get; set; } = [];

    // Data cho Select / Checkboxes
    public List<Author> Authors { get; set; } = new();
    public List<CategoryOption> CategoryOptions { get; set; } = new();
    public List<Publisher> Publishers { get; set; } = new();

    public class CategoryOption
    {
        public int Id { get; set; }
        public string DisplayName { get; set; } = string.Empty;
    }

    public class BookEditInput : BookWriteInput { public int Id {get;set;} }

    public async Task<IActionResult> OnGetAsync(int id)
    {
        var book = await _db.Books
            .IgnoreQueryFilters()
            .Include(b => b.BookAuthors)
            .Include(b => b.BookCategories)
            .FirstOrDefaultAsync(b => b.Id == id);

        if (book == null) return NotFound();

        await LoadBookStateAsync(book);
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
            AuthorNames         = string.Join(", ", await _db.Authors.Where(a => book.BookAuthors.Select(ba => ba.AuthorId).Contains(a.Id)).Select(a => a.FullName).ToListAsync()),
            SelectedCategoryIds = book.BookCategories.Select(bc => bc.CategoryId).ToList()
        };

        await LoadFormDataAsync();
        ViewData["Title"] = $"Sửa sách: {book.Title}";
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(int id)
    {
        var book=await _db.Books.IgnoreQueryFilters().AsNoTracking().SingleOrDefaultAsync(x=>x.Id==id);
        if(book is null)return NotFound();
        await LoadBookStateAsync(book);
        if(!ModelState.IsValid){await LoadFormDataAsync();return Page();}
        try
        {
            await _catalog.SaveAsync(id,Input,CoverFile);
            TempData["SuccessMessage"]="Đã lưu sách.";
            return RedirectToPage("./Index");
        }
        catch(KeyNotFoundException){return NotFound();}
        catch(UnauthorizedAccessException){return Forbid();}
        catch(Exception ex) when(ex is InvalidOperationException or IOException or DbUpdateException or ValidationException)
        {
            ModelState.AddModelError(CoverFile is null?"":nameof(CoverFile),ex is DbUpdateException?"Không lưu được sách; kiểm tra dữ liệu liên quan.":ex.Message);
            await LoadFormDataAsync();return Page();
        }
    }

    public Task<IActionResult> OnPostAdjustAsync(int id, int delta, string reason) => RunAsync(async () =>
    {
        await _inventory.AdjustAsync(id, delta, reason);
        TempData["SuccessMessage"] = "Đã cập nhật tồn kho.";
        return RedirectToPage(new { id });
    });

    private async Task LoadBookStateAsync(Book book)
    {
        var user=await _actor.RequireUserAsync();var grants=await _access.ForUserAsync(user.Id);
        CanAdjustInventory=grants.Contains(Permissions.Inventory);CanManageCatalog=grants.Contains(Permissions.Catalog);
        BookId=book.Id;CurrentTitle=book.Title;CurrentStock=book.StockQuantity;
        if(!CanAdjustInventory){StockHistory=[];StockActors=[];return;}
        StockHistory=await _db.InventoryAdjustments.Where(x=>x.BookId==book.Id).OrderByDescending(x=>x.Id).Take(20).ToListAsync();
        var actorIds=StockHistory.Select(x=>x.ActorUserId).ToArray();
        StockActors=await _db.Users.Where(x=>actorIds.Contains(x.Id)).ToDictionaryAsync(x=>x.Id,x=>x.Email??x.UserName??x.Id);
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
