# S06 - Giao diện Book Shop: 9 màn hình

- Mã nguồn: S06.
- PDF gốc: `Giao diện Book Shop.pdf`.
- Số trang PDF: 1.
- Đây là bản chuyển đổi nội dung nguồn, không phải quyết định thiết kế mới hoặc xác nhận code đang hoạt động.

## Trang PDF 1 - Cách đọc bản thiết kế

PDF chỉ có 1 trang khổ rất rộng (9284 × 3907 đơn vị PDF), ghép 9 màn hình từ trái sang phải. Bản này chia theo màn hình, không coi chúng là 9 trang PDF.

Đây là wireframe/UI mẫu. Nút, chữ, số, giá và trạng thái trên ảnh không chứng minh chức năng đã được lập trình hoặc quy tắc đã chốt. Không suy ra công thức tích điểm/giảm giá chỉ từ dữ liệu mẫu.

### Thành phần chung phía khách

- Thương hiệu BOOKSTORE; ô tìm kiếm theo tên sách, tác giả, ISBN.
- Icon theo dõi đơn/gói hàng, giỏ hàng có badge 3, tài khoản Thái, hạng Bạc, 1.250 F-Point.
- Menu Tất cả sách, Văn học, Kinh tế, Kỹ năng sống, Thiếu nhi, Công nghệ.
- Footer: Nhà sách trực tuyến & cộng đồng đọc sách; Chính sách đổi trả; Phương thức vận chuyển; VNPAY/COD; email hotro@bookstore.vn; số liên hệ mẫu 1900 1234.
- Hộp “Sơ đồ màn hình” xuất hiện như lớp nổi trong các màn hình xuất PDF; chưa xác định là chức năng sản phẩm hay tiện ích của bản wireframe.

## Màn hình 1 - Trang chủ (trang PDF 1, khung trái thứ 1)

- Banner carousel “Tuần lễ sách mới”; tháng 10; mã FAHASA20; giảm đến 30% cho hơn 500 đầu sách văn học; nút Mua ngay.
- Bốn thẻ dịch vụ: giao hàng toàn quốc, miễn phí đơn từ 250.000đ; VNPAY hoặc COD; tích F-Point nâng hạng; đổi trả 7 ngày cho sách lỗi in ấn.
- Hai kệ: Sách bán chạy; Mới phát hành; có Xem tất cả.
- Mỗi thẻ sách: ảnh bìa/placeholder, tên, tác giả, sao và số đánh giá, giá bán/giá gốc, nhãn giảm giá; nút Thêm vào giỏ hoặc Tạm hết hàng.
- Khổ xuất hiện tại hiển thị lưới 3 cột; không coi đây là số cột bắt buộc cho mọi độ rộng.

Ảnh: `images/S06_screen_01.png`.

## Màn hình 2 - Danh sách và bộ lọc (trang PDF 1, khung thứ 2)

- Breadcrumb Trang chủ / Danh sách sách.
- Danh mục cha-con: Văn học → Tiểu thuyết, Truyện ngắn; Kinh tế → Quản trị, Tài chính cá nhân; Kỹ năng sống; Thiếu nhi; Công nghệ.
- Khoảng giá Từ/Đến, nhãn “Lọc theo SalePrice”.
- Đánh giá: Tất cả, từ 4.5 sao, từ 4 sao, từ 3 sao.
- Checkbox tác giả: Nguyễn Nhật Ánh, Paulo Coelho, Dale Carnegie, Morgan Housel, Haruki Murakami, Robert C. Martin, Tô Hoài.
- Checkbox NXB: Trẻ, Hội Nhà Văn, Tổng hợp TP.HCM, Kim Đồng, Lao Động.
- Checkbox Chỉ hiện sách còn hàng; Xóa lọc.
- Tiêu đề Tất cả sách, 8 đầu sách, dropdown Phổ biến nhất.
- 8 thẻ sách; phân trang lùi/1/2/3/tiến.
- Chưa có danh sách đầy đủ các lựa chọn sắp xếp ngoài giá trị đang hiển thị.

Ảnh: `images/S06_screen_02.png`.

## Màn hình 3 - Chi tiết sách và review (trang PDF 1, khung thứ 3)

- Sách “Cho tôi xin một vé đi tuổi thơ”; Nguyễn Nhật Ánh; NXB Trẻ; tag Văn học/Tiểu thuyết.
- Ảnh chính và 4 ảnh nhỏ.
- Giá bán 76.000đ, gốc 95.000đ; điểm 4.6 với 128 đánh giá; tồn 42 cuốn.
- Bộ chọn số lượng trừ/1/cộng; Thêm vào giỏ hàng; Mua ngay.
- Tủ sách của tôi: dropdown Thêm vào tủ sách; Thêm vào Reading List.
- Tabs Mô tả / Thông tin chi tiết / Đánh giá (128). Nội dung đầy đủ của hai tab chưa chọn không hiện trong nguồn này.
- Tổng quan đánh giá: 5 sao 62%, 4 sao 24%, 3 sao 9%, 2 sao 3%, 1 sao 2%.
- Form review: chọn sao, nội dung cảm nhận, nút Đăng review; dòng thông báo đã mua và review có nhãn “Đã mua sách”.
- Review Minh Anh ngày 12/09/2026 có nhãn đã mua, nội dung nhớ tuổi thơ/văn phong nhẹ nhàng, 24 Like và 2 bình luận; reply Hoàng Long rồi Minh Anh tạo hai cấp hiển thị.
- Review Thu Trang ngày 02/09/2026, nội dung sách hay nhưng ngắn/bìa đẹp/giao nhanh, 8 Like và 0 bình luận.
- Mỗi review có Báo cáo.
- Sách cùng danh mục: Nhà giả kim (hết hàng), Rừng Na Uy, Mắt biếc.

Ảnh: `images/S06_screen_03.png`.

## Màn hình 4 - Giỏ hàng (trang PDF 1, khung thứ 4)

- Stepper: 1 Giỏ hàng → 2 Giao hàng & Thanh toán → 3 Hoàn tất.
- Tiêu đề “Giỏ hàng (2 sản phẩm)” là hai dòng hàng; tổng số cuốn trong ví dụ là 3.
- Cột Sản phẩm / Đơn giá / Số lượng / Thành tiền; mỗi dòng có tăng/giảm số lượng và icon xóa.

| Sản phẩm | SKU | Đơn giá | Giá gốc | Số lượng | Thành tiền |
|---|---|---:|---:|---:|---:|
| Cho tôi xin một vé đi tuổi thơ | VH-0001 | 76.000đ | 95.000đ | 1 | 76.000đ |
| Tâm lý học về tiền | KT-0001 | 151.000đ | 189.000đ | 2 | 302.000đ |

- Tạm tính/Tổng cộng 378.000đ; vận chuyển tính ở bước sau.
- Tiến hành đặt hàng; Tiếp tục mua sắm.

Ảnh: `images/S06_screen_04.png`.

## Màn hình 5 - Giao hàng và thanh toán (trang PDF 1, khung thứ 5)

- Stepper ở bước 2, bước giỏ hàng đã hoàn tất.
- Chọn địa chỉ trong hai địa chỉ mẫu của Nguyễn Văn Thái; có nhãn Mặc định, địa chỉ Công ty và Thêm địa chỉ mới.
- Thanh toán: COD hoặc Ví VNPAY / Thẻ ATM / QR (chuyển tới cổng VNPAY).
- Danh sách sản phẩm như giỏ hàng: 76.000đ × 1; 151.000đ × 2.
- Mã khuyến mãi với placeholder FAHASA20; nút Áp dụng.
- Tạm tính 378.000đ; phí vận chuyển miễn phí; giảm giá -0đ; tổng thanh toán 378.000đ.
- Dòng “+37 F-Point sau khi đơn hoàn thành”. Không tự suy ra công thức điểm từ một ví dụ.
- Nút Đặt hàng.

Ảnh: `images/S06_screen_05.png`.

## Màn hình 6 - Đơn hàng của tôi và chi tiết (trang PDF 1, khung thứ 6)

- Tabs Tất cả / Chờ xác nhận / Đang xử lý / Đang giao / Hoàn thành / Đã hủy.
- Đơn DH20260926-0016: Clean Code; 26/09/2026 19:22; 272.000đ; Đang giao.
- Đơn DH20260915-0012: Cho tôi xin một vé đi tuổi thơ, Đắc nhân tâm, Dế Mèn phiêu lưu ký; 15/09/2026 08:47; 232.000đ; Hoàn thành.
- Chi tiết đơn đang giao có timeline Chờ xác nhận → Đang xử lý → Đang giao → Hoàn thành.
- Địa chỉ người nhận, phương thức VNPAY, trạng thái thanh toán Success.
- Clean Code 272.000đ × 1; vận chuyển 0đ; giảm giá -0đ; tổng 272.000đ.
- Thông báo “Đơn hàng không thể hủy ở trạng thái hiện tại.” Nguồn không nêu đầy đủ các trạng thái được phép hủy.

Ảnh: `images/S06_screen_06.png`.

## Màn hình 7 - Admin quản lý sách (trang PDF 1, khung thứ 7)

- Sidebar ADMIN: Quản lý sách, Quản lý đơn hàng, Danh mục, Tác giả/NXB, Khuyến mãi, Kiểm duyệt; Về trang cửa hàng. Một số mục được vẽ mờ; không suy ra quy tắc phân quyền từ màu mờ.
- Thêm sách mới.
- Thống kê mẫu: tổng đầu sách 8; hết hàng 1; sắp hết (≤10) 2; đã xóa mềm 1.
- Tìm tên/ISBN/SKU; dropdown tất cả danh mục, tất cả trạng thái.
- Các cột text có trong PDF: sách, ISBN/SKU, giá bán/giá gốc, tồn kho, đánh giá, trạng thái, thao tác.
- Một số cột phía phải vượt khung của màn hình và tràn sang vùng màn hình thêm sách trong PDF gốc. Không diễn giải vùng tràn này là trường của form thêm sách.
- Dòng cuối: Hiển thị 9/9 sách; Trang 1/1. Tổng 8 trên thẻ không được tự đổi thành 9, vì chưa có định nghĩa bộ đếm.

### Dữ liệu sách mẫu đọc được từ bảng và các thẻ liên quan

| Tên | Tác giả | ISBN | SKU | Giá bán | Giá gốc | Tồn | Điểm | Lượt review |
|---|---|---|---|---:|---:|---:|---:|---:|
| Cho tôi xin một vé đi tuổi thơ | Nguyễn Nhật Ánh | 9786041234561 | VH-0001 | 76.000 | 95.000 | 42 | 4.6 | 128 |
| Nhà giả kim | Paulo Coelho | 9786041234562 | VH-0002 | 69.000 | 89.000 | 0 | 4.8 | 342 |
| Đắc nhân tâm | Dale Carnegie | 9786041234563 | KN-0001 | 88.000 | 110.000 | 120 | 4.7 | 512 |
| Tâm lý học về tiền | Morgan Housel | 9786041234564 | KT-0001 | 151.000 | 189.000 | 8 | 4.5 | 96 |
| Rừng Na Uy | Haruki Murakami | 9786041234565 | VH-0003 | 145.000 | 145.000 | 25 | 4.3 | 210 |
| Clean Code | Robert C. Martin | 9786041234566 | CN-0001 | 272.000 | 320.000 | 15 | 4.9 | 74 |
| Dế Mèn phiêu lưu ký | Tô Hoài | 9786041234567 | TN-0001 | 48.000 | 60.000 | 60 | 4.7 | 188 |
| Mắt biếc | Nguyễn Nhật Ánh | 9786041234568 | VH-0004 | 93.000 | 110.000 | 3 | 4.4 | 156 |
| Quản trị bằng mục tiêu (bản cũ) | Morgan Housel | 9786041234569 | KT-0002 | 99.000 | 130.000 | 0 | 3.9 | 12 |

Dòng Nhà giả kim có trạng thái Hết hàng; Quản trị bằng mục tiêu có Đã xóa mềm; các dòng còn lại Đang bán. Đơn vị giá trong bảng là đồng. Đây là dữ liệu mockup, không phải seed data đã phê duyệt.

Ảnh: `images/S06_screen_07.png`. Xem thêm raw text để giữ các nhãn cột bị tràn.

## Màn hình 8 - Admin thêm sách (trang PDF 1, khung thứ 8)

- Quay lại danh sách; Hủy; Tạo sách.
- Thông tin cơ bản: Tên sách bắt buộc; ISBN bắt buộc, nhãn “13 chữ số, không trùng”; SKU bắt buộc, mã kho nội bộ không trùng; Mô tả.
- Phân loại (quan hệ nhiều-nhiều): Tác giả, Danh mục, Nhà xuất bản đều có dấu bắt buộc. UI đang là dropdown; nguồn không mô tả rõ cách chọn nhiều trong dropdown.
- Giá gốc, giá bán, tồn kho bắt buộc; số trang, năm xuất bản.
- Ảnh bìa: kéo thả và Tải ảnh lên.
- Chỉ số tự động chỉ đọc: AverageRating “—”; ReviewCount 0; trạng thái Đang bán; nhãn “cập nhật khi khách viết Review”.
- Một số chữ “Trạng thái/Thao tác/Đang bán/Hết hàng/Đã xóa mềm” ở sát mép trái vùng khung này thực chất là cột tràn của bảng quản lý sách bên trái, không phải trạng thái mặc định mới của form.

Ảnh: `images/S06_screen_08.png`.

## Màn hình 9 - Admin đơn hàng (trang PDF 1, khung thứ 9)

- Tabs và số đếm: Tất cả 7; Chờ xác nhận 1; Đang xử lý 1; Đang giao 2; Hoàn thành 2; Đã hủy 1.
- Tìm theo mã đơn, tên hoặc SĐT khách hàng.
- Bảng: Mã đơn, Khách hàng, Ngày đặt, Tổng tiền, Thanh toán, Trạng thái.

| Mã đơn | Khách hàng | Thời gian | Tổng | Phương thức | Payment | Đơn hàng |
|---|---|---|---:|---|---|---|
| DH20260926-0016 | Nguyễn Văn Thái | 26/09/2026 19:22 | 272.000đ | VNPAY | Success | Đang giao |
| DH20260915-0012 | Nguyễn Văn Thái | 15/09/2026 08:47 | 232.000đ | COD | Success | Hoàn thành |
| DH20261002-0021 | Trần Thị Mai | 02/10/2026 09:14 | 184.000đ | COD | Pending | Chờ xác nhận |
| DH20261001-0020 | Lê Quốc Huy | 01/10/2026 20:41 | 252.000đ | VNPAY | Success | Đang xử lý |
| DH20260930-0019 | Phạm Ngọc Hân | 30/09/2026 15:02 | 322.000đ | COD | Pending | Đang giao |
| DH20260928-0018 | Võ Minh Tuấn | 28/09/2026 11:30 | 116.000đ | VNPAY | Success | Hoàn thành |
| DH20260927-0017 | Đặng Thu Hà | 27/09/2026 08:05 | 165.000đ | VNPAY | Failed | Đã hủy |

- Chi tiết đơn #10016, mã DH20260926-0016; đang giao; timeline như phía khách.
- Địa chỉ người nhận; VNPAY, Payment: Success; Clean Code × 1; vận chuyển/giảm giá 0; tổng 272.000đ.
- Nút cập nhật “Chuyển sang Hoàn thành”.
- Sidebar bị đặt thấp giữa trang trong bản xuất; giữ ảnh tham chiếu, không suy ra bố cục này là chủ ý thiết kế.
- Số điện thoại/địa chỉ mẫu được giữ trong raw text, không cần xem chúng là dữ liệu thật để triển khai.

Ảnh: `images/S06_screen_09.png`.
