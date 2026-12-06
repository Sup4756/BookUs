# BookUs

Website bán sách (ASP.NET Core Razor Pages, .NET 10, EF Core + SQLite/SQL Server).

| Module | Nội dung | Trạng thái |
|---|---|---|
| 1 | Tài khoản / đăng nhập | Chưa làm (giỏ & đơn tạm gắn với cookie `bookus_cid`) |
| 2 | Danh mục & sách (khách xem, quản trị CRUD, xóa mềm) | Xong |
| **3** | **Giỏ hàng · Đặt hàng COD · Lịch sử đơn · Voucher** | **Xong (xem bên dưới)** |

## Chạy dự án

```bash
dotnet run                # http://localhost:5xxx  (xem Properties/launchSettings.json)
dotnet test               # chạy toàn bộ test (BookUs.Tests)
```

CSDL mặc định là SQLite (`bookus.db`, tự tạo + seed khi chạy lần đầu). Muốn dùng SQL Server: đặt `"UseSqlite": false`
và chỉnh `ConnectionStrings:DefaultConnection` trong `appsettings.json`.

> **Nâng cấp từ bản cũ:** nếu bạn đã chạy bản trước Module 3 thì file `bookus.db` cũ chưa có bảng giỏ hàng/đơn hàng.
> Hãy **xóa `bookus.db`** (và `bookus.db-shm`, `bookus.db-wal` nếu có) rồi chạy lại để tạo CSDL mới.

## Cấu hình cửa hàng (`appsettings.json`, mục `Shop`)

```json
"Shop": { "ShippingFee": 25000, "FreeShipThreshold": 300000, "EnableVoucher": true }
```

* `ShippingFee` – phí giao hàng tiêu chuẩn (đ).
* `FreeShipThreshold` – tạm tính từ mức này trở lên được miễn phí giao hàng (xét **trước** khi trừ voucher).
* `EnableVoucher` – **bật/tắt toàn bộ tính năng voucher** (khi `false`: ô nhập mã ẩn, mã không được áp, test vẫn đúng).

## Module 3 – Luồng khách hàng

```
Xem sách (/Books) → Thêm giỏ → Giỏ hàng (/Cart) → Đặt hàng (/Checkout) → Thành công (/Orders/Success/{mã})
                                                                       → Lịch sử đơn (/Orders) → Chi tiết / Hủy đơn (/Orders/Details/{mã})
Quản trị: /Admin/Orders  (Xác nhận → Giao vận chuyển → Đã giao & thu tiền COD; hủy khi Chờ xác nhận/Đã xác nhận)
```

**Công thức tiền:** `Tổng = Tạm tính − Giảm giá (voucher) + Phí giao hàng`;
phí giao hàng = 0 nếu `Tạm tính ≥ FreeShipThreshold`.

**Trạng thái đơn:** `Chờ xác nhận → Đã xác nhận → Đang giao → Đã giao`; hủy được khi `Chờ xác nhận` (khách) hoặc
`Chờ xác nhận / Đã xác nhận` (quản trị). COD: thanh toán `Chưa thanh toán` cho tới khi `Đã giao` thì tự chuyển `Đã thanh toán`.

**Các ca lỗi được chặn** (cả ở giao diện lẫn server): giỏ trống · số lượng < 1 hoặc > 99 · vượt tồn kho · sách hết hàng /
ngừng kinh doanh · thiếu/sai thông tin nhận hàng (họ tên, SĐT di động VN, tỉnh/quận/phường/địa chỉ) · tổng tiền khách thấy lệch tổng
server tính lại · bấm đặt 2 lần / 2 tab · hai khách mua cuốn cuối cùng · voucher sai/hết hạn/hết lượt/chưa đủ đơn tối thiểu ·
hủy đơn sai trạng thái · xem đơn của người khác.

**Voucher mẫu (seed):** `WELCOME10` (−10%, tối đa 50.000đ) · `GIAM20K` (−20.000đ, đơn ≥ 150.000đ) ·
`BOOKUS50K` (−50.000đ, đơn ≥ 400.000đ) · `HETHAN` (đã hết hạn) · `HETLUOT` (đã hết lượt) – hai mã cuối để demo thông báo lỗi.

## Cấu trúc mã chính của Module 3

| Thư mục | Vai trò |
|---|---|
| `Models/Cart.cs, Order.cs, Voucher.cs, OrderEnums.cs` | Thực thể + quy tắc trạng thái (`OrderStatusRules`) |
| `Services/CartService, OrderService, CartPricing, CheckoutValidator, CustomerTokenProvider` | Nghiệp vụ (đăng ký DI ở `Program.cs`) |
| `Pages/Cart, Checkout, Orders, Admin/Orders` | Giao diện Razor Pages |
| `Pages/Shared/_OrderBody, _OrderTimeline` | Partial dùng chung cho chi tiết đơn |
| `BookUs.Tests/` | xUnit: service, công thức tiền, validator, luồng web đầu-cuối |

## Tài liệu

* `docs/Module3_KichBanDemo.md` – kịch bản demo đặt hàng COD
* `docs/Module3_HuongDanKhachHang.md` – hướng dẫn sử dụng phía khách hàng
* `docs/Module3_KiemThu.md` – bảng ca kiểm thử + cách chạy
