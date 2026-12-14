# Giao diện demo BookUs — 15/12/2026

Phạm vi: hoàn thiện 28 trang Razor hiện có, giữ nghiệp vụ và phân quyền đã thống nhất với main của team. Bản UI được đưa vào lượt commit bàn giao trên nhánh `Thinh` theo yêu cầu tiếp theo của người dùng. Kiểm thử tự động tiếp tục hoãn theo yêu cầu; các bước bên dưới là thao tác nhanh trên bản chạy LocalDB bằng Edge.

## Các phần đã hoàn thiện

| Khu vực | Thay đổi |
|---|---|
| Bố cục chung | Giữ màu nâu/kem, Segoe UI/Arial, tăng cỡ chữ và khoảng cách; điều hướng tài khoản, trạng thái hiện tại, skip link và focus bàn phím; responsive desktop/tablet/mobile. Không thêm thư viện hoặc tải font từ Google. |
| Trang chủ, danh mục, tìm sách | Banner cùng bảng màu, ô tìm kiếm đủ rộng; bộ lọc thu gọn trên màn hình nhỏ; sắp xếp giữ đúng lựa chọn; thẻ sách cân chiều cao, giá và nút mua dễ thấy. |
| Chi tiết sách, cộng đồng | Tab có quan hệ ARIA và điều khiển bằng phím; trạng thái hết hàng; điều kiện đánh giá sau mua; bình luận và trả lời một cấp có bố cục riêng; liên kết trang độc giả và tủ sách. |
| Đăng nhập, đăng ký, đăng xuất | Form có nhãn, gợi ý mật khẩu, lỗi tiếng Việt, hiện/ẩn mật khẩu; GET đăng xuất có trang xác nhận, POST vẫn thực hiện đăng xuất. |
| Hồ sơ và địa chỉ | Phân biệt Hồ sơ của tôi với Trang độc giả; form chỉnh sửa và sổ địa chỉ; giữ dữ liệu nhập khi lưu lỗi, không để validation của form còn lại gây nhiễu. |
| Giỏ và checkout | Danh sách sách và tóm tắt tiền; cập nhật/bỏ sách; chọn địa chỉ đã lưu; tính thử điểm; giữ dữ liệu khi nhập lỗi; trạng thái đang gửi; VNPAY chưa cấu hình được thông báo rõ. Backend vẫn xác thực giá, tồn kho, điểm và ticket. |
| Đơn hàng và điểm | Danh sách đơn, thanh toán, lịch sử xử lý thực tế, yêu cầu hủy và kết quả; giao dịch/hoàn tiền và sổ điểm dùng nhãn chung. |
| Tủ sách, theo dõi, trang độc giả | Nhiều danh sách có tên, public/private, giữ sách đang chọn; thao tác thêm/bỏ/đổi tên/xóa; danh sách theo dõi dùng tên hiển thị, không đưa email ra giao diện công khai. |
| Báo cáo và kiểm duyệt | Người gửi thấy trạng thái/lý do kết luận; hàng đợi có bộ lọc và nội dung báo cáo, lý do gần nhất; hành động đúng vai trò và trạng thái hiện tại. |
| Quản trị sách và kho | Phân trang 20 sách, giữ bộ lọc; phân biệt đang bán/ngừng bán/hết hàng/đã ẩn; nút thao tác dễ thấy; trên mobile hiển thị từng mục; form thêm/sửa/ảnh bìa/kho cùng kiểu trình bày. |
| Danh mục, tác giả, NXB | Bỏ khoảng trống cột cũ và chữ kỹ thuật trong giao diện; form/dialog nhất quán; thêm đường dẫn sửa và form dự phòng khi JavaScript bị tắt. |
| Tài khoản và xử lý đơn | Vai trò có nhãn dễ hiểu, lịch sử có tên tài khoản; đơn có thông tin chi tiết thu gọn, bộ lọc/phân trang, dialog vừa nội dung; giữ xác nhận thu COD, lý do hủy, xử lý yêu cầu và căn cứ hoàn tiền. |
| Lỗi và quyền riêng tư | Nội dung tiếng Việt, đường quay lại; 404 thân thiện vẫn trả 404; không đổi hợp đồng API/payment endpoints. |

## Đã xem và thao tác nhanh

- Release build thành công, 0 lỗi và 0 cảnh báo biên dịch.
- Mở đủ chín màn quản trị: sách, thêm/sửa sách, danh mục, tác giả, NXB, tài khoản, đơn/giao dịch và kiểm duyệt; đều trả 200 cho Admin.
- Đăng nhập Customer, Staff, Moderator và Admin. Staff chỉ thấy điều hướng xử lý đơn/giao dịch; Moderator thấy kiểm duyệt và vẫn mở cửa hàng được.
- Mở hồ sơ, đơn và chi tiết đơn, tủ sách, đang theo dõi, báo cáo cá nhân. Phát hiện và sửa lỗi SQL không dịch được việc sắp xếp sau projection record của trang đang theo dõi; đã mở lại thành công.
- Thêm sách vào giỏ, mở checkout; gửi tên chỉ gồm khoảng trắng: lỗi tiếng Việt, địa chỉ/ghi chú đã nhập còn nguyên. Sau đó đặt một đơn COD hợp lệ thành công qua UI: đơn số 12, ghi chú `Demo giao diện 15/12/2026`, đang Chờ xác nhận để tiếp tục demo.
- Guest sạch cookie mở hồ sơ bị chuyển sang đăng nhập; danh sách riêng tư trả 404; trang độc giả công khai mở được; URL không tồn tại hiển thị trang lỗi và giữ status 404.
- Xem ảnh chụp desktop 1440px, mobile 390px và danh mục ở tablet 768px; các trang catalog/checkout/quản trị sách đã kiểm tra không tràn ngang toàn trang. Đây là các viewport đại diện, chưa phải kiểm tra mọi thiết bị.
- Mở/đóng dialog bằng Escape, kiểm tra tên truy cập của dialog; dialog xử lý đơn đã bỏ chiều cao trống 900px. Chế độ tắt JavaScript mở được form sửa danh mục và tác giả với giá trị hiện tại và đúng POST handler.
- Ảnh chụp cục bộ ở `artifacts/ui-*.png` được Git bỏ qua. Ảnh toàn trang có thể chụp trước khi các ảnh lazy bên dưới được tải.

## Tiếp tục sau demo

Các ca hồi quy, đồng thời SQL Server, accessibility đầy đủ, mọi biến thể lỗi và các thao tác CRUD chưa bấm trong lượt này được giữ ở TEST_BACKLOG.md. Không xem build hoặc các thao tác nhanh là bộ kiểm thử đã đạt.

VNPAY Sandbox thật vẫn chờ cấu hình và endpoint IPN. Ảnh bìa giữ dữ liệu/mapping của team; chưa xác minh thêm nguồn và đúng ấn bản. Tự hết hạn đơn vẫn ngoài scope. Không đổi schema, không seed lại, không sửa mật khẩu/cấu hình local hoặc tài liệu đăng ký đã nộp. Impeccable được giữ nguyên; không thêm ignore thủ công.

## Xem bằng Visual Studio

Dừng phiên ứng dụng cũ nếu còn chạy, chọn profile `https`, nhấn **Ctrl+F5** hoặc **F5**. Trong trình duyệt nhấn **Ctrl+Shift+R** để tải lại CSS/JavaScript. Dùng cửa sổ InPrivate mới để xem như Guest. Xem tài khoản và cấu hình ở [DEMO.md](../DEMO.md).
