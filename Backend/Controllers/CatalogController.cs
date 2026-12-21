using BookUs.Backend.Contracts;
using BookUs.Models;
using System.ComponentModel.DataAnnotations;
using BookUs.Data;
using BookUs.Security;
using BookUs.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
namespace BookUs.Backend.Controllers;

[ApiController,Route("api")]
public sealed class CatalogController(ApplicationDbContext db,CatalogManagementService catalog,InventoryService inventory):ControllerBase
{
    public sealed record CategoryInput([Required,MaxLength(100)]string Name,int? ParentCategoryId);
    public sealed record PartnerInput([Required,MaxLength(200)]string Name,[MaxLength(2000)]string? Bio);
    public sealed record Adjustment(int Delta,[Required,MaxLength(500)]string Reason);
    public sealed record Visibility(bool IsDeleted,bool IsForSale);
    [AllowAnonymous,HttpGet("books")]
    [ProducesResponseType(typeof(PageResponse<BookSummary>),200)]
    public async Task<object> Books([MaxLength(200)]string? q=null,int? categoryId=null,int? authorId=null,int? publisherId=null,
        decimal? minPrice=null,decimal? maxPrice=null,bool? inStock=null,string? sort=null,int page=1,int pageSize=20)
    {
        Pagination.Offset(page,pageSize);
        if(minPrice<0||maxPrice<0||minPrice>maxPrice)throw new BusinessException("Bộ lọc không hợp lệ.");
        var query=db.Books.AsNoTracking();
        if(!string.IsNullOrWhiteSpace(q))query=query.Where(x=>x.Title.Contains(q)||x.ISBN!=null&&x.ISBN.Contains(q)||x.BookAuthors.Any(a=>a.Author.FullName.Contains(q)));
        if(categoryId is not null)query=query.Where(x=>x.BookCategories.Any(c=>c.CategoryId==categoryId));
        if(authorId is not null)query=query.Where(x=>x.BookAuthors.Any(a=>a.AuthorId==authorId));
        if(publisherId is not null)query=query.Where(x=>x.PublisherId==publisherId);
        if(minPrice is not null)query=query.Where(x=>x.SalePrice>=minPrice);if(maxPrice is not null)query=query.Where(x=>x.SalePrice<=maxPrice);
        if(inStock==true)query=query.Where(x=>x.StockQuantity>0);
        var total=await query.CountAsync();query=sort switch {"priceAsc"=>query.OrderBy(x=>x.SalePrice).ThenBy(x=>x.Id),"priceDesc"=>query.OrderByDescending(x=>x.SalePrice).ThenBy(x=>x.Id),"rating"=>query.OrderByDescending(x=>x.AverageRating).ThenBy(x=>x.Id),_=>query.OrderByDescending(x=>x.Id)};
        var items=await query.Skip(Pagination.Offset(page,pageSize)).Take(pageSize).Select(x=>new {x.Id,x.Title,x.ISBN,x.SKU,x.CoverImageUrl,x.OriginalPrice,x.SalePrice,x.StockQuantity,x.AverageRating,x.ReviewCount,authors=x.BookAuthors.Select(a=>new {a.AuthorId,a.Author.FullName})}).ToListAsync();
        return new {page,pageSize,total,items};
    }
    [AllowAnonymous,HttpGet("books/{id:int}")]
    [ProducesResponseType(typeof(BookDetailsResponse),200)]
    public async Task<object> Book(int id)=>await db.Books.AsNoTracking().Where(x=>x.Id==id).Select(x=>new
        {x.Id,x.Title,x.ISBN,x.SKU,x.Description,x.CoverImageUrl,x.OriginalPrice,x.SalePrice,x.StockQuantity,x.Pages,x.PublishYear,x.PublisherId,
            publisher=x.Publisher==null?null:x.Publisher.Name,x.AverageRating,x.ReviewCount,
            authors=x.BookAuthors.Select(a=>new {a.AuthorId,a.Author.FullName}),categories=x.BookCategories.Select(c=>new {c.CategoryId,c.Category.Name})})
        .SingleOrDefaultAsync()??throw new KeyNotFoundException();
    [AllowAnonymous,HttpGet("categories")]
    [ProducesResponseType(typeof(CategoryResponse[]),200)]
    public async Task<object> Categories()=>await db.Categories.AsNoTracking().OrderBy(x=>x.Name).Select(x=>new {x.Id,x.Name,x.ParentCategoryId}).ToListAsync();
    [AllowAnonymous,HttpGet("authors")]
    [ProducesResponseType(typeof(AuthorResponse[]),200)]
    public async Task<object> Authors()=>await db.Authors.AsNoTracking().OrderBy(x=>x.FullName).Select(x=>new {x.Id,x.FullName,x.Bio}).ToListAsync();
    [AllowAnonymous,HttpGet("publishers")]
    [ProducesResponseType(typeof(PublisherResponse[]),200)]
    public async Task<object> Publishers()=>await db.Publishers.AsNoTracking().OrderBy(x=>x.Name).Select(x=>new {x.Id,x.Name}).ToListAsync();
    [Authorize(Policy=BackofficePolicies.Catalog),HttpGet("admin/books")]
    [ProducesResponseType(typeof(ItemsResponse<AdminBookSummary>),200)]
    public async Task<object> AdminBooks(string? q=null,int page=1)
    {
        var query=db.Books.IgnoreQueryFilters().AsNoTracking();if(!string.IsNullOrWhiteSpace(q))query=query.Where(x=>x.Title.Contains(q)||x.SKU.Contains(q));
        return new {total=await query.CountAsync(),items=await query.OrderByDescending(x=>x.Id).Skip(Pagination.Offset(page)).Take(20).Select(x=>new {x.Id,x.Title,x.SKU,x.SalePrice,x.StockQuantity,x.IsDeleted,x.IsForSale}).ToListAsync()};
    }
    [Authorize(Policy=BackofficePolicies.Catalog),HttpGet("admin/books/{id:int}")]
    [ProducesResponseType(typeof(AdminBookResponse),200)]
    public async Task<object> AdminBook(int id)=>await db.Books.IgnoreQueryFilters().AsNoTracking().Where(x=>x.Id==id).Select(x=>new
        {x.Id,x.Title,x.ISBN,x.SKU,x.Description,x.CoverImageUrl,x.OriginalPrice,x.SalePrice,x.StockQuantity,x.Pages,x.PublishYear,x.PublisherId,x.IsDeleted,x.IsForSale,
            selectedAuthorIds=x.BookAuthors.Select(a=>a.AuthorId),selectedCategoryIds=x.BookCategories.Select(c=>c.CategoryId)})
        .SingleOrDefaultAsync()??throw new KeyNotFoundException();
    [Authorize(Policy=Permissions.Catalog),HttpPost("admin/books")]
    [ProducesResponseType(typeof(BookCreatedResponse),200)]
    public async Task<object> Create(BookWriteInput input){var b=await catalog.SaveAsync(null,input);return new {b.Id,b.SKU};}
    [Authorize(Policy=Permissions.Catalog),HttpPut("admin/books/{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Update(int id,BookWriteInput input){await catalog.SaveAsync(id,input);return NoContent();}
    [Authorize(Policy=Permissions.Catalog),HttpPut("admin/books/{id:int}/visibility")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Hide(int id,Visibility input)
    {
        await catalog.SetVisibilityAsync(id,input.IsDeleted,input.IsForSale);return NoContent();
    }
    [Authorize(Policy=Permissions.Catalog),HttpPost("admin/books/{id:int}/cover")]
    [ProducesResponseType(typeof(CoverResponse),200)]
    [RequestSizeLimit(6*1024*1024)]
    public async Task<object> Cover(int id,IFormFile file)
    {
        return new {coverImageUrl=await catalog.SaveCoverAsync(id,file)};
    }
    [Authorize(Policy=Permissions.Inventory),HttpPost("admin/books/{id:int}/inventory")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Adjust(int id,Adjustment input){await inventory.AdjustAsync(id,input.Delta,input.Reason);return NoContent();}
    [Authorize(Policy=Permissions.Inventory),HttpGet("admin/books/{id:int}/inventory")]
    [ProducesResponseType(typeof(InventoryAdjustment[]),200)]
    public async Task<object> Adjustments(int id)=>await db.InventoryAdjustments.Where(x=>x.BookId==id).OrderByDescending(x=>x.Id).Take(100).ToListAsync();
    [Authorize(Policy=Permissions.Catalog),HttpPost("admin/categories")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> CreateCategory(CategoryInput input){await catalog.SaveCategoryAsync(null,input.Name,input.ParentCategoryId);return NoContent();}
    [Authorize(Policy=Permissions.Catalog),HttpPut("admin/categories/{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> UpdateCategory(int id,CategoryInput input){await catalog.SaveCategoryAsync(id,input.Name,input.ParentCategoryId);return NoContent();}
    [Authorize(Policy=Permissions.Catalog),HttpDelete("admin/categories/{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteCategory(int id){await catalog.DeleteCategoryAsync(id);return NoContent();}
    [Authorize(Policy=Permissions.Catalog),HttpPost("admin/partners/{kind}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> CreatePartner(string kind,PartnerInput input){await catalog.SavePartnerAsync(IsPublisher(kind),null,input.Name,input.Bio);return NoContent();}
    [Authorize(Policy=Permissions.Catalog),HttpPut("admin/partners/{kind}/{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> UpdatePartner(string kind,int id,PartnerInput input){await catalog.SavePartnerAsync(IsPublisher(kind),id,input.Name,input.Bio);return NoContent();}
    [Authorize(Policy=Permissions.Catalog),HttpDelete("admin/partners/{kind}/{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeletePartner(string kind,int id){await catalog.DeletePartnerAsync(IsPublisher(kind),id);return NoContent();}
    private static bool IsPublisher(string kind)=>kind switch {"publishers"=>true,"authors"=>false,_=>throw new KeyNotFoundException()};
}
