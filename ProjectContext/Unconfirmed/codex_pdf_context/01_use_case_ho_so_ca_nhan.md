# S01 - Use Case: Tương tác xã hội và quản lý hồ sơ cá nhân

- Mã nguồn: S01.
- PDF gốc: `1. Use Case — Quản lý hồ sơ cá nhân.pdf`.
- Số trang PDF: 1.
- Đây là bản chuyển đổi nội dung nguồn, không phải quyết định thiết kế mới hoặc xác nhận code đang hoạt động.

## Trang PDF 1 - Nội dung nhìn thấy trên sơ đồ

Tiêu đề trong hình: “1. Use Case — Module 4 (Tương tác mạng xã hội & Quản lý hồ sơ cá nhân)”. Ranh giới hệ thống ghi “Quản lý hồ sơ cá nhân”.

### Actor và liên kết trực tiếp

| Actor | Use case có đường nối trực tiếp |
|---|---|
| Người dùng | Tạo hồ sơ cá nhân; Tải lên Avatar; Bình luận (Comment); Thả tim bài viết (React); Theo dõi / Bỏ theo dõi (Follow / Unfollow) |
| Admin (Quản trị viên) | Quản lý nội dung; Xóa nội dung vi phạm; Xem danh sách báo cáo; Ẩn / khóa người dùng; Khóa tài khoản |

### Các use case khác trong ranh giới hệ thống

- Quản lý và xác minh hồ sơ người dùng.
- Trao huy hiệu.
- Tạo Ranking List.
- Thêm / Sửa / Xóa hồ sơ.
- Xem bảng lịch sử hoạt động.
- Xem hành vi người dùng gần đây.

Không tự gán actor cho các use case không có đường nối rõ trong bản gốc.

### Các quan hệ vẽ trong bản gốc

| Điểm đầu | Nhãn | Điểm cuối | Ghi chú chuyển đổi |
|---|---|---|---|
| Tạo hồ sơ cá nhân | include | Quản lý và xác minh hồ sơ người dùng | Đường nét đứt hướng sang phải |
| Thả tim bài viết (React) | include | Thêm / Sửa / Xóa hồ sơ | Giữ nguyên dù ý nghĩa nghiệp vụ chưa rõ |
| Trao huy hiệu | extend | Xóa nội dung vi phạm | Giữ nguyên quan hệ lạ này, không tự sửa |
| Không xác định rõ | include | Khu vực phía trên “Xem bảng lịch sử hoạt động” | Đoạn nét đứt dọc không nối đầy đủ tới hai đầu use case |

### Những phần chưa được xác định bởi sơ đồ

- “Tạo Ranking List” không đồng nghĩa đã được xác nhận là “Reading List”.
- “Ẩn / khóa người dùng” và “Khóa tài khoản” cùng tồn tại; chưa có giải thích sự khác nhau.
- Chưa có điều kiện cấp huy hiệu, quyền xem lịch sử hoạt động hoặc xác minh hồ sơ.
- Chưa có actor Moderator trong sơ đồ này.
- Đây là bản chép trung thực các nhãn và đường nối; các quan hệ include/extend cần đối chiếu đặc tả, không nên dùng trực tiếp làm quy tắc triển khai.

Ảnh đối chiếu: `images/S01_page_001.png`.
