# BookUs — Bàn giao cho nhóm viết báo cáo

Ngày 24/12/2026. Nhánh **Thinh** đã fast-forward từ **master `b99c78f55689f0d11164191349ba922869f5b61c`**, giữ toàn bộ lịch sử trước đó. Commit bàn giao bổ sung tài liệu/ảnh, không sửa ứng dụng hoặc DB. Đây là mục lục hiện trạng mới nhất; các báo cáo cũ vẫn giữ nguyên theo mốc lịch sử.

## Kiến trúc và chạy ứng dụng

- **Frontend/BookUs.Frontend.csproj**: Razor Pages độc lập, gọi Backend bằng HTTPS/HttpClient, quản lý phiên/token phía server; không truy cập DB trực tiếp.
- **Backend/BookUs.Api.csproj**: ASP.NET Core API .NET 10, JWT/refresh/logout, Identity và permission động. **Core/BookUs.Core.csproj** dùng lại Data/Models/Services/Security ở root; EF Core + SQL Server.
- **BookUs.csproj** ở root là Razor legacy/fallback, không phải host Frontend mới. AI/NodeTrail là dịch vụ riêng; gói/tài liệu của thành viên phụ trách được giữ nguyên, không chạy hoặc chỉnh trong lượt bàn giao.
- Visual Studio: mở `BookUs.slnx`, startup **BookUs.Api + BookUs.Frontend**, profile `https`, F5. API **7286**, Frontend **7486**, DB nhóm **BookUs_Demo**. Không dùng Start-Sandbox.bat cho dữ liệu nhóm. Xem [Backend runbook](docs/BACKEND_API.md), [routing DB](docs/DATABASE_ROUTING_VERIFICATION.md), [catalog runbook](docs/catalog-update/RUNBOOK.md).
- Tự tạo cấu hình local từ [Backend/appsettings.Local.example.json](Backend/appsettings.Local.example.json) và hướng dẫn DB; khóa JWT/mật khẩu/merchant secret phải nhập riêng, không lấy từ Git. Giao diện không cần connection string DB.

## Tài liệu chính để viết báo cáo

| Nội dung | File/thư mục |
|---|---|
| Danh sách đăng ký chính thức, ưu tiên khi chấm | [Nhóm 7 Danh Sách Đăng Ký Chức Năng.docx](<ProjectContext/Nhóm 7 Danh Sách Đăng Ký Chức Năng.docx>) — không sửa tài liệu gốc |
| Báo cáo Word/PDF, slides 20 trang, tiến độ Excel, khung báo cáo | [ProjectContext/BaoCao](ProjectContext/BaoCao), [hướng dẫn các bản báo cáo](ProjectContext/BaoCao/README_BookUs_Report_Review.md). Dùng bản “Bo cuc anh gon” khi cần bố cục ảnh gọn; không viết lại toàn bộ báo cáo |
| API/DTO và OpenAPI | [API_CONTRACT.md](docs/API_CONTRACT.md), [OpenAPI JSON](docs/openapi/bookus-api-v1.json), [BACKEND_API.md](docs/BACKEND_API.md) |
| Kiến trúc và tích hợp thực tế | [FRONTEND_INTEGRATION_REPORT.md](docs/FRONTEND_INTEGRATION_REPORT.md), [INTEGRATION_AND_DEPLOYMENT_READINESS.md](docs/INTEGRATION_AND_DEPLOYMENT_READINESS.md), [REPOSITORY_STRUCTURE_AUDIT.md](docs/REPOSITORY_STRUCTURE_AUDIT.md) |
| EF schema và ERD | [Data/Migrations](Data/Migrations), [ApplicationDbContext](Data/ApplicationDbContext.cs), [ProjectContext/DesignReview](ProjectContext/DesignReview), [schema/ERD/architecture assets](ProjectContext/BaoCao/BookUs_Report_Assets) |
| JWT, quyền động và các bản sửa Backend | [BACKEND_REMEDIATION_REPORT.md](docs/BACKEND_REMEDIATION_REPORT.md), [BACKEND_TRACEABILITY.md](docs/BACKEND_TRACEABILITY.md), [API_CONTRACT.md](docs/API_CONTRACT.md) |
| VNPAY và giới hạn bằng chứng | [VNPAY_SANDBOX_ACCEPTANCE.md](docs/VNPAY_SANDBOX_ACCEPTANCE.md), [VNPAY_SANDBOX_RUNBOOK.md](docs/VNPAY_SANDBOX_RUNBOOK.md) |
| Catalog được duyệt, mapping sau đối chiếu và ID thực tế | [BOOKUS_CATALOG_MAPPING_57.csv](BOOKUS_CATALOG_MAPPING_57.csv), [verified mapping](docs/catalog-update/BOOKUS_CATALOG_VERIFIED_57.csv), [MAIN_APPLIED_MAPPING.csv](docs/catalog-update/MAIN_APPLIED_MAPPING.csv), [báo cáo cập nhật](docs/BOOKUS_CATALOG_UPDATE_REPORT.md), [ảnh bìa](wwwroot/images/books) |
| Script catalog hiện có | [CatalogDatabase.ps1](scripts/CatalogDatabase.ps1), [Update-BookUsCatalog.ps1](scripts/Update-BookUsCatalog.ps1). Script thứ hai là công cụ chuẩn bị **clone**, cần fixture local; không chạy nó lên DB nhóm hoặc coi là seed tự động trên máy mới |
| Ảnh catalog mới nhất và kiểm tra phần vừa sửa | [CurrentCatalog](ProjectContext/BaoCao/BookUs_Report_Assets/CurrentCatalog), [39 kiểm tra catalog](ProjectContext/Handoff/CurrentAcceptance/catalog-page-results.json), [mốc nhập kho](ProjectContext/Handoff/CurrentAcceptance/stock-adjustments.json) |
| Context và AI | [ProjectContext](ProjectContext), [NodeTrail runbook](docs/NODETRAIL.md), [gói nguồn do thành viên phụ trách cung cấp](integrations/nodetrail/NodeTrail-source.zip) |

Tài liệu/ảnh cũ có thể mô tả host 7186, schema cũ hoặc 4 sách/trang. Khi viết phần kết quả hiện tại, ưu tiên source/migrations/API contract và ảnh **CurrentCatalog**; không tự suy rằng ERD/slide cũ đã đồng bộ mọi thay đổi mới. `ProjectContext/Unconfirmed` và PDF tham khảo chỉ là nguồn tham khảo, không phải implementation Frontend đang chạy.

## Hiện trạng hoàn thành và phần chưa nghiệm thu

- Backend/API độc lập, JWT, quyền động, nghiệp vụ commerce/community và Frontend tích hợp đã triển khai; chứng cứ các lượt trước nằm trong các báo cáo tương ứng, không chạy lại suite toàn hệ thống trong lượt push này.
- Catalog nhóm đã có **57 sách/57 ảnh đã duyệt**, cộng **8 record lịch sử giữ ẩn**: tổng 65 record, 56 public, 9 ẩn. Tám sách thay thế có ID 58–65; sau import đã nhập **20 cuốn/sách** qua Inventory API, có audit; còn 7 sách công khai hết hàng để nghiệm thu. Số tồn có thể thay đổi khi nhóm giao dịch thử. MAIN_APPLIED_MAPPING phản ánh mốc import ban đầu; mốc nhập kho bổ sung ở JSON nêu trên.
- Catalog hiện **12 sách/trang**, desktop **4×3**, tablet/mobile 2 cột; giữ search/filter/sort/pagination/card. Frontend build đạt, 39 kiểm tra tập trung và kiểm tra 1440/768/390/320px đạt. Không mở bán record lịch sử, không bỏ kiểm tồn Backend.
- Ma trận đăng ký gần nhất đã tổng hợp trước lượt catalog: **53 PASS, 2 PARTIAL** trong báo cáo VNPAY; đây không phải kết quả chạy lại toàn bộ 55 tiêu chí hôm nay. Raw IPN/URL lịch sử không còn để kiểm lại chữ ký; không tuyên bố VNPAY đã nghiệm thu toàn diện.
- AI runtime/E2E toàn hệ thống chưa được xác minh lại; cấu hình/runtime AI do thành viên phụ trách tiếp tục xử lý. Metadata không bắt buộc chưa xác minh giữ NULL. Docker/CI/CD/AWS chưa triển khai; nghiệm thu toàn hệ thống và deployment còn là bước tiếp theo.

## Tiếp nhận database nhóm — bắt buộc đọc

**Git không chứa dữ liệu SQL Server đang chạy**, tài khoản thực, audit, đơn/giao dịch hoặc private backup. Source/migrations tạo schema; `Data/SeedCatalog.cs`/`DemoSeed.cs` là dữ liệu seed cũ, **không tái tạo nguyên trạng catalog mới và lịch sử**. Không seed/reset một DB đang có dữ liệu để lấy ảnh mới.

1. Nhận **bản backup BookUs_Demo mới nhất sau cập nhật catalog và nhập kho** qua kênh riêng được nhóm cho phép. Chủ DB cần xuất/cung cấp riêng khi bàn giao; không upload `.bak`, password hash hay token lên GitHub. Các file `*_before_catalog_*.bak` local là backup rollback trước cập nhật, không đại diện dữ liệu mới nhất.
2. Trên máy nhận, restore vào **DB mới/tên khác hoặc instance riêng**, kiểm tra đích trước khi thao tác; không restore đè DB cá nhân đã có dữ liệu. Sau xác nhận mới cấu hình connection string local cho đúng DB. Giữ User/Password nếu cần ở local secret, không ghi vào source.
3. Nhận đủ ảnh bìa đã track trong `wwwroot/images/books`; dữ liệu Books.CoverImageUrl phải khớp file. Kiểm tra 65 record/57 sách đã duyệt, 8 record cũ giữ ẩn, catalog public và sample order/review sau restore. Mapping/JSON trong Git phục vụ đối chiếu, không thay thế backup đầy đủ.
4. Nếu chưa nhận DB riêng thì chưa thể demo đầy đủ cùng dữ liệu nhóm. Có thể build source và đọc schema/API trước; không tự chạy script clone có đường dẫn artifacts thiếu hoặc tự chế dữ liệu tài khoản/đơn để coi là bản nhóm.

Không đưa lên Git: `appsettings.Local.json`, email merchant `ProjectContext/VNPAY/Mail.md`, Accounts.txt, JWT/ngrok/VNPAY secrets, backup, artifacts/log/cache, profile browser, dependency khôi phục được, file khóa Office và `.vs/bin/obj`. Các nguồn này vẫn giữ trên máy chủ project khi còn cần cho demo/khôi phục. Không lấy khóa riêng trong history hoặc chép config riêng vào tài liệu báo cáo.
