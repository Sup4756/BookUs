# S03 - Activity: Báo cáo và kiểm duyệt

- Mã nguồn: S03.
- PDF gốc: `3. Activity — Báo cáo và kiểm duyệt.pdf`.
- Số trang PDF: 1.
- Đây là bản chuyển đổi nội dung nguồn, không phải quyết định thiết kế mới hoặc xác nhận code đang hoạt động.

## Trang PDF 1 - Swimlane

Ba lane: Người dùng, Hệ thống, Moderator.

## Luồng trên hình

1. Bắt đầu ở lane Người dùng.
2. Người dùng phát hiện nội dung vi phạm.
3. Người dùng nhấn nút “Báo cáo”.
4. Hệ thống hiển thị form báo cáo.
5. Ô tiếp theo trong lane Hệ thống: “Chọn lý do vi phạm (spam / quấy rối / khác)”. Giữ vị trí lane nguyên bản, dù đây có thể là thao tác người dùng trên form.
6. Ô “Gửi báo cáo” nằm trong lane Hệ thống.
7. Hệ thống lưu báo cáo và gửi thông báo kiểm duyệt.
8. Moderator xem danh sách báo cáo chờ xử lý.
9. Moderator chọn một báo cáo để kiểm tra.
10. Moderator quyết định “Vi phạm?”:
    - Có: “Ẩn / xóa nội dung; Cảnh báo người dùng”.
    - Không: “Đóng báo cáo; Không xử lý”.
11. Đường từ nhánh Có đi tới “Gửi kết quả xử lý đến người báo cáo” ở lane Hệ thống, rồi kết thúc ở lane Người dùng.

## Điểm cần giữ nguyên khi đối chiếu

- Hình không có lane Admin hoặc bước chuyển Admin xử lý mức nghiêm trọng.
- Nhánh Không có ô đóng báo cáo nhưng không thấy đường nối tiếp rõ ràng tới ô gửi kết quả/kết thúc; chưa tự bổ sung cạnh còn thiếu.
- Hai ô kết quả ở lane Moderator chồng lấn một phần trong bản gốc, nhưng vẫn đọc được nhãn.

Ảnh đối chiếu: `images/S03_page_001.png`.
