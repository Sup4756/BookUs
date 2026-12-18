# Chạy giao diện và tài khoản demo

Ứng dụng dùng .NET 10 và SQL Server LocalDB. Menu và các trang dùng lại các route Razor Pages hiện có. Các kệ **Muốn đọc**, **Đang đọc**, **Đã đọc** là Reading List riêng tư được tạo bằng nút tương ứng; có thể đổi quyền xem trên từng danh sách.

Để tạo hai tài khoản demo, dùng riêng database phát triển `BookUs_Demo` (kiểm tra connection string trong `appsettings.Local.json` trước khi chạy). Lệnh khởi tạo chạy migrations và seed, có ghi database; không áp dụng lên database catalog cũ chưa có migration history.

```powershell
$env:ASPNETCORE_ENVIRONMENT = 'Development'
dotnet run --project BookUs.csproj -c Release --no-launch-profile -- --Database:Initialize=true --Demo:Seed=false --Demo:Accounts:Seed=true
dotnet run --project BookUs.csproj -c Release --launch-profile https
```

Mở `https://localhost:7186`. Tài khoản demo: `admin@gmail.com` và `user@gmail.com`, cùng mật khẩu `abc`. Seed chỉ chạy khi bật cờ tường minh, trong Development và database đúng tên `BookUs_Demo`. Mật khẩu được hash bằng Identity; đăng ký tài khoản thông thường vẫn phải theo chính sách mật khẩu mạnh. Seed chạy lại không thêm tài khoản hoặc vai trò trùng. Nếu email đã mang vai trò khác, seed dừng để tránh tự nâng quyền.

VNPAY cần cấu hình Sandbox và IPN HTTPS công khai để thử giao dịch thật; COD dùng được khi database có sách còn tồn kho. Ảnh bìa thiếu sẽ hiện khung dự phòng.

## Học cùng AI

Trên menu chính của BookUs, chọn **Học cùng AI** rồi mở NodeTrail để tải PDF, xem sơ đồ kiến thức và luyện tập. Xem [hướng dẫn chạy trên Windows](docs/NODETRAIL.md).
