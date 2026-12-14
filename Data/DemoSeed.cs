using System.Security.Claims;
using BookUs.Models;
using BookUs.Security;
using BookUs.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace BookUs.Data;

public static class DemoSeed
{
    private static readonly string[] Titles =
    [
        "Bản đồ của những mùa mưa", "Ngày mai bên cửa sổ", "Thư gửi một thành phố", "Con đường qua vườn cũ", "Khoảng trời sau trang sách", "Những câu chuyện bên bờ sông",
        "Đi tìm điều đáng tin", "Thói quen của người học", "Một giờ mỗi ngày", "Sống chậm giữa phố đông", "Kỹ năng đặt câu hỏi", "Lắng nghe để hiểu nhau",
        "Ghi chép về dòng tiền", "Bắt đầu với ngân sách", "Kinh tế trong đời sống", "Những lựa chọn nhỏ", "Hiểu giá trị lao động", "Quản lý chi tiêu gia đình",
        "Cửa sổ vào lập trình", "Mẫu hình trong mã nguồn", "Dữ liệu quanh ta", "Thiết kế cho người dùng", "Hành trình của một sản phẩm", "Làm quen với an toàn số",
        "Khu vườn của bé", "Trái đất kể chuyện", "Cuộc phiêu lưu của hạt mầm", "Những người bạn trên mây", "Em hỏi vì sao", "Một ngày ở thư viện",
        "Khám phá bầu trời", "Nhật ký của nhà quan sát", "Câu chuyện về đại dương", "Những phát minh gần gũi", "Khoa học trong căn bếp", "Đi dọc hành tinh xanh",
        "Bước đầu học ngoại ngữ", "Từ vựng trong đời sống", "Đọc hiểu mỗi ngày", "Viết câu chuyện của mình", "Nói rõ và lắng nghe", "Ngôn ngữ và văn hóa",
        "Bếp nhà mùa nắng", "Món ăn từ khu vườn", "Hành trình nấu ăn", "Bàn ăn cuối tuần", "Công thức từ quê nhà", "Chuyện nhỏ trong căn bếp"
    ];
    private static readonly string[] Categories = ["Văn học", "Kỹ năng sống", "Kinh tế", "Công nghệ", "Thiếu nhi", "Khoa học", "Ngoại ngữ", "Ẩm thực"];
    private static readonly string[] Authors = ["An Nhiên", "Bảo Châu", "Cao Minh", "Diệu Linh", "Gia Huy", "Hà My", "Khánh Duy", "Lan Phương", "Minh Anh", "Ngọc Quân", "Phương Thảo", "Thanh Tùng"];
    private static readonly string[] Publishers = ["BookUs Demo A", "BookUs Demo B", "BookUs Demo C", "BookUs Demo D", "BookUs Demo E", "BookUs Demo F"];

    public static async Task InitializeAsync(IServiceProvider provider, IConfiguration config)
    {
        var password = config["Demo:Password"];
        if (string.IsNullOrWhiteSpace(password) || password.Length < 12)
            throw new InvalidOperationException("Thiếu Demo:Password mạnh trong cấu hình Development cục bộ.");
        await using var scope = provider.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        if (!db.Database.IsSqlServer() || !string.Equals(db.Database.GetDbConnection().Database, "BookUs_Demo", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Demo seed chỉ dùng database SQL Server BookUs_Demo.");
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var ids = new Dictionary<string, string>();
        foreach (var (name, role) in Accounts())
        {
            var email = name + "@example.com";
            var user = await EnsureAccountAsync(users, email, role, password);
            ids[name] = user.Id;
            if (!await db.PointAccounts.AnyAsync(x => x.UserId == user.Id)) db.PointAccounts.Add(new PointAccount { UserId = user.Id });
        }
        await db.SaveChangesAsync();

        var categories = new Dictionary<string, Category>();
        foreach (var name in Categories)
        {
            var category = await db.Categories.SingleOrDefaultAsync(x => x.Name == name && x.ParentCategoryId == null);
            if (category is null) { category = new Category { Name = name }; db.Categories.Add(category); await db.SaveChangesAsync(); }
            categories[name] = category;
        }
        var authors = new List<Author>();
        foreach (var name in Authors)
        {
            var author = await db.Authors.SingleOrDefaultAsync(x => x.FullName == name);
            if (author is null) { author = new Author { FullName = name }; db.Authors.Add(author); await db.SaveChangesAsync(); }
            authors.Add(author);
        }
        var publishers = new List<Publisher>();
        foreach (var name in Publishers)
        {
            var publisher = await db.Publishers.SingleOrDefaultAsync(x => x.Name == name);
            if (publisher is null) { publisher = new Publisher { Name = name }; db.Publishers.Add(publisher); await db.SaveChangesAsync(); }
            publishers.Add(publisher);
        }
        for (var i = 0; i < Titles.Length; i++)
        {
            var sku = $"DEMO-{i + 1:0000}";
            var book = await db.Books.IgnoreQueryFilters().SingleOrDefaultAsync(x => x.SKU == sku);
            if (book is null)
            {
                var baseIsbn = $"978604990{i + 1:000}";
                var sum = baseIsbn.Select((digit, index) => (digit - '0') * (index % 2 == 0 ? 1 : 3)).Sum();
                var isbn = baseIsbn + ((10 - sum % 10) % 10);
                if (!CatalogRules.IsIsbn13(isbn)) throw new InvalidOperationException("ISBN demo không hợp lệ.");
                var price = 55000m + (i % 9) * 18000m;
                book = new Book { SKU = sku, ISBN = isbn, Title = Titles[i],
                    Description = "Dữ liệu sách mẫu để trình diễn BookUs; thông tin xuất bản và ISBN là mô phỏng.",
                    PublisherId = publishers[i % publishers.Count].Id, PublishYear = 2020 + i % 6, Pages = 120 + i % 11 * 32,
                    OriginalPrice = price, SalePrice = price - (i % 4) * 5000m, StockQuantity = i % 9 == 0 ? 0 : 8 + i % 24,
                    CreatedAt = DateTime.UtcNow.AddDays(-i) };
                db.Books.Add(book);
                await db.SaveChangesAsync();
            }
            var authorId = authors[i % authors.Count].Id;
            if (string.IsNullOrWhiteSpace(book.CoverImageUrl))
                book.CoverImageUrl = $"/images/books/demo-{i + 1:0000}.webp";
            var categoryId = categories[Categories[i / 6]].Id;
            if (!await db.BookAuthors.AnyAsync(x => x.BookId == book.Id && x.AuthorId == authorId))
                db.BookAuthors.Add(new BookAuthor { BookId = book.Id, AuthorId = authorId });
            if (!await db.BookCategories.AnyAsync(x => x.BookId == book.Id && x.CategoryId == categoryId))
                db.BookCategories.Add(new BookCategory { BookId = book.Id, CategoryId = categoryId });
            await db.SaveChangesAsync();
        }

        async Task<T> As<T>(string id, Func<IServiceProvider, Task<T>> action)
        {
            await using var userScope = provider.CreateAsyncScope();
            var http = userScope.ServiceProvider.GetRequiredService<IHttpContextAccessor>();
            var context = new DefaultHttpContext();
            context.Request.Scheme = "https";
            context.User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, id)], "DemoSeed"));
            http.HttpContext = context;
            try { return await action(userScope.ServiceProvider); }
            finally { http.HttpContext = null; }
        }
        async Task<long> Place(string customer, string sku, string marker, long points = 0)
        {
            var existing = await db.Orders.Where(x => x.Note == marker).Select(x => x.Id).FirstOrDefaultAsync();
            if (existing != 0) return existing;
            return await As(ids[customer], async services =>
            {
                var data = services.GetRequiredService<ApplicationDbContext>();
                var bookId = await data.Books.Where(x => x.SKU == sku).Select(x => x.Id).SingleAsync();
                var carts = services.GetRequiredService<CartService>();
                await carts.SetAsync(bookId, 1, false);
                var cart = await carts.GetAsync();
                var orders = services.GetRequiredService<OrderService>();
                var ticket = await orders.MakeTicketAsync(cart);
                var order = await orders.CreateAsync(new CheckoutInput { Ticket = ticket, ReceiverName = "Độc giả BookUs", ReceiverPhone = "0900000000",
                    ReceiverEmail = customer + "@example.com", Address = "12 Đường Sách, Quận 1, TP.HCM", Method = "COD", UsedPoints = points, Note = marker });
                return order.Id;
            });
        }
        foreach (var name in new[] { "reader01", "reader02", "reader03" })
            await As(ids[name], async services =>
            {
                var profiles = services.GetRequiredService<ProfileService>();
                var info = await profiles.GetAsync();
                if (info.Profile is null) await profiles.SaveProfileAsync(new() { DisplayName = "Độc giả " + name, Email = name + "@example.com", Phone = "0900000000" });
                if (info.Addresses.Count == 0) await profiles.SaveAddressAsync(null, new() { ReceiverName = "Độc giả " + name, ReceiverPhone = "0900000000", Address = "12 Đường Sách, Quận 1, TP.HCM" });
                return true;
            });
        await Place("reader01", "DEMO-0002", "BookUs Demo: pending COD");
        var completedId = await Place("reader01", "DEMO-0003", "BookUs Demo: completed COD");
        if (await db.Orders.AnyAsync(x => x.Id == completedId && x.OrderStatus == "Pending"))
            await As(ids["staff01"], async services =>
            {
                var data = services.GetRequiredService<ApplicationDbContext>();
                var orders = services.GetRequiredService<OrderService>();
                foreach (var next in new[] { "Preparing", "Shipping", "Completed" })
                {
                    var order = await data.Orders.AsNoTracking().SingleAsync(x => x.Id == completedId);
                    await orders.MoveAsync(order.Id, order.Version, next, next == "Completed", "Dữ liệu demo đã giao và thu COD");
                }
                return true;
            });
        var cancelledId = await Place("reader02", "DEMO-0004", "BookUs Demo: cancelled COD");
        if (await db.Orders.AnyAsync(x => x.Id == cancelledId && x.OrderStatus == "Pending"))
        {
            await As(ids["reader02"], async services => { await services.GetRequiredService<OrderService>().RequestCancelAsync(cancelledId, "Dữ liệu demo"); return true; });
            await As(ids["staff01"], async services =>
            {
                var data = services.GetRequiredService<ApplicationDbContext>();
                var request = await data.CancellationRequests.Where(x => x.OrderId == cancelledId && x.Status == "Pending").Select(x => x.Id).SingleAsync();
                await services.GetRequiredService<OrderService>().DecideCancelAsync(request, true, "Đã chấp thuận trong dữ liệu demo");
                return true;
            });
        }
        var completedBookId = await db.OrderItems.Where(x => x.OrderId == completedId).Select(x => x.BookId).SingleAsync();
        await As(ids["reader01"], async services => { await services.GetRequiredService<ReviewService>().SaveAsync(completedBookId, 5, "Sách dễ đọc, nội dung rõ ràng. Đây là đánh giá mẫu cho buổi demo."); return true; });
        foreach (var (reader, sku, rating, content, reporter) in new[]
        {
            ("reader02", "DEMO-0011", 4, "Nhịp kể vừa phải, các ví dụ gần gũi nên mình đọc hết trong hai buổi. Phần cuối có vài gợi ý dễ áp dụng.", "reader06"),
            ("reader03", "DEMO-0020", 5, "Mình thích cách sách giải thích khái niệm bằng tình huống nhỏ. Người mới học lập trình có thể theo từng chương.", "reader07"),
            ("reader04", "DEMO-0025", 4, "Minh họa vui và câu chữ ngắn. Bé nhà mình tự chọn đọc lại nhiều lần trước giờ ngủ.", "reader08"),
            ("reader05", "DEMO-0031", 3, "Các câu chuyện khoa học thú vị, nhưng mình muốn có thêm sơ đồ ở một vài chương khó.", "reader06")
        })
        {
            var orderId = await Place(reader, sku, $"BookUs Demo: review {sku}");
            if (await db.Orders.AnyAsync(x => x.Id == orderId && x.OrderStatus == "Pending"))
                await As(ids["staff01"], async services =>
                {
                    var data = services.GetRequiredService<ApplicationDbContext>();
                    var orders = services.GetRequiredService<OrderService>();
                    foreach (var next in new[] { "Preparing", "Shipping", "Completed" })
                    {
                        var order = await data.Orders.AsNoTracking().SingleAsync(x => x.Id == orderId);
                        await orders.MoveAsync(order.Id, order.Version, next, next == "Completed", "Dữ liệu demo đã giao và thu COD");
                    }
                    return true;
                });
            var bookId = await db.Books.Where(x => x.SKU == sku).Select(x => x.Id).SingleAsync();
            if (!await db.BookReviews.AnyAsync(x => x.BookId == bookId && x.UserId == ids[reader]))
                await As(ids[reader], async services => { await services.GetRequiredService<ReviewService>().SaveAsync(bookId, rating, content); return true; });
            var sampleReviewId = await db.BookReviews.Where(x => x.BookId == bookId && x.UserId == ids[reader]).Select(x => x.Id).SingleAsync();
            if (!await db.ModerationReports.AnyAsync(x => x.ReporterUserId == ids[reporter] && x.ReviewId == sampleReviewId))
                await As(ids[reporter], async services => { await services.GetRequiredService<ModerationService>().SubmitAsync(bookId, "review", sampleReviewId, "Other", "Báo cáo mẫu để kiểm tra hàng đợi duyệt."); return true; });
        }
        var reviewId = await db.BookReviews.Where(x => x.BookId == completedBookId && x.UserId == ids["reader01"]).Select(x => x.Id).SingleAsync();
        if (!await db.Comments.AnyAsync(x => x.ReviewId == reviewId && x.UserId == ids["reader02"] && !x.IsDeleted))
            await As(ids["reader02"], async services => { await services.GetRequiredService<CommunityService>().AddCommentAsync(completedBookId, reviewId, null, "Mình cũng quan tâm cuốn này. Cảm ơn bạn đã chia sẻ!"); return true; });
        var commentId = await db.Comments.Where(x => x.ReviewId == reviewId && x.UserId == ids["reader02"] && !x.IsDeleted).Select(x => x.Id).FirstAsync();
        await As(ids["reader03"], async services =>
        {
            await services.GetRequiredService<CommunityService>().SetLikeAsync(completedBookId, "review", reviewId, true);
            await services.GetRequiredService<CommunityService>().SetLikeAsync(completedBookId, "comment", commentId, true);
            return true;
        });
        if (!await db.ModerationReports.AnyAsync(x => x.ReporterUserId == ids["reader03"] && x.ReviewId == reviewId))
            await As(ids["reader03"], async services => { await services.GetRequiredService<ModerationService>().SubmitAsync(completedBookId, "review", reviewId, "Other", "Báo cáo mẫu đang chờ kiểm duyệt."); return true; });
        if (!await db.ModerationReports.AnyAsync(x => x.ReporterUserId == ids["reader03"] && x.CommentId == commentId))
            await As(ids["reader03"], async services => { await services.GetRequiredService<ModerationService>().SubmitAsync(completedBookId, "comment", commentId, "Other", "Báo cáo mẫu chuyển cấp."); return true; });
        var escalate = await db.ModerationReports.Where(x => x.CommentId == commentId && x.ReporterUserId == ids["reader03"] && x.Status == "Pending")
            .Select(x => new { x.Id, x.Version }).FirstOrDefaultAsync();
        if (escalate is not null)
            await As(ids["moderator01"], async services => { await services.GetRequiredService<ModerationService>().DecideAsync(escalate.Id, escalate.Version, "escalate", "Chuyển Admin xem xét trong demo"); return true; });
        if (!await db.Carts.AnyAsync(x => x.UserId == ids["reader03"] && x.State == "Active" && x.Items.Any()))
            await As(ids["reader03"], async services =>
            {
                var data = services.GetRequiredService<ApplicationDbContext>();
                var id = await data.Books.Where(x => x.SKU == "DEMO-0005").Select(x => x.Id).SingleAsync();
                await services.GetRequiredService<CartService>().SetAsync(id, 1, false);
                return true;
            });
    }

    public static async Task<ApplicationUser> EnsureAccountAsync(
        UserManager<ApplicationUser> users, string email, string role, string password)
    {
        if (!AppRoles.All.Contains(role)) throw new InvalidOperationException("Vai trò tài khoản demo không hợp lệ.");
        var user = await users.FindByEmailAsync(email);
        if (user is null)
        {
            user = new ApplicationUser { UserName = email, Email = email, EmailConfirmed = true };
            var created = await users.CreateAsync(user, password);
            if (!created.Succeeded)
                throw new InvalidOperationException("Không tạo được tài khoản demo: " + string.Join(", ", created.Errors.Select(x => x.Code)));
            var assigned = await users.AddToRoleAsync(user, role);
            if (!assigned.Succeeded) throw new InvalidOperationException("Không gán được vai trò demo.");
        }
        else if (!await users.IsInRoleAsync(user, role))
            throw new InvalidOperationException("Email demo đã thuộc tài khoản với vai trò khác: " + email);
        return user;
    }

    private static IEnumerable<(string Name, string Role)> Accounts()
    {
        for (var i = 1; i <= 2; i++) yield return ($"admin{i:00}", AppRoles.Admin);
        for (var i = 1; i <= 2; i++) yield return ($"staff{i:00}", AppRoles.Staff);
        for (var i = 1; i <= 2; i++) yield return ($"moderator{i:00}", AppRoles.Moderator);
        for (var i = 1; i <= 8; i++) yield return ($"reader{i:00}", AppRoles.Customer);
    }
}
