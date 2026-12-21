# Bàn giao triển khai BookUs Backend — 21/12/2026

**Backend API đã build/run độc lập và qua smoke JWT, role động, catalog, COD, review, report, callback thanh toán cục bộ.** Giao diện/AI mới và VNPAY Sandbox thật chưa được nghiệm thu. Không commit/push/merge/rebase/stash/reset trong lượt này.

## Mốc và dữ liệu được giữ

- Baseline `main@791a7d277ef51ddd3c937fc84131f6e967d35f2c`, khớp reassessment `artifacts/BOOKUS_REASSESSMENT_20261220.md`. Khi kiểm tra remote, bảy remote heads chưa đổi so với lần đánh giá; không giả định đây là source mới nhất trên máy teammate.
- Nhánh làm việc `feature/backend-api`, HEAD vẫn ở commit baseline do chưa commit. Không phải master, không merge module cũ.
- Baseline build 0 warning/error, existing checks 211/211. Các thay đổi local có sẵn và báo cáo/slides/config đã được backup trước khi sửa ở `artifacts/prep-main-nodetrail-20261221-000940`.
- Bốn file dirty từ trước (`.impeccable/config.json`, `DEMO.md`, `ProjectContext/Handoff/BOOKUS_HANDOFF.md`, `ProjectContext/Response.md`) không bị sửa trong lượt Backend. Tài liệu đăng ký DOCX gốc không thay đổi. Không chạm giao diện/CSS/font.
- DB `BookUs_Demo`: backup SQL Server COPY_ONLY + CHECKSUM, đã `RESTORE VERIFYONLY`; file `BookUs_Demo_before_BackendAPI.bak` trong thư mục backup trên. Áp duy nhất migration cộng thêm rồi đối chiếu số hàng/hash toàn bộ cột cũ của **38 bảng cũ**: không thay đổi. DB sau nâng cấp có **41 bảng ứng dụng, 9 migration**. Không tạo user/order smoke vào DB demo; smoke dùng SQL Server DB riêng.

## Task và trạng thái

| Task | Kết quả | Giới hạn còn lại |
|---|---|---|
| T0 Baseline/preservation/branch | Hoàn thành | Không đồng bộ/merge source chưa nhận |
| T1 Scope/contract/traceability | Hoàn thành contract sơ bộ và ánh xạ đủ15 nhóm | Response OpenAPI của một số action còn object tổng quát; contract viết tay mô tả shape. Audit lại với frontend thật |
| T2 Backend riêng, dùng chung business | Hoàn thành phần Backend độc lập và giữ Razor fallback | Chưa tích hợp frontend mới qua API; old Razor navigation vẫn role cố định |
| T3 JWT Backend | Hoàn thành login/register/me/refresh/logout, session revocation, lock/stamp/lifetime checks | Browser token strategy/BFF/cookie hoãn |
| T4 Role/permission động | Hoàn thành API CRUD/catalog/membership/effective rights/audit/admin cuối | UI quản lý role chưa nằm trong lượt này |
| T5 Catalog/account/inventory/orders/payment API | Hoàn thành implementation Backend + smoke luồng chính | Chưa exhaustive HTTP test từng mutation; VNPAY thật bị block |
| T6 Customer/cart/checkout/profile | Hoàn thành implementation Backend + smoke luồng chính | Frontend guest cookie/price acknowledgment/integration chờ source |
| T7 Review/community/moderation | Hoàn thành implementation Backend + smoke luồng chính | Chưa E2E UI mới/AI |
| Giá/tồn/ETA | Đã bổ sung và kiểm tra | ETA là ước tính ngày lịch; đơn cũ không backfill ETA |
| TLS/security/build/smoke | Đã kiểm tra trong môi trường local Windows/SQL Server | Không phải security audit toàn diện, chưa nghiệm thu production deployment |
| VNPAY Sandbox thật | Blocked | Thiếu merchant/HashSecret và IPN HTTPS công khai phù hợp; không coi local signed callback là gateway thật |
| UI/AI mới, full E2E | Hoãn đúng scope | Chờ code, không làm lại AI/giao diện |

## Các thành phần thay đổi

- `Core/BookUs.Core.csproj`: class library .NET10 biên dịch linked nguồn model/data/service/security hiện có. `BookUs.csproj`, `BookUs.slnx`: reference Core, loại biên dịch trùng, thêm Backend. Model/EF migration chỉ một bản sở hữu.
- `Backend/BookUs.Api.csproj`, `Program.cs`, `Properties/launchSettings.json`, appsettings/example: API riêng, JWTBearer, OpenAPI, HTTPS7286, middleware lỗi/config local. `TokenService.cs`, `ApiErrors.cs`, `UtcDateTimeConverter.cs`: token/session và error/time serialization.
- Bảy controller `Auth`, `Access`, `Catalog`, `Profile`, `Commerce`, `Community`, `PaymentCallbacks`: DTO/validation/route/projection, permission và ownership. Không phụ thuộc PageModel/TempData/View.
- `Security/Permissions.cs`, `CurrentActor.cs`, `Services/RoleManagementService.cs`: permission trong RoleClaims, fallback defaults có marker, đọc quyền live, audit và bảo vệ admin cuối trong transaction.
- `Services/AccountAdminService.cs`: sử dụng chung role/lock business; `InventoryService`, `OrderService`, `PaymentService`, `ModerationService` dùng permission cho thao tác API. Giữ guard state/version/refund/idempotency của business cũ.
- `Services/CatalogManagementService.cs`: đưa mutation sách/category/partner đang ở PageModel vào service dùng chung. Các PageModels Create/Edit Books, Categories, Partners gọi lại service này, giữ UI cũ.
- `Services/CartService.cs`, `Models/Commerce.cs`: quan sát giá/tồn, acknowledge và ETA; không thay công thức tiền mặc định và không làm mất extras cũ.
- `Models/ApiSecurity.cs`, `Data/ApplicationDbContext.Api.cs`, context chính, migration+designer+snapshot: session/refreshhash/securityaudit và các cột nullable cộng thêm.
- `Tests/api_smoke.py`, `Run-ApiSmoke.ps1`: focused HTTP smoke trên database riêng; `ModelDiff.cs/.csproj`, test project exclude để kiểm tra snapshot. Giữ bộ211 checks cũ và thêm một regression HTTP cho trang sửa sách: validation thất bại vẫn giữ đúng tồn kho và route điều chỉnh, tổng212 checks.
- `docs/BACKEND_API.md`, `API_CONTRACT.md`, `BACKEND_TRACEABILITY.md`, báo cáo này, OpenAPI export và `Backend/BookUs.Api.http`: tài liệu giao teammate và demo.

Root config local được giữ nguyên. File `Backend/appsettings.Local.json` mới chỉ là cấu hình riêng Git-ignored với key ngẫu nhiên; publish loại file này. Không thêm secret hoặc credential thật vào file tracked. JWT transitive package `Microsoft.Bcl.Cryptography` được pin10.0.16 thay dependency10.0.2 có cảnh báo; audit package Backend sau sửa không báo package dễ tổn thương.

## Kết quả kiểm tra

| Kiểm tra | Kết quả / ý nghĩa |
|---|---|
| Restore + Release solution build | Thành công,0 warnings/errors; cả Razor/Core/Api |
| `Tests/BookUs.Checks.csproj` trước/sau | Baseline211/211; sau sửa212/212 gồm một regression mới cho invalid book edit; TestServer/SQLite, không thay thế bằng chứng SQL concurrency |
| `Tests/ModelDiff.csproj` | Exit0, model khớp canonical snapshot |
| HTTP API core trên SQL Server riêng | 30/30: JWT, 401/403 JSON, role tùy chỉnh và live grant/revoke, admin cuối, CRUD/catalog/inventory, guestcart, giá đổi/ack, COD/idempotency/stock/ETA, review/community/moderation, profile owner, lock/logout/refresh reuse |
| Callback payment local | 10/10: pending-retry guard, invalid signature, amount mismatch, duplicate query, return không Paid, IPN đúng JSON field casing, idempotency/replay, cancel/refund. Chỉ key biết trước trong fixture; không gọi gateway |
| Edges trên SQL Server riêng | 9/9: expired/issuer/audience JWT, giá sai, tồn đổi/quá lượng, quote deny, hai buyer tranh bản cuối, own hidden review, UTC Z |
| Script reproducible từ đầu | `Tests/Run-ApiSmoke.ps1` tự build/init DB riêng/run49checks/stop process đã chạy thành công; bằng chứng `artifacts/api-smoke-20261221_005158_511` và `artifacts/backend-api-reproducible-smoke.log` |
| Chạy trên DB demo hiện có | Startup HTTPS, health200, catalog200 với56 sách công khai (không đồng nghĩa tổng số sách DB), OpenAPI200. Không seed hay ghi đơn/user thử nghiệm vào DB demo |
| Publish Backend riêng | Publish thành công, không Razor view/BookUs.dll/config local bí mật; chạy từ thư mục publish, đọc DB SQL và phục vụ ảnh bìa qua HTTPS đã trust;61paths/76operations OpenAPI |
| NuGet vulnerable audit Backend incl.transitive | Không tìm thấy vulnerable package ở thời điểm kiểm tra; không khẳng định ứng dụng không còn lỗ hổng |

Log local khác: `artifacts/backend-final-build.log`, `backend-legacy-checks.log`, `backend-api-smoke-core.log`, `backend-api-smoke-payment.log`, `backend-api-smoke-edges.log`, `backend-demo-startup-check.json`, `backend-api-publish.log`. Không commit `artifacts` vì có backup DB/settings/credential fixture. Các database thử nghiệm được giữ, không tự xóa. Đã dừng process API kiểm thử/publish, port7286 được trả lại.

`git diff --check` cho các thay đổi của lượt này không có lỗi whitespace; file `ProjectContext/Response.md` đã có trailing whitespace từ trước, được giữ nguyên thay vì sửa lịch sử nội dung local ngoài scope. SHA-256 kiểm tra lại cả74 file local được bảo vệ khớp backup và DOCX đăng ký khớp HEAD.

## Chạy và demo

Xem [hướng dẫn build/run, migration, Visual Studio và JWT/role demo](BACKEND_API.md). Khởi chạy ngắn:

```powershell
dotnet run --project Backend/BookUs.Api.csproj --launch-profile https
```

Kiểm tra `/api/books` và import `/openapi/v1.json`. Các tài khoản Identity đang có dùng tiếp. Demo role bằng `.http` hoặc Postman; token của worker cần login lại sau đổi membership, nhưng sửa permission role có hiệu lực ngay trên JWT đang dùng. Demo COD→Completed→review không cần NodeTrail/AI/merchant VNPAY.

## Việc tiếp theo và audit khi nhận source UI/AI

1. Audit source teammate trên nhánh/checkout riêng trước merge: framework/routes/API calls, schema/Identity/seed/migration do code mới tự thêm, AI service và dependency thực tế. Không ghi đè Core và database theo giả định UI mới tương thích.
2. So contract field/enum/pagination/errors/media URL, guest cookie và login merge. Frontend hiển thị giá/tồn đổi, lấy quote mới và giữ ticket cho retry; không tự tính quyền/số tiền để server tin.
3. Chốt browser token storage/refresh cookie/BFF, origin/CORS allowlist, logout/refresh behavior, upload và callback navigation. Kiểm tra AI dùng identity/permission/ownership đúng, không lấy key merchant/JWT/DB vào frontend.
4. Có merchant Sandbox + IPN reachable thì chạy giao dịch thật: success/fail/cancel/retry, IPN lặp, mismatch/late result trong phạm vi test cho phép; lưu bằng chứng và cập nhật trạng thái riêng. Kiểm tra refund thực tế/ghi nhận nhân viên, không gọi fixture là bank refund.
5. Chạy lại regression Backend và E2E với UI/AI thật; nghiệm thu từng tiêu chí đăng ký cùng giảng viên. Hỏi rõ mã hóa truyền dữ liệu có cần vượt HTTPS hay không trước khi thêm payload encryption.
6. Hoàn thiện giao diện role/permission và UI chức năng đăng ký theo yêu cầu bổ sung, sau khi audit source. Roadmap không phân công năm người; hai working members có thể thống nhất trên contract và gửi source qua lại, chưa ép tổ chức nhóm ngoài nhu cầu.

Không có reset/xóa dữ liệu, không tự động đồng bộ GitHub và không thay tài liệu đăng ký. Chưa kết luận hoàn thành UI/AI, Sandbox thật hoặc toàn hệ thống chỉ vì Backend có endpoint/build thành công.
