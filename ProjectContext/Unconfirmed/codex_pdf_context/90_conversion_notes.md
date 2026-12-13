# Ghi chú chuyển đổi và điểm cần đối chiếu

## Cách sử dụng

Đây là nhận xét khi đối chiếu các PDF, không phải yêu cầu mới hoặc kết luận rằng một nguồn sai. Người dùng cần chỉ rõ tài liệu nào đã nộp/không được đổi. Không có căn cứ xác định file “cứng” chỉ từ tên các file nhận được.

## Điểm khác nhau giữa các nguồn

| Mã | Vấn đề | Nguồn | Điều đã quan sát |
|---|---|---|---|
| C01 | Tên hệ thống | S04; S05; S06 | BookUs, FAHAHA, BOOKSTORE cùng xuất hiện; chưa chốt thương hiệu |
| C02 | Ranking List / Reading List | S01 p1; S05 p2-3; S06 màn hình 3 | S01 ghi Ranking List; các nguồn sau ghi Reading List; chưa coi là một khái niệm |
| C03 | Quyền kiểm duyệt | S01 p1; S03 p1; S05 p1,2,5 | S01 chỉ có Admin; S03 có Moderator; S05 tách Moderator/Admin |
| C04 | Include/extend lạ | S01 p1 | React include sửa hồ sơ; trao huy hiệu extend xóa nội dung; giữ nguyên và cần xác nhận |
| C05 | Nhánh không vi phạm | S03 p1 | Không thấy nối từ đóng báo cáo tới thông báo/kết thúc; không tự thêm |
| C06 | Khi nào Admin duyệt | S05 p1 hình; S05 p5 văn bản | Hình cho nhánh vi phạm đi qua Admin; văn bản giới hạn nghiêm trọng/cần khóa tài khoản |
| C07 | Thứ tự realtime và response | S02 p1; S05 p1 hình,p4 | S02 gửi notification trước response; S05 có luồng/khung thể hiện khác; không chốt thứ tự chung |
| C08 | Notification khi offline | S02 p1; S05 p4 | S02 yêu cầu lưu/gửi khi online lại; S05 tập trung user đang online, chưa nêu cơ chế bù |
| C09 | Target Like | S05 p2-4,p6 | Nghiệp vụ gồm bài viết/review/comment; schema gợi ý ReviewLike chỉ có ReviewId |
| C10 | Entity bài viết và thời gian comment | S05 p4,p6 | Comment nhắc ReviewId/PostId, nhưng bảng không có Post entity; CreatedAt xuất hiện ở p4, thiếu ở p6 |
| C11 | ISBN | S04 p7 ảnh; S06 màn hình 8 | S04 ghi 10-13 chữ số; S06 ghi 13 chữ số |
| C12 | Ảnh bìa | S04 p6 văn bản,p7 ảnh; S06 màn hình 8 | Văn bản nói upload/live preview; ảnh báo cáo dùng URL; wireframe dùng kéo thả/upload |
| C13 | Số cột lưới | S04 p2 văn bản/ảnh; S06 màn hình 1-2 | Văn bản danh sách nói 4 cột; ảnh trang chủ S04 là 5; wireframe S06 là 3. Khác màn hình/khổ ảnh, chưa chắc là xung đột bắt buộc |
| C14 | Đếm sách/sắp hết | S04 p5; S06 màn hình 7 | S04 sắp hết 3, có thêm sách Hướng dẫn sinh tồn; S06 sắp hết 2. S06 hiển thị tổng 8 nhưng bảng 9 dòng, trong đó 1 xóa mềm |
| C15 | Quy tắc hủy | S07 p1; S06 màn hình 6 | S07 có yêu cầu hủy qua Admin duyệt; S06 chỉ minh họa đơn đang giao không thể hủy, chưa nêu đầy đủ chính sách |
| C16 | Bán tại quầy | S07 p1; S06 | S07 có cashier/mua trực tiếp/thẻ thành viên; S06 không có màn hình POS tương ứng |
| C17 | Điểm tích lũy | S07 p1; S06 màn hình 5; S05 p2 | S07 nhắc cộng điểm sau thanh toán; S06 ghi sau hoàn thành. S05 Completed là điều kiện Verified Purchase, không đồng nghĩa quy tắc tích điểm |

## Lỗi trích xuất và giới hạn quan sát

- Tổng cộng 7 PDF, 20 trang PDF; S06 có 9 khung màn hình trong 1 trang.
- S07 và S04 trang 4,9 không có lớp text; đã đọc ảnh và viết mô tả.
- S05 trang 5,6 có chữ/bảng chồng lặp trong lớp text; bản chuẩn hóa chép một lần theo ảnh. Bản raw giữ lỗi gốc để đối chiếu.
- S06 khổ ngang cực rộng: nếu trích theo hàng toàn trang thì nội dung các màn hình bị trộn. Đã chia 9 khung và ghi rõ phần chữ tràn giữa khung Admin quản lý sách và thêm sách.
- Các đường không nhãn, đoạn nối thiếu, chữ bị che không được bổ sung bằng suy đoán.
- Bản chuyển đổi không kiểm tra repository, không xác nhận 100% hoàn thành, không chốt kiến trúc hoặc quyền mới.
- Giá, ISBN, tên, số điện thoại, địa chỉ, số điểm và số lượt đánh giá là nội dung dữ liệu mẫu của nguồn; chưa phải dữ liệu seed được phê duyệt.

## Bản raw và ảnh

- `raw_text/`: text trích từ PDF theo từng trang, bỏ khoảng trắng thừa nhưng giữ nội dung lỗi/chồng lặp.
- `images/`: ảnh sơ đồ, screenshot nhúng trong báo cáo và 9 ảnh cắt màn hình S06.
- `manifest.json`: tên nguồn, số trang, SHA-256, file chuyển đổi và đối chiếu trang.
