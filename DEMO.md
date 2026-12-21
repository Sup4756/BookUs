# Chạy demo BookUs

Bản tích hợp ngày 15/12/2026 trên nhánh `Thinh`: đã tiếp nhận `214f3d3` từ `origin/main` và giữ các sửa lỗi demo local. Xem [bản đối chiếu các nhánh](docs/BRANCH_ALIGNMENT.md).

## Mở ứng dụng

**Cập nhật cho source 5fd582b:** máy đang có DB cần áp dụng migration mã giảm giá trước khi dùng checkout/đơn hàng. Xem [DATABASE_UPDATE_20261215.md](docs/DATABASE_UPDATE_20261215.md). DB `BookUs_Demo` trên máy bàn giao đã được backup và cập nhật, hiện có 38 bảng ứng dụng. Không cần seed lại.

Source đã bổ sung phương thức **VNPay QR Demo** (`VNPAYDEMO`), tách riêng khỏi `VNPAY` Sandbox thật. Mã `BOOKUS10` đã được Admin tạo qua UI trên máy bàn giao để chụp báo cáo; máy khác có thể tự tạo mã tương tự tại `/Admin/DiscountCodes`, không mặc định nó có trong seed.

Từ thư mục dự án:

```powershell
dotnet build BookUs.csproj -c Release
dotnet run --project BookUs.csproj -c Release --no-build --launch-profile https
```

Mở **https://localhost:7186**. Dùng HTTPS để cookie đăng nhập và giỏ khách hoạt động.
Máy hiện tại đã có cấu hình `appsettings.Local.json`, database SQL Server LocalDB **BookUs_Demo** và dữ liệu mẫu. Khởi động thông thường không cần chạy seed lại.

## Tài khoản demo

| Email | Vai trò | Dùng để trình diễn |
|---|---|---|
| admin@gmail.com | Admin | Tài khoản demo theo quy ước của team |
| user@gmail.com | Customer | Tài khoản demo theo quy ước của team |
| admin01@example.com, admin02@example.com | Admin | Sách/danh mục/tác giả/NXB, tồn kho, tài khoản, báo cáo chuyển cấp |
| staff01@example.com, staff02@example.com | Staff | Đơn hàng, giao hàng và thu COD, yêu cầu hủy |
| moderator01@example.com, moderator02@example.com | Moderator | Hàng đợi báo cáo, xử lý thường, chuyển Admin |
| reader01@example.com đến reader08@example.com | Customer | Mua sách, review, bình luận, báo cáo, tủ sách, Follow và điểm |

Hai tài khoản `admin@gmail.com` và `user@gmail.com` dùng mật khẩu demo cố định trong [Data/DemoAccountSeed.cs](Data/DemoAccountSeed.cs), theo lựa chọn của người dùng giữ cơ chế của team. Khi chủ động bật `Demo:Accounts:Seed`, seed tạo hoặc đặt lại mật khẩu/mở khóa hai tài khoản này, chỉ trong Development trên `BookUs_Demo`. Khởi động bình thường không đặt lại tài khoản.

14 tài khoản `@example.com` có sẵn vẫn được giữ. Mật khẩu lúc tạo chúng lấy từ **`Demo.Password` trong `appsettings.Local.json`**; sửa cấu hình không đổi mật khẩu tài khoản đã tồn tại. Không đưa cấu hình local hoặc mật khẩu riêng vào Git.

Có 57 sách, gồm 9 sách catalog ban đầu và 48 sách mô phỏng ghi rõ trong mô tả. Hiện có 16 tài khoản demo. Team đã bổ sung 9 JPG theo mapping và 48 WebP cho catalog demo; nguồn/ấn bản của 9 bìa cần được xác minh thêm. Thao tác qua giao diện có thể bổ sung hoặc thay đổi dữ liệu này.

## Kịch bản trình diễn

1. Chưa đăng nhập: mở `/Books`, tìm/lọc sách, mở chi tiết và thêm sách còn hàng vào giỏ.
2. Từ `/Cart` chọn đặt hàng, đăng nhập Customer. Giỏ được giữ; nhập địa chỉ hoặc dùng địa chỉ đã lưu và chọn COD.
3. Mở `/Orders` để xem đơn và điểm. Đơn mới chờ xác nhận, chưa thanh toán.
4. Dùng trình duyệt khác hoặc cửa sổ riêng đăng nhập Staff, mở `/Admin/Orders`. Chuyển **Đang chuẩn bị → Đang giao → Hoàn tất**; bước cuối tích **Đã giao và đã thu đủ tiền COD**. Không tích thì hệ thống từ chối hoàn tất.
5. Customer mở lại đơn, thấy đã thanh toán; vào đúng sách vừa mua để viết review. Tài khoản khác có thể thích, bình luận, trả lời một cấp và báo cáo.
6. Moderator mở `/Moderation/Queue`, xử lý báo cáo hoặc chuyển Admin. Admin xử lý báo cáo đã chuyển cấp. Người gửi xem kết quả ở `/Reports`.
7. Từ trang sách, chọn thêm vào tủ sách; tạo nhiều danh sách có tên, riêng tư/công khai. Không có cơ chế ba trạng thái đọc riêng. Mở tên độc giả ở khu vực review để Follow; xem người đang theo dõi ở `/ReadingLists/Following`.
8. Admin có thể trình diễn quản trị tác giả/NXB tại `/Admin/Partners`, điều chỉnh kho tại trang sửa sách, vai trò/khóa tài khoản và audit tại `/Admin/Accounts`.

Để demo hủy đơn: Customer gửi yêu cầu khi đơn còn chờ xác nhận, Staff chấp thuận kèm lý do trước khi giao. Gửi yêu cầu chưa làm hoàn kho/điểm; chỉ hủy thành công mới hoàn.

## Dựng lại dữ liệu demo khi cần

Yêu cầu .NET 10 SDK và SQL Server LocalDB `MSSQLLocalDB`. Cấu hình hiện tại trỏ riêng `BookUs_Demo`; không xóa database để thêm ảnh hoặc khởi động ứng dụng.

Trên máy khác, tạo `appsettings.Local.json` theo mẫu dưới đây, thay giá trị mật khẩu bằng mật khẩu demo mạnh do nhóm chọn. Giữ cấu hình VNPAY riêng nếu đã được bổ sung.

```json
{
  "UseSqlite": false,
  "ConnectionStrings": {
    "DefaultConnection": "Server=(localdb)\\MSSQLLocalDB;Database=BookUs_Demo;Trusted_Connection=True;MultipleActiveResultSets=False;TrustServerCertificate=True"
  },
  "Demo": {
    "Password": "<MAT_KHAU_DEMO_MANH_TOI_THIEU_12_KY_TU>",
    "Seed": false
  }
}
```

Sau khi build, khởi tạo bằng:

```powershell
$env:ASPNETCORE_ENVIRONMENT = 'Development'
dotnet run --project BookUs.csproj -c Release --no-build --no-launch-profile -- --Database:Initialize=true --Demo:Seed=true --Demo:Accounts:Seed=true
```

Lệnh chạy migrations, seed rồi thoát. Sau đó chạy profile `https` như đầu tài liệu. Chỉ seed demo trong Development trên database tên `BookUs_Demo`. Nếu giảng viên đã xóa DB demo thì chạy lại lệnh khởi tạo; không cần xây công cụ nâng cấp DB catalog cũ cho vòng demo này.

## Phần đang chờ

Giao diện đã được hoàn thiện theo [UI_REVIEW.md](docs/UI_REVIEW.md), gồm hướng dẫn tải lại CSS khi chạy bằng Visual Studio. Đơn COD số 12 (ghi chú `Demo giao diện 15/12/2026`) được đặt thành công qua giao diện mới và đang Chờ xác nhận để tiếp tục trình diễn bằng tài khoản Staff. Đơn này chỉ có trong DB của máy đã kiểm tra; Git không mang theo database. Team trên máy khác tạo đơn qua UI để trình diễn.

Đã build Release 0 lỗi/0 cảnh báo và thao tác nhanh bằng Edge trên SQL Server thật: giỏ guest giữ qua đăng nhập, đặt/hoàn tất COD có xác nhận thu tiền, tích điểm, dùng 5 điểm rồi hủy/hoàn lại đúng 5 điểm; review sau mua, like/comment/report, Moderator và Admin xử lý báo cáo; hồ sơ/địa chỉ, Follow và tủ sách public/private. Đã kiểm tra lại bộ lọc giao dịch, lý do xử lý mới nhất, giữ sách đang chọn sau khi tạo list và gửi báo cáo Tiết lộ tình tiết. Đây là bằng chứng kiểm tra nhanh UI, không phải kết quả bộ test tự động.

- VNPAY Sandbox chờ merchant, secret và endpoint IPN HTTPS công khai. Chưa thực hiện giao dịch Sandbox thật; không dùng dữ liệu giả để đánh dấu đã thanh toán.
- Bìa từ commit team đã có; đối chiếu nguồn và đúng ấn bản theo `BOOK_COVER_MAPPING.csv` và `BOOK_COVERS.md`. CSV phục vụ đối chiếu, không được ứng dụng tự import.
- Tự hết hạn đơn nằm ngoài scope.
- Kiểm thử tự động hoãn theo yêu cầu. Các thao tác nhanh trên trình duyệt và dữ liệu demo không thay thế kiểm thử đầy đủ hoặc kiểm tra đồng thời.
