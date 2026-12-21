using System.ComponentModel.DataAnnotations;
using BookUs.Data;
using BookUs.Models;
using BookUs.Security;
using Microsoft.EntityFrameworkCore;
namespace BookUs.Services;
public class BookWriteInput
{
    [Required,MaxLength(500)] public string Title {get;set;}="";
    [MaxLength(32),Isbn13] public string? ISBN {get;set;}
    [MaxLength(50)] public string? SKU {get;set;}
    [MaxLength(5000)] public string? Description {get;set;}
    [MaxLength(500),CoverPath] public string? CoverImageUrl {get;set;}
    [Range(1000,100000000)] public decimal OriginalPrice {get;set;}
    [Range(0,100000000)] public decimal SalePrice {get;set;}
    [Range(0,1000000)] public int StockQuantity {get;set;}
    [Range(1,10000)] public int? Pages {get;set;}
    [Range(1800,2100)] public int? PublishYear {get;set;}
    public int? PublisherId {get;set;}
    [Required] public List<int> SelectedAuthorIds {get;set;}=[];
    [Required] public List<int> SelectedCategoryIds {get;set;}=[];
    [MaxLength(1000)] public string? AuthorNames {get;set;}
    public bool IsDeleted {get;set;}
    public bool IsForSale {get;set;}=true;
}
public sealed class CatalogManagementService(ApplicationDbContext db,CurrentActor actor,BookCoverUpload covers)
{
    public async Task<string> SaveDiscountAsync(int? id,string code,int percent,decimal minimum,decimal maximum,bool active)
    {
        await actor.RequirePermissionAsync(Permissions.Catalog);code=code.Trim().ToUpperInvariant();
        if(!System.Text.RegularExpressions.Regex.IsMatch(code,"^[A-Z0-9_-]{3,32}$")||percent is <1 or >100||minimum<0||minimum>9999999999m||maximum<1||maximum>9999999999m)
            throw new BusinessException("Thông tin mã giảm giá không hợp lệ.");
        if(await db.DiscountCodes.AnyAsync(x=>x.Code==code&&x.Id!=id))throw new ConflictException("Mã này đã tồn tại.","discount_code_duplicate");
        var item=id.HasValue?await db.DiscountCodes.FindAsync(id.Value)??throw new KeyNotFoundException():new DiscountCode();
        item.Code=code;item.Percent=percent;item.MinimumSubtotal=minimum;item.MaximumDiscount=maximum;item.IsActive=active;
        if(!id.HasValue)db.DiscountCodes.Add(item);await db.SaveChangesAsync();return code;
    }
    public async Task<Book> SetVisibilityAsync(int id,bool? deleted,bool? forSale)
    {
        await actor.RequirePermissionAsync(Permissions.Catalog);
        var book=await db.Books.IgnoreQueryFilters().SingleOrDefaultAsync(x=>x.Id==id)??throw new KeyNotFoundException();
        if(deleted.HasValue)book.IsDeleted=deleted.Value;
        if(forSale.HasValue)book.IsForSale=forSale.Value;
        await db.SaveChangesAsync();return book;
    }
    public async Task<string> SaveCoverAsync(int id,IFormFile file)
    {
        await actor.RequirePermissionAsync(Permissions.Catalog);
        var book=await db.Books.IgnoreQueryFilters().SingleOrDefaultAsync(x=>x.Id==id)??throw new KeyNotFoundException();
        var url=await covers.SaveAsync(file);
        try {book.CoverImageUrl=url;await db.SaveChangesAsync();return url;}
        catch {covers.DeleteNew(url);throw;}
    }
    public async Task<Book> SaveAsync(int? id,BookWriteInput input,IFormFile? cover=null)
    {
        await actor.RequirePermissionAsync(Permissions.Catalog);
        Validator.ValidateObject(input,new ValidationContext(input),true);input.Title=input.Title.Trim();
        input.ISBN=CatalogRules.NormalizeIsbn(input.ISBN);
        if(input.Title.Length==0||input.SalePrice>input.OriginalPrice)throw new BusinessException("Tên hoặc giá sách không hợp lệ.");
        if(input.PublisherId is not null&&!await db.Publishers.AnyAsync(x=>x.Id==input.PublisherId))throw new BusinessException("Nhà xuất bản không tồn tại.");
        var authorIds=input.SelectedAuthorIds.Distinct().ToArray();var categoryIds=input.SelectedCategoryIds.Distinct().ToArray();
        if(AuthorNames.Parse(input.AuthorNames).Any(x=>x.Length>200)||await db.Authors.CountAsync(x=>authorIds.Contains(x.Id))!=authorIds.Length||
            await db.Categories.CountAsync(x=>categoryIds.Contains(x.Id))!=categoryIds.Length)throw new BusinessException("Tác giả/danh mục không hợp lệ.");
        if(input.ISBN is not null&&await db.Books.IgnoreQueryFilters().AnyAsync(x=>x.ISBN==input.ISBN&&x.Id!=id))throw new BusinessException("ISBN đã tồn tại.");
        string? newCover=null;
        try
        {
            if(cover is not null)newCover=await covers.SaveAsync(cover);
            await using var tx=await db.Database.BeginTransactionAsync();
            var book=id is null?new Book {SKU=CatalogRules.NewSku(),StockQuantity=input.StockQuantity}:
                await db.Books.IgnoreQueryFilters().Include(x=>x.BookAuthors).Include(x=>x.BookCategories).SingleOrDefaultAsync(x=>x.Id==id)??throw new KeyNotFoundException();
            book.Title=input.Title;book.ISBN=input.ISBN;book.Description=input.Description?.Trim();
            book.OriginalPrice=input.OriginalPrice;book.SalePrice=input.SalePrice;book.Pages=input.Pages;book.PublishYear=input.PublishYear;
            book.PublisherId=input.PublisherId;book.IsDeleted=input.IsDeleted;book.IsForSale=input.IsForSale;
            book.CoverImageUrl=newCover??(string.IsNullOrWhiteSpace(input.CoverImageUrl)?book.CoverImageUrl:input.CoverImageUrl.Trim());
            if(id is null)db.Books.Add(book);
            authorIds=authorIds.Concat(await AuthorNames.ResolveAsync(db,input.AuthorNames)).Distinct().ToArray();
            db.BookAuthors.RemoveRange(book.BookAuthors.Where(x=>!authorIds.Contains(x.AuthorId)));
            db.BookCategories.RemoveRange(book.BookCategories.Where(x=>!categoryIds.Contains(x.CategoryId)));
            foreach(var aid in authorIds.Except(book.BookAuthors.Select(x=>x.AuthorId)))book.BookAuthors.Add(new BookAuthor {AuthorId=aid,Book=book});
            foreach(var cid in categoryIds.Except(book.BookCategories.Select(x=>x.CategoryId)))book.BookCategories.Add(new BookCategory {CategoryId=cid,Book=book});
            await db.SaveChangesAsync();await tx.CommitAsync();return book;
        }
        catch {covers.DeleteNew(newCover);throw;}
    }
    public async Task SaveCategoryAsync(int? id,string name,int? parent)
    {
        await actor.RequirePermissionAsync(Permissions.Catalog);name=name.Trim();
        if(name.Length is <1 or >100)throw new BusinessException("Tên danh mục từ 1 đến 100 ký tự.");
        if(await db.Categories.AnyAsync(x=>x.Id!=id&&x.ParentCategoryId==parent&&x.Name.ToLower()==name.ToLower()))throw new BusinessException("Tên danh mục đã tồn tại ở cấp này.");
        var seen=new HashSet<int>();var cursor=parent;
        while(cursor is not null)
        {
            if(cursor==id||!seen.Add(cursor.Value))throw new BusinessException("Danh mục không được tạo chu trình.");
            var ancestor=await db.Categories.FindAsync(cursor.Value)??throw new BusinessException("Danh mục cha không tồn tại.");cursor=ancestor.ParentCategoryId;
        }
        var item=id is null?new Category():await db.Categories.FindAsync(id.Value)??throw new KeyNotFoundException();
        item.Name=name;item.ParentCategoryId=parent;if(id is null)db.Categories.Add(item);await db.SaveChangesAsync();
    }
    public async Task DeleteCategoryAsync(int id)
    {
        await actor.RequirePermissionAsync(Permissions.Catalog);
        if(await db.Categories.AnyAsync(x=>x.ParentCategoryId==id)||await db.BookCategories.AnyAsync(x=>x.CategoryId==id))throw new BusinessException("Danh mục còn liên kết.");
        var item=await db.Categories.FindAsync(id)??throw new KeyNotFoundException();db.Categories.Remove(item);await db.SaveChangesAsync();
    }
    public async Task SavePartnerAsync(bool publisher,int? id,string name,string? bio)
    {
        await actor.RequirePermissionAsync(Permissions.Catalog);name=AuthorNames.Normalize(name);
        if(name.Length is <1 or >200||bio?.Length>2000)throw new BusinessException("Thông tin đối tác không hợp lệ.");
        if(publisher)
        {
            if(await db.Publishers.AnyAsync(x=>x.Name==name&&x.Id!=id))throw new BusinessException("Tên NXB đã tồn tại.");
            var item=id is null?new Publisher():await db.Publishers.FindAsync(id.Value)??throw new KeyNotFoundException();item.Name=name;
            if(id is null)db.Publishers.Add(item);
        }
        else
        {
            if(await db.Authors.AnyAsync(x=>x.FullName==name&&x.Id!=id))throw new BusinessException("Tên tác giả đã tồn tại.");
            var item=id is null?new Author():await db.Authors.FindAsync(id.Value)??throw new KeyNotFoundException();item.FullName=name;item.Bio=bio?.Trim();
            if(id is null)db.Authors.Add(item);
        }
        await db.SaveChangesAsync();
    }
    public async Task DeletePartnerAsync(bool publisher,int id)
    {
        await actor.RequirePermissionAsync(Permissions.Catalog);
        if(publisher)
        {
            if(await db.Books.IgnoreQueryFilters().AnyAsync(x=>x.PublisherId==id))throw new BusinessException("NXB còn liên kết.");
            var item=await db.Publishers.FindAsync(id)??throw new KeyNotFoundException();db.Publishers.Remove(item);
        }
        else
        {
            if(await db.BookAuthors.AnyAsync(x=>x.AuthorId==id))throw new BusinessException("Tác giả còn liên kết.");
            var item=await db.Authors.FindAsync(id)??throw new KeyNotFoundException();db.Authors.Remove(item);
        }
        await db.SaveChangesAsync();
    }
}
