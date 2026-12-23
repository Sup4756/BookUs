# Truy vết 15 nhóm chức năng đăng ký → Backend API

Cập nhật hiện tại sau integration và nghiệm thu Sandbox 22/12/2026: **53 PASS, 2 PARTIAL, 0 BLOCKED**. Xem [ma trận đủ 55 dòng và bằng chứng](VNPAY_SANDBOX_ACCEPTANCE.md#f-ma-trận-55-tiêu-chí-hiện-tại). Các bảng remediation bên dưới giữ mốc lịch sử 21/12; không phải trạng thái mới nhất. Chữ ký callback lịch sử chưa thể kiểm lại vì raw URL/log không còn.

Nguồn chính thức: `ProjectContext/Nhóm 7 Danh Sách Đăng Ký Chức Năng.docx`, đã đọc trực tiếp nội dung DOCX và không sửa file gốc. Yêu cầu bổ sung về API/JWT/role động ưu tiên hơn mô tả role cố định trước đây. Reassessment cũ chỉ làm baseline, không dùng để suy đoán source UI/AI chưa nhận.

Mốc sau remediation 21/12/2026: **224 regression (212 gốc+12),49 API smoke và 32 kiểm tra bổ sung đạt**. Đây là kết quả Backend/current fallback, chưa nghiệm thu UI/AI mới hoặc VNPAY Sandbox thật. Xem [báo cáo remediation](BACKEND_REMEDIATION_REPORT.md) cho chi tiết 55 gạch và bằng chứng.

| Nhóm | Implementation dùng chung / API chính | Validation, quyền, ownership và tiêu chí nghiệm thu | Bằng chứng / kết luận hiện tại |
|---|---|---|---|
| **I.1 Tài khoản, đăng nhập, phân quyền, khóa/mở/audit** | `TokenService`, `CurrentActor`, `PermissionAccess`, `RoleManagementService`, `AuthController`, `AccessController`; `/api/auth/*`, `/api/admin/users*`, `/roles*`, `/permissions`, audit | Identity hash; JWT/session; register chỉ Customer; khóa không xóa lịch sử; permission backend; guard admin khả dụng cuối; role tùy chỉnh grant/revoke không restart; mọi mutation quyền có reason/audit | Smoke core đăng nhập/401/403, role mới, thu hồi/cấp lại với JWT đang dùng, guard admin cuối, lock/logout/refresh reuse; edges expiry/issuer/audience. **Đã triển khai và kiểm tra Backend**, UI quản lý role hoãn |
| **I.2 Sách/danh mục/tác giả/NXB/bìa** | `CatalogManagementService`, `BookCoverUpload`, `CatalogController`; public `/books`, `/categories`, `/authors`, `/publishers`; admin CRUD sách/visibility/cover/category/partner | `Catalog.Manage`; server SKU immutable; ISBN-13 unique tùy chọn; giá/số lượng hợp lệ; ảnh header/extension/size; bảo vệ liên kết/cycle danh mục; soft hide | Core tạo/sửa sách, SKU, tìm/lọc, link-delete guards; edges giá bán sai bị chặn; legacy checks upload/ISBN/catalog. **Backend đã triển khai; không khẳng định đã click-test mọi endpoint CRUD qua UI mới** |
| **I.3 Tồn kho** | `InventoryService.AdjustAsync`, `OrderService.CreateAsync`/cancel; `/admin/books/{id}/inventory` | `Inventory.Adjust`; lý do/lịch sử; không âm; không overwrite tồn khi sửa metadata; order + trừ/hoàn tồn trong transaction | Core adjustment, checkout trừ đúng một lần; edges hai khách tranh bản cuối chỉ một thành công, kho không âm; legacy checks cancel/rollback. **Đã kiểm tra các luồng chính trên SQL Server** |
| **I.4 Quản lý/xử lý đơn** | `OrderService.MoveAsync`, `DecideCancelAsync`; `/admin/orders*`, `/cancellation-requests*` | Order.Read/Process/Cancel; filter mã/ngày/status; version; Pending→Preparing→Shipping→Completed; lý do/history; cancel chỉ trước Shipping; COD thu tiền rõ ràng, online phải Paid | Core role worker xử lý COD đến Completed và chặn hoàn tất thiếu xác nhận; payment cancel/refund; legacy kiểm state/version/history. **Backend luồng chính qua smoke** |
| **I.5 Giao dịch COD/VNPAY** | Giữ `PaymentService`/`VnpayProtocol`; `/admin/payments`, `/admin/refunds`, `/payments/vnpay/ipn`, `/return` | Payment.Read/Refund.Resolve; filter; không lưu thẻ; signature/reference/amount; IPN idempotent; return không settle; paid cancel tạo case refund; refund reference/note audit nghiệp vụ | Core COD; payment 10 checks callback có key kiểm thử, duplicate/replay/amount, cancel/refund; protocol JSON exact-case. **Một phần: chưa nghiệm thu VNPAY Sandbox thật**, không có tự động bank refund |
| **I.6 Kiểm duyệt** | `ModerationService.QueueAsync`/`DecideAsync`; `/moderation/reports*` | Report.ReadQueue + Handle/HandleEscalated theo trạng thái; reason/version/audit; không coi report là vi phạm tự động; ẩn/xóa mềm và tính lại rating | Core report→moderator hide→public không còn review; author sửa vẫn hidden; legacy kiểm escalation/version. **Backend luồng chính đã kiểm tra**, UI mới chờ |
| **II.1 Tài khoản/hồ sơ/owner-only** | `AuthController`, `ProfileService`, `ProfileController`; `/auth/*`, `/profile`, `/profile/addresses*` | Tên/email/phone/address validation; guest chỉ public; identity từ JWT; projection không hash/stamp; đơn/địa chỉ riêng theo owner | Core registration không tự nâng quyền, profile an toàn, địa chỉ và đơn user khác bị từ chối; token invalid/lock/logout. **Đã kiểm tra Backend** |
| **II.2 Catalog/tìm/lọc/phân trang** | `CatalogController.Books`; `/books?q=&categoryId=&minPrice=&maxPrice=&page=&pageSize=` | Guest được đọc; query filter chỉ sách bán công khai; tìm tên/tác giả/ISBN; bounds; giữ filter khi phân trang thuộc UI client | Core query thực tế và paging; legacy global visibility. **Backend có và đã smoke**, chưa nghiệm thu giữ filter qua navigation UI mới |
| **II.3 Chi tiết/đánh giá công khai** | `CatalogController.Book`, `CommunityController.Get`, `ReviewService`/`BookService`; `/books/{id}`, `/books/{id}/reviews` | Dữ liệu bìa/tác giả/NXB/giá/tồn/rating; không public hidden/deleted; server chặn mua hết hàng; purchase controls phía UI cần tích hợp | Core rating/review public, moderation hide; stock unavailable; legacy rating aggregation. **Backend có và luồng chính qua kiểm tra** |
| **II.4 Giỏ và cảnh báo giá/tồn** | `CartService` + quan sát `LastSeenUnitPrice/StockQuantity`; `/cart`, `/cart/items`, `/cart/acknowledge` | Cookie guest + merge; lượng nguyên; thông báo priceChanged/stockChanged; explicit acknowledge; quote chặn giá/tồn chưa rà; không tin tiền client | Core guest merge, giá đổi/ack/tổng mới; edges tồn đổi/quá số lượng bị quote-deny. **Đã bổ sung Backend và kiểm tra SQL**, phần thông báo/confirm UI chờ source |
| **II.5 Đặt hàng COD/VNPAY** | `OrderService` ticket/transaction/snapshot/idempotency; `/checkout/quote`, POST `/orders`, `/orders/{id}/payment` | Auth/owner; địa chỉ; server total; mặc định subtotal+shipping không coupon/point; retry cùng ticket không trừ kho lặp; chặn tạo đơn một phần; chỉ COD/VNPAY trên API mới | Core COD + same-ticket retry và client total bị bỏ qua; edges last-copy; payment local callback/retry. **COD đã smoke; VNPAY thật chưa nghiệm thu; return navigation UI chưa tích hợp** |
| **II.6 Theo dõi/hủy/refund/ETA** | `OrderService.RequestCancelAsync`; GET `/orders*`, POST cancel request; ETA snapshot fields trong Order | Owner-only, snapshot địa chỉ; yêu cầu hủy chỉ Pending; staff quyết định; hoàn kho đúng một lần; theo dõi refund; ETA 3–5 ngày lịch cấu hình, không hãng vận chuyển | Core owner/ETA/COD completion; payment paid cancel/refund/replay; edges UTC Z. **ETA/luồng Backend đã bổ sung và kiểm tra**, đơn cũ ETA null, refund ngân hàng thật chưa kiểm chứng |
| **II.7 Review sau mua** | `ReviewService.SaveAsync`/`DeleteAsync`; GET/PUT/DELETE `/books/{id}/review` | Completed order chứa sách, một review/user/book, sao nguyên1–5, content1–5000, owner, badge server, giữ moderation hide, cập nhật rating | Core từ chối chưa mua, cho phép sau COD Completed, rating cập nhật, edit không bỏ hide; edges đọc own hidden. **Đã kiểm tra Backend** |
| **II.8 Like/comment/reply** | `CommunityService`; PUT likes, POST/PUT/DELETE comments dưới `/books/{id}` | Auth, unique/idempotent like, target visibility, comment owner, content không trắng, reply chuẩn hóa một cấp | Core like hai lần không trùng/reply một cấp; legacy ownership/hide/delete. **Luồng Backend chính đã kiểm tra**, không khẳng định mọi UI action mới đã có |
| **II.9 Báo cáo/theo dõi kết quả** | `ModerationService.SubmitAsync`/`MyReportsAsync`; POST/GET `/reports` | Auth, kind/target hợp lệ, reason catalog, description bound; report của chính user; không tự ẩn target | Core submit/own tracking và moderator xử lý; legacy duplicate/visibility/ownership. **Backend đã triển khai/kiểm tra luồng chính** |

## Yêu cầu bổ sung sau chấm

| Yêu cầu | Hiện trạng bàn giao |
|---|---|
| Phân quyền linh động/tạo role | Backend có, không sửa code/restart khi tạo role/cấp quyền; chưa làm UI role editor theo phạm vi lượt này |
| Tách frontend/backend | Backend project độc lập, dùng chung Core/DB; UI Razor vẫn fallback; **chưa nghiệm thu toàn bộ hệ thống tách rời** vì frontend mới chưa được đồng bộ/nối API |
| JWT | Backend đã triển khai và kiểm tra vòng đời/session/revocation; frontend token storage/refresh cookie/BFF chưa chốt |
| Mã hóa khi truyền API | API local chỉ HTTPS, certificate được client kiểm tra; HTTPS production/reverse proxy chưa có topology; không thêm mã hóa payload riêng khi chưa xác nhận yêu cầu |
| Giao diện mới | Teammate báo hoàn thành nhưng chưa có code để kiểm chứng; không triển khai lại |
| AI | Teammate báo hoàn thành nhưng chưa có code để kiểm chứng; không dựng AI thay thế hoặc NodeTrail runtime |
| Đầy đủ chức năng đăng ký | 15 nhóm có ánh xạ Backend; thiếu nghiệm thu gateway thật, frontend contract integration và E2E đầy đủ. Không gọi đây là hoàn tất toàn project |

Reading List, Follow, coupon, tích điểm được giữ ở code dùng chung/Razor nhưng không mở rộng API ngoài đăng ký trong lượt này. Chính sách tự hết hạn đơn vẫn ngoài scope. Không sửa danh sách đăng ký hoặc báo cáo/slides cũ để tuyên bố tính năng chưa kiểm chứng.


## Cập nhật55 tiêu chí sau N01–N06

Đối chiếu lại 55 nội dung Word; không sửa tài liệu gốc. **49 PASS, 4 PARTIAL, 0 FAIL, 0 UNVERIFIED, 2 BLOCKED**. [Ma trận chi tiết](BACKEND_REMEDIATION_REPORT.md#ma-trận-55-tiêu-chí-đăng-ký-sau-sửa) có nguyên văn, endpoint, implementation, quy tắc và nguồn kiểm chứng từng dòng. PASS ở Backend/current fallback không xác nhận UI mới chưa có source.

| Mã | Trước → sau | Phạm vi Backend |
|---|---|---|
| I.1.1 | PASS → **PASS** | PASS |
| I.1.2 | PARTIAL → **PASS** | PASS |
| I.1.3 | FAIL → **PASS** | PASS |
| I.1.4 | PASS → **PASS** | PASS |
| I.2.1 | PASS → **PASS** | PASS |
| I.2.2 | PASS → **PASS** | PASS |
| I.2.3 | PASS → **PASS** | PASS |
| I.3.1 | PASS → **PASS** | PASS |
| I.3.2 | PASS → **PASS** | PASS |
| I.3.3 | PASS → **PASS** | PASS |
| I.3.4 | PASS → **PASS** | PASS |
| I.4.1 | PARTIAL → **PASS** | PASS |
| I.4.2 | PASS → **PASS** | PASS |
| I.4.3 | PASS → **PASS** | PASS |
| I.4.4 | PASS → **PASS** | PASS |
| I.4.5 | PASS → **PASS** | PASS |
| I.5.1 | PASS → **PASS** | PASS |
| I.5.2 | PASS → **PASS** | PASS |
| I.5.3 | BLOCKED → **BLOCKED** | BLOCKED |
| I.5.4 | PASS → **PASS** | PASS |
| I.5.5 | PASS → **PASS** | PASS |
| I.5.6 | PASS → **PASS** | PASS |
| I.6.1 | PASS → **PASS** | PASS |
| I.6.2 | PASS → **PASS** | PASS |
| I.6.3 | PASS → **PASS** | PASS |
| II.1.1 | PASS → **PASS** | PASS |
| II.1.2 | PASS → **PASS** | PASS |
| II.1.3 | PASS → **PASS** | PASS |
| II.2.1 | PARTIAL → **PASS** | PASS |
| II.2.2 | PARTIAL → **PASS** | PASS |
| II.2.3 | PASS → **PASS** | PASS |
| II.3.1 | PASS → **PASS** | PASS |
| II.3.2 | PASS → **PASS** | PASS |
| II.3.3 | PARTIAL → **PARTIAL** | PASS trong phạm vi API |
| II.4.1 | PASS → **PASS** | PASS |
| II.4.2 | PASS → **PASS** | PASS |
| II.4.3 | PARTIAL → **PASS** | PASS |
| II.5.1 | PARTIAL → **PARTIAL** | PASS trong phạm vi API |
| II.5.2 | PASS → **PASS** | PASS |
| II.5.3 | PASS → **PASS** | PASS |
| II.5.4 | BLOCKED → **BLOCKED** | BLOCKED |
| II.5.5 | PARTIAL → **PARTIAL** | PARTIAL: điều hướng UI/gateway chờ tích hợp |
| II.5.6 | PARTIAL → **PASS** | PASS |
| II.6.1 | PASS → **PASS** | PASS |
| II.6.2 | PARTIAL → **PARTIAL** | PASS trong phạm vi API |
| II.6.3 | PASS → **PASS** | PASS |
| II.6.4 | PASS → **PASS** | PASS |
| II.7.1 | PASS → **PASS** | PASS |
| II.7.2 | PASS → **PASS** | PASS |
| II.7.3 | PASS → **PASS** | PASS |
| II.8.1 | PASS → **PASS** | PASS |
| II.8.2 | PASS → **PASS** | PASS |
| II.8.3 | PASS → **PASS** | PASS |
| II.9.1 | PASS → **PASS** | PASS |
| II.9.2 | PASS → **PASS** | PASS |
