using BookUs.Models;
using Microsoft.EntityFrameworkCore;

namespace BookUs.Data;

/// <summary>
/// Seed dữ liệu mẫu Module 2: Danh mục, Tác giả, NXB, Sách
/// Seed dữ liệu mẫu Module 3: Voucher (xem <see cref="SeedVouchersAsync"/>)
/// Dữ liệu dựa theo DemoGiaoDien/src/data/books.ts & catalog.ts
/// </summary>
public static class SeedData
{
    public static async Task InitializeAsync(ApplicationDbContext context)
    {
        // Đảm bảo DB và các bảng đã được tạo
        await context.Database.EnsureCreatedAsync();

        // Danh mục/sách chỉ seed một lần; voucher seed riêng để CSDL cũ (đã có sách) vẫn có voucher mẫu.
        if (!await context.Categories.AnyAsync())
            await SeedCatalogAsync(context);

        await SeedVouchersAsync(context);
    }

    private static async Task SeedCatalogAsync(ApplicationDbContext context)
    {
        // ===== 1. Danh mục (Categories) =====
        var catVanHoc    = new Category { Id = 1, Name = "Văn học" };
        var catTieuThuyet= new Category { Id = 2, Name = "Tiểu thuyết",      ParentCategoryId = 1 };
        var catTruyenNgan= new Category { Id = 3, Name = "Truyện ngắn",      ParentCategoryId = 1 };
        var catKinhTe    = new Category { Id = 4, Name = "Kinh tế" };
        var catQuanTri   = new Category { Id = 5, Name = "Quản trị",         ParentCategoryId = 4 };
        var catTaiChinh  = new Category { Id = 6, Name = "Tài chính cá nhân",ParentCategoryId = 4 };
        var catKyNang    = new Category { Id = 7, Name = "Kỹ năng sống" };
        var catThieuNhi  = new Category { Id = 8, Name = "Thiếu nhi" };
        var catCongNghe  = new Category { Id = 9, Name = "Công nghệ" };

        var categories = new[] { catVanHoc, catTieuThuyet, catTruyenNgan,
                                  catKinhTe, catQuanTri, catTaiChinh,
                                  catKyNang, catThieuNhi, catCongNghe };
        context.Categories.AddRange(categories);

        // ===== 2. Nhà xuất bản (Publishers) =====
        var pubTre     = new Publisher { Id = 1, Name = "NXB Trẻ" };
        var pubHNV     = new Publisher { Id = 2, Name = "NXB Hội Nhà Văn" };
        var pubTHCM    = new Publisher { Id = 3, Name = "NXB Tổng hợp TP.HCM" };
        var pubKimDong = new Publisher { Id = 4, Name = "NXB Kim Đồng" };
        var pubLaoDong = new Publisher { Id = 5, Name = "NXB Lao Động" };

        context.Publishers.AddRange(pubTre, pubHNV, pubTHCM, pubKimDong, pubLaoDong);

        // ===== 3. Tác giả (Authors) =====
        var aNNA    = new Author { Id = 1, FullName = "Nguyễn Nhật Ánh" };
        var aCoelho = new Author { Id = 2, FullName = "Paulo Coelho" };
        var aCarneg = new Author { Id = 3, FullName = "Dale Carnegie" };
        var aHousel = new Author { Id = 4, FullName = "Morgan Housel" };
        var aMuraka = new Author { Id = 5, FullName = "Haruki Murakami" };
        var aMartin = new Author { Id = 6, FullName = "Robert C. Martin" };
        var aToHoai = new Author { Id = 7, FullName = "Tô Hoài" };

        context.Authors.AddRange(aNNA, aCoelho, aCarneg, aHousel, aMuraka, aMartin, aToHoai);

        // ===== 4. Sách (Books) =====
        var books = new List<Book>
        {
            new Book
            {
                Id = 1, Title = "Cho tôi xin một vé đi tuổi thơ",
                ISBN = "9786041234561", SKU = "VH-0001",
                OriginalPrice = 95000, SalePrice = 76000, StockQuantity = 42,
                AverageRating = 4.6m, ReviewCount = 128,
                PublisherId = 1, Pages = 220, PublishYear = 2023,
                Description = "Một cuốn sách dành cho người lớn từng là trẻ con. Câu chuyện nhẹ nhàng đưa người đọc trở về những năm tháng hồn nhiên nhất.",
                CoverImageUrl = "/images/books/ve-di-tuoi-tho.jpg"
            },
            new Book
            {
                Id = 2, Title = "Nhà giả kim",
                ISBN = "9786041234562", SKU = "VH-0002",
                OriginalPrice = 89000, SalePrice = 69000, StockQuantity = 0,
                AverageRating = 4.8m, ReviewCount = 342,
                PublisherId = 2, Pages = 228, PublishYear = 2022,
                Description = "Hành trình của chàng chăn cừu Santiago đi tìm kho báu và khám phá vận mệnh của chính mình.",
                CoverImageUrl = "/images/books/nha-gia-kim.jpg"
            },
            new Book
            {
                Id = 3, Title = "Đắc nhân tâm",
                ISBN = "9786041234563", SKU = "KN-0001",
                OriginalPrice = 110000, SalePrice = 88000, StockQuantity = 120,
                AverageRating = 4.7m, ReviewCount = 512,
                PublisherId = 3, Pages = 320, PublishYear = 2021,
                Description = "Cuốn sách kinh điển về nghệ thuật giao tiếp, thu phục lòng người và tạo ảnh hưởng tích cực.",
                CoverImageUrl = "/images/books/dac-nhan-tam.jpg"
            },
            new Book
            {
                Id = 4, Title = "Tâm lý học về tiền",
                ISBN = "9786041234564", SKU = "KT-0001",
                OriginalPrice = 189000, SalePrice = 151000, StockQuantity = 8,
                AverageRating = 4.5m, ReviewCount = 96,
                PublisherId = 5, Pages = 300, PublishYear = 2023,
                Description = "19 câu chuyện ngắn khám phá cách con người suy nghĩ về tiền bạc và đưa ra quyết định tài chính.",
                CoverImageUrl = "/images/books/tam-ly-hoc-ve-tien.jpg"
            },
            new Book
            {
                Id = 5, Title = "Rừng Na Uy",
                ISBN = "9786041234565", SKU = "VH-0003",
                OriginalPrice = 145000, SalePrice = 145000, StockQuantity = 25,
                AverageRating = 4.3m, ReviewCount = 210,
                PublisherId = 2, Pages = 556, PublishYear = 2020,
                Description = "Tiểu thuyết về tuổi trẻ, tình yêu và mất mát tại Tokyo cuối thập niên 1960.",
                CoverImageUrl = "/images/books/rung-na-uy.jpg"
            },
            new Book
            {
                Id = 6, Title = "Clean Code",
                ISBN = "9786041234566", SKU = "CN-0001",
                OriginalPrice = 320000, SalePrice = 272000, StockQuantity = 15,
                AverageRating = 4.9m, ReviewCount = 74,
                PublisherId = 5, Pages = 464, PublishYear = 2022,
                Description = "Cẩm nang về cách viết mã sạch, dễ đọc và dễ bảo trì dành cho lập trình viên.",
                CoverImageUrl = "/images/books/clean-code.jpg"
            },
            new Book
            {
                Id = 7, Title = "Dế Mèn phiêu lưu ký",
                ISBN = "9786041234567", SKU = "TN-0001",
                OriginalPrice = 60000, SalePrice = 48000, StockQuantity = 60,
                AverageRating = 4.7m, ReviewCount = 188,
                PublisherId = 4, Pages = 144, PublishYear = 2021,
                Description = "Chuyến phiêu lưu của chú Dế Mèn qua thế giới loài vật đầy màu sắc.",
                CoverImageUrl = "/images/books/de-men-phieu-luu-ky.jpg"
            },
            new Book
            {
                Id = 8, Title = "Mắt biếc",
                ISBN = "9786041234568", SKU = "VH-0004",
                OriginalPrice = 110000, SalePrice = 93000, StockQuantity = 3,
                AverageRating = 4.4m, ReviewCount = 156,
                PublisherId = 1, Pages = 300, PublishYear = 2019,
                Description = "Câu chuyện tình đơn phương của Ngạn dành cho Hà Lan suốt nhiều năm.",
                CoverImageUrl = "/images/books/mat-biec.jpg"
            },
            new Book
            {
                Id = 9, Title = "Quản trị bằng mục tiêu (bản cũ)",
                ISBN = "9786041234569", SKU = "KT-0002",
                OriginalPrice = 130000, SalePrice = 99000, StockQuantity = 0,
                AverageRating = 3.9m, ReviewCount = 12,
                PublisherId = 5, Pages = 260, PublishYear = 2015,
                Description = "Ấn bản cũ đã ngừng kinh doanh.",
                IsDeleted = true,
                CoverImageUrl = "/images/books/default.jpg"
            }
        };
        context.Books.AddRange(books);

        await context.SaveChangesAsync();

        // ===== 5. Quan hệ BookAuthor =====
        var bookAuthors = new[]
        {
            new BookAuthor { BookId = 1, AuthorId = 1 },
            new BookAuthor { BookId = 2, AuthorId = 2 },
            new BookAuthor { BookId = 3, AuthorId = 3 },
            new BookAuthor { BookId = 4, AuthorId = 4 },
            new BookAuthor { BookId = 5, AuthorId = 5 },
            new BookAuthor { BookId = 6, AuthorId = 6 },
            new BookAuthor { BookId = 7, AuthorId = 7 },
            new BookAuthor { BookId = 8, AuthorId = 1 },
            new BookAuthor { BookId = 9, AuthorId = 4 }
        };
        context.BookAuthors.AddRange(bookAuthors);

        // ===== 6. Quan hệ BookCategory =====
        var bookCategories = new[]
        {
            new BookCategory { BookId = 1, CategoryId = 1 },
            new BookCategory { BookId = 1, CategoryId = 2 },
            new BookCategory { BookId = 2, CategoryId = 1 },
            new BookCategory { BookId = 2, CategoryId = 2 },
            new BookCategory { BookId = 3, CategoryId = 7 },
            new BookCategory { BookId = 4, CategoryId = 4 },
            new BookCategory { BookId = 4, CategoryId = 6 },
            new BookCategory { BookId = 5, CategoryId = 1 },
            new BookCategory { BookId = 5, CategoryId = 2 },
            new BookCategory { BookId = 6, CategoryId = 9 },
            new BookCategory { BookId = 7, CategoryId = 8 },
            new BookCategory { BookId = 8, CategoryId = 1 },
            new BookCategory { BookId = 8, CategoryId = 2 },
            new BookCategory { BookId = 9, CategoryId = 4 },
            new BookCategory { BookId = 9, CategoryId = 5 }
        };
        context.BookCategories.AddRange(bookCategories);

        await context.SaveChangesAsync();
    }

    /// <summary>
    /// Voucher mẫu để demo/kiểm thử đủ các tình huống (hợp lệ, chưa đủ đơn tối thiểu, hết hạn, hết lượt, ...).
    /// Chỉ thêm nếu bảng Vouchers còn trống.
    /// </summary>
    private static async Task SeedVouchersAsync(ApplicationDbContext context)
    {
        if (await context.Vouchers.AnyAsync()) return;

        context.Vouchers.AddRange(
            // Giảm 10%, tối đa 50.000đ, không yêu cầu đơn tối thiểu → mã "chào bạn mới"
            new Voucher
            {
                Code = "WELCOME10", Description = "Giảm 10% (tối đa 50.000đ) cho mọi đơn hàng",
                Type = DiscountType.Percent, Value = 10, MaxDiscount = 50000, MinOrderAmount = 0
            },
            // Giảm thẳng 20.000đ cho đơn từ 150.000đ
            new Voucher
            {
                Code = "GIAM20K", Description = "Giảm 20.000đ cho đơn từ 150.000đ",
                Type = DiscountType.Fixed, Value = 20000, MinOrderAmount = 150000
            },
            // Giảm 50.000đ cho đơn lớn từ 400.000đ
            new Voucher
            {
                Code = "BOOKUS50K", Description = "Giảm 50.000đ cho đơn từ 400.000đ",
                Type = DiscountType.Fixed, Value = 50000, MinOrderAmount = 400000
            },
            // Mã đã hết hạn (dùng để demo thông báo lỗi)
            new Voucher
            {
                Code = "HETHAN", Description = "Mã đã hết hạn (dùng để demo)",
                Type = DiscountType.Percent, Value = 15, MinOrderAmount = 0,
                ExpiresAt = new DateTime(2026, 1, 31, 0, 0, 0, DateTimeKind.Utc)
            },
            // Mã đã hết lượt dùng (dùng để demo thông báo lỗi)
            new Voucher
            {
                Code = "HETLUOT", Description = "Mã đã hết lượt sử dụng (dùng để demo)",
                Type = DiscountType.Percent, Value = 20, MinOrderAmount = 0,
                UsageLimit = 100, UsedCount = 100
            });

        await context.SaveChangesAsync();
    }
}
