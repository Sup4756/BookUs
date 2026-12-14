# BookUs — ghi chú triển khai bản sửa 14/12/2026

## Phạm vi

Bản sửa này xử lý mapping/fallback ảnh, Identity và bảo vệ Admin, giỏ thật, nền tảng đơn/COD/điểm, VNPAY Sandbox và refund, review/rating, ISBN/SKU, seed/migrations và Html.Raw danh mục.
Không sửa hai Word, ERD hoặc ma trận quyền; không tải ảnh, tạo bìa giả, chạy migration vào database hiện có, commit hay push.

Đây **chưa phải hoàn thành toàn bộ đồ án**: comment/like/report/kiểm duyệt đầy đủ, Follow, Reading List và những module ERD chưa có vẫn cần tiếp tục triển khai.
Ma trận là căn cứ quyền; màn hình quản trị catalog/accounts/orders được bảo vệ bằng policy và service kiểm quyền tài nguyên.
Các sơ đồ vẫn là bản thiết kế cũ; không hiểu giữ nguyên file là đã đồng bộ mọi chi tiết triển khai vào chúng.

## Môi trường và cấu hình

Môi trường người dùng xác nhận: Visual Studio 2026 + SQL Server LocalDB.
Project vẫn net10.0. Package EF/Identity được đồng bộ bản vá 10.0.16; có bản vá PKCS 10.0.16, không suppress NU1903.
Nguồn: [Identity advisory](https://github.com/advisories/GHSA-47j5-f64q-w7xc), [PKCS advisory](https://github.com/advisories/GHSA-846f-f764-76mx).

UseSqlite mặc định false; SQL Server connection cấu hình trong appsettings.json, DB mặc định BookUs.
Không có mật khẩu seed cố định. Role cố định: Customer, Staff, Moderator, Admin. Khi initialize, role cũ OrderStaff được đổi tên hoặc gộp membership/claims sang Staff; trước lần initialize đó, policy vẫn tương thích role cũ như Staff nhưng Admin UI không cho gán role thứ năm.
Tạo một Admin bootstrap bằng cấu hình riêng; sau đó tài khoản thường đăng ký Customer, Admin gán vai trò nghiệp vụ qua /Admin/Accounts.

Có thể đặt cấu hình riêng trong `appsettings.Local.json` (được ignore Git). Sao chép từ `appsettings.Local.example.json`, tự điền trên máy, không gửi secret vào chat hoặc commit.
File local chỉ dùng phát triển và không publish; môi trường triển khai nên cấp cấu hình riêng.
Các khóa cần thiết:

- Bootstrap:AdminEmail, Bootstrap:AdminPassword (mật khẩu mạnh tối thiểu 12 ký tự; không tự ghi đè mật khẩu tài khoản đã có).
- Vnpay:TmnCode, Vnpay:HashSecret, Vnpay:ReturnUrl (HTTPS trỏ /payments/vnpay/return).
- VNPAY đăng ký IPN HTTPS tới /payments/vnpay/ipn; localhost không tự được máy chủ VNPAY truy cập.
- Checkout:ShippingFee mặc định 25000 VND; không tự tính phí hãng vận chuyển.

Không có cấu hình merchant thì COD vẫn dùng được; VNPAY báo chưa cấu hình và không ghi nhận thanh toán giả.

## Database: tạo mới và giữ dữ liệu cũ

Bình thường mở ứng dụng **không** chạy EnsureCreated, migrate hoặc seed.
Lượt sửa chưa kết nối LocalDB và chưa áp dụng migration.

Với **database SQL Server mới/trống**, người phụ trách tự kiểm tra tên database trong cấu hình, sau đó chạy ở thư mục project:

```powershell
dotnet build BookUs.csproj
dotnet run --project BookUs.csproj --no-launch-profile -- --Database:Initialize=true
```

Chế độ Initialize chạy migrations + seed rồi thoát; không mở web server. Cần điền Bootstrap Admin trước lần đầu.
Có thể dùng migration trong Visual Studio Package Manager Console (Update-Database) để tạo schema; Initialize cần cho role/tài khoản/catalog seed.
Sau đó chạy HTTPS profile trong Visual Studio để đăng nhập (cookie Secure).

Seed dùng khóa tự nhiên/SKU, không chèn Id identity cố định; có transaction, bổ sung liên kết còn thiếu khi chạy lại, không reset giá/tồn/cover của sách đã có.
Các ISBN fixture sai checksum được bỏ nếu bản ghi còn khớp fixture cũ; không tự thay bằng ISBN thật.
Sau Initialize, rating/count tính từ review thật, không dùng số sao seed giả.
Tài khoản bootstrap đã tồn tại mà không phải Admin sẽ không được tự nâng quyền; dùng email bootstrap riêng hoặc quy trình Admin hiện có.

**DB catalog cũ tạo bằng EnsureCreated chưa có migration history:** không áp dụng mù Initial migration lên nó vì sẽ trùng bảng.
Không xóa database và không tự chèn migration history để bỏ qua schema. Cần baseline/upgrade sau khi kiểm tra schema thật hoặc tạo DB LocalDB mới với tên riêng, giữ nguyên DB cũ và chuyển dữ liệu có kiểm soát.
Bản sửa chưa tự chuyển SQLite cũ sang SQL Server và chưa nghiệm thu upgrade trên DB catalog SQL Server cũ.
Với việc thay ảnh, không cần những thao tác nâng schema này: giữ URL và bổ sung file, hoặc cập nhật CoverImageUrl qua Admin.

## Các quy tắc quan trọng trong code

- Guest cart dùng token ngẫu nhiên trong cookie HttpOnly/Secure, hash ở DB. Giữ/gộp khi đăng nhập, không âm thầm bỏ số lượng vượt tồn.
- Checkout dùng ticket được bảo vệ, gắn user + mã đơn + dòng giỏ/giá. Dùng Orders.Code unique làm khóa chống lặp, không thêm bảng/cột chỉ cho mapping ảnh.
- Cùng ticket/nội dung trả cùng đơn; đổi nội dung với ticket đã dùng bị từ chối. Giá/tồn/điểm được kiểm ở backend trong transaction.
- COD tạo Pending/Unpaid; đúng nhân viên/Admin mới chuyển trạng thái. Hoàn tất COD phải xác nhận đã giao và thu tiền; receipt, history và điểm trong cùng transaction.
- VNPAY phải Paid trước Preparing. Return chỉ dẫn người dùng về trạng thái backend đã ghi; IPN xác minh chữ ký/merchant/reference/amount/result mới ghi nhận.
- Mỗi retry là một attempt riêng. IPN lặp không cộng tác động; thành công đến sau hủy không phục hồi đơn. Thu trùng được mở RefundCase.
- Refund khoản thu thừa ở đơn còn hiệu lực không đổi cả đơn sang Refunded. Sandbox chỉ ghi nhận xử lý có căn cứ; không có lệnh tự hoàn tiền production.
- Khách request cancel khi Pending; nhân viên xử lý trước Shipping. Chưa xử lý request thì không cho chuyển Shipping. Chấp thuận mới hoàn kho/điểm đúng một lần.
- Nhân viên/Admin cũng được chủ động hủy đơn Pending/Preparing có lý do, không cần giả làm khách gửi yêu cầu. Dùng chung luồng hoàn kho/điểm và đóng các yêu cầu đang chờ.
- Review cần completed order item cùng user/book; tối đa một/user/book; tự xác minh, không nhận nhãn từ client. Rating/count loại hidden/deleted; sửa review không bỏ hidden.
- Admin đổi role/khóa có audit, bảo vệ Admin khả dụng cuối cùng, cookie cũ bị từ chối khi stamp thay đổi. API cookie có antiforgery; không có UI sửa permission.

Thời hạn giữ đơn/kho chưa được người dùng chốt. URL attempt VNPAY có hạn hiệu lực riêng 15 phút; **không đồng nghĩa đơn tự hủy sau 15 phút**.
Nhân viên vẫn phải xử lý đơn treo/yêu cầu hủy; chưa tự đưa thêm chính sách auto-cancel.
Số tiền nhỏ hơn giới hạn VNPAY được từ chối rõ, không tự chuyển phương thức hay tự đánh Paid.

## Kiểm tra và giới hạn

Kết quả lần cuối 14/12/2026: project build không lỗi/cảnh báo; **71 kiểm tra đã qua** trong chương trình kiểm tra bên dưới. Audit `dotnet list BookUs.csproj package --vulnerable --include-transitive` không báo package có lỗ hổng theo nguồn đang dùng. Đây là kết quả tại lúc chạy, không thay thế audit về sau.

```powershell
dotnet build BookUs.csproj
dotnet run --project Tests/BookUs.Checks.csproj --no-launch-profile
```

Bộ kiểm tra dùng SQLite trong RAM và WebApplicationFactory/TestServer nội bộ, DataProtection tạm trong RAM; không dùng LocalDB hiện có, không gửi giao dịch VNPAY thật.
Ca kiểm tra static file chỉ tạo rồi xóa một file .txt tạm trong wwwroot; không tạo ảnh/bìa giả. Kiểm tra dự phòng ảnh qua HTML/HTTP, chưa kiểm trực quan toàn bộ giao diện trong trình duyệt.
Có kiểm tra SQL Server migration script bằng model, không kết nối máy chủ SQL Server.
Không đồng nhất kết quả SQLite với đã kiểm thử khóa/cạnh tranh SQL Server hoặc VNPAY Sandbox thực.

Lệnh dotnet đầu tiên trên máy đã tạo chứng chỉ HTTPS dev trong hồ sơ người dùng và dùng cache package NuGet thông thường; không chạy lệnh trust cert.
Các source/mapping/hướng dẫn tạo trong workspace; không tạo thư mục ảnh ở nơi khác.
Xem [BOOK_COVERS.md](BOOK_COVERS.md) và [BOOK_COVER_MAPPING.csv](BOOK_COVER_MAPPING.csv) khi có ảnh thật.

