# BookUs — Báo cáo tích hợp Frontend Razor

**Cập nhật sau mốc báo cáo này:** [VNPAY Sandbox và PaymentReturn](VNPAY_SANDBOX_ACCEPTANCE.md) có ma trận hiện tại **53 PASS, 2 PARTIAL** và giới hạn bằng chứng chữ ký lịch sử. Số liệu 52/1/2 bên dưới giữ nguyên theo mốc bàn giao integration ban đầu.

Ngày hoàn tất: **22/12/2026**. Nguồn UI cố định: `bf34968c5e1ebb9d162735e657344ed2b74403f7`. Không dùng main mới tự động; đã kiểm tra remote cuối lượt vẫn ở SHA này.

## Kết quả bàn giao

Đã tạo **Frontend Razor độc lập**, dùng thiết kế mới của nhóm và gọi Backend bằng HTTPS/HttpClient. Không chuyển sang React, không tạo BFF/API Gateway/project phân tán, không tham chiếu Core/EF/Identity user store hoặc kết nối SQL từ Frontend. Backend business code, API contract và N01–N06 giữ nguyên.

- Checkpoint local: **`75962dafcc78e27021787b79c17403b4a5b7c05b`** trên `feature/backend-api`,83 file source/project/migration/test/docs đã duyệt; private config/artifacts/report/slides ngoài scope không stage.
- Branch đang làm: **`feature/frontend-integration`**, xuất phát checkpoint. **Bản tích hợp chưa commit; không push/merge remote.** Các thay đổi user ngoài scope vẫn giữ local.
- Build solution Release: **0 warning/0 error**. Frontend build riêng và hai project publish riêng đạt. Hai DLL chạy thành process riêng qua HTTPS trong integration runner.
- **224/224 regression**, **49/49 API smoke**, **32/32 backend remediation**, **40/40 Frontend→API checks**. Có Edge thật1280px/390px: chọn địa chỉ đã lưu, screenshot checkout/catalog và kiểm không tràn ngang mobile.
- 55 tiêu chí: **52 PASS,1 PARTIAL,2 BLOCKED** trong phạm vi bằng chứng bên dưới; trước49/4/2. Ba dòng nâng trạng thái là **II.3.3,II.5.1,II.6.2**. II.5.5 vẫn PARTIAL; I.5.3/II.5.4 vẫn BLOCKED bởi gateway thật. Không quy đổi thành điểm của giảng viên hoặc coi mọi thao tác UI đã E2E.
- AI ZIP nhận nguyên bản, SHA-256 khớp; không giải nén dựng runtime, build/run, sửa dependency/launcher/config/prompt/model/inference của AI.
- Không migration mới, không thay DB chính. So hash38 bảng/cột gốc của `BookUs_Demo` đạt, model diff không có operation.

## Phương án tiếp nhận và bảo toàn

Chọn **port file/hunk từ git show tại bf34968**, đưa markup/assets vào `Frontend/`; không merge toàn nhánh. Lý do: incoming còn PageModel/role policy cũ, moderation404 và validation khác contract. Không chọn ours/theirs cả thư mục. Danh sách đủ69 file và disposition ở phụ lục;14 overlap đã được xử lý bằng giữ fallback/backend và tạo adapter HTTP riêng.

Giữ nguyên source `Backend/`, `Core/`, `Data/`, `Models/`, `Services/`, `Security/`, toàn bộ Razor fallback `Pages/`, `Tests/Program.cs` cùng contract/OpenAPI so đầu lượt. Root project chỉ thêm exclude Frontend để không compile/content lẫn; solution thêm frontend project. Nhận ảnh incoming vào Frontend static assets và các ảnh root `wwwroot/images` tương ứng để API dùng được ảnh mới. Không ghi SQL để đổi ảnh hay dữ liệu catalog.

Từ chối: role checks cố định của main, mutation DbContext trực tiếp, moderation404 và test mong404; phone regex9–11 làm hẹp contract; dashboard doanh thu/hoàn tiền chưa có quyền/API; coupon administration mở rộng. ReadingList/Follow/points/coupon đang có trong fallback/Backend được giữ, không dựng API hoặc mock thay chúng trong frontend mới. Link tính năng ngoài phạm vi chưa có API được bỏ khỏi frontend mới thay vì dẫn tới host fallback.

`DEMO.md`, Response/Handoff, tài liệu đăng ký, báo cáo/slides và cấu hình user ngoài scope được bảo toàn. Hướng dẫn mới nằm trong báo cáo này; không sửa các tài liệu đó để hợp thức hóa tính năng chưa nghiệm thu.

## Kiến trúc và ranh giới thực tế

```text
BookUs.slnx
  Frontend/BookUs.Frontend.csproj       .NET10 Razor Pages, không ProjectReference/EF package
    Program.cs, appsettings.json, Properties/launchSettings.json
    Infrastructure/ApiClient.cs        HTTP + JWT server-side, ProblemDetails/204/401/409
    Infrastructure/VisitorSession.cs   session/cookie riêng theo visitor, memory cache + lock
    Infrastructure/BindingValidationFilter.cs
    Models/ViewDtos.cs                 DTO/view models, không EF mapping/user store
    Presentation/OrderLabels.cs        nhãn hiển thị
    Pages/Account,Books,Cart,Checkout,Orders,Reports,Learn
    Pages/Admin/Books,Categories,Partners,Accounts,Roles,Orders
    Pages/Moderation/Queue,Shared
    wwwroot/                          thiết kế/ảnh/font/JS từ incoming
  Backend/BookUs.Api.csproj -> Core/BookUs.Core.csproj
  Models/,Data/,Services/,Security/    linked source của Core, không frontend reference
  BookUs.csproj + Pages/              Razor cũ fallback, giữ nguyên nghiệp vụ
  integrations/nodetrail/NodeTrail-source.zip  nguyên bản, không chạy
```

```mermaid
flowchart LR
  Browser -->|HTTPS, opaque HttpOnly session cookie + CSRF| FE[Frontend Razor :7486]
  FE -->|HTTPS REST, Bearer JWT, guest cookie riêng từng visitor| API[Backend API :7286]
  API --> Core[Core shared business]
  Core --> SQL[(SQL Server)]
  FE -->|URL cấu hình /Learn| AI[NodeTrail độc lập do teammate quản lý]
  Fallback[Razor cũ, chỉ reference/test] --> Core
```

Bằng chứng: `Frontend/BookUs.Frontend.csproj` không ProjectReference/PackageReference; `dotnet list ... reference` không có project dependency. Scanner trong artifact xác nhận PageModel không DbContext/UserManager/SignInManager/EF hoặc dùng namespace business phía Backend. Frontend config không ConnectionStrings; integration launcher **không truyền DB/JWT signing/merchant secrets vào process Frontend**. Output publish Frontend không `BookUs.Core.dll` hoặc EF assemblies. Runtime Frontend không cần Python/Node/Docker/AI để chạy cửa hàng.

PageModel chỉ bind input, gọi HTTP, map DTO và điều hướng. `ViewDataMapper` dựng model trình bày từ JSON; các tính toán badge/filter hiển thị không quyết định giá/tồn/ownership/trạng thái. Giá tổng checkout lấy quote server. Không dùng mock hoặc đọc database để thay nghiệp vụ bắt buộc.

## Authentication, permission và API client

`VisitorStore` cấp session ID ngẫu nhiên32 byte trong cookie `BookUs.Frontend.Session` HttpOnly/Secure/SameSite=Lax; JWT/refresh/guest cart cookie chỉ ở memory server theo session. Không dùng CookieContainer chung (`UseCookies=false`), không default Authorization header chung. Mỗi request tự gắn token/cookie đúng visitor. Session ID rotate khi login/logout; logout gọi API để thu hồi phiên rồi xóa state frontend.

`SessionMiddleware` lấy user/permission qua `GET auth/me` mỗi request động, tạo claims permission cho Razor authorization; không dùng tên role. Khi quyền bị thu hồi, API vẫn kiểm live quyền tại mutation. Semaphore của từng visitor tuần tự hóa refresh và các request dùng cùng session; refresh khi token sắp hết hạn và tối đa một lần khi API trả401, không retry409. API reject/revoked refresh làm phiên frontend hết hiệu lực, yêu cầu login. Health không tạo visitor/session hoặc gọi API.

CSRF dùng Razor antiforgery với cookie riêng `BookUs.Frontend.Antiforgery`; TempData cookie riêng tránh đụng host fallback. `BindingValidationFilter` chặn lỗi bind trước mutation: ví dụ quantity='not-a-number' không được biến thành quantity0 rồi xóa giỏ. Required/domain rules vẫn do API xác minh; không nhận validation hẹp của incoming.

`ApiClient` xử lý204 trước parse JSON; phân biệt401/403/404/409/validation, hiển thị lỗi được sanitize. Stale order/role/moderation tải lại dữ liệu cho người dùng quyết định, không retry mutation mù. Cookies/tokens giữa hai visitor được kiểm bằng HTTP thật. Test riêng với access lifetime1 phút chứng minh refresh rotation từ frontend; SQL evidence chỉ đếm refresh đã dùng của **phiên frontend**, loại session của API test client. Logout kiểm Backend session đã revoked.

Session memory là lựa chọn cho demo một instance; restart frontend yêu cầu đăng nhập lại, nhưng giỏ/đơn vẫn ở Backend. Khi multi-instance cần session affinity hoặc shared session store/refresh coordination; chưa thêm Redis. `DataProtection:KeyPath` có thể cấu hình cho key ring frontend. Backend key ring/JWT secret phải được giữ ổn định khi deploy; frontend không giữ signing key của API.

## Các nhóm chức năng đã nối

| Nhóm | Frontend và hành vi thực tế |
|---|---|
| Tài khoản/hồ sơ | Register/login/logout qua API; hồ sơ và sổ địa chỉ own-only; tách thao tác membership và lock theo hai endpoint, không giả là transaction chung |
| Role/permission | UI tạo/sửa/xóa role, checkbox permission từ API, gán/thu hồi role bằng user ID; role hệ thống/manager cuối do API bảo vệ; pending moderation cần ReadQueue+Handle |
| Catalog | Trang chủ, tìm/lọc, page4 giữ query, detail, category tree; DTO/cover theo API origin; không hiển thị form mua/qty cho sách không khả dụng |
| Catalog admin | API create/edit/visibility/multipart cover/category/author/publisher; load-more HTML được tạo từ dữ liệu API, không DbContext; SKU/tồn immutable metadata do API bảo vệ |
| Kho/đơn | Điều chỉnh và ledger qua API; queue/detail/history, chuyển trạng thái theo version, COD receipt, cancel request/decision; không cấp dữ liệu payment/order theo Catalog.Manage |
| Cart/checkout | Per-visitor guest cookie, login merge, giữ warning khi đổi qty, explicit reviewToken, stale409, quote mới, chọn địa chỉ, COD snapshot/total/idempotency/stock |
| Thanh toán/ETA | Own order/payment/status/ETA range từ Backend; paymentUrl redirect và trang return không suy Paid từ verified; giao dịch/refund qua API theo permission |
| Community | Review sau Completed, own edit/delete; like/unlike explicit vì API không trả viewer-liked flag; comment/reply/edit/delete, report/own status, moderation không bị tắt |
| Learn | Giữ cấu hình `NodeTrail:WebUrl` và điều kiện URL của source hiện có; chỉ liên kết dịch vụ AI, không SSO/AI run hay đổi nội bộ |

Các filter optional không có query tương ứng trong API (rating, admin category/status/stats, kết hợp payment q+reference) được map bằng **đọc đầy đủ kết quả API được cấp quyền rồi mới lọc/paging**, không lọc một page và bịa total. Không thay contract chỉ để ghép UI. Đây là shortcut rõ ràng cho dataset đồ án nhỏ, cần server filter additive khi catalog/giao dịch lớn; có comment trong source. Không dùng API Order.Read để bù dữ liệu cho user chỉ có Payment.Read. Filter ngày quản trị hiển thị UTC phù hợp contract. Dashboard chưa được đưa vào frontend.

Visibility adapter phải gửi đủ `isDeleted/isForSale` theo API hiện có: ẩn/restore chỉ đổi cờ ẩn và đọc giữ cờ bán, tránh defaultfalse vô tình ngừng bán. Metadata + cover là hai API request; nếu upload lỗi sau khi tạo/sửa sách, UI báo sách đã lưu/ảnh chưa lưu và chuyển edit, không retry tạo sách. Không tuyên bố chúng là một transaction mới.

## Kiểm chứng

| Kiểm tra | Kết quả / bằng chứng |
|---|---|
| Checkpoint/index/scope |83 file đã duyệt tại75962da; không secret/private config/artifacts/report/slides ngoài scope; integration chưa stage/commit |
| Build solution |`artifacts/frontend-integration-20261221/build-final.log`:0 warning/0 error |
| Publish riêng |`publish-frontend.log`, `publish-backend.log`; private appsettings không nằm trong output |
| Regression |224/224, `regression224-final.log`; giữ nguyên212 gốc+12 N01/N02 |
| API smoke + remediation |49/49+32/32, `frontend-final.log`; fixture `BookUs_ApiSmoke_20261222_001533_539` |
| Frontend→API |**40/40**, `frontend-complete.log`; `artifacts/api-smoke-20261222_001533_539/frontend-20261222-002749/frontend-results.json` |
| Edge thật |`browser-results.json`, `checkout-desktop.png`, `catalog-mobile.png`; đã xem ảnh, address change event đạt,390px không tràn ngang |
| Token rotation/logout |Access1 phút chỉ ở fixture; query read-only đếm refresh dùng và active sessions, giữ session logged-in rồi logout revoked |
| Schema/DB chính |`model-diff.log` exit0 không diff; `primary-final.json`:38 bảng/cột gốc/ID/value hash không đổi; không chạy migrate/seed chính |
| Bảo toàn source |`preservation-final.json`; protected files giữ hash, AI ZIP exact, API contract/OpenAPI không đổi |

Bộ40 gồm positive/negative thực: create metadata/relations/link-delete guard; guest isolation/merge; CSRF và bind invalid; qty/price warning, stale ack, old-ticket stock change, duplicate COD POST; saved-address selection và ETA; staff state/stale409; review trước/sau mua, like/unlike/reply; report/hide và role moderator tùy chỉnh; custom role CRUD permissions/membership, revoke/relogin/lock; cover upload/API image URL; unavailable buy controls; return pending, paid-cancel/refund fixture; refresh/logout.

Lỗi phát hiện và đã xử lý trong frontend/harness: adapter visibility gửi thiếu cờ bán; binder invalid-number mặc định0; controls filter chưa map đủ; cookie isolation với fallback. Fixture sửa đúng protocol/role: Admin mặc định không có Handle pending nên test dùng role động phù hợp và giữ assert403 cho request sai quyền; provider transaction fixture phải là số; HttpOnly attr so không phân biệt hoa/thường; assertion qty chỉ kiểm HTML input, không bắt nhầm JS selector. Edge probe sửa quoting/enumeration, không tắt TLS verification. Không hạ assertion hoặc đổi test gốc để chấp nhận chức năng mất.

Giới hạn:40 checks không phải automated test exhaust mọi màn hình/biến thể/browser; nhiều validation/ownership/transition dùng bằng chứng224/49/32 trên Backend không đổi. Chưa Linux/container test, chưa test DB chính bằng mutation, chưa gateway thật/AI runtime/E2E với AI. Screenshot/test JSON chứa dữ liệu và credential fixture trong artifacts Git ignore, không upload chúng.

## Ma trận55 tiêu chí cập nhật

Nguồn nguyên văn Word không chỉnh. Cột baseline đã tính remediation N01–N06 (49/4/2); cột hiện tại thêm bằng chứng UI cho3 tiêu chí. **PASS không có nghĩa đã click-test mọi biến thể Frontend**: bảng ghi rõ inherited Backend evidence và main-flow frontend evidence. Phần gateway thật và AI được tách riêng, không dùng build hoặc fixture để nâng điểm.

| Mã | Đăng ký nguyên văn | Baseline | Hiện tại | Frontend route | Implementation | Bằng chứng | Giới hạn |
|---|---|---|---|---|---|---|---|
| I.1.1 | Người dùng đăng ký, đăng nhập và đăng xuất. Mật khẩu được lưu bằng cơ chế băm phù hợp của nền tảng; hệ thống không lưu mật khẩu dạng văn bản thuần. | PASS | PASS | /Account/*; /Admin/Accounts; /Admin/Roles | Account/Roles PageModels, ApiClient, SessionMiddleware | F: registration/login/logout, dynamic role, revoke/relogin/lock; B:212+12/S49/M32 | Backend criteria use prior verified assertions plus the current unchanged API; frontend main flow checked, not every UI permutation. |
| I.1.2 | Phân biệt ba vai trò: Quản trị viên (Admin), Nhân viên xử lý đơn và Kiểm duyệt viên (Moderator). Mỗi vai trò chỉ được xem và thực hiện các chức năng được cấp quyền. | PASS | PASS | /Account/*; /Admin/Accounts; /Admin/Roles | Account/Roles PageModels, ApiClient, SessionMiddleware | F: registration/login/logout, dynamic role, revoke/relogin/lock; B:212+12/S49/M32 | Backend criteria use prior verified assertions plus the current unchanged API; frontend main flow checked, not every UI permutation. |
| I.1.3 | Kiểm tra quyền ở phía máy chủ đối với thao tác quản trị, cập nhật đơn và kiểm duyệt. | PASS | PASS | /Account/*; /Admin/Accounts; /Admin/Roles | Account/Roles PageModels, ApiClient, SessionMiddleware | F: registration/login/logout, dynamic role, revoke/relogin/lock; B:212+12/S49/M32 | Backend criteria use prior verified assertions plus the current unchanged API; frontend main flow checked, not every UI permutation. |
| I.1.4 | Admin tìm tài khoản, khóa hoặc mở khóa tài khoản theo chính sách; lưu người thực hiện, thời gian và lý do. Khóa tài khoản không xóa đơn hàng hoặc đánh giá cũ. | PASS | PASS | /Account/*; /Admin/Accounts; /Admin/Roles | Account/Roles PageModels, ApiClient, SessionMiddleware | F: registration/login/logout, dynamic role, revoke/relogin/lock; B:212+12/S49/M32 | Backend criteria use prior verified assertions plus the current unchanged API; frontend main flow checked, not every UI permutation. |
| I.2.1 | Hiển thị danh sách, tìm kiếm và xem chi tiết sách; tạo mới, cập nhật thông tin, ẩn sách hoặc chuyển sách sang trạng thái ngừng bán. | PASS | PASS | /Admin/Books/*; /Admin/Categories; /Admin/Partners | BookForm/Create/Edit/Index; Categories/Partners API PageModels | F: book/author/publisher/category create, relation guard, cover upload, hide/restore; B validation/uniqueness | Backend criteria use prior verified assertions plus the current unchanged API; frontend main flow checked, not every UI permutation. |
| I.2.2 | Quản lý tên sách, ảnh bìa, mô tả, tác giả, nhà xuất bản, ISBN hoặc SKU, danh mục và giá bán. ISBN/SKU không được trùng khi trường này được sử dụng. | PASS | PASS | /Admin/Books/*; /Admin/Categories; /Admin/Partners | BookForm/Create/Edit/Index; Categories/Partners API PageModels | F: book/author/publisher/category create, relation guard, cover upload, hide/restore; B validation/uniqueness | Backend criteria use prior verified assertions plus the current unchanged API; frontend main flow checked, not every UI permutation. |
| I.2.3 | Thêm, sửa hoặc xóa danh mục, tác giả và nhà xuất bản không làm mất liên kết cần thiết của sách đang kinh doanh. | PASS | PASS | /Admin/Books/*; /Admin/Categories; /Admin/Partners | BookForm/Create/Edit/Index; Categories/Partners API PageModels | F: book/author/publisher/category create, relation guard, cover upload, hide/restore; B validation/uniqueness | Backend criteria use prior verified assertions plus the current unchanged API; frontend main flow checked, not every UI permutation. |
| I.3.1 | Xem tồn kho của từng sách; cập nhật số lượng khi nhập thêm hoặc điều chỉnh tồn, đồng thời lưu số lượng mới trong cơ sở dữ liệu. | PASS | PASS | /Admin/Books/Edit/{id}?handler=Adjust; /Checkout; /Admin/Orders | EditModel; CheckoutModel; Orders.IndexModel | F: stock adjustment, old ticket409, duplicate COD, paid-cancel stock restore; B: last-copy race/rollback | Backend criteria use prior verified assertions plus the current unchanged API; frontend main flow checked, not every UI permutation. |
| I.3.2 | Từ chối giá bán âm, tồn kho âm và dữ liệu số lượng không hợp lệ; thông tin tồn được dùng để hiển thị tình trạng còn hàng cho khách. | PASS | PASS | /Admin/Books/Edit/{id}?handler=Adjust; /Checkout; /Admin/Orders | EditModel; CheckoutModel; Orders.IndexModel | F: stock adjustment, old ticket409, duplicate COD, paid-cancel stock restore; B: last-copy race/rollback | Backend criteria use prior verified assertions plus the current unchanged API; frontend main flow checked, not every UI permutation. |
| I.3.3 | Kiểm tra tồn kho tại thời điểm khách đặt hàng. Việc ghi đơn và cập nhật tồn phải nhất quán; nếu bước thiết yếu thất bại thì không để lại đơn thiếu dữ liệu. | PASS | PASS | /Admin/Books/Edit/{id}?handler=Adjust; /Checkout; /Admin/Orders | EditModel; CheckoutModel; Orders.IndexModel | F: stock adjustment, old ticket409, duplicate COD, paid-cancel stock restore; B: last-copy race/rollback | Backend criteria use prior verified assertions plus the current unchanged API; frontend main flow checked, not every UI permutation. |
| I.3.4 | Khi đơn bị hủy theo quy tắc hệ thống, khôi phục số lượng đã giữ hoặc trừ tồn theo cách nhất quán để không làm sai số liệu kho. | PASS | PASS | /Admin/Books/Edit/{id}?handler=Adjust; /Checkout; /Admin/Orders | EditModel; CheckoutModel; Orders.IndexModel | F: stock adjustment, old ticket409, duplicate COD, paid-cancel stock restore; B: last-copy race/rollback | Backend criteria use prior verified assertions plus the current unchanged API; frontend main flow checked, not every UI permutation. |
| I.4.1 | Nhân viên được phân quyền xem hàng đợi đơn mới; tìm hoặc lọc đơn theo ngày đặt, mã đơn và trạng thái. | PASS | PASS | /Admin/Orders; /Admin/Orders/Details/{id} | Orders.IndexModel/DetailsModel -> admin API | F: COD through all states, stale409, cancellation approval; B: filters/snapshot/history/transition guards | Backend criteria use prior verified assertions plus the current unchanged API; frontend main flow checked, not every UI permutation. |
| I.4.2 | Xem chi tiết đơn gồm thông tin khách hàng, địa chỉ giao hàng đã chốt, sách, số lượng, đơn giá tại thời điểm đặt, phí giao hàng, tổng tiền và phương thức thanh toán. | PASS | PASS | /Admin/Orders; /Admin/Orders/Details/{id} | Orders.IndexModel/DetailsModel -> admin API | F: COD through all states, stale409, cancellation approval; B: filters/snapshot/history/transition guards | Backend criteria use prior verified assertions plus the current unchanged API; frontend main flow checked, not every UI permutation. |
| I.4.3 | Cập nhật trạng thái theo luồng: Chờ xác nhận → Đang chuẩn bị → Đang giao hàng → Hoàn tất; đơn có thể chuyển sang Đã hủy theo điều kiện được phép. | PASS | PASS | /Admin/Orders; /Admin/Orders/Details/{id} | Orders.IndexModel/DetailsModel -> admin API | F: COD through all states, stale409, cancellation approval; B: filters/snapshot/history/transition guards | Backend criteria use prior verified assertions plus the current unchanged API; frontend main flow checked, not every UI permutation. |
| I.4.4 | Hệ thống không cho nhảy trạng thái trái quy trình. Nhân viên ghi nhận lý do khi hủy; mỗi lần đổi trạng thái lưu người thực hiện, thời gian và trạng thái trước/sau. | PASS | PASS | /Admin/Orders; /Admin/Orders/Details/{id} | Orders.IndexModel/DetailsModel -> admin API | F: COD through all states, stale409, cancellation approval; B: filters/snapshot/history/transition guards | Backend criteria use prior verified assertions plus the current unchanged API; frontend main flow checked, not every UI permutation. |
| I.4.5 | Khách chỉ gửi yêu cầu hủy khi đơn còn chờ xác nhận; nhân viên có thể hủy trước khi đơn chuyển sang đang giao hàng. | PASS | PASS | /Admin/Orders; /Admin/Orders/Details/{id} | Orders.IndexModel/DetailsModel -> admin API | F: COD through all states, stale409, cancellation approval; B: filters/snapshot/history/transition guards | Backend criteria use prior verified assertions plus the current unchanged API; frontend main flow checked, not every UI permutation. |
| I.5.1 | Xem phương thức và trạng thái thanh toán gắn với từng đơn; tra cứu giao dịch theo mã đơn, phương thức, thời gian hoặc trạng thái. | PASS | PASS | /Admin/Orders#payments; /Orders/Details/{id}; /Orders/PaymentReturn | Orders PageModels; PaymentNavigation; ApiClient | F: COD receipt; return/IPN/refund fixtures. S49 payment protocol; no real Sandbox | Backend criteria use prior verified assertions plus the current unchanged API; frontend main flow checked, not every UI permutation. |
| I.5.2 | Với COD, đơn được ghi nhận là thanh toán khi nhận hàng/chưa thu tiền cho đến khi nhân viên cập nhật đã thu theo nghiệp vụ được nhóm triển khai. | PASS | PASS | /Admin/Orders#payments; /Orders/Details/{id}; /Orders/PaymentReturn | Orders PageModels; PaymentNavigation; ApiClient | F: COD receipt; return/IPN/refund fixtures. S49 payment protocol; no real Sandbox | Backend criteria use prior verified assertions plus the current unchanged API; frontend main flow checked, not every UI permutation. |
| I.5.3 | Với VNPAY, lưu mã tham chiếu giao dịch, số tiền, thời điểm tạo và kết quả giao dịch; chỉ ghi nhận đã thanh toán sau khi kết quả được xác nhận hợp lệ từ VNPAY. | BLOCKED | BLOCKED | /Admin/Orders#payments; /Orders/Details/{id}; /Orders/PaymentReturn | Orders PageModels; PaymentNavigation; ApiClient | F: COD receipt; return/IPN/refund fixtures. S49 payment protocol; no real Sandbox | No merchant/public IPN/real Sandbox payment evidence. Local signed fixtures and VNPAYDEMO do not qualify. |
| I.5.4 | Theo dõi các trạng thái phù hợp: Chờ thanh toán, Thành công, Thất bại hoặc Đã hủy. Không đánh dấu thành công chỉ vì khách quay lại trang website sau khi thanh toán. | PASS | PASS | /Admin/Orders#payments; /Orders/Details/{id}; /Orders/PaymentReturn | Orders PageModels; PaymentNavigation; ApiClient | F: COD receipt; return/IPN/refund fixtures. S49 payment protocol; no real Sandbox | Backend criteria use prior verified assertions plus the current unchanged API; frontend main flow checked, not every UI permutation. |
| I.5.5 | Không tạo ghi nhận thanh toán trùng khi VNPAY gửi lại kết quả; không lưu số thẻ hoặc thông tin bảo mật thẻ của khách trong hệ thống. | PASS | PASS | /Admin/Orders#payments; /Orders/Details/{id}; /Orders/PaymentReturn | Orders PageModels; PaymentNavigation; ApiClient | F: COD receipt; return/IPN/refund fixtures. S49 payment protocol; no real Sandbox | Backend criteria use prior verified assertions plus the current unchanged API; frontend main flow checked, not every UI permutation. |
| I.5.6 | Nếu đơn đã thanh toán VNPAY bị hủy, ghi nhận trạng thái cần xử lý hoàn tiền | PASS | PASS | /Admin/Orders#payments; /Orders/Details/{id}; /Orders/PaymentReturn | Orders PageModels; PaymentNavigation; ApiClient | F: COD receipt; return/IPN/refund fixtures. S49 payment protocol; no real Sandbox | Backend criteria use prior verified assertions plus the current unchanged API; frontend main flow checked, not every UI permutation. |
| I.6.1 | Kiểm duyệt viên xem danh sách báo cáo, nội dung bị báo cáo, người gửi và lý do; lọc theo trạng thái hoặc loại nội dung. | PASS | PASS | /Moderation/Queue | QueueModel -> moderation API | F: dynamic moderator role, pending deny, report/hide/public removal; B: escalation/concurrency/audit | Backend criteria use prior verified assertions plus the current unchanged API; frontend main flow checked, not every UI permutation. |
| I.6.2 | Đóng báo cáo hoặc ẩn đánh giá/bình luận vi phạm theo quyền. Việc nhận báo cáo không tự động đồng nghĩa nội dung đã vi phạm. | PASS | PASS | /Moderation/Queue | QueueModel -> moderation API | F: dynamic moderator role, pending deny, report/hide/public removal; B: escalation/concurrency/audit | Backend criteria use prior verified assertions plus the current unchanged API; frontend main flow checked, not every UI permutation. |
| I.6.3 | Lưu trạng thái báo cáo, người xử lý, thời gian và lý do xử lý. Nội dung bị ẩn không xuất hiện với khách công khai nhưng dấu vết kiểm duyệt vẫn được lưu. | PASS | PASS | /Moderation/Queue | QueueModel -> moderation API | F: dynamic moderator role, pending deny, report/hide/public removal; B: escalation/concurrency/audit | Backend criteria use prior verified assertions plus the current unchanged API; frontend main flow checked, not every UI permutation. |
| II.1.1 | Đăng ký, đăng nhập và đăng xuất; xem, cập nhật tên hiển thị, email hoặc số điện thoại. | PASS | PASS | /Account/* | Login/Register/Profile/Logout PageModels | F: own addresses, isolated sessions, login/logout/refresh/revocation; B: profile validation/ownership | Backend criteria use prior verified assertions plus the current unchanged API; frontend main flow checked, not every UI permutation. |
| II.1.2 | Khách vãng lai được xem danh mục sách và nội dung cộng đồng công khai. Người dùng phải đăng nhập để đặt hàng hoặc tạo tương tác cộng đồng. | PASS | PASS | /Account/* | Login/Register/Profile/Logout PageModels | F: own addresses, isolated sessions, login/logout/refresh/revocation; B: profile validation/ownership | Backend criteria use prior verified assertions plus the current unchanged API; frontend main flow checked, not every UI permutation. |
| II.1.3 | Mỗi khách chỉ xem đơn hàng thuộc tài khoản của mình; thông tin lỗi không làm lộ mật khẩu, thông tin thanh toán hoặc dữ liệu riêng của tài khoản khác. | PASS | PASS | /Account/* | Login/Register/Profile/Logout PageModels | F: own addresses, isolated sessions, login/logout/refresh/revocation; B: profile validation/ownership | Backend criteria use prior verified assertions plus the current unchanged API; frontend main flow checked, not every UI permutation. |
| II.2.1 | Hiển thị sách đang được phép bán theo danh mục, có phân trang; giữ nguyên từ khóa và điều kiện lọc khi chuyển trang. | PASS | PASS | /Books; /Categories | Books.IndexModel, category/tree DTO mapping | F: real catalog/browser rendering, author/category/rating filters; S49/M32 paging/search/ISBN | Backend criteria use prior verified assertions plus the current unchanged API; frontend main flow checked, not every UI permutation. |
| II.2.2 | Tìm theo tên sách, tác giả hoặc ISBN; lọc theo danh mục và khoảng giá. Thông báo rõ khi không tìm thấy kết quả. | PASS | PASS | /Books; /Categories | Books.IndexModel, category/tree DTO mapping | F: real catalog/browser rendering, author/category/rating filters; S49/M32 paging/search/ISBN | Backend criteria use prior verified assertions plus the current unchanged API; frontend main flow checked, not every UI permutation. |
| II.2.3 | Chỉ hiển thị sách đang được phép bán; sách bị ẩn hoặc ngừng bán không xuất hiện trong kết quả công khai. | PASS | PASS | /Books; /Categories | Books.IndexModel, category/tree DTO mapping | F: real catalog/browser rendering, author/category/rating filters; S49/M32 paging/search/ISBN | Backend criteria use prior verified assertions plus the current unchanged API; frontend main flow checked, not every UI permutation. |
| II.3.1 | Trang chi tiết hiển thị tên, ảnh bìa, mô tả, tác giả, nhà xuất bản, ISBN nếu có, giá bán và trạng thái còn hàng. | PASS | PASS | /Books/Details/{id} | DetailsModel; _BookCard/_BookCover | F: unavailable forms absent, actual API-origin image fetch; B public review visibility/details | Backend criteria use prior verified assertions plus the current unchanged API; frontend main flow checked, not every UI permutation. |
| II.3.2 | Hiển thị điểm đánh giá trung bình, số lượt đánh giá và nội dung đánh giá công khai; các số liệu được cập nhật sau khi review hợp lệ thay đổi. | PASS | PASS | /Books/Details/{id} | DetailsModel; _BookCard/_BookCover | F: unavailable forms absent, actual API-origin image fetch; B public review visibility/details | Backend criteria use prior verified assertions plus the current unchanged API; frontend main flow checked, not every UI permutation. |
| II.3.3 | Không hiển thị thao tác mua khi sách không còn khả dụng; thông tin từ giao diện không được dùng thay cho kiểm tra tồn kho phía máy chủ. | PARTIAL | PASS | /Books/Details/{id} | DetailsModel; _BookCard/_BookCover | F: unavailable forms absent, actual API-origin image fetch; B public review visibility/details | Frontend hides both purchase forms and quantity controls; HTTP test checks actual HTML elements, not disabled buttons. |
| II.4.1 | Thêm sách vào giỏ từ danh mục hoặc trang chi tiết; thay đổi số lượng, xóa từng dòng và xem số lượng, giá hiện tại cùng tiền tạm tính. | PASS | PASS | /Cart | CartModel -> cart API | F: guest isolation/merge, qty warning remains, stale/explicit reviewToken; B legacy-null/merge variants | Backend criteria use prior verified assertions plus the current unchanged API; frontend main flow checked, not every UI permutation. |
| II.4.2 | Số lượng phải là số nguyên dương. Hệ thống kiểm tra sản phẩm còn bán và đủ tồn khi thêm hoặc sửa giỏ; kiểm tra lại trước khi tạo đơn. | PASS | PASS | /Cart | CartModel -> cart API | F: guest isolation/merge, qty warning remains, stale/explicit reviewToken; B legacy-null/merge variants | Backend criteria use prior verified assertions plus the current unchanged API; frontend main flow checked, not every UI permutation. |
| II.4.3 | Nếu giá hoặc tồn kho thay đổi trước lúc thanh toán, thông báo cho khách rà soát giỏ và cập nhật tổng tiền trước khi xác nhận. | PASS | PASS | /Cart | CartModel -> cart API | F: guest isolation/merge, qty warning remains, stale/explicit reviewToken; B legacy-null/merge variants | Backend criteria use prior verified assertions plus the current unchanged API; frontend main flow checked, not every UI permutation. |
| II.5.1 | Khách đã đăng nhập chọn hoặc nhập địa chỉ nhận hàng, rà soát sách và số lượng, xem phí giao hàng cấu hình cùng tổng tiền trước khi xác nhận. | PARTIAL | PASS | /Checkout; /Orders/PaymentReturn | CheckoutModel, PaymentNavigation, PaymentReturnModel | F: actual Edge address selection + HTTP COD/ticket/409/idempotency; VNPAY local fixture only | Edge change event selects a second saved address; actual HTTP order preserves address snapshot/server total. |
| II.5.2 | Chọn một trong hai phương thức: COD hoặc VNPAY. Tổng tiền bản đầu tiên bằng tổng giá các dòng sách cộng phí giao hàng; chưa áp dụng mã giảm giá hoặc điểm thưởng. | PASS | PASS | /Checkout; /Orders/PaymentReturn | CheckoutModel, PaymentNavigation, PaymentReturnModel | F: actual Edge address selection + HTTP COD/ticket/409/idempotency; VNPAY local fixture only | Backend criteria use prior verified assertions plus the current unchanged API; frontend main flow checked, not every UI permutation. |
| II.5.3 | Với COD, hệ thống tạo đơn ở trạng thái chờ xác nhận và ghi nhận khách thanh toán khi nhận hàng. | PASS | PASS | /Checkout; /Orders/PaymentReturn | CheckoutModel, PaymentNavigation, PaymentReturnModel | F: actual Edge address selection + HTTP COD/ticket/409/idempotency; VNPAY local fixture only | Backend criteria use prior verified assertions plus the current unchanged API; frontend main flow checked, not every UI permutation. |
| II.5.4 | Với VNPAY, hệ thống tạo yêu cầu thanh toán đúng số tiền và mã đơn rồi chuyển khách đến trang thanh toán VNPAY. Khi giao dịch thành công, hệ thống chỉ cập nhật đã thanh toán sau khi xác thực phản hồi hợp lệ; nếu thất bại hoặc khách hủy, thông báo kết quả và không ghi nhận đã thu tiền. | BLOCKED | BLOCKED | /Checkout; /Orders/PaymentReturn | CheckoutModel, PaymentNavigation, PaymentReturnModel | F: actual Edge address selection + HTTP COD/ticket/409/idempotency; VNPAY local fixture only | No merchant/public IPN/real Sandbox payment evidence. Local signed fixtures and VNPAYDEMO do not qualify. |
| II.5.5 | Sau khi quay lại BookUs, hiển thị mã đơn, phương thức và kết quả thanh toán. Có thể thử thanh toán lại theo trạng thái đơn được phép; không tạo đơn hoặc giao dịch thanh toán trùng do tải lại trang. | PARTIAL | PARTIAL | /Checkout; /Orders/PaymentReturn | CheckoutModel, PaymentNavigation, PaymentReturnModel | F: actual Edge address selection + HTTP COD/ticket/409/idempotency; VNPAY local fixture only | Frontend displays code/method/current status and does not infer Paid from verified=true; callback/redirect with a real gateway and merchant environment still unaccepted. |
| II.5.6 | Kiểm tra tồn kho ngay trước khi tạo đơn. Nếu bất kỳ sách nào không còn bán hoặc không đủ số lượng, thông báo mặt hàng cần sửa và không tạo đơn một phần. | PASS | PASS | /Checkout; /Orders/PaymentReturn | CheckoutModel, PaymentNavigation, PaymentReturnModel | F: actual Edge address selection + HTTP COD/ticket/409/idempotency; VNPAY local fixture only | Backend criteria use prior verified assertions plus the current unchanged API; frontend main flow checked, not every UI permutation. |
| II.6.1 | Xem danh sách đơn đã đặt và chi tiết từng đơn: mã đơn, thời gian, sách, địa chỉ đã chốt, tổng tiền, phương thức và trạng thái thanh toán/vận chuyển. | PASS | PASS | /Orders; /Orders/Details/{id} | Orders.Index/Details PageModels | F: exact ETA range, own order/address/total, cancellation; B: owner-only/history/old-null ETA | Backend criteria use prior verified assertions plus the current unchanged API; frontend main flow checked, not every UI permutation. |
| II.6.2 | Theo dõi trạng thái Chờ xác nhận, Đang chuẩn bị, Đang giao hàng, Hoàn tất hoặc Đã hủy; thời gian giao hàng chỉ là ước tính hiển thị, không kết nối hãng vận chuyển bên ngoài. | PARTIAL | PASS | /Orders; /Orders/Details/{id} | Orders.Index/Details PageModels | F: exact ETA range, own order/address/total, cancellation; B: owner-only/history/old-null ETA | Both displayed dates match the API snapshot; old-null fallback is implemented; no carrier integration. |
| II.6.3 | Khách gửi yêu cầu hủy khi đơn còn chờ xác nhận; không tự sửa địa chỉ hoặc hủy qua giao diện sau khi đơn chuyển sang đang giao hàng. | PASS | PASS | /Orders; /Orders/Details/{id} | Orders.Index/Details PageModels | F: exact ETA range, own order/address/total, cancellation; B: owner-only/history/old-null ETA | Backend criteria use prior verified assertions plus the current unchanged API; frontend main flow checked, not every UI permutation. |
| II.6.4 | Với đơn đã thanh toán VNPAY bị hủy, hiển thị tình trạng xử lý hoàn tiền theo thông tin nhân viên cập nhật. | PASS | PASS | /Orders; /Orders/Details/{id} | Orders.Index/Details PageModels | F: exact ETA range, own order/address/total, cancellation; B: owner-only/history/old-null ETA | Backend criteria use prior verified assertions plus the current unchanged API; frontend main flow checked, not every UI permutation. |
| II.7.1 | Khách đã đăng nhập tạo một đánh giá cho mỗi sách, gồm số sao nguyên từ 1 đến 5 và nội dung không để trống; được sửa hoặc xóa đánh giá của chính mình. | PASS | PASS | /Books/Details/{id}?handler=Review/DeleteReview | DetailsModel -> review API | F: no form before completed purchase, completed buyer review/public result; B: edit/delete/unique guards | Backend criteria use prior verified assertions plus the current unchanged API; frontend main flow checked, not every UI permutation. |
| II.7.2 | Chỉ đánh giá được tạo khi tài khoản có đơn hoàn tất chứa sách đó; hệ thống tự gắn nhãn “Đã mua sách này”, người dùng không tự chọn nhãn. | PASS | PASS | /Books/Details/{id}?handler=Review/DeleteReview | DetailsModel -> review API | F: no form before completed purchase, completed buyer review/public result; B: edit/delete/unique guards | Backend criteria use prior verified assertions plus the current unchanged API; frontend main flow checked, not every UI permutation. |
| II.7.3 | Tính lại điểm trung bình và số lượng đánh giá sau khi tạo, sửa hoặc xóa đánh giá hợp lệ. | PASS | PASS | /Books/Details/{id}?handler=Review/DeleteReview | DetailsModel -> review API | F: no form before completed purchase, completed buyer review/public result; B: edit/delete/unique guards | Backend criteria use prior verified assertions plus the current unchanged API; frontend main flow checked, not every UI permutation. |
| II.8.1 | Người dùng đã đăng nhập thích hoặc bỏ thích đánh giá; một tài khoản chỉ có một lượt thích đang hoạt động trên cùng đánh giá. | PASS | PASS | /Books/Details/{id}?handler=Like/Comment/EditComment/DeleteComment | DetailsModel; _Comment | F: explicit like/unlike, comment/reply; B: owner-only edit/delete/hidden-content validation | Backend criteria use prior verified assertions plus the current unchanged API; frontend main flow checked, not every UI permutation. |
| II.8.2 | Đăng bình luận dưới đánh giá và trả lời bình luận ở một cấp; chủ bình luận được sửa hoặc xóa nội dung của mình. | PASS | PASS | /Books/Details/{id}?handler=Like/Comment/EditComment/DeleteComment | DetailsModel; _Comment | F: explicit like/unlike, comment/reply; B: owner-only edit/delete/hidden-content validation | Backend criteria use prior verified assertions plus the current unchanged API; frontend main flow checked, not every UI permutation. |
| II.8.3 | Không cho thích nội dung đã bị ẩn; nội dung bình luận không được để trống. | PASS | PASS | /Books/Details/{id}?handler=Like/Comment/EditComment/DeleteComment | DetailsModel; _Comment | F: explicit like/unlike, comment/reply; B: owner-only edit/delete/hidden-content validation | Backend criteria use prior verified assertions plus the current unchanged API; frontend main flow checked, not every UI permutation. |
| II.9.1 | Người dùng đã đăng nhập báo cáo một đánh giá hoặc bình luận cụ thể, chọn lý do như spam, xúc phạm hoặc tiết lộ tình tiết quan trọng; có thể mô tả thêm. | PASS | PASS | /Books/Details/{id}?handler=Report; /Reports | DetailsModel.Report; Reports.IndexModel | F: report -> moderator hide -> own Resolved state; B: own isolation/invalid target | Backend criteria use prior verified assertions plus the current unchanged API; frontend main flow checked, not every UI permutation. |
| II.9.2 | Theo dõi trạng thái xử lý báo cáo. Gửi báo cáo không tự động làm ẩn nội dung; kết quả do kiểm duyệt viên xử lý. | PASS | PASS | /Books/Details/{id}?handler=Report; /Reports | DetailsModel.Report; Reports.IndexModel | F: report -> moderator hide -> own Resolved state; B: own isolation/invalid target | Backend criteria use prior verified assertions plus the current unchanged API; frontend main flow checked, not every UI permutation. |

## API contract và AI

**Không đổi API route/field/response/status contract hoặc OpenAPI export.** Frontend tuân thủ POST acknowledge với reviewToken, stock-aware quote,204, ProblemDetails và409 của N01–N06; phone vẫn theo contract tối đa30, không nhận regex9–11 của incoming. Khác biệt guest cookie đã xử lý tại HttpClient/server session, không mở CORS wildcard hoặc đổi API sang Identity cookie.

AI ZIP ở `integrations/nodetrail/NodeTrail-source.zip`, SHA-256 `fb9a004abdddb311cf95787e24b8e8210a5cd3c09bec8d5640e7457d34e8de49`, đúng blob nguồn. Tài liệu NODETRAIL nhận nguyên bản từbf34968. Các adapter/launcher/dependency/config/prompt/model/inference và assets AI hiện có giữ hash. Không chạy prepare_runtime.py vì script sẽ patch runtime. AI tests/build/provider không chạy. `/Learn` chỉ kiểm entry URL được cấu hình; test URL example không phải nghiệm thu AI.

## Hướng dẫn chạy

Từ root repo, hai terminal riêng, dùng cấu hình API private hiện có:

```powershell
dotnet build BookUs.slnx -c Release
dotnet run --project Backend/BookUs.Api.csproj --launch-profile https
```

```powershell
dotnet run --project Frontend/BookUs.Frontend.csproj --launch-profile https
```

Frontend: **https://localhost:7486**. API: **https://localhost:7286**, OpenAPI Development `/openapi/v1.json`. Có thể mở solution trong Visual Studio, chọn nhiều Startup Projects: **BookUs.Api + BookUs.Frontend**, profile https; project BookUs gốc là fallback, không cần chạy để frontend mới hoạt động. Tài khoản/password là Identity hiện có của API. Không seed/reset DB. Nếu cần, `dotnet dev-certs https --trust` là thao tác trust trên Windows; các test không bỏ kiểm certificate.

Frontend đọc `Frontend/appsettings.json`, optional `Frontend/appsettings.Local.json` bị ignore, rồi env/CLI. Cấu hình `Backend__BaseUrl` cho server HTTP calls và `Backend__PublicOrigin` cho URL ảnh; mặc định API localhost7286. Không đưa DB connection/signing key/merchant secret vào frontend. `NodeTrail__WebUrl` giữ cùng tên cấu hình cho service AI do teammate cung cấp; thiếu URL thì Learn báo chưa cấu hình.

Với VNPAY UI mới, khi merchant/callback đã sẵn sàng, đặt **ở môi trường Backend** trước khi chạy: `Vnpay__ReturnUrl=https://localhost:7486/Orders/PaymentReturn` hoặc URL HTTPS public của frontend. IPN vẫn tới Backend `/api/payments/vnpay/ipn`. Không đổi contract hoặc cấu hình AI. Localhost không phải IPN public. Chưa có bằng chứng gateway thật nên II.5.5 giữ PARTIAL và hai dòng gateway giữ BLOCKED.

Kiểm tra lại trên DB riêng:

```powershell
dotnet build Tests/BookUs.Checks.csproj
dotnet Tests/bin/Debug/net10.0/BookUs.Checks.dll
powershell -NoProfile -ExecutionPolicy Bypass -File Tests/Run-FrontendIntegration.ps1
```

Runner mặc định tạo DB smoke mới, chạy49+32 rồi40 frontend checks; cần7286/7386/5286/7486 trống theo từng phase, Edge/CDP9227 trống, Python, LocalDB và dev cert trust. Chỉ dừng process nó tạo, không drop DB; artifacts có secret kiểm thử phải giữ riêng. Các tests SQL helpers chỉ nhận prefixBookUs_ApiSmoke_. Không dùng VNPAYDEMO hoặc gateway thật.

## Việc còn lại trước Docker/CI/CD

1. User review bản tích hợp và báo cáo trước commit tiếp theo; không có push ở lượt này. Pipeline/registry/AWS resource chưa tạo.
2. Nghiệm thu merchant/IPN/return gateway thật và AI runtime với teammate; không tự sửa hoặc đóng gói AI trong task sau nếu chưa thống nhất boundary.
3. Frontend image có context riêng; Backend image vẫn cần root context gồm Core/Models/Data/Services/Security. Cần Docker ignore private config/artifacts/AI ZIP khỏi API image; không bake secrets. Chưa tạo Dockerfile/Compose.
4. SQL Server TCP thay LocalDB bằng config; migration job/backup/restore riêng. Normal startup không migrate/seed; không đổi DB engine để dùng chung PostgreSQL AI.
5. Persistent media và key ring API; frontend DataProtection key path; JWT secret ổn định. File media hiện filesystem, chưa S3 adapter. Persist volumes không đồng nghĩa đã bảo vệ key at rest; Windows→Linux key portability cần kiểm chứng, ticket/reviewToken vẫn có TTL.
6. Memory session frontend không chia sẻ nhiều instance; chọn affinity hoặc shared store/coordination khi cần, không thêm Redis cho demo hiện tại. Restart frontend yêu cầu login lại, không làm mất đơn/giỏ Backend.
7. Production TLS/trusted proxy/AllowedHosts/internal vs public API origin cần cấu hình và kiểm thực tế. HttpClient server calls không cần browser CORS; chưa chọn browser token store vì không đưa JWT xuống browser.
8. Bộ224 chạy bằng DLL sau build. Hai project console trong Tests dùng chung thư mục obj/apphost nên không chạy build song song với ModelDiff; đã gặp apphost chạy nhầm chương trình im lặng. Log cuối được xác minh có đủ224 PASS và dòng CHECKS PASSED, không lấy exit0/log rỗng làm bằng chứng. Smoke/Edge/SQL orchestration hiện phụ thuộc Windows/PowerShell/LocalDB. Muốn Linux CI phải chuyển DB TCP/cert/harness tương đương và giữ assertions; chưa tuyên bố Linux PASS.
9. Chưa rõ giảng viên có yêu cầu payload encryption ngoài HTTPS; chưa thêm cơ chế đó. Dashboard và tính năng ngoài đăng ký tiếp tục hoãn.

## Phụ lục69 file incoming

Rà toàn bộ, không chỉ14 overlap. Mỗi path dưới đây thuộc sourcebf34968; đường dẫn nhận có thể là Frontend tương ứng, không phải overwrite fallback.

| Git | Incoming path | Quyết định |
|---|---|---|
| M | `DEMO.md` | Giữ local ngoài scope; hướng dẫn mới trong report |
| M | `Pages/Account/Profile.cshtml` | Nhận markup/partial vào Frontend và adapt DTO/permission/API contract |
| M | `Pages/Account/Register.cshtml` | Nhận markup/partial vào Frontend và adapt DTO/permission/API contract |
| M | `Pages/Account/Register.cshtml.cs` | Không nhận DB/service PageModel; thay bằng HTTP API adapter |
| M | `Pages/Admin/Accounts/Index.cshtml` | Nhận markup/partial vào Frontend và adapt DTO/permission/API contract |
| M | `Pages/Admin/Books/Create.cshtml` | Nhận markup/partial vào Frontend và adapt DTO/permission/API contract |
| M | `Pages/Admin/Books/Edit.cshtml` | Nhận markup/partial vào Frontend và adapt DTO/permission/API contract |
| M | `Pages/Admin/Books/Edit.cshtml.cs` | Không nhận DB/service PageModel; thay bằng HTTP API adapter |
| M | `Pages/Admin/Books/Index.cshtml` | Nhận markup/partial vào Frontend và adapt DTO/permission/API contract |
| M | `Pages/Admin/Books/Index.cshtml.cs` | Không nhận DB/service PageModel; thay bằng HTTP API adapter |
| A | `Pages/Admin/Books/_BookRows.cshtml` | Nhận markup/partial vào Frontend và adapt DTO/permission/API contract |
| M | `Pages/Admin/Categories/Index.cshtml` | Nhận markup/partial vào Frontend và adapt DTO/permission/API contract |
| A | `Pages/Admin/Dashboard/Index.cshtml` | Hoãn: thiếu API/permission phù hợp |
| A | `Pages/Admin/Dashboard/Index.cshtml.cs` | Hoãn: thiếu API/permission phù hợp |
| M | `Pages/Admin/DiscountCodes/Index.cshtml` | Không port phần mở rộng ngoài đăng ký; fallback giữ nguyên |
| M | `Pages/Admin/DiscountCodes/Index.cshtml.cs` | Không port phần mở rộng ngoài đăng ký; fallback giữ nguyên |
| A | `Pages/Admin/Index.cshtml` | Thay redirect dashboard bằng redirect area được permission cho phép |
| A | `Pages/Admin/Index.cshtml.cs` | Thay redirect dashboard bằng redirect area được permission cho phép |
| M | `Pages/Admin/Orders/Index.cshtml` | Nhận markup/partial vào Frontend và adapt DTO/permission/API contract |
| M | `Pages/Admin/Partners/Index.cshtml` | Nhận markup/partial vào Frontend và adapt DTO/permission/API contract |
| M | `Pages/Books/Details.cshtml` | Nhận markup/partial vào Frontend và adapt DTO/permission/API contract |
| M | `Pages/Books/Details.cshtml.cs` | Không nhận DB/service PageModel; thay bằng HTTP API adapter |
| M | `Pages/Books/Index.cshtml` | Nhận markup/partial vào Frontend và adapt DTO/permission/API contract |
| M | `Pages/Books/Index.cshtml.cs` | Không nhận DB/service PageModel; thay bằng HTTP API adapter |
| M | `Pages/Cart.cshtml` | Nhận markup/partial vào Frontend và adapt DTO/permission/API contract |
| M | `Pages/Checkout.cshtml` | Nhận markup/partial vào Frontend và adapt DTO/permission/API contract |
| M | `Pages/Index.cshtml` | Nhận markup/partial vào Frontend và adapt DTO/permission/API contract |
| M | `Pages/Index.cshtml.cs` | Không nhận DB/service PageModel; thay bằng HTTP API adapter |
| M | `Pages/Moderation/Queue.cshtml` | Giữ queue hiện có/N01, áp CSS mới; không nhận404 |
| M | `Pages/Moderation/Queue.cshtml.cs` | Không nhận DB/service PageModel; thay bằng HTTP API adapter |
| M | `Pages/Orders/Index.cshtml` | Nhận markup/partial vào Frontend và adapt DTO/permission/API contract |
| M | `Pages/Shared/_BookCard.cshtml` | Nhận markup/partial vào Frontend và adapt DTO/permission/API contract |
| A | `Pages/Shared/_BookPagination.cshtml` | Nhận markup/partial vào Frontend và adapt DTO/permission/API contract |
| A | `Pages/Shared/_CheckoutSteps.cshtml` | Nhận markup/partial vào Frontend và adapt DTO/permission/API contract |
| M | `Pages/Shared/_Layout.cshtml` | Nhận markup/partial vào Frontend và adapt DTO/permission/API contract |
| A | `Pages/Shared/_SiteAccountMenu.cshtml` | Nhận markup/partial vào Frontend và adapt DTO/permission/API contract |
| A | `Pages/Shared/_UiIcon.cshtml` | Nhận markup/partial vào Frontend và adapt DTO/permission/API contract |
| M | `Program.cs` | Không nhận DI/policy cũ; tạo frontend composition riêng |
| M | `Services/CheckoutInput.cs` | Không nhận validation khác contract |
| M | `Services/ProfileService.cs` | Không nhận validation khác contract |
| M | `Tests/Program.cs` | Không nhận đổi moderation test sang404; giữ224 checks |
| M | `docs/NODETRAIL.md` | Nhận nguyên bản, kiểm hash; không chạy/sửa AI |
| A | `integrations/nodetrail/NodeTrail-source.zip` | Nhận nguyên bản, kiểm hash; không chạy/sửa AI |
| M | `wwwroot/css/site.css` | Nhận vào Frontend; ảnh tương ứng vào media root; JS bỏ coupon handler cũ |
| M | `wwwroot/css/ui.css` | Nhận vào Frontend; ảnh tương ứng vào media root; JS bỏ coupon handler cũ |
| A | `wwwroot/images/admin-reading-desk.png` | Nhận vào Frontend; ảnh tương ứng vào media root; JS bỏ coupon handler cũ |
| M | `wwwroot/images/books/clean-code.jpg` | Nhận vào Frontend; ảnh tương ứng vào media root; JS bỏ coupon handler cũ |
| M | `wwwroot/images/books/dac-nhan-tam.jpg` | Nhận vào Frontend; ảnh tương ứng vào media root; JS bỏ coupon handler cũ |
| M | `wwwroot/images/books/de-men-phieu-luu-ky.jpg` | Nhận vào Frontend; ảnh tương ứng vào media root; JS bỏ coupon handler cũ |
| M | `wwwroot/images/books/mat-biec.jpg` | Nhận vào Frontend; ảnh tương ứng vào media root; JS bỏ coupon handler cũ |
| M | `wwwroot/images/books/nha-gia-kim.jpg` | Nhận vào Frontend; ảnh tương ứng vào media root; JS bỏ coupon handler cũ |
| M | `wwwroot/images/books/rung-na-uy.jpg` | Nhận vào Frontend; ảnh tương ứng vào media root; JS bỏ coupon handler cũ |
| M | `wwwroot/images/books/tam-ly-hoc-ve-tien.jpg` | Nhận vào Frontend; ảnh tương ứng vào media root; JS bỏ coupon handler cũ |
| A | `wwwroot/images/books/upload-0641d6a226514b21b711a87935d29767.jpg` | Nhận vào Frontend; ảnh tương ứng vào media root; JS bỏ coupon handler cũ |
| A | `wwwroot/images/books/upload-3fcf4b07797646fdb7720b9250ca7f4e.jpg` | Nhận vào Frontend; ảnh tương ứng vào media root; JS bỏ coupon handler cũ |
| A | `wwwroot/images/books/upload-47cc84be15004971a806508bec3ba408.jpg` | Nhận vào Frontend; ảnh tương ứng vào media root; JS bỏ coupon handler cũ |
| A | `wwwroot/images/books/upload-604963e73aa84a45af2f8ff7cf0e6d1e.jpg` | Nhận vào Frontend; ảnh tương ứng vào media root; JS bỏ coupon handler cũ |
| A | `wwwroot/images/books/upload-62e4be53bce44b3db8597f2d4b3f53f7.jpg` | Nhận vào Frontend; ảnh tương ứng vào media root; JS bỏ coupon handler cũ |
| A | `wwwroot/images/books/upload-aaf618118c6b4a3b92643382e5106305.jpg` | Nhận vào Frontend; ảnh tương ứng vào media root; JS bỏ coupon handler cũ |
| A | `wwwroot/images/books/upload-dbfcc7014bfb42dda2d9ade5a7203e13.jpg` | Nhận vào Frontend; ảnh tương ứng vào media root; JS bỏ coupon handler cũ |
| A | `wwwroot/images/books/upload-df2986d21fdf4cbb9122d63dc13134eb.jpg` | Nhận vào Frontend; ảnh tương ứng vào media root; JS bỏ coupon handler cũ |
| A | `wwwroot/images/books/upload-e538050d2f4642ca8d741c06d0545bec.jpg` | Nhận vào Frontend; ảnh tương ứng vào media root; JS bỏ coupon handler cũ |
| M | `wwwroot/images/books/ve-di-tuoi-tho.jpg` | Nhận vào Frontend; ảnh tương ứng vào media root; JS bỏ coupon handler cũ |
| A | `wwwroot/images/interface.svg` | Nhận vào Frontend; ảnh tương ứng vào media root; JS bỏ coupon handler cũ |
| A | `wwwroot/images/reading-room-garden.jpg` | Nhận vào Frontend; ảnh tương ứng vào media root; JS bỏ coupon handler cũ |
| A | `wwwroot/images/reading-room-rain.jpg` | Nhận vào Frontend; ảnh tương ứng vào media root; JS bỏ coupon handler cũ |
| A | `wwwroot/images/reading-room-weekend.jpg` | Nhận vào Frontend; ảnh tương ứng vào media root; JS bỏ coupon handler cũ |
| A | `wwwroot/images/reading-room.jpg` | Nhận vào Frontend; ảnh tương ứng vào media root; JS bỏ coupon handler cũ |
| M | `wwwroot/js/site.js` | Nhận vào Frontend; ảnh tương ứng vào media root; JS bỏ coupon handler cũ |

Các file mới riêng: Frontend project/infrastructure/DTO/API PageModels/role UI,4 scripts kiểm thử frontend và báo cáo này. File source đã đổi/nhận được liệt kê bằng git diff + untracked; checkpoint83 file được lưu tại `artifacts/frontend-integration-20261221/checkpoint-files.json`. `preservation-final.json` xác nhận protected source/tài liệu giữ nguyên và không có staged integration commit.
