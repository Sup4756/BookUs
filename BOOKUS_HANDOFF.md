# BookUs — điểm vào bàn giao

Bản bàn giao 15/12/2026 dùng nhánh **Thinh**, đã tích hợp main tại `214f3d3`, các sửa demo local và lượt hoàn thiện UI. Người dùng đã yêu cầu commit/push bản này lên `origin/Thinh`; các chỉ thị không commit/push trong ghi chú của những lượt trước là lịch sử.

Cập nhật tiếp theo: người dùng yêu cầu đưa thêm `ProjectContext/Response.md` và đồng bộ bản bàn giao lên cả **Thinh** và **master**. Response là lịch sử tham khảo; không dùng các nhận định cũ trong đó thay cho source hoặc quyết định mới nhất.

Đọc theo thứ tự:

1. [TEAM_HANDOFF.md](docs/TEAM_HANDOFF.md): prompt cho team làm báo cáo và xử lý lỗi.
2. Các mục cập nhật mới nhất ở [handoff chi tiết](ProjectContext/Handoff/BOOKUS_HANDOFF.md). Các mốc ở phần dưới là lịch sử, không dùng để kết luận module hiện tại còn thiếu.
3. [DEMO.md](DEMO.md): cấu hình, khởi tạo máy mới, tài khoản và kịch bản chạy.
4. [UI_REVIEW.md](docs/UI_REVIEW.md): phạm vi UI, các bước đã kiểm tra và giới hạn.
5. [BRANCH_ALIGNMENT.md](docs/BRANCH_ALIGNMENT.md): phần đã tiếp nhận hoặc chỉ tham khảo từ các nhánh team.
6. [TEST_BACKLOG.md](TEST_BACKLOG.md): các ca kiểm thử còn hoãn.

Ưu tiên demo chính chạy được và báo cáo phản ánh đúng source. Giữ toàn bộ nghiệp vụ, validation, phân quyền và kiến trúc hiện có. Build và thao tác nhanh qua UI đã được thực hiện; chưa chạy lại bộ test tự động hoặc VNPAY Sandbox thật. Tự hết hạn đơn nằm ngoài scope. Không ghi đè tài liệu đăng ký chức năng đã nộp, cấu hình riêng hoặc backup.
