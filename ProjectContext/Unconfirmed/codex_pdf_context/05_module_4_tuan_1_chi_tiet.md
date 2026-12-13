# S05 - Đặc tả và phân tích Module 4, tuần 1

- Mã nguồn: S05.
- PDF gốc: `Fahaha_Module4_Tuan1_ChiTiet.pdf`.
- Số trang PDF: 6.
- Đây là bản chuyển đổi nội dung nguồn, không phải quyết định thiết kế mới hoặc xác nhận code đang hoạt động.

## Trang PDF 1 - Phạm vi và kết quả cần đạt

Tên dự án trong tài liệu: FAHAHA BOOK COMMUNITY PLATFORM.

Tiêu đề: ĐẶC TẢ VÀ PHÂN TÍCH MODULE 4 - TUẦN 1.

Chủ đề: Mạng xã hội đọc sách & Quản lý tủ sách cá nhân.

Phạm vi tuần 1: kiểm tra luồng tương tác xã hội, tủ sách cá nhân, Reading List và Moderation; xây dựng Use Case, Sequence và Activity Diagram.

Kết quả cần đạt:

- Mô tả Actor, Use Case và quy tắc nghiệp vụ Module 4.
- Like/Unlike và Comment đa tầng có thông báo realtime bằng SignalR.
- Report → Moderator xử lý → Admin xử lý mức nghiêm trọng.

### Diễn giải hình tổng quan được nhúng trong trang 1

- Actor Độc giả (Customer/Reader) nối các use case xem bài viết/đánh giá, Like/Unlike, Comment, Reply, Follow/Unfollow.
- Khối tủ sách: cập nhật trạng thái đọc Want to read / Reading / Read; tạo Reading List; thêm/xóa sách vào danh sách.
- Khối xem thông tin cá nhân: xem hồ sơ; xem danh sách theo dõi/người theo dõi. Có hai đường nét đứt nhãn include nối từ vùng mạng xã hội, chưa xác định đầy đủ use case nguồn cho từng đường.
- Khối moderation: báo cáo vi phạm, xem danh sách báo cáo, ẩn/xóa bài viết, khóa tài khoản. Moderator liên kết phần báo cáo; Admin liên kết ẩn/xóa và khóa tài khoản. Chú giải bên phải nói Moderator có thể ẩn/xóa, Admin khóa tài khoản nghiêm trọng.
- Sequence Like/Unlike và Comment là hai khung riêng. User → Web → API → DB; kết quả trở lại Web/User; sau đó có luồng realtime qua SignalR tới người online. Trong hình, mũi tên gửi SignalR có vẻ xuất phát vùng Database; văn bản trang 4 mô tả API là bên gọi SignalR. Giữ khác biệt để đối chiếu.
- Activity có bốn lane Người dùng, Hệ thống, Moderator, Admin. Nhánh không vi phạm đóng báo cáo; nhánh vi phạm đề xuất xử lý và đi qua Admin xác nhận/thực thi. Văn bản trang 5 chỉ yêu cầu chuyển Admin khi nghiêm trọng/cần khóa tài khoản, nên hai mô tả chưa hoàn toàn trùng nhau.

Ảnh tổng quan: `images/S05_page_001_embedded.png`.

## Trang PDF 2 - Phạm vi công việc tuần 1

Module 4 - Book Community & Social Interactions mở rộng website bán sách thành cộng đồng đọc sách: tương tác bài viết/review, theo dõi nhau, quản lý tiến trình đọc và báo cáo nội dung vi phạm.

| Nhóm | Chức năng chính | Actor |
|---|---|---|
| Tương tác mạng xã hội | Like/Unlike, Comment, Reply, Follow/Unfollow, xem profile | Customer/Reader |
| Tủ sách cá nhân | Want to Read, Currently Reading, Read | Customer/Reader |
| Reading List | Tạo danh sách, thêm/xóa sách, Public/Private | Customer/Reader |
| Moderation | Report, xem báo cáo, ẩn/xóa nội dung | Moderator |
| Quản trị nghiêm trọng | Khóa tài khoản, xác nhận xử lý | Admin |

### Business Rules

- Like: mỗi người chỉ có một trạng thái Like/Unlike cho một đối tượng tại một thời điểm; Like lần nữa có thể thành Unlike.
- Follow: không theo dõi chính mình; FollowerId != FolloweeId; quan hệ nên có Unique(FollowerId, FolloweeId).
- Review: mỗi người chỉ có một Review chính thức cho mỗi đầu sách và được sửa Review đó.
- Reading List Private: chỉ chủ sở hữu được xem và thêm/xóa sách trong danh sách riêng tư.
- Verified Purchase: huy hiệu chỉ xuất hiện khi người dùng có Order chứa sách ở trạng thái Completed.
- Moderator xử lý nội dung; Admin xử lý mức cao như khóa tài khoản.

## Trang PDF 3 - Use Case

### Actor

- Customer/Reader: xem nội dung, Like, Comment/Reply, Follow/Unfollow, quản lý tủ sách và Reading List.
- Moderator: tiếp nhận, xử lý báo cáo cộng đồng.
- Admin: xử lý trường hợp nghiêm trọng, gồm khóa tài khoản.

| Use Case | Mô tả | Điều kiện/Quy tắc |
|---|---|---|
| Xem bài viết/Review | Xem nội dung, tác giả, số Like, Comment | Nội dung còn được hiển thị |
| Like/Unlike | Thả/bỏ tim bài viết, review hoặc comment | Mỗi user có một trạng thái Like |
| Comment | Đăng bình luận | Nội dung hợp lệ, không vi phạm |
| Reply Comment | Trả lời comment cụ thể | Có ParentCommentId |
| Follow/Unfollow | Theo dõi/bỏ theo dõi user khác | Không Follow chính mình |
| Cập nhật trạng thái đọc | Want to Read / Reading / Read | Một user có trạng thái cho từng sách |
| Tạo Reading List | Bộ sưu tập sách theo chủ đề | Có tên; Public/Private |
| Thêm/Xóa sách | Quản lý sách trong Reading List | Private chỉ chủ sở hữu |
| Report | Báo cáo bài viết/comment | Chọn lý do và gửi |

### Quan hệ giữa use case (mức đề xuất của nguồn)

- Comment có thể include kiểm tra nội dung.
- Report include ghi nhận lý do và lưu báo cáo.
- Quản lý Reading List include thêm/xóa sách.
- Follow/Unfollow là hai hành vi thay đổi trạng thái cùng quan hệ.

### Luồng tủ sách cá nhân

Mở trang sách → chọn Want to Read / Currently Reading / Read → kiểm tra trạng thái hiện tại → lưu UserBookTracking → cập nhật số liệu tủ sách cá nhân → trả kết quả giao diện.

## Trang PDF 4 - Sequence Like/Comment + SignalR

### Thành phần

User/Reader; Web/App; API Backend; Database; SignalR Hub; Other Online Users.

### Luồng A - Like/Unlike

| Bước | Thành phần | Xử lý |
|---|---|---|
| 1 | User → Web | Click Like/Unlike |
| 2 | Web → API | Gửi request kèm UserId, TargetId, TargetType |
| 3 | API | Kiểm tra đăng nhập và quyền thao tác |
| 4 | API → DB | Tạo/xóa/cập nhật ReviewLike |
| 5 | DB → API | Trả kết quả và số Like mới |
| 6 | API → SignalR | Phát sự kiện LikeUpdated |
| 7 | SignalR → user khác | Cập nhật số Like/notification realtime |
| 8 | API → Web | Trả response để giao diện cập nhật |

UserId trong request là mô tả nguồn, không phải xác nhận cơ chế xác thực an toàn; nguồn chưa nói rõ cách ràng buộc UserId với tài khoản đăng nhập.

### Luồng B - Comment đa tầng

1. User nhập nội dung → Web gửi CreateComment.
2. API kiểm tra ParentCommentId nếu Reply, quyền và nội dung.
3. Lưu Comment với PostId/ReviewId, UserId, ParentCommentId.
4. API trả comment mới cho người gửi.
5. SignalR phát CommentCreated tới người theo dõi/đang xem nội dung.
6. UI cập nhật comment/reply không cần F5.

### Ý nghĩa SignalR theo nguồn

Kênh realtime giữa server/client; khi Like hoặc Comment được tạo, server đẩy sự kiện tới client liên quan để cập nhật số Like, comment và thông báo.

### Dữ liệu đề xuất trên trang 4

- ReviewLike: Id, UserId, ReviewId, CreatedAt.
- Comment: Id, UserId, ParentCommentId, ReviewId/PostId, Content, CreatedAt, Status.
- Notification: Id, UserId, Type, ReferenceId, IsRead, CreatedAt.

## Trang PDF 5 - Activity Report & Moderation

Lớp text PDF ở trang này bị chồng lặp. Bảng dưới được đọc lại từ ảnh trang để khôi phục nội dung hiển thị một lần, không thay đổi nghiệp vụ.

| Giai đoạn | Nội dung |
|---|---|
| 1. Phát hiện | Phát hiện bài viết/comment có spam, nội dung xấu, vi phạm hoặc spoiler |
| 2. Report | Người dùng nhấn Report, chọn lý do và gửi |
| 3. Ghi nhận | Lưu Report, liên kết nội dung và người báo cáo |
| 4. Phân loại | Chuyển báo cáo vào hàng chờ Moderation |
| 5. Moderator xem xét | Đọc nội dung, lý do và lịch sử liên quan |
| 6. Quyết định | Không vi phạm: đóng báo cáo; vi phạm: đề xuất ẩn/xóa |
| 7. Admin xử lý | Nếu nghiêm trọng hoặc cần khóa tài khoản: chuyển Admin xác nhận |
| 8. Kết quả | Cập nhật trạng thái, lưu lịch sử, thông báo kết quả cho người báo cáo |

### Trạng thái Report đề xuất

- Thông thường: Pending → Reviewing → Resolved / Rejected.
- Cần xử lý tài khoản: Pending → Reviewing → Escalated → AdminAction → Resolved.

### Quy tắc xử lý

- Moderator không tự khóa tài khoản nếu quyền này thuộc Admin.
- Mọi thao tác ẩn/xóa/khóa nên có Audit Log: người xử lý, thời gian, lý do.
- Không xóa vật lý ngay nếu cần lưu lịch sử; có thể dùng Soft Delete/Status.
- Nội dung ẩn không xuất hiện với người dùng thông thường nhưng vẫn giữ để kiểm duyệt.

## Trang PDF 6 - Thiết kế dữ liệu phục vụ Module 4

Bảng entity là **gợi ý của nguồn**, chưa phải schema đã chốt. Lớp text bị chồng lặp; đã đối chiếu ảnh để chép lại.

| Entity | Thuộc tính quan trọng | Quan hệ |
|---|---|---|
| BookReview | Id, UserId, BookId, Rating, Title, Content, VerifiedPurchase, Status | User 1-N Review; Book 1-N Review |
| Comment | Id, UserId, ReviewId/PostId, ParentCommentId, Content, Status | Tự liên kết ParentCommentId |
| ReviewLike | Id, UserId, ReviewId, CreatedAt | Unique(UserId, ReviewId) |
| UserFollow | FollowerId, FolloweeId, CreatedAt | Unique(FollowerId, FolloweeId) |
| UserBookTracking | UserId, BookId, Status, UpdatedAt | Unique(UserId, BookId) |
| ReadingList | Id, UserId, Name, IsPrivate, Description | User 1-N ReadingList |
| ReadingListItem | ReadingListId, BookId, AddedAt | Unique(ReadingListId, BookId) |
| Report | Id, ReporterId, TargetId, TargetType, Reason, Status, ModeratorId | Liên kết nội dung bị báo cáo |
| Notification | Id, UserId, Type, ReferenceId, IsRead, CreatedAt | Nhận sự kiện từ SignalR |

CreatedAt có trong Comment ở trang 4 nhưng không có trong danh sách Comment trên trang 6; giữ nguyên khác biệt.

### Checklist công việc tuần 1 (các ô nguồn đều chưa được đánh dấu)

- [ ] Kiểm tra Like/Unlike, Comment đa tầng, Follow/Unfollow.
- [ ] Kiểm tra Want to Read / Currently Reading / Read.
- [ ] Kiểm tra tạo Reading List và Public/Private.
- [ ] Kiểm tra Report và Moderator/Admin.
- [ ] Hoàn thành Use Case Module 4.
- [ ] Hoàn thành Sequence Like/Comment + SignalR.
- [ ] Hoàn thành Activity Report & Moderation.
- [ ] Đối chiếu Entity/Business Rule với đặc tả tổng thể.

### Kết quả đầu ra đề xuất

- 01 Use Case: Tương tác mạng xã hội + Tủ sách cá nhân + Reading List.
- 01 Sequence: Like/Unlike, Comment/Reply, SignalR notification.
- 01 Activity: Report → kiểm tra → Moderator → Admin → cập nhật kết quả.
- 01 bộ đặc tả nghiệp vụ và Business Rules làm cơ sở API/Database.

Ghi chú nguồn: tài liệu được xây dựng theo đặc tả Module 4 được cung cấp và có thể dùng làm khung hoàn thiện báo cáo/đồ án tuần 1.
