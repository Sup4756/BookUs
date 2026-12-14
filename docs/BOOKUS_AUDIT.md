# BOOKUS — Báo cáo khảo sát kiến trúc và chức năng

**Ngày khảo sát:** 14/12/2026  
**Phạm vi:** đọc hai DOCX do người dùng cung cấp; khảo sát source trong `D:\BookUs`; chạy restore/build/checks khi môi trường cho phép.  
**Giới hạn an toàn:** chỉ tạo báo cáo này. Không sửa code, không sinh migration, không kết nối/khởi tạo/xóa/reset database.

## 1. Tóm tắt kết quả

- Đây là ứng dụng **ASP.NET Core Web App, .NET 10 (`net10.0`)**, giao diện chính là **Razor Pages** (`.cshtml` + PageModel `.cshtml.cs`), có thêm **MVC API controllers** cho order/payment. Không phải Blazor.
- Kiến trúc một project theo lớp: Pages/Controllers → Services → EF Core `ApplicationDbContext` → SQL Server. Có ASP.NET Core Identity và authorization theo role/policy.
- Cấu hình mặc định chọn **SQL Server LocalDB**, database `BookUs`; `UseSqlite=false`. SQLite được dùng cho runner kiểm tra trong bộ nhớ. `Database:Initialize=false`; startup thông thường không migrate/seed.
- Năm migration source khai báo **33 bảng**: 7 bảng ASP.NET Identity và 26 bảng nghiệp vụ. Đây là số suy ra từ migration/model, **không phải số bảng đọc trực tiếp từ database đang chạy**. Với cách loại 6 bảng nối thuần túy (5 bảng liên kết nghiệp vụ và `AspNetUserRoles`), còn 27 bảng được tính; NFR-08 đạt 25 theo cách đếm này. `CartItems` và `OrderItems` có dữ liệu nghiệp vụ riêng (số lượng/giá snapshot), được tính là bảng nghiệp vụ.
- Role Identity hiện hành là Customer, Staff, Moderator và Admin. `IdentitySeed` nâng cấp role `OrderStaff` cũ khi initialize; đến lúc đó policy/backend vẫn xem role cũ như Staff và Admin UI chỉ hiển thị lựa chọn canonical. Membership/claims được giữ, account không bị ghi đè.
- Luồng catalog, tài khoản/hồ sơ, cart, checkout, order, review, like/comment cơ bản, moderation, COD/VNPAY Sandbox và điểm có backend thực. Follow và Reading List chưa có entity/service/page. Quản trị tác giả/NXB và tra cứu giao dịch chuyên biệt còn thiếu.
- **Release build:** đạt, 0 warning/0 error, dùng `--no-restore` và loại thư mục `artifacts/` khỏi glob của SDK. **Runner kiểm tra hiện có:** 157/157 đạt trên SQLite in-memory + TestServer. Runner có ghi log lỗi quyền ghi Data Protection key nhưng kết thúc thành công.
- **Restore:** không hoàn tất vì NuGet.org không truy cập được (`NU1801`, service index unavailable); đã dừng lần thử bị treo. LocalDB smoke không chạy trong lượt này; không có database nào bị chạm tới.

## 2. Nguồn và cách đối chiếu

Đã đọc nội dung và bảng trong:

1. `Dac_ta_he_thong_ban_sach_va_cong_dong_doc_sach (2).docx`: yêu cầu nghiệp vụ và phạm vi, actor, FR-01…FR-18, BR-01…BR-12, NFR-01…NFR-08.
2. `Nhóm 7 Danh Sách Đăng Ký Chức Năng (1).docx`: danh sách chức năng đăng ký theo nhóm Admin/Staff/Moderator và khách hàng/độc giả; đây là danh sách chức năng, không phải ma trận mã FR/BR độc lập.

Đối chiếu với source đang có, gồm PageModel/controller, service, entity, DbContext, migrations, cấu hình và test runner. Trạng thái “Hoàn thành” chỉ dùng khi có luồng xử lý backend và quy tắc liên quan; bảng test là bằng chứng bổ sung, không thay thế kiểm tra source.

## 3. Kiến trúc tổng thể

### Nền tảng và cấu trúc

| Khu vực | Vai trò hiện tại |
|---|---|
| `BookUs.csproj` | Web SDK, `TargetFramework=net10.0`, nullable và implicit usings bật; EF Core/Identity 10.0.16; provider SQL Server và SQLite. |
| `Pages/` | Razor Pages cho public catalog, tài khoản, profile, cart/checkout, đơn, admin, reports và moderation. Mỗi page nghiệp vụ thường có `.cshtml` và PageModel `.cshtml.cs`. |
| `Controllers/` | MVC controllers cho `/api/orders` và callback/return của VNPAY. Không có dấu hiệu ứng dụng Blazor. |
| `Models/` | Entity và một số view model. Không có layer `Entities/` tách riêng; entity nằm trong `Models/`. |
| `Services/` | Luật nghiệp vụ dùng chung: `BookService`, `CartService`, `OrderService`, `PaymentService`, `ReviewService`, `CommunityService`, `ModerationService`, `ProfileService`, `AccountAdminService`. |
| `Data/` | `ApplicationDbContext` (partial), seed, design-time factory và EF migrations/snapshot. |
| `Security/` | Role/policy constants và `CurrentActor`, lấy người dùng từ phiên hiện tại, kiểm tra trạng thái và role. |
| `Tests/` | `BookUs.Checks.csproj` là runner tự kiểm tra, dùng SQLite memory + TestServer; `LocalDbSmoke.csproj` là smoke riêng cần connection string database test. |
| `ProjectContext/Unconfirmed/` | Tư liệu/artefact chưa xác nhận, không phải layer runtime đã chứng minh; không dùng làm bằng chứng chức năng chạy được. |

Không có thư mục Repository riêng hoặc repository abstraction rõ ràng: các PageModel/service dùng trực tiếp EF Core `ApplicationDbContext`. Middleware chủ yếu là pipeline ASP.NET Core trong `Program.cs` (HTTPS redirection, static files, routing, authentication, authorization, exception handler/HSTS). Không có middleware nghiệp vụ tùy biến riêng.

### Dependency Injection và request flow

`Program.cs` đăng ký `ApplicationDbContext` qua `AddDbContext` (scoped theo request), ASP.NET Identity qua `AddIdentity<ApplicationUser, IdentityRole>().AddEntityFrameworkStores<ApplicationDbContext>()`, `IHttpContextAccessor`, `CurrentActor` và các service nghiệp vụ bằng `AddScoped`. Razor Pages, controllers và MVC exception/anti-forgery filters được đăng ký cùng DI. PageModel/controller nhận DbContext/service qua constructor.

Luồng điển hình: **HTTP Razor Page/API → PageModel/controller → service (xác thực actor, validation, transaction/state rule) → EF Core DbContext → provider SQL Server**. Entity và migration ở cùng project web.

### Database, EF Core, Identity và startup

- `ApplicationDbContext : IdentityDbContext<ApplicationUser>`; model mapping và constraints ở `Data/ApplicationDbContext.cs` và `Data/ApplicationDbContext.Commerce.cs`.
- Provider runtime chọn bởi `UseSqlite`: true thì connection `SqliteConnection`; mặc định false thì `DefaultConnection` là `(localdb)\MSSQLLocalDB`, database `BookUs`. `Data/DesignTimeDbContextFactory.cs` cũng trỏ SQL Server LocalDB `BookUs` cho tooling.
- `appsettings.json` hiện khai báo `Database:Initialize=false`. Không có `appsettings.Local.json` tại workspace; file mẫu là `appsettings.Local.example.json`. Vì vậy không xác nhận được cấu hình sandbox riêng/secret cục bộ, và không thể kết luận DB đang tồn tại, phiên bản schema vật lý hay dữ liệu thật.
- Khi bật `Database:Initialize`, `Program.cs` chỉ cho phép SQL Server, chặn tình huống catalog cũ có bảng `Books` nhưng thiếu `__EFMigrationsHistory`, rồi mới `MigrateAsync`, seed Identity/catalog, tạo point account thiếu, tính lại rating. Demo seed còn yêu cầu môi trường Development và database tên `BookUs_Demo`. Nhánh initialize kết thúc ứng dụng sau khi khởi tạo.
- Startup bình thường không tự chạy migrate, reset hoặc seed. Các migrations source: `InitialSecurityCommerce`, `UniqueEmailAndCatalogFilters`, `AddProfilesAndAddresses`, `AddCommunityInteractions`, `AddModerationWorkflow`; snapshot hiện hữu.

### Xác thực và phân quyền

- Identity cookie dùng `/Account/Login`, `/Account/Denied`, HttpOnly, Secure Always và SameSite Lax. Email duy nhất; password length tối thiểu 12; lockout 5 lần sai trong 15 phút. Password hash do Identity quản lý.
- Role cố định trong code: `Customer`, `Staff`, `Moderator`, `Admin`. `IdentitySeed` đổi tên role cũ `OrderStaff` hoặc gộp membership/claims nếu cả hai role cùng tồn tại. Policies: catalog/accounts chỉ Admin; orders Admin hoặc Staff; moderation Admin hoặc Moderator.
- Razor conventions: `/Admin` yêu cầu đăng nhập; các folder sách/danh mục/tài khoản/đơn áp policy phù hợp; `/Orders`, `/Checkout`, `/Account/Profile`, `/Reports` yêu cầu đăng nhập; `/Moderation` policy moderation.
- Backend kiểm tra bổ sung trong `CurrentActor`, `OrderService`, `AccountAdminService`, `ModerationService` và service khác. Query orders/reports theo ID lấy từ phiên; runner kiểm tra trực tiếp URL với guest/customer/staff/moderator/admin, quyền sở hữu order, cookie cũ sau khóa/đổi role, anti-forgery API và role.
- Anti-forgery validation được bật toàn cục cho controller unsafe requests; callback payment có xử lý theo giao thức bên ngoài. Trang quản trị account bảo vệ tài khoản Admin cuối cùng theo test.

## 4. Database: bảng, quan hệ và ràng buộc

### Danh sách bảng trong migration source

**ASP.NET Identity/phân quyền (7):** `AspNetUsers`, `AspNetRoles`, `AspNetUserRoles`, `AspNetUserClaims`, `AspNetRoleClaims`, `AspNetUserLogins`, `AspNetUserTokens`.

**Nghiệp vụ catalog và hồ sơ (8):** `Books`, `Categories`, `Authors`, `Publishers`, `BookAuthors`, `BookCategories`, `UserProfiles`, `ShippingAddresses`.

**Nghiệp vụ commerce (12):** `Carts`, `CartItems`, `Orders`, `OrderItems`, `OrderStatusHistories`, `CancellationRequests`, `PaymentTransactions`, `RefundCases`, `PointAccounts`, `PointTransactions`, `BookReviews`, `AdminAuditLogs`.

**Nghiệp vụ cộng đồng/kiểm duyệt (6):** `Comments`, `BookLikes`, `ReviewLikes`, `CommentLikes`, `ModerationReports`, `ModerationActions`.

**Tổng: 33 bảng trong migrations hiện có = 7 Identity + 26 nghiệp vụ.** Bảng nối nghiệp vụ thuần: `BookAuthors`, `BookCategories`, `BookLikes`, `ReviewLikes`, `CommentLikes`; bảng Identity nối role là `AspNetUserRoles`. Cart/order line không phải bridge thuần vì lưu quantity và order line còn lưu đơn giá snapshot. Chưa truy vấn catalog SQL Server thực để xác nhận số bảng vật lý.

### Quan hệ chính

- `Books` ↔ `Authors` qua `BookAuthors` (PK ghép BookId/AuthorId); `Books` ↔ `Categories` qua `BookCategories` (PK ghép BookId/CategoryId). `Categories.ParentCategoryId` tự tham chiếu cây danh mục.
- `Books` → `Publishers`; `UserProfiles` → `AspNetUsers` (1–1); `ShippingAddresses` → `AspNetUsers` (1–n).
- `Carts` → user hoặc guest token; `CartItems` → cart/book. `Orders` → user; `OrderItems` → order/book; trạng thái, hủy, payment/refund và point transaction liên kết với order/account/user theo FK.
- `BookReviews` → book/user/order item; `Comments` → review, author, parent comment/reply target và user xóa; likes → user cùng book/review/comment tương ứng.
- `ModerationReports` → reporter, nội dung review hoặc comment (đúng một loại), assignee; `ModerationActions` → report và actor. `AdminAuditLogs` giữ actor/target user.
- Identity `AspNetUserRoles` nối user/role; các bảng claims/logins/tokens liên kết user/role theo mapping Identity.
- Cấu hình đặt delete behavior `NoAction` rộng rãi trong phần commerce và `Restrict` cho nhiều quan hệ nội dung/catalog, tránh xóa dây chuyền phá lịch sử.

### Unique indexes, keys và check constraints quan trọng

- Unique: normalized email (filtered not null); `Books.ISBN`, `Books.SKU` (filtered not null); `Publishers.Name`; `Orders.Code`; `PaymentTransactions.MerchantReference`; `(Method, ProviderTransactionNo)` khi provider number tồn tại; `RefundCases.PaymentTransactionId`; `(UserId, BookId)` review; `(OrderId, Kind)` point transaction; `(CartId, BookId)` cart line.
- Unique theo trạng thái: một active cart/user hoặc guest token; một địa chỉ default/user (filtered). Các bảng bridge dùng composite PK/user-target ngăn duplicate active association.
- Check: giá/tồn sách không âm và giá gốc ≥ giá bán; cart owner là user hoặc guest; quantity > 0; order amount khớp subtotal + shipping − point discount; order line quantity/unit price hợp lệ; point balance ≥ 0; rating 1–5; moderation report chỉ gắn đúng một target.
- Test runner sinh được SQL migration script không cần connection và xác nhận snapshot không pending model changes. Đây là kiểm tra model/migrations, không thay việc xác minh schema database thật.

## 5. Vai trò và truy cập trực tiếp URL/backend

| Vai trò | URL/giao diện | Backend và giới hạn đã thấy |
|---|---|---|
| Customer | Public catalog/details; profile/orders/reports/checkout sau login; không được mở catalog/account admin hoặc moderation queue. | Service lấy UserId từ principal, chỉ query order/report/profile của owner; không xử lý đơn, gán role hay kiểm duyệt. Test HTTP và service có negative cases. |
| Staff | `/Admin/Orders`, xử lý đơn/cancel/refund. | Policy Orders và `RequireOrdersAsync`; không truy cập account admin hoặc moderation queue; test HTTP xác nhận. |
| Moderator | `/Moderation/Queue`, lọc và xử lý report bình thường, ẩn nội dung thường. | `ModerationService` giới hạn moderator ở Pending; escalation khóa nội dung cho Admin; không khóa user/đổi role. Test escalation/role đã chạy. |
| Admin | Catalog, categories, accounts, orders và báo cáo escalated. | Policy Admin cho catalog/accounts; được xử lý escalated report; quản lý lock/role qua `AccountAdminService`; bảo vệ Admin cuối cùng. |
| Guest | Catalog/details công khai; thao tác giỏ khách; không checkout/đặt order/tương tác cộng đồng cần auth. | Runner xác nhận URL bảo vệ và API không xác thực; service cũng gọi `CurrentActor`. |

Các thử nghiệm URL được chạy bằng TestServer, không phải browser production. Trạng thái “đã kiểm tra trực tiếp URL” ở đây nghĩa là HTTP request tới route trong TestServer, không phải kiểm tra hosting thật.

## 6. Đối chiếu FR-01 đến FR-18 và BR-01 đến BR-12

Ký hiệu bảng: “—” = không có page/service/entity tương ứng trong source hiện tại; tên bảng database theo migration. Trạng thái phản ánh source và luồng backend.

### Functional Requirements

| Mã | Tên chức năng | Trang/route | Service xử lý | Entity/bảng | Trạng thái | Bằng chứng source | Việc còn thiếu |
|---|---|---|---|---|---|---|---|
| FR-01 | Xem danh mục sách | `/Books`, `/Categories`, `/` | `IBookService`/`BookService` | Book, Category, BookAuthor, BookCategory | Hoàn thành | `Pages/Books/Index.cshtml.cs` truy vấn và phân trang; filter mặc định loại sách không bán/xóa. | — |
| FR-02 | Tìm kiếm và lọc sách | `/Books` | `BookService` | Books, Authors, BookAuthors, Categories, BookCategories | Hoàn thành | PageModel lọc title/author/ISBN, category, giá và sort; state query giữ qua paging. | — |
| FR-03 | Xem chi tiết sách | `/Books/Details/{id}` | `BookService`, `ReviewService` | Books, Authors, Publishers, BookReviews, Comments | Hoàn thành | Details query public review/comment và rating; mua chỉ hiện khi khả dụng; review service tính lại rating. | — |
| FR-04 | Quản lý tài khoản và hồ sơ | `/Account/Register`, `/Login`, `/Logout`, `/Profile` | Identity, `ProfileService`, `AccountAdminService` | AspNetUsers/Identity, UserProfiles, ShippingAddresses, AdminAuditLogs | Một phần | Register/Login PageModel; profile service kiểm owner/email; cookie/Identity config trong `Program.cs`. | Ảnh đại diện không có; cần cấu hình triển khai email/VNPAY nếu yêu cầu thực tế. |
| FR-05 | Quản lý giỏ hàng | `/Cart`, add-to-cart từ details/card | `CartService` | Carts, CartItems, Books | Hoàn thành | Guest token/session; nhập/hợp nhất giỏ đăng nhập; kiểm số lượng và tồn; runner kiểm giữ giỏ qua sign-in/hợp nhất lặp. | Thông báo/UX dòng giá-tồn đổi cần người dùng rà soát có thể làm rõ hơn. |
| FR-06 | Tạo đơn hàng | `/Checkout`, `/api/orders` | `OrderService`, `PaymentService` | Orders, OrderItems, Carts, CartItems, Books, PaymentTransactions, Point* | Hoàn thành | Serializable transaction, checkout ticket/tồn kiểm lại, đơn giá snapshot; COD/VNPAY và retry idempotent; test không tạo đơn dở dang. | Cấu hình merchant Sandbox ngoài source chưa được xác nhận. |
| FR-07 | Theo dõi và hủy đơn | `/Orders`, `/Orders/Details/{id}` | `OrderService`, `PaymentService` | Orders, OrderItems, CancellationRequests, OrderStatusHistories, RefundCases | Hoàn thành | Owner predicate cho mọi truy vấn order; hủy qua request/decide, hoàn kho/điểm; test ID người khác trả 404 và late IPN không hồi sinh đơn. | Hoàn tiền là ghi nhận xử lý có căn cứ, không thực hiện refund production. |
| FR-08 | Quản lý sách và danh mục | `/Admin/Books`, `/Admin/Categories` | `BookService`, Catalog rules/PageModel | Books, Categories, Authors, Publishers, BookAuthors, BookCategories | Một phần | Admin policy; tạo SKU tự sinh/immutable; ISBN13 validate và unique kể cả soft-delete; soft delete/restore; category CRUD. | Không có trang CRUD riêng cho Author/Publisher; không có giao diện nhập/điều chỉnh kho có lịch sử nhập. |
| FR-09 | Xử lý đơn hàng | `/Admin/Orders` | `OrderService`, `PaymentService` | Orders, OrderItems, OrderStatusHistories, CancellationRequests, PaymentTransactions | Một phần | role Admin/Staff; state machine, version, COD receipt; danh sách status và thao tác cập nhật. | Page hiện lọc trạng thái; tìm theo mã và lọc ngày như yêu cầu chưa thấy trong PageModel. |
| FR-10 | Viết và quản lý đánh giá | `/Books/Details/{id}` | `ReviewService`, `BookService` | BookReviews, OrderItems, Books | Hoàn thành | Backend yêu cầu order Completed chứa book; unique user/book; rating/content validation; upsert chủ review/delete mềm/recalc; test eligibility/hidden review. | — |
| FR-11 | Thích/bỏ thích nội dung | `/Books/Details/{id}` | `CommunityService` | BookLikes, ReviewLikes, CommentLikes | Hoàn thành | Like theo loại, kiểm nội dung còn hiển thị; composite keys/idempotency; test repeat like chỉ còn một row và unlike xóa active. | — |
| FR-12 | Bình luận và trả lời | `/Books/Details/{id}` | `CommunityService` | Comments, CommentLikes | Một phần | Add/edit/delete kiểm owner; reply được chuẩn hóa nằm một cấp dưới root; test quyền và không reply root đã xóa. | Chưa thấy UX/validation @mention theo tên như mô tả chi tiết FR-12; reply-to-user chỉ được gắn từ comment đích. |
| FR-13 | Báo cáo và kiểm duyệt | `/Reports`, `/Moderation/Queue` | `ModerationService`, `BookService` | ModerationReports, ModerationActions, BookReviews, Comments | Một phần | Submit yêu cầu lý do, không auto hide; queue/filter; close/hide/delete/escalate, actor/time/reason/version; test report owner/escalation. | Mã lý do có Spam/Abuse/Hate/Other, không có lý do spoiler riêng; giao diện/ngữ nghĩa đối chiếu nhóm chưa hoàn toàn đồng nhất. |
| FR-14 | Quản lý tài khoản bởi Admin | `/Admin/Accounts` | `AccountAdminService` | AspNetUsers, AspNetUserRoles, AdminAuditLogs | Hoàn thành | Tìm account, đổi role/lock có lý do; audit; guard last Admin; test customer deny và last Admin protected. | Giới hạn 100 kết quả, chưa thấy paging. |
| FR-15 | Thanh toán và tra cứu giao dịch | `/Orders/Details`, `/Admin/Orders`, `/payments/vnpay/ipn`, `/payments/vnpay/return` | `PaymentService`, `VnpayProtocol` | PaymentTransactions, Orders, RefundCases | Một phần | VNPAY ký/hash, amount/reference/status validation, IPN idempotent; COD receipt; giao dịch/hoàn xem trong order admin/customer. | Chưa có bộ lọc/tra cứu giao dịch riêng theo mã giao dịch/phương thức/ngày/trạng thái; không xác minh Sandbox thật do thiếu cấu hình/network. |
| FR-16 | Theo dõi độc giả | — | — | — | Chưa có | Không thấy follow entity, DbSet, service, route/page hoặc migration. | Follow/unfollow và danh sách quan hệ chưa triển khai. |
| FR-17 | Tủ sách/Reading List | — | — | — | Chưa có | Không thấy ReadingList entity/DbSet/service/route/page/migration. | CRUD Reading List và sách trong list chưa triển khai. |
| FR-18 | Tích lũy và sử dụng điểm | `/Checkout`, `/Orders` | `OrderService`, `PaymentRules` | PointAccounts, PointTransactions, Orders | Hoàn thành | Checkout đổi điểm có cap; transaction ghi redeem/earn/restore; COD completion/Completed cấp một lần; lịch sử/số dư hiển thị; test idempotency. | Quy tắc tỷ lệ/điểm thuộc phạm vi bổ sung và cần chốt theo tài liệu nhóm. |

### Business Rules

| Mã | Quy tắc | Trang/route liên quan | Service | Entity/bảng | Trạng thái | Bằng chứng source | Việc còn thiếu |
|---|---|---|---|---|---|---|---|
| BR-01 | Đăng nhập khi đặt hàng/tương tác | Checkout, details, orders/reports | `CurrentActor`, Cart/Order/Review/Community/Moderation services | Identity, Carts, Orders, BookReviews, likes/comments/reports | Hoàn thành | Auth conventions và `RequireUserAsync`; HTTP guest/API checks và service rejects. | — |
| BR-02 | Giá/tồn không âm; quantity dương | Admin Books, Cart, Checkout | `CatalogRules`, `CartService`, `OrderService` | Books, CartItems, OrderItems, Orders | Hoàn thành | Data annotations, service validation và DB check constraints; runner kiểm invalid ISBN/cart/checkout. | — |
| BR-03 | Kiểm tra tồn khi sửa giỏ và trong giao dịch đặt hàng | Cart, Checkout | `CartService`, `OrderService` | Books, Carts, CartItems, Orders, OrderItems | Hoàn thành | Tồn recheck trong serializable checkout; test stock changed/atomic failure. | — |
| BR-04 | Giá chi tiết đơn là giá chốt tại thời điểm đặt | Checkout, order details | `OrderService` | OrderItems.UnitPriceSnapshot | Hoàn thành | Order line snapshot được kiểm tra lại bởi checkout ticket; model/database lưu snapshot. | — |
| BR-05 | Tổng tiền gồm sách + ship − quy đổi điểm | Checkout, Orders | `PaymentRules`, `OrderService` | Orders, PointAccounts, PointTransactions | Hoàn thành | `Checkout:ShippingFee`, discount calculation/check constraint và test cap 50%. | — |
| BR-06 | Order/payment state tách biệt; COD receipt lưu actor/time | Admin Orders, order details | `OrderService`, `PaymentService` | Orders, PaymentTransactions, OrderStatusHistories | Hoàn thành | COD tạo Unpaid; chỉ thao tác xác nhận thu COD cập nhật Paid/Completed và log nhân viên/thời gian. | — |
| BR-07 | Chỉ chuyển trạng thái hợp lệ; đơn hủy không quay lại | Admin Orders, VNPAY callback | `OrderService`, `PaymentService` | Orders, OrderStatusHistories, PaymentTransactions | Hoàn thành | Transition/version validation; late IPN không khôi phục cancelled; test các nhánh. | — |
| BR-08 | Owner sửa/xóa review/comment; admin/mod xử lý theo quyền | Details, Moderation Queue | Review/Community/Moderation/AccountAdmin services | BookReviews, Comments, reports/actions, Identity | Hoàn thành | Query theo owner; service permission boundaries; Admin/Moderator escalation checks và HTTP test. | — |
| BR-09 | Mỗi user/book một review; chỉ sau Completed; verified tự gắn | Details | `ReviewService` | BookReviews, OrderItems, Orders | Hoàn thành | Backend kiểm Completed + item; unique index user/book; VerifiedOrderItemId do server gán; test. | — |
| BR-10 | Một active like/user/object; unlike gỡ | Details | `CommunityService` | BookLikes, ReviewLikes, CommentLikes | Hoàn thành | Composite PK, checks target visible, idempotency/unlike; test cho book/review/comment. | — |
| BR-11 | Nội dung ẩn không public nhưng giữ dấu vết | Details, Moderation Queue | `ModerationService`, `BookService` | BookReviews, Comments, ModerationReports, ModerationActions | Hoàn thành | Public query bỏ hidden/deleted; moderation soft hide/delete và lưu action; rating recalc; test. | — |
| BR-12 | Báo cáo cần lý do; report không tự kết luận vi phạm | Details, Reports, Moderation Queue | `ModerationService` | ModerationReports, ModerationActions | Hoàn thành | Required reason code; submit chỉ tạo Pending report, quyết định riêng mới close/hide; test. | — |

## 7. Chức năng hiện có và thiếu

### Có luồng backend

- Browse/search/filter/page catalog; details, authors/publisher display, cover fallback, reviews/rating.
- Identity register/login/logout; customer profile and shipping addresses; role/lock account administration.
- Guest/member cart, sign-in merge; inventory and price validation; order creation, snapshots, status history, cancellation request and decision.
- COD receipt confirmation; VNPAY Sandbox request/callback validation/retry/idempotency; refund case tracking.
- Review eligibility/edit/delete soft; likes on book/review/comment; one-level comment/reply/edit/delete; reports and differentiated moderation/escalation.
- Reward point balance, earn/redeem/restore and transaction history.

### Chưa có hoặc còn một phần

- Follow/unfollow độc giả (FR-16) và Reading List (FR-17).
- CRUD độc lập cho tác giả/nhà xuất bản; trang nhập/điều chỉnh tồn kho kèm audit nhập.
- Đơn hàng staff: lọc ngày và tra theo mã order; quản trị account/order list paging.
- Tra cứu payment transaction như module riêng, lọc theo phương thức/mã giao dịch/thời gian/trạng thái.
- UX @mention theo FR-12; report category phân biệt spoiler.
- Avatar và một số trường “nếu nhóm triển khai”; email confirmation/production payment/carrier integrations nằm ngoài scope demo.

## 8. Lỗi, rủi ro và giới hạn kiểm tra

1. **Restore phụ thuộc network:** cả restore mặc định và lần thử có `--ignore-failed-sources` báo `NU1801` với `https://api.nuget.org/v3/index.json`. Restore bị dừng sau khi xác nhận source không truy cập. Build dùng `--no-restore` với assets đã có; do đó chưa xác nhận restore sạch từ feed.
2. **Build quét artefacts lớn:** thư mục `artifacts/` chứa output lồng nhiều lớp. Build thông thường mất thời gian không có output; build thành công sau khi loại `artifacts/**` khỏi glob bằng command property (không sửa project file). Cần xử lý cấu hình output/exclusion ở lượt sửa riêng nếu cần build mặc định ổn định.
3. **Data Protection trong runner:** test ghi `UnauthorizedAccessException` khi KeyRingProvider lưu key trên filesystem, dù runner kết thúc với 157/157 checks pass. Xem lại writable key location hoặc provider test-only trong lượt cấu hình/test riêng.
4. **Chưa xác nhận database vật lý:** không kết nối LocalDB/SQL Server. Cấu hình trỏ `BookUs`, `Database:Initialize=false`; migration source và test SQL generation được kiểm tra tĩnh. Không khẳng định migration đã được áp dụng vào database hiện hành.
5. **Sandbox payment:** không có cấu hình Local riêng tại workspace; không chạy VNPAY sandbox thật. Bằng chứng VNPAY là protocol/signature + test callback nội bộ.
6. **Codebase có thay đổi chưa commit trước lượt audit:** nhiều file source/test/migration đã modified/untracked. Không thay đổi hoặc dọn các file đó; audit dựa trên tree quan sát được trong lượt này.
7. Không chạy LocalDB smoke vì suite này yêu cầu `BOOKUS_SMOKE_CONNECTION` trỏ database `BookUs_Codex_*` và có ghi dữ liệu. Không truy cập database BookUs của nhóm.

Không phát hiện `NotImplementedException`/TODO rõ ràng trong các vùng source đã quét. Build Release không có lỗi compile. Test runner xác nhận migration script có `Orders`/`AspNetUsers` và model snapshot không có pending changes. Không kiểm tra browser thật, stress/concurrency SQL Server hoặc giao dịch Sandbox thật.

## 9. Khác biệt giữa hai tài liệu

- Đặc tả chính có FR-01…FR-18/BR-01…BR-12. Tài liệu đăng ký chức năng nhóm là checklist chia vai trò; không gán mã FR/BR và không bao phủ đầy đủ các chức năng bổ sung trong đặc tả.
- Đặc tả đánh dấu follow, Reading List và tích điểm là **phạm vi bổ sung, mô tả/nghiệm thu riêng**. Tài liệu nhóm chưa liệt kê follow, Reading List hoặc tích điểm; nhóm ghi checkout bản đầu chưa áp dụng điểm. Source đã có điểm nhưng chưa có hai module follow/list.
- Đặc tả cho phép chọn COD hoặc VNPAY Sandbox; phần nhóm mô tả COD/VNPAY nhưng cũng nêu “bản đầu tiên” chưa điểm, nên thứ tự/ngưỡng nghiệm thu điểm cần hiểu là khác phạm vi, không phải mâu thuẫn kỹ thuật.
- Đặc tả chi tiết reply có @tên và report nội dung spoiler; checklist nhóm chỉ yêu cầu reply một cấp và reason ví dụ spam/xúc phạm/spoiler. Source đáp ứng một cấp, nhưng chưa có @mention và code reason spoiler độc lập.
- Đặc tả yêu cầu quản lý tác giả/nhà xuất bản và tìm/lọc order theo date/code/status; checklist nhóm cũng nêu các việc này. Source có model/association nhưng chưa CRUD Author/Publisher; order list hiện có lọc status, chưa thấy filter date/code.
- SKU: đặc tả yêu cầu SKU luôn tự sinh, duy nhất, ổn định; tài liệu nhóm mô tả không trùng khi trường được dùng. Source áp quy tắc chặt hơn: tạo tự sinh, không cho sửa qua Edit, unique index.
- NFR-08 yêu cầu ≥25 bảng theo quy ước môn học, tính Identity/permission và không tính bảng trung gian. Migrations hiện có 33 bảng; báo cáo ghi rõ bảng bridge và phép đếm để người chấm áp cùng quy ước. Physical database chưa được truy vấn.

## 10. Thứ tự đề xuất triển khai tiếp

1. Chốt với nhóm cách nghiệm thu phạm vi bổ sung (points, follow, Reading List), lý do report, @mention và quy tắc bảng trung gian cho NFR-08.
2. Hoàn tất CRUD Author/Publisher, tồn kho có dấu vết và tìm/lọc đơn theo order code/date/status.
3. Bổ sung tra cứu giao dịch thanh toán; rà soát quyền xử lý refund và cấu hình VNPAY Sandbox trên môi trường được phép.
4. Bổ sung follow/Reading List nếu được nghiệm thu trong scope; giữ validation/quyền sở hữu/backend checks tương tự các service hiện có.
5. Hoàn thiện UX @mention/spoiler reason và paging account/order lists theo yêu cầu đã chốt.
6. Khi được chỉ thị cho giai đoạn triển khai, khắc phục restore feed/build artifacts glob và Data Protection test logging; sau đó lặp restore, Release build, checks SQLite và LocalDB smoke chỉ trên database test có tên cho phép. Không dùng DB `BookUs` làm DB test.

## 11. Kết quả kiểm tra đã chạy

| Kiểm tra | Kết quả thực tế |
|---|---|
| `dotnet restore BookUs.slnx` | Không hoàn tất; không truy cập được NuGet service index. Bản thử có `--ignore-failed-sources` phát `NU1801`; đã dừng. |
| Release build | `dotnet build BookUs.csproj -c Release --no-restore ...` thành công; 0 warning, 0 error. Command loại `artifacts/**` khỏi glob do artefact lồng nhiều lớp. |
| Existing checks runner | `dotnet run --project Tests/BookUs.Checks.csproj -c Release --no-restore ...` thành công; **157 checks pass**, SQLite in-memory + TestServer; không LocalDB và không VNPAY network transaction. Có log Data Protection filesystem access denied nêu ở mục 8. |
| LocalDB smoke | Không chạy để tránh ghi database; yêu cầu connection `BookUs_Codex_*`. |
| Migration/schema consistency | Runner sinh SQL Server migration script không cần kết nối và `HasPendingModelChanges()` false. Không query database vật lý. |


