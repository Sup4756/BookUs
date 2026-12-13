# S02 - Sequence: Thả tim, bình luận và SignalR

- Mã nguồn: S02.
- PDF gốc: `2. Sequence — Thả tim và bình luận.pdf`.
- Số trang PDF: 1.
- Đây là bản chuyển đổi nội dung nguồn, không phải quyết định thiết kế mới hoặc xác nhận code đang hoạt động.

## Trang PDF 1 - Thành phần tham gia

Theo thứ tự từ trái sang phải: Website (Frontend), API (Backend), Database, SignalR (Realtime), Người nhận (đang online).

## Trang PDF 1 - Trình tự thông điệp

| Bước | Từ | Đến | Nội dung nhãn trong sơ đồ |
|---|---|---|---|
| 1 | Website | API | Gửi yêu cầu thả tim / bình luận |
| 2 | API | Database | Kiểm tra người dùng & nội dung |
| 3 | Database | API | Trả kết quả hợp lệ |
| 4 | API | Database | Lưu Reaction / Comment |
| 5 | API | SignalR | Gửi notification tới SignalR Hub |
| 6 | SignalR | Người nhận | Push thông báo realtime |
| 7 | Người nhận | SignalR | Đã nhận thông báo |
| 8 | SignalR | API | Kết quả gửi notification |
| 9 | API | Website | Trả về trạng thái thành công |
| 10 | Đường nét đứt cuối sơ đồ, nối vùng người nhận với Website | Website | Cập nhật số lượt tim / hiển thị comment mới |

Bước 5-8 nằm trong khung có nhãn `realtime`. Bước 10 là cách thể hiện cập nhật trên sơ đồ gốc, chưa đủ cơ sở để coi là một API gọi từ người nhận sang Website.

## Ghi chú nguyên bản về mất kết nối

Nếu người nhận bị mất kết nối: tin được lưu, hệ thống sẽ gửi Notification khi họ online trở lại.

## Những điểm bản gốc chưa quy định

- Không có nhánh chưa đăng nhập, nội dung không hợp lệ, lưu DB thất bại hoặc gửi realtime thất bại.
- Không mô tả cơ chế lưu/gửi bù Notification; không được suy ra SignalR tự cung cấp cơ chế này.
- Không xác định target là bài viết, review hay comment cho tất cả thao tác.
- Bước 7 là thông điệp trên sơ đồ; chưa có giao thức acknowledgement chi tiết.

Ảnh đối chiếu: `images/S02_page_001.png`.
