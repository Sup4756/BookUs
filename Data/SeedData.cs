using System.Data;
using BookUs.Models;
using Microsoft.EntityFrameworkCore;
namespace BookUs.Data;

public static class SeedData
{
    public static async Task InitializeAsync(ApplicationDbContext db)
    {
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var categories = new Dictionary<string, Category>();
        foreach (var (name, parent) in new (string, string?)[]
        {
            ("Văn học", null), ("Tiểu thuyết", "Văn học"), ("Truyện ngắn", "Văn học"),
            ("Kinh tế", null), ("Quản trị", "Kinh tế"), ("Tài chính cá nhân", "Kinh tế"),
            ("Kỹ năng sống", null), ("Thiếu nhi", null), ("Công nghệ", null)
        })
        {
            int? parentId = parent is null ? null : categories[parent].Id;
            var item = await db.Categories.SingleOrDefaultAsync(x => x.Name == name && x.ParentCategoryId == parentId);
            if (item is null)
            {
                item = new Category { Name = name, ParentCategoryId = parentId };
                db.Categories.Add(item);
                await db.SaveChangesAsync();
            }
            categories[name] = item;
        }
        string[][] categoryNames =
        [
            ["Văn học", "Tiểu thuyết"], ["Văn học", "Tiểu thuyết"], ["Kỹ năng sống"],
            ["Kinh tế", "Tài chính cá nhân"], ["Văn học", "Tiểu thuyết"], ["Công nghệ"],
            ["Thiếu nhi"], ["Văn học", "Tiểu thuyết"], ["Kinh tế", "Quản trị"]
        ];
        foreach (var seed in SeedCatalog.Books)
        {
            var publisher = await db.Publishers.SingleOrDefaultAsync(x => x.Name == seed.Publisher);
            if (publisher is null)
            {
                publisher = new Publisher { Name = seed.Publisher };
                db.Publishers.Add(publisher);
            }
            var author = await db.Authors.SingleOrDefaultAsync(x => x.FullName == seed.Author);
            if (author is null)
            {
                author = new Author { FullName = seed.Author };
                db.Authors.Add(author);
            }
            await db.SaveChangesAsync();
            var book = await db.Books.IgnoreQueryFilters().SingleOrDefaultAsync(x => x.SKU == seed.Sku);
            if (book is null)
            {
                book = new Book
                {
                    Title = seed.Title, SKU = seed.Sku, ISBN = seed.Isbn,
                    Description = SeedCatalog.Descriptions.GetValueOrDefault(seed.Sku),
                    PublisherId = publisher.Id, Pages = seed.Pages, PublishYear = seed.PublishYear,
                    OriginalPrice = seed.OriginalPrice, SalePrice = seed.SalePrice, StockQuantity = seed.Stock,
                    CoverImageUrl = "/images/books/" + seed.CoverFile,
                    IsDeleted = seed.SeedId == 9, IsForSale = seed.SeedId != 9
                };
                db.Books.Add(book);
                await db.SaveChangesAsync();
            }
            // Only repair known invalid fixtures; never overwrite a supplied edition or cover.
            if (book.ISBN == seed.LegacyIsbn && !Services.CatalogRules.IsIsbn13(book.ISBN))
                book.ISBN = null;
            if (!await db.BookAuthors.IgnoreQueryFilters().AnyAsync(x => x.BookId == book.Id && x.AuthorId == author.Id))
                db.BookAuthors.Add(new BookAuthor { BookId = book.Id, AuthorId = author.Id });
            foreach (var name in categoryNames[seed.SeedId - 1])
                if (!await db.BookCategories.IgnoreQueryFilters().AnyAsync(x => x.BookId == book.Id && x.CategoryId == categories[name].Id))
                    db.BookCategories.Add(new BookCategory { BookId = book.Id, CategoryId = categories[name].Id });
            await db.SaveChangesAsync();
        }
        await tx.CommitAsync();
    }
}
