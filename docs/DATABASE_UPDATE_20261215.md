# Cập nhật database demo — 15/12/2026

Đã áp dụng migration `20261214224016_AddDiscountCodes` cho SQL Server LocalDB `(localdb)\MSSQLLocalDB`, database `BookUs_Demo`, theo source `5fd582b`.

- Trước cập nhật: 37 bảng ứng dụng và 7 migration đã áp dụng; chưa có bảng/cột mã giảm giá.
- Sau cập nhật: 38 bảng ứng dụng, không tính `__EFMigrationsHistory`; migration thứ tám có trong history. Có `DiscountCodes`, `Orders.DiscountCode`, `Orders.CouponDiscountAmount`, unique index của mã và CHECK tổng tiền mới.
- Trước khi migrate đã tạo backup `COPY_ONLY, CHECKSUM` và chạy `RESTORE VERIFYONLY WITH CHECKSUM` thành công. Backup cục bộ: `artifacts/db-report-20261215-081359/BookUs_Demo_before_AddDiscountCodes.bak`.
- Ngay sau migration, số dòng và SHA-256 của toàn bộ cột cũ trong cả 37 bảng đều khớp trước cập nhật. Không chạy seed/reset, không thay mật khẩu/cấu hình riêng.

Sau bước xác minh bảo toàn dữ liệu, đã mở ứng dụng và thao tác nhanh để chụp minh chứng báo cáo: Admin tạo mã `BOOKUS10` (10%, tiền sách tối thiểu 50.000đ, giảm tối đa 20.000đ), Customer áp dụng mã và đặt một đơn `VNPAYDEMO`, hoàn tất mô phỏng thành `Paid`. Đây là dữ liệu demo được tạo qua UI có chủ đích sau migration, không phải biến đổi dữ liệu do migration. Không có giao dịch tiền thật hoặc VNPAY Sandbox thật.

Bản báo cáo Word/Markdown mới trong `ProjectContext/BaoCao` đã được đối chiếu với source và schema này. Ảnh, ERD và SQL schema đi kèm ở `BookUs_Report_Assets`; script SQL không mang theo dữ liệu hoặc mật khẩu local.

## Máy khác đã có DB

Backup DB trước. Trong Visual Studio, mở **Tools → NuGet Package Manager → Package Manager Console**, chọn project `BookUs`, kiểm tra `appsettings.Local.json` đang trỏ đúng DB cần cập nhật, rồi chạy:

```powershell
Update-Database
```

Design-time factory đọc cấu hình local; lệnh này chỉ áp dụng các migration còn thiếu, không chạy seed của ứng dụng. Khởi động lại profile `https` sau khi hoàn thành. Không cần xóa DB, chạy `Add-Migration` lại hoặc bật seed chỉ để thêm bảng mã giảm giá.

Máy mới chưa có DB/dữ liệu demo làm theo `DEMO.md`. Các thao tác UI trên máy bàn giao không được mang sang máy khác bằng Git. Chưa chạy lại bộ test tự động trong lượt cập nhật này.
