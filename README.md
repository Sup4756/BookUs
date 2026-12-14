# BookUs
# hi

## Tài khoản

Chạy `dotnet run --launch-profile http`, rồi mở `/Account/Register` để tạo tài khoản người đọc. Tài khoản có thể đăng nhập, đăng xuất và sử dụng các tính năng cá nhân khi bảng dữ liệu tương ứng đã được tạo. Mật khẩu được băm trước khi lưu trong SQLite.

Khi chạy ở môi trường Development, ứng dụng tự tạo hai tài khoản mẫu nếu chưa có: `admin` / `abc` (quản trị) và `user` / `abc` (người đọc). Tài khoản mẫu không được tạo ở môi trường Production. Hãy đổi hoặc bỏ các tài khoản mẫu trước khi đưa ứng dụng lên môi trường công khai.
Sau khi đăng nhập, `admin` được chuyển đến trang quản lý sách, còn `user` được chuyển đến trang chủ. Menu cũng hiển thị theo quyền của tài khoản.

Để tạo tài khoản quản trị, đặt hai biến môi trường trước khi khởi động ứng dụng (không ghi mật khẩu vào `appsettings.json`):

```powershell
$env:Auth__AdminEmail = "admin@example.com"
$env:Auth__AdminPassword = "mat-khau-manh-it-nhat-8-ky-tu"
dotnet run --launch-profile http
```

Ứng dụng sẽ tạo hoặc cập nhật tài khoản quản trị theo email này khi khởi động. Sau đó đăng nhập tại `/Account/Login`. Các trang `/Admin` chỉ cho tài khoản có quyền Admin truy cập.
