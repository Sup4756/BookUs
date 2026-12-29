# BookUs · Nhà sách và cộng đồng độc giả

Đồ án .NET của Nhóm 7. BookUs giúp độc giả tìm sách, đặt hàng và trao đổi sau khi mua. Nhà sách quản lý danh mục, tồn kho, đơn hàng, thanh toán và nội dung cộng đồng.

## Chạy trên Windows

Chuẩn bị [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) và SQL Server Express LocalDB với instance `MSSQLLocalDB`. Nếu dùng Visual Studio, cài workload **ASP.NET and web development**.

### 1. Cấu hình Backend

Từ thư mục gốc, chạy PowerShell. Đoạn lệnh tạo khóa JWT riêng cho máy mới và giữ nguyên cấu hình nếu đã có.

```powershell
dotnet dev-certs https --trust
dotnet restore BookUs.slnx

if (-not (Test-Path 'Backend/appsettings.Local.json')) {
    $settings = Get-Content 'Backend/appsettings.Local.example.json' -Raw | ConvertFrom-Json
    $bytes = New-Object byte[] 48
    $rng = [Security.Cryptography.RandomNumberGenerator]::Create()
    try { $rng.GetBytes($bytes) } finally { $rng.Dispose() }
    $settings.Jwt.SigningKey = [Convert]::ToBase64String($bytes)
    $settings | ConvertTo-Json -Depth 8 | Set-Content 'Backend/appsettings.Local.json' -Encoding UTF8
}
```

Backend mặc định kết nối `(localdb)\MSSQLLocalDB`, database `BookUs_Demo`. Cấu hình riêng ở root và trong `Backend/` có thể ghi đè giá trị mặc định. Giữ mọi file `appsettings.Local.json` ngoài Git.

### 2. Chuẩn bị dữ liệu

- **Đã có dữ liệu nhóm** — dùng database hiện tại. Nếu chuyển máy, nhận bản sao lưu SQL và thư mục `wwwroot/images/` qua kênh riêng. Git chỉ cung cấp mã nguồn, migration và tài nguyên đã theo dõi.
- **Máy mới, cần database trống** — kiểm tra tên database trước khi chạy. Nếu cần tài khoản quản trị đầu tiên, thêm `Bootstrap:AdminEmail` và `Bootstrap:AdminPassword` vào cấu hình riêng theo [hướng dẫn Backend](docs/BACKEND_API.md). Lệnh dưới đây áp dụng migration, tạo vai trò và quyền mặc định rồi thoát. Catalog của nhóm cần được phục hồi riêng.

```powershell
dotnet run --project Backend/BookUs.Api.csproj --launch-profile https -- --Database:Initialize=true
```

Startup thông thường không tự migrate hay seed. Với database đã có dữ liệu, sao lưu trước khi nâng cấp. Kiểm tra migration `20261224230000_CustomerPurchasePermission` để khách hàng có quyền mua mặc định.

### 3. Mở website

Chạy hai lệnh trong **hai terminal** tại root. Đợi Backend khởi động trước khi mở Frontend.

```powershell
dotnet run --project Backend/BookUs.Api.csproj --launch-profile https
```

```powershell
dotnet run --project Frontend/BookUs.Frontend.csproj --launch-profile https
```

Trong Visual Studio, mở `BookUs.slnx` → **Configure Startup Projects** → **Multiple startup projects** → đặt `BookUs.Api` và `BookUs.Frontend` thành **Start**, chọn profile HTTPS. Project `BookUs` ở root là bản Razor cũ để đối chiếu.

| Mục | Địa chỉ |
|---|---|
| Website | [https://localhost:7486](https://localhost:7486) |
| Danh mục | [https://localhost:7486/Books](https://localhost:7486/Books) |
| Backend | [https://localhost:7286/health](https://localhost:7286/health) |
| Kiểm tra kết nối catalog | [https://localhost:7286/health/ready](https://localhost:7286/health/ready) |
| OpenAPI trong Development | [https://localhost:7286/openapi/v1.json](https://localhost:7286/openapi/v1.json) |

Nếu `/health` hoạt động nhưng `/health/ready` trả 503, kiểm tra LocalDB, tên database và migration. Nếu danh mục chỉ có hai sách mẫu, kiểm tra bạn có đang dùng launcher Sandbox riêng hay không.

## Kịch bản trình diễn

1. **Khách vãng lai** tìm sách theo tên, tác giả hoặc ISBN, lọc theo danh mục và khoảng giá, rồi thêm sách vào giỏ.
2. **Khách hàng** đăng nhập để gộp giỏ, chọn địa chỉ và xem tổng tiền. Nếu giá hoặc tồn kho thay đổi, khách cần xác nhận lại trước khi đặt đơn COD.
3. **Nhân viên** mở **Đơn, giao dịch và hoàn tiền**, kiểm tra đơn, chuyển sang chuẩn bị, giao hàng và xác nhận thu COD để hoàn tất.
4. **Khách hàng** mở lại sách đã mua để đánh giá. Độc giả có thể thích, bình luận, trả lời một cấp và báo cáo nội dung.
5. **Kiểm duyệt viên** xem báo cáo và quyết định cách xử lý. Người gửi theo dõi kết quả tại **Báo cáo của tôi**.
6. **Quản trị viên** tạo vai trò trong **Vai trò và quyền**, chọn quyền nghiệp vụ rồi gán tại **Tài khoản**. Khi lưu, chọn đủ các vai trò cần giữ.

Để dùng hai tài khoản cùng lúc, mở hai hồ sơ trình duyệt riêng hoặc một cửa sổ thường và một cửa sổ ẩn danh. Hai tab cùng hồ sơ dùng chung phiên.

## Kiến trúc

```mermaid
flowchart LR
    Browser["Trình duyệt"] -->|HTTPS| Web["Frontend · Razor Pages"]
    Web -->|HttpClient + JWT| Api["Backend · Web API"]
    Api --> Core["Core · dịch vụ nghiệp vụ"]
    Core -->|EF Core| DB[(SQL Server)]
    Api --> Media["Ảnh bìa và file upload"]
    VNPAY -->|IPN| Api
    VNPAY -->|Return URL| Web
    Browser -->|Học cùng AI| NodeTrail["NodeTrail riêng"]
```

| Thư mục | Trách nhiệm |
|---|---|
| [Frontend](Frontend/) | Razor Pages, HTML, CSS, JavaScript, biểu mẫu và phiên người dùng. Gọi API qua HttpClient. |
| [Backend](Backend/) | ASP.NET Core Web API, JWT, kiểm tra quyền, OpenAPI và phục vụ ảnh. |
| [Core](Core/) | Thư viện dùng chung, liên kết [Models](Models/), [Services](Services/), [Security](Security/) và [Data](Data/). |
| [Data/Migrations](Data/Migrations/) | Lịch sử thay đổi lược đồ và dữ liệu cấu hình của EF Core. |
| [Tests](Tests/) | Kiểm tra nghiệp vụ, API, tích hợp giao diện và triển khai. |
| [deploy](deploy/) | Dockerfile, Caddy, script vận hành và mẫu cấu hình EC2. |
| [ProjectContext](ProjectContext/) | Tài liệu yêu cầu, thiết kế, báo cáo và tài liệu bàn giao. |

Frontend giữ token phía máy chủ, trình duyệt dùng cookie phiên. Backend xác minh JWT, kiểm tra phiên và quyền hiện hành. Quyền được cộng gộp từ các vai trò. Mặc định Customer có `Purchase.Create`, còn Admin, Staff và Moderator có các quyền quản trị tương ứng.

Khi đặt hàng, Backend kiểm tra lại tồn kho và lưu giá, thông tin giao nhận tại thời điểm đặt. Ghi đơn và trừ kho diễn ra trong cùng giao dịch. Đơn đã thanh toán vẫn có thể đang chờ xác nhận. Khi có yêu cầu hủy đang chờ xử lý, hệ thống chặn khởi tạo thanh toán mới.

## VNPAY và AI

- **VNPAY Sandbox với catalog nhóm** — sau khi cấu hình merchant và ngrok, dùng [Start-BookUs.bat](Start-BookUs.bat) hoặc chạy hai project rồi mở [Start-Vnpay-IPN.bat](Start-Vnpay-IPN.bat). Dừng phần do launcher quản lý bằng [Stop-BookUs.bat](Stop-BookUs.bat). Xem [hướng dẫn VNPAY](docs/VNPAY_SANDBOX_RUNBOOK.md). Thanh toán chỉ được ghi nhận sau khi Backend xác minh IPN hợp lệ. Trang trả về đọc kết quả từ API.
- **NodeTrail** — dịch vụ học từ PDF chạy riêng. Cấu hình `NodeTrail:WebUrl` cho Frontend sau khi khởi động dịch vụ theo [hướng dẫn NodeTrail](docs/NODETRAIL.md).

## Triển khai và tài liệu

Workflow [GitHub Actions](.github/workflows/cloud.yml) kiểm tra hai ứng dụng và build Docker images. Push lên `master` có thể triển khai qua AWS Systems Manager sau khi CI thành công, cấu hình môi trường `production` và bật `DEPLOY_ENABLED=true`. Xem [hướng dẫn AWS, backup, restore và rollback](docs/CLOUD_DEPLOYMENT_GUIDE.md) trước khi bật CD.

- [Hợp đồng API](docs/API_CONTRACT.md) · [OpenAPI JSON](docs/openapi/bookus-api-v1.json)
- [Danh sách chức năng đã đăng ký](ProjectContext/Nhóm%207%20Danh%20Sách%20Đăng%20Ký%20Chức%20Năng.docx)
- [Báo cáo tích hợp Frontend và Backend](docs/FRONTEND_INTEGRATION_REPORT.md) · [Ma trận nghiệm thu và giới hạn bằng chứng VNPAY](docs/VNPAY_SANDBOX_ACCEPTANCE.md)
- [Sơ đồ thiết kế](ProjectContext/DesignReview/) · [Báo cáo nhóm](ProjectContext/BaoCao/) · [Danh sách dọn repo](docs/REPO_CLEANUP.md)
