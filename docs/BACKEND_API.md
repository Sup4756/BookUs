# Chạy BookUs Backend độc lập

Bản triển khai ngày 21/12/2026, branch `feature/backend-api`, nền `main@791a7d2`. API chạy được khi chưa có frontend/AI mới. Contract tích hợp còn sơ bộ: [API_CONTRACT.md](API_CONTRACT.md), [OpenAPI](openapi/bookus-api-v1.json), [ma trận chức năng](BACKEND_TRACEABILITY.md), [kết quả triển khai](BACKEND_IMPLEMENTATION_20261221.md).

## Kiến trúc và điều kiện

```text
Frontend mới (chờ source) --> HTTPS /api --> Backend/BookUs.Api.csproj
                                                |
Giao diện Razor cũ ------------------------> Core/BookUs.Core.csproj
                                                |
                        Identity + EF Core + SQL Server hiện có
```

`Core` biên dịch trực tiếp các file `Models`, `Data`, `Services`, `Security` đang có, bằng linked source. Không có bản sao order/payment/review/moderation để phải duy trì hai nghiệp vụ. Backend không tham chiếu project Razor, PageModel hay TempData. Sau N01, Razor dự phòng và API cùng tra permission hiện tại từ DB; role tùy chỉnh dùng được qua cả hai host. Menu chỉ phản ánh quyền; policy và shared service mới là nơi bắt buộc kiểm tra quyền. Không redesign Razor.

Cần .NET SDK 10, SQL Server/LocalDB và HTTPS development certificate. Visual Studio phải hỗ trợ .NET 10. Python chỉ cần khi chạy smoke, không phải dependency runtime. Không cần NodeTrail, Node.js, Docker hoặc frontend để chạy API.

## Chạy trên máy hiện tại

Database `BookUs_Demo` đã được backup và nâng cấp ở lượt triển khai Backend trước. Lượt sửa N01–N06 **không thêm migration hoặc cập nhật DB chính**, không cần seed/tạo lại DB. `Backend/appsettings.Local.json` chứa signing key riêng và bị Git ignore. Không gửi file này cho người khác.

Tại thư mục gốc repo:

```powershell
dotnet restore BookUs.slnx
dotnet build BookUs.slnx -c Release
dotnet run --project Backend/BookUs.Api.csproj --launch-profile https
```

- Health: `https://localhost:7286/health` (liveness, không phải truy vấn database).
- Catalog có truy vấn DB: `https://localhost:7286/api/books`.
- OpenAPI JSON trong Development: `https://localhost:7286/openapi/v1.json`.
- Import URL OpenAPI vào Postman/Bruno hoặc dùng [BookUs.Api.http](../Backend/BookUs.Api.http) trong Visual Studio. Không có trang Swagger UI trong bản này.

Trong Visual Studio: mở `BookUs.slnx`, đặt **BookUs.Api** làm Startup Project, chọn profile **https**, Ctrl+F5. Đăng nhập API bằng tài khoản Identity hiện có. Không cần chạy project Razor song song. Nếu dev certificate chưa được tin cậy, chạy `dotnet dev-certs https --trust` và xác nhận hộp thoại Windows; không bỏ kiểm tra chứng chỉ trong API client.

## Máy khác và cấu hình riêng

Tạo `Backend/appsettings.Local.json` từ `Backend/appsettings.Local.example.json`; điền connection string và signing key riêng tối thiểu 32 byte. Có thể tạo key bằng PowerShell, rồi dán vào file local, không commit:

```powershell
$bytes = New-Object byte[] 48
$rng = [Security.Cryptography.RandomNumberGenerator]::Create()
try { $rng.GetBytes($bytes); [Convert]::ToBase64String($bytes) } finally { $rng.Dispose() }
```

API đọc thêm file local ở root để dùng lại cấu hình DB hiện có, sau đó file local trong Backend; environment variables và command line được ưu tiên sau cùng. Có thể dùng `Jwt__SigningKey` thay file. `Jwt:Issuer=BookUs.Api`, `Jwt:Audience=BookUs.Client`, access mặc định 10 phút, refresh 14 ngày; lifetime được giới hạn trong code. Mất/đổi signing key làm access token đang dùng không còn hợp lệ. Giữ DataProtection keys ổn định nếu cần giữ checkout ticket qua lần khởi động lại.

`Delivery:MinDays=3`, `MaxDays=5` là **ngày lịch**, không phải SLA hãng vận chuyển; giới hạn 1–30 ngày. ETA được chốt trên đơn mới, đơn cũ có giá trị null, không bịa ngày giao cho lịch sử. `Checkout:ShippingFee` mặc định 25.000 VND. Không gửi coupon và dùng `usedPoints=0` để demo đúng công thức đăng ký.

Ảnh được phục vụ dưới `/images`, không phục vụ Razor. Trong repo dùng chung `wwwroot` hiện có. Khi publish riêng, cấu hình `Media:RootPath` là đường dẫn tuyệt đối đến thư mục media chứa `images`, cấp quyền ghi cho ảnh upload. Nếu không có media dùng chung, API tạo `wwwroot/images` trong content root. Cần mang theo ảnh hiện có nếu muốn hiển thị bìa cũ. URL ảnh tương đối phải resolve theo **API origin**, không theo frontend origin.

Đã kiểm tra publish độc lập bằng `dotnet publish Backend/BookUs.Api.csproj -c Release -o artifacts/backend-api-publish`. Khi chạy DLL từ thư mục đó, đặt connection string/signing key qua environment hoặc cấu hình riêng tại content root, cấu hình HTTPS certificate phù hợp môi trường. Không copy signing key vào file publish để commit. API publish không chứa Razor app/view hoặc file local bí mật.

## Migration và database

Normal startup không tự migrate/seed. Với database SQL Server đã có migration history, backup trước rồi cập nhật:

```powershell
dotnet ef database update --project Core/BookUs.Core.csproj --startup-project Backend/BookUs.Api.csproj
```

Cần EF CLI 10 tương ứng; máy hiện tại có sẵn `artifacts/db-report-20261215-081359/tools/dotnet-ef.exe` thay `dotnet ef`, không cài thêm toàn cục. Migration mới: `20261220172256_BackendSessionsAndCartObservations`. Nó thêm ba bảng session/token/audit, hai cột quan sát giỏ và hai cột ETA nullable. Không đổi/xóa dữ liệu lịch sử. Không chạy `database drop` hoặc migration Down trên DB demo.

Với DB **mới riêng**, có thể dùng lệnh khởi tạo rõ ràng sau khi cấu hình `Bootstrap:AdminEmail`/`Bootstrap:AdminPassword` trong cấu hình riêng:

```powershell
dotnet run --project Backend/BookUs.Api.csproj -- --Database:Initialize=true
```

Lệnh áp migration, gọi seed Identity hiện có, bổ sung PointAccount nếu thiếu, seed permission mặc định rồi thoát. Không chạy để ghi đè quyền hoặc tài khoản đang có; permission đã quản lý có marker sẽ được giữ. Nếu gặp catalog cũ có `Books` nhưng không có `__EFMigrationsHistory`, lệnh dừng bảo toàn dữ liệu. Không tự baseline bằng EnsureCreated.

Canonical model snapshot vẫn ở `Data/Migrations/ApplicationDbContextModelSnapshot.cs`. Do linked source, EF CLI có thể sinh snapshot mới dưới `Core/BookUs/Data/Migrations`; khi tạo migration tiếp theo phải đưa nội dung snapshot về canonical, không để hai snapshot cùng biên dịch. Chạy `dotnet run --project Tests/ModelDiff.csproj` để kiểm tra model/snapshot khớp nhau.

## Demo JWT và role mới

1. `POST /api/auth/login` với email/password hiện có; lấy `accessToken`, thêm `Authorization: Bearer <token>` vào request sau. `GET /api/auth/me` xem roles/permission hiệu lực.
2. Admin gọi `GET /api/admin/permissions`, `POST /api/admin/roles` với name `XuLyDonDemo`, permissions `["Order.Read","Order.Process"]`, reason không rỗng. Không cần sửa code hoặc restart.
3. Tìm user bằng `GET /api/admin/users?q=...`. `PUT /api/admin/users/{id}/roles` với `roles:["Customer","XuLyDonDemo"]`, reason. Đây là **thay toàn bộ membership**, truyền tên role, không truyền id. User đăng nhập lại vì thao tác membership đổi SecurityStamp.
4. JWT của user mới gọi được `GET /api/admin/orders` và chuyển trạng thái phù hợp qua endpoint `status`; `POST /api/admin/books` phải trả 403.
5. Lấy version mới bằng `GET /api/admin/roles/{id}`, PUT role với permissions `[]`, giữ name/version/reason. JWT đang dùng lập tức bị 403 khi đọc/xử lý đơn. Cấp lại quyền có hiệu lực ngay với JWT đó.
6. Xem `/api/admin/security-audit`. Không thể loại bỏ/khóa quản trị role khả dụng cuối cùng, đổi tên/xóa role hệ thống hoặc xóa role tùy chỉnh đang được gán. Lưu version mới sau mỗi PUT.

Các session được lưu DB. Access token xác minh cả signature/issuer/audience/lifetime và session/user/SecurityStamp hiện tại. Refresh dùng một lần, tái sử dụng refresh cũ thu hồi cả session. Logout thu hồi session hiện tại; `?all=true` thu hồi mọi session API của user. Permission đọc từ DB mỗi request; không nhét quyền cũ vào JWT. Chưa quyết định browser lưu token, cookie refresh/BFF hay CORS production. Đây là issuer JWT nội bộ cho project, không phải OAuth/OIDC server.

## VNPAY, TLS và giới hạn nghiệm thu

Luồng giỏ sau sửa N02: GET `/api/cart` để hiển thị cảnh báo và lấy `reviewToken`; sau khi khách xác nhận, POST `/api/cart/acknowledge` với `{reviewToken}`, rồi POST `/api/checkout/quote` lấy ticket mới. Đổi số lượng không xóa cảnh báo. Nếu giá/tồn tiếp tục đổi, API trả 409 cùng mã lỗi và từng mặt hàng cần sửa. Không tự acknowledge thay người dùng. Xem [contract và breaking changes](API_CONTRACT.md#thay-đổi-contract-cần-phía-frontend-chú-ý).

API giữ `PaymentService`/`VnpayProtocol` cũ. Điền `Vnpay:TmnCode`, `HashSecret` riêng; đặt `ReturnUrl=https://localhost:7286/api/payments/vnpay/return` khi demo API local, và URL HTTPS công khai tương ứng khi thử gateway. IPN phải được merchant cấu hình đến `/api/payments/vnpay/ipn` và VNPAY truy cập được; localhost không nhận được cuộc gọi từ server VNPAY.

IPN không dùng JWT: cơ chế riêng là xác minh callback, reference, amount và idempotency. Return không đánh dấu Paid và không trả dữ liệu riêng của chủ đơn. Sau return, frontend cần lấy đơn bằng JWT; điều hướng frontend sẽ audit khi nhận source. Phản hồi IPN dùng đúng `RspCode`/`Message` theo [tài liệu VNPAY](https://sandbox.vnpayment.vn/apis/docs/thanh-toan-pay/pay.html).

Hiện thiếu merchant/secret thật và callback công khai nên **chưa nghiệm thu Sandbox thật**. Các test chữ ký sử dụng key biết trước của môi trường kiểm thử; không giao dịch ngân hàng. Hoàn tiền hiện là case cần nhân viên xử lý rồi ghi nhận reference/note, không tự gọi API hoàn tiền của ngân hàng. API mới chỉ nhận COD/VNPAY; mô phỏng VNPAYDEMO còn ở UI cũ.

API yêu cầu HTTPS, từ chối HTTP. Production cần certificate hợp lệ và endpoint HTTPS; chưa cấu hình reverse proxy/forwarded headers vì chưa có topology. Không thêm mã hóa payload riêng hoặc CORS wildcard. Không bật log bearer/refresh/secret. Refresh response và auth được đánh dấu no-store.

## Kiểm tra lại

```powershell
dotnet build BookUs.slnx -c Release
dotnet run --project Tests/BookUs.Checks.csproj --no-launch-profile
dotnet run --project Tests/ModelDiff.csproj --no-launch-profile
powershell -NoProfile -ExecutionPolicy Bypass -File Tests/Run-ApiSmoke.ps1
powershell -NoProfile -ExecutionPolicy Bypass -File Tests/Run-BackendRemediation.ps1
```

Smoke cần port 7286 trống, Python, LocalDB và dev certificate đã trust. Script tạo DB `BookUs_ApiSmoke_*` **mới**, key/bootstrap/fake merchant riêng dưới `artifacts/api-smoke-*` (Git ignore), chạy 49 checks HTTP/TLS + SQL Server, dừng đúng process nó khởi chạy và khôi phục biến môi trường. Không xóa DB, không dùng `BookUs_Demo`, không gửi gateway. Thư mục bằng chứng có secret kiểm thử, không upload. Dữ liệu kiểm thử được giữ để kiểm tra; dọn DB về sau là thao tác riêng có chủ ý.

Runner remediation mặc định chạy đủ 49 smoke trên DB mới rồi 32 kiểm tra bổ sung N01–N06 với API và Razor (cần trống 5286/7286/7386). Bộ `BookUs.Checks` đạt 224 checks: giữ nguyên 212 gốc và bổ sung 12 regression N01/N02. [Báo cáo remediation](BACKEND_REMEDIATION_REPORT.md) ghi kết quả, giới hạn và ma trận 55 tiêu chí. OpenAPI dùng response DTO, ProblemDetails và Bearer metadata; không cài thêm Swagger UI hoặc framework lỗi riêng.
