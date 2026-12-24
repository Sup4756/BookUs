# Chạy và kiểm tra catalog sau thử nghiệm clone

**Trạng thái mới nhất 24/12/2026:** đã cập nhật `BookUs_Demo` theo xác nhận của người dùng: 57 sách/57 ảnh, 8 bản ghi cũ lưu ẩn; tổng 65 record, 56 public. Boot Visual Studio theo mục 4 để xem trực tiếp. [Mapping ID sau áp dụng](MAIN_APPLIED_MAPPING.csv). Các mục về clone dưới đây giữ để tham khảo lượt thử trước, không phải trạng thái catalog chính hiện tại.

## 1. Đọc kết quả trước

Mở [báo cáo](../BOOKUS_CATALOG_UPDATE_REPORT.md), [verified mapping](BOOKUS_CATALOG_VERIFIED_57.csv) và [dry-run](DRY_RUN.csv). Hiện có 43 UPDATE đã thử trên clone, 14 dòng bị chặn. Các cột Proposed* là đầu vào gốc; cột Verified* và JSON plan phản ánh dữ liệu được phép thử.

Không chỉnh file mapping đầu vào để làm script bỏ qua snapshot, không coi CSV là file tự import.

Ảnh đối chiếu đã tải đúng URL được duyệt: [sheet 1](../../artifacts/catalog-update-20261224/approved-01.png), [2](../../artifacts/catalog-update-20261224/approved-02.png), [3](../../artifacts/catalog-update-20261224/approved-03.png), [4](../../artifacts/catalog-update-20261224/approved-04.png), [5](../../artifacts/catalog-update-20261224/approved-05.png). Bằng chứng Frontend dùng API clone: [catalog desktop](../../artifacts/catalog-update-20261224/uat-catalog-1440.png), [chi tiết mobile](../../artifacts/catalog-update-20261224/uat-detail-390.png). Các ảnh này chỉ là bằng chứng local trong artifacts, không tự chuyển vào catalog chính.

## 2. Kiểm tra lại script clone

Mở PowerShell ở root repository:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/Update-BookUsCatalog.ps1 -Mode Check
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/Update-BookUsCatalog.ps1 -Mode DryRun
```

Vì clone đã áp dụng đúng kế hoạch, hiện hai lệnh trả `NO_CHANGE`. Lệnh Apply cũng chỉ trả `NO_CHANGE` nếu dữ liệu/schema và plan khớp receipt; dữ liệu drift sẽ bị chặn. Script không được dùng để ghi DB chính hoặc VNPAY Sandbox.

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File Tests/CatalogUpdateChecks.ps1
```

Các guard checks chỉ chạy khi còn đủ artifacts/clone đã tạo; không tự seed hoặc restore DB.

## 3. Xem catalog clone bằng hai terminal riêng

Không dùng `Start-Sandbox.bat`. Không sửa appsettings.Local.json để đổi DB thường. Dùng cửa sổ trình duyệt riêng tư cho preview để tách cookie với phiên thường.

Terminal 1, tại root repository:

```powershell
$env:ConnectionStrings__DefaultConnection='Server=(localdb)\MSSQLLocalDB;Database=BookUs_CatalogUAT_20261224_110007;Trusted_Connection=True;TrustServerCertificate=True'
$env:UseSqlite='false'
$env:Database__Initialize='false'
$env:ASPNETCORE_ENVIRONMENT='Development'
$env:Media__RootPath=Join-Path (Get-Location).Path 'artifacts/catalog-update-20261224/media'
$env:Vnpay__HashSecret=''
$bytes=New-Object byte[] 48
$rng=[Security.Cryptography.RandomNumberGenerator]::Create()
$rng.GetBytes($bytes)
$rng.Dispose()
$env:Jwt__SigningKey=[Convert]::ToBase64String($bytes)
dotnet run --project Backend/BookUs.Api.csproj --no-launch-profile --urls=https://localhost:7386 --Database:Initialize=false
```

Terminal 2 mới, tại root repository:

```powershell
$env:Backend__BaseUrl='https://localhost:7386/'
$env:Backend__PublicOrigin='https://localhost:7386/'
$env:ASPNETCORE_ENVIRONMENT='Development'
$env:DataProtection__KeyPath=Join-Path (Get-Location).Path 'artifacts/catalog-update-20261224/preview-keys'
dotnet run --project Frontend/BookUs.Frontend.csproj --no-launch-profile --urls=https://localhost:7586
```

Mở **https://localhost:7586/Books**. Tìm “The Pragmatic Programmer” để xem bìa, tác giả và NXB đã thử; sách này vẫn hết hàng theo stock cũ. Tìm “Không gia đình” để xem một sách đã thử đang còn hàng. ID 9 vẫn ẩn; 14 record bị chặn vẫn hiển thị thông tin/placeholder cũ.

**Clone sạch dành cho duyệt catalog.** Nếu tự đặt hàng/sửa dữ liệu trên clone này, guard lần sau sẽ báo drift; không có tự reset. Các mutation probe đã chạy trên clone thứ hai có hậu tố `_2` để giữ clone preview sạch. VNPAY thật bị vô hiệu ở host preview; không nhập merchant secret hoặc thử thanh toán tại đây.

Dừng mỗi host bằng Ctrl+C và đóng hai terminal khi xong; environment chỉ có hiệu lực trong các terminal đó, không đổi cấu hình máy hoặc Visual Studio.

## 4. Boot Visual Studio ở chế độ thường

1. Dừng Sandbox bằng `Stop-Sandbox.bat` nếu nó đang chạy.
2. Dừng/đóng các terminal preview nếu không còn dùng.
3. Mở solution trong Visual Studio; Startup Projects: **BookUs.Api + BookUs.Frontend = Start**, project Razor cũ BookUs = None.
4. Dùng profile `https`, nhấn F5.
5. API thường: **7286**, Frontend thường: **7486**, DB chính: **BookUs_Demo**.

DB chính và asset đã được cập nhật, nên chạy thường sẽ thấy catalog mới. Nhấn Ctrl+F5 trong trình duyệt nếu còn nội dung cũ. Tám sách thay thế mới có tồn kho 0 theo xác nhận; không tự tăng tồn hoặc chạy seed/migration để “lấy ảnh mới”.

## 5. Giữ và khôi phục bằng chứng

- Giữ nguyên folder `artifacts/catalog-update-20261224/` vì chứa backup, media staging, receipt và test evidence. Folder bị Git ignore, không đồng nghĩa có thể xóa.
- Backup DB nguồn đã được restore thật và kiểm fingerprint đủ 42 bảng; media gốc cũng có bản sao.
- `-RollbackAfterApply` chỉ dùng trên clone baseline trước commit để diễn tập transaction; không undo lần Apply đã commit.
- Nếu muốn bỏ kết quả clone đã commit, giữ clone hiện tại và restore backup vào một clone mới với tên/file khác sau khi kiểm FILELISTONLY. Không restore đè BookUs_Demo/Sandbox, không dùng reset hoặc seed để rollback.
- Khi bàn giao lên máy khác cần cả DB/asset phù hợp; commit source không tự chuyển dữ liệu DB hay artifacts.

Script clone vẫn giữ guard chặn ghi chính. Lần áp dụng chính đã được thực hiện riêng với backup và receipt tại `artifacts/catalog-main-20261224/`; không chạy lại script import hoặc restore đè DB khi đang kiểm tra giao diện.
