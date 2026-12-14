# Đối chiếu và tích hợp các nhánh — 15/12/2026

Đã fetch origin và đối chiếu lịch sử, thay đổi và mã chính của cả bảy nhánh. Đây là rà soát source, không phải chứng nhận toàn bộ tính năng đã chạy đúng.

| Nhánh | Commit tại lúc kiểm tra | Kết luận tích hợp |
|---|---|---|
| main | 214f3d3 | Nền tích hợp mới, nối trực tiếp c41fc0c; đã đưa vào Thinh local |
| feature/bookus-improvements | c41fc0c | Đã nằm trong main |
| Thinh | 63f7c8a trên origin | Đã nằm trong main; Thinh local đã cập nhật lên 214f3d3 |
| master | 63f7c8a | Đã nằm trong main; remote HEAD vẫn trỏ master tại lúc kiểm tra |
| Thai | 65bc1f5 | Đã nằm trong lịch sử main |
| Nghi | 689e168 | Module COD/cart từ nền cũ, chủ đơn bằng cookie token, chưa tích hợp Identity, có voucher ngoài scope hiện hành; giữ tham khảo |
| feature/bookus-mtri | 5e21686 | Từ nền e541c22, model AppUser/SaleOrder và workflow khác; giữ tham khảo, không trộn lại vào nền Identity hiện hành |

## Kết quả thống nhất

- Giữ kiến trúc Razor Pages + Service + API, Identity/cookie và SQL Server. Không thay schema hay workflow COD/VNPAY đang có.
- Giữ UI quản trị, menu tài khoản, dialog, phân trang, upload bìa và ảnh từ main.
- Giữ các sửa local: lọc giao dịch `Succeeded` và mã đơn; lý do kiểm duyệt mới nhất và kết quả cho người gửi; không tự hiện lại nội dung bị kiểm duyệt xóa; lọc sách ẩn trong list và xóa liên kết đầy đủ; giữ BookId sau tạo/sửa/xóa list.
- Theo quyết định người dùng: dùng DemoAccountSeed của team cho hai tài khoản demo; giữ giới hạn Development/BookUs_Demo và cờ bật chủ động, không đổi password policy đăng ký thông thường.
- Reading List và tủ sách là một chức năng: nhiều danh sách có tên, public/private, owner-only với private. Bỏ lối tắt tạo ba kệ trạng thái; không xóa danh sách người dùng đã có.
- Dùng duy nhất `Services/OrderLabels.cs` cho nhãn đơn, thanh toán, điểm, báo cáo. Sửa `RefundPending` thành trạng thái thực tế `RefundRequired`, bổ sung `Succeeded`; bỏ helper StatusLabels trùng.
- Thống nhất font Segoe UI/Arial cho nội dung và form; bỏ import Inter và Courier New rải rác. Không gỡ Impeccable hoặc thêm ignore.

## Bảo toàn và xác minh

Response.md, Accounts.txt và appsettings.Local.json được đối chiếu SHA-256, giữ nguyên. Các sửa local trước tích hợp được giữ trong stash `255ff0529bf32941a6b06fee627cc33435373a4b`; manifest và backup SQL Server nằm ở artifacts/integration-20261215/ (Git bỏ qua). Không sửa hai Word, ERD hoặc ma trận quyền.

Đã build Release 0 lỗi/0 cảnh báo, khởi tạo hai tài khoản team và cập nhật dữ liệu demo trên SQL Server sau khi backup. Kiểm tra nhanh qua trình duyệt theo [DEMO.md](../DEMO.md); không chạy unit/integration/E2E hoặc runner theo yêu cầu hoãn test. Chưa nghiệm thu toàn bộ UI, cạnh tranh SQL Server hoặc VNPAY Sandbox thật.

Trong bản hợp nhất đã thao tác: đăng nhập hai tài khoản team; tạo list giữ BookId; đặt COD và xử lý qua dialog mới đến Completed/Paid; giữ bộ lọc sau POST; viết/sửa review sau mua; lọc giao dịch Succeeded; mở form sách trong iframe. Body/input trong iframe cùng dùng Segoe UI/Arial; trang chi tiết ở viewport 390px không tràn ngang. Không có pageerror JavaScript trong những thao tác này. Ảnh chụp kiểm tra nằm ở artifacts/demo-screenshots/integrated-admin.png và integrated-mobile.png.

Ở thời điểm tích hợp chưa tạo commit mới hoặc push. Sau lượt hoàn thiện UI, người dùng yêu cầu bàn giao các sửa sau 214f3d3 bằng commit trên nhánh `Thinh`; xem [TEAM_HANDOFF.md](TEAM_HANDOFF.md) và lịch sử Git của nhánh để lấy bản hiện hành.
