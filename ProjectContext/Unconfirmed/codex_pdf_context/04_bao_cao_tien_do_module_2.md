# S04 - Báo cáo tiến độ Module 2, tuần 3 và 4

- Mã nguồn: S04.
- PDF gốc: `Báo cáo tiến độ .NET.pdf`.
- Số trang PDF: 9.
- Đây là bản chuyển đổi nội dung nguồn, không phải quyết định thiết kế mới hoặc xác nhận code đang hoạt động.

## Lưu ý về giá trị bằng chứng

Các con số 100% và nhận định “hoàn thiện/tối ưu” là tuyên bố của báo cáo nguồn. Bản chuyển đổi không khảo sát repository, không chạy ứng dụng và không xác nhận các tuyên bố đó. Giá, số sách, thông tin cá nhân hiển thị là dữ liệu trong ảnh mẫu.

## Trang PDF 1

### Tuần 3 - Thông tin và kết quả được báo cáo

- Thành viên: Nguyễn Minh Thái.
- Phân hệ: Module 2 - Quản lý Danh mục & Sản phẩm Sách.
- Nhiệm vụ: Dựng trang menu chính, chi tiết sách và danh mục (bố cục hình ảnh theo cột).
- Mức độ hoàn thành tự báo cáo: 100%.

**1. Cơ sở dữ liệu & Entity**

- Thiết lập các Entity: Book, Category, Author, Publisher, BookAuthor, BookCategory.
- Cấu hình DbContext và khởi tạo Seed Data theo wireframe.

**2. Giao diện & Layout chung**

- Header tích hợp thanh tìm kiếm thông minh.
- Menu danh mục động và CSS đồng bộ cho phân hệ.

**3. Trang chủ & Menu chính**

- Dựng banner quảng cáo.

Ghi chú trích xuất: ký tự đầu tiêu đề có vẻ bị thiếu trong lớp text (“ÁO CÁO…”); không ảnh hưởng việc nhận diện đây là báo cáo tuần 3.

## Trang PDF 2

### Tuần 3 - Kết quả tiếp theo

- Trang chủ có kệ Sách bán chạy và Sách mới phát hành.

**4. Trang danh sách sách `/Books`**

- Lưới sách dạng 4 cột theo phần văn bản báo cáo.
- Bộ lọc: cây danh mục cha-con, khoảng giá, số sao đánh giá, tác giả, nhà xuất bản, tình trạng tồn kho.
- Sắp xếp sản phẩm.

**5. Trang chi tiết sách `/Books/Details`**

- Thông tin sách và bảng thông số kỹ thuật.
- Bộ chọn số lượng mua.
- Gợi ý sản phẩm cùng danh mục.

### Diễn giải ảnh chụp trang chủ

- Thương hiệu BookUs, thanh tìm kiếm theo tên sách/tác giả/ISBN; điều hướng Trang chủ, Danh mục, Giỏ hàng, Đăng nhập.
- Menu Công nghệ, Kinh tế, Kỹ năng sống, Thiếu nhi, Văn học.
- Banner “Tuần lễ sách mới”, khối quảng bá bên phải, bốn thẻ dịch vụ: giao hàng, thanh toán, tích điểm F-Point, đổi trả.
- Ảnh hiển thị các hàng thẻ sách theo 5 cột ở kích thước chụp này; mỗi thẻ có ảnh/placeholder, tên, tác giả, đánh giá, giá và nút thêm giỏ hoặc tạm hết hàng.
- Ảnh là bằng chứng giao diện trong báo cáo; chưa chứng minh backend hoặc toàn bộ chức năng đã chạy đúng.

Ảnh: `images/S04_page_002_embedded.png`.

## Trang PDF 3

### Tuần 3 - Danh mục

**6. Trang danh mục `/Categories`**

- Danh sách danh mục gốc.
- Tag danh mục con và số lượng sách tương ứng.

### Diễn giải ảnh trang chi tiết sách

- Sách mẫu: Đắc nhân tâm; tác giả Dale Carnegie; NXB Tổng hợp TP.HCM.
- Điểm 4,7 với 512 đánh giá; giá bán 88.000đ; giá gốc 110.000đ; giảm 20%; tồn kho 120 cuốn.
- Nút thêm giỏ, mua ngay, thêm vào tủ sách và Reading List.
- Ảnh chính và 4 thumbnail.
- Tabs: Mô tả, Thông tin chi tiết, Đánh giá (512).
- Thông số mẫu: ISBN 9786041234563; SKU KN-0001; năm xuất bản 2021; 320 trang; danh mục Kỹ năng sống.

Ảnh: `images/S04_page_003_embedded.png`.

## Trang PDF 4

### Trang chỉ chứa ảnh - Danh mục sách

- Header BookUs và ô tìm kiếm; điều hướng Trang chủ, Danh mục, Giỏ hàng, Đăng nhập.
- Breadcrumb Trang chủ / Danh mục sách.
- Thẻ danh mục: Công nghệ (1 đầu sách), Kinh tế (2 đầu sách), Kỹ năng sống (1 đầu sách), Thiếu nhi (1 đầu sách), Văn học (4 đầu sách).
- Kinh tế có tag Quản trị, Tài chính cá nhân; Văn học có Tiểu thuyết, Truyện ngắn.
- Nút “Xem tất cả sách”.
- Không có lớp text PDF trên trang này; nội dung trên được đọc từ ảnh.

Ảnh: `images/S04_page_004_embedded.png`.

## Trang PDF 5

### Tuần 4 - Quản trị sách

- Thành viên: Nguyễn Minh Thái.
- Phân hệ: Module 2 - Quản lý Danh mục & Sản phẩm Sách.
- Nhiệm vụ: Thêm/Sửa/Xóa sách và danh mục; tối ưu tìm kiếm, bộ lọc; thông tin chi tiết và tính điểm đánh giá.
- Mức độ hoàn thành tự báo cáo: 100%.

**1. Quản trị Sách `/Admin/Books`**

- Dashboard tổng số sách, hết hàng, sắp hết hàng, đã xóa mềm.
- Tìm theo tên sách, ISBN, SKU; lọc danh mục và tồn kho.
- Soft Delete: ẩn sách ở trang khách nhưng bảo toàn lịch sử đơn hàng; cho phép khôi phục hoặc xóa vĩnh viễn khi cần.

### Diễn giải ảnh

- Các thẻ thống kê: tổng đầu sách đang bán 8; hết hàng (kho = 0) 1; sắp hết (≤10 cuốn) 3; đã xóa mềm (ẩn) 1.
- Bảng có ID, sách, ISBN/SKU, giá bán/giá gốc, tồn kho, đánh giá, trạng thái, thao tác.
- Sách đang bán có Sửa/Ẩn; sách đã xóa mềm có Sửa/Hiện lại/Xóa.
- Có nút quản lý danh mục và thêm sách mới.
- Có hàng “Hướng dẫn sinh tồn”, tồn 8, giá 50.000đ/51.000đ; đây là dữ liệu mẫu khác wireframe S06.

Ảnh: `images/S04_page_005_embedded.png`.

## Trang PDF 6

### Tuần 4 - Thêm và sửa sách

**2. `/Admin/Books/Create` và `/Edit`**

- Validation: ISBN/SKU duy nhất; giá bán ≤ giá bìa.
- BookAuthor và BookCategory là quan hệ nhiều-nhiều; một sách có thể có nhiều tác giả và danh mục; cập nhật lại liên kết khi sửa.
- Xem trước ảnh bìa ngay khi tải ảnh lên.

## Trang PDF 7

### Tuần 4 - Quản trị danh mục

**3. `/Admin/Categories`**

- Cây phân cấp cha-con, kèm số sách liên kết.
- Thêm mới và cập nhật danh mục.

### Diễn giải ảnh form thêm sách

- Tên sách; ISBN; SKU; tóm tắt/mô tả.
- Tác giả và danh mục là danh sách checkbox cho phép chọn nhiều; nhà xuất bản là ô chọn.
- Giá bìa, giá bán, tồn kho; số trang và năm xuất bản.
- Ảnh bìa là ô URL ảnh và khung xem trước; chú thích đường dẫn ảnh cục bộ hoặc URL ngoài.
- Nhãn ISBN trong ảnh ghi 10-13 chữ số, duy nhất toàn hệ thống.
- Ghi chú nghiệp vụ: ISBN/SKU không trùng; giá bán ≤ giá bìa; tồn kho = 0 tự động khóa nút thêm vào giỏ.
- Có nút Hủy và Tạo sách.

Ảnh: `images/S04_page_007_embedded.png`.

## Trang PDF 8

### Tuần 4 - Ràng buộc danh mục và đánh giá

- Chặn xóa danh mục đang chứa sách hoặc có danh mục con.

**4. Điểm đánh giá & Tìm kiếm**

- Tối ưu truy vấn LINQ cho tìm kiếm và lọc đa tiêu chí.
- BookService tự tính AverageRating và ReviewCount, sẵn sàng nối Module 4.

### Diễn giải ảnh quản trị danh mục

- Bảng cây Parent-Child có ID, tên danh mục, cấp bậc, số đầu sách, thao tác Sửa/Xóa.
- Công nghệ 1; Kinh tế 2 với con Quản trị 1 và Tài chính cá nhân 1; Kỹ năng sống 1; Thiếu nhi 1; Văn học 4 với Tiểu thuyết 4 và Truyện ngắn 0.
- Form thêm: tên danh mục bắt buộc; chọn danh mục cha hoặc “Không có (Làm danh mục gốc)”; Lưu danh mục; Đặt lại.
- Ghi chú trên ảnh: không xóa danh mục đang có sách hoặc có danh mục con.

Ảnh: `images/S04_page_008_embedded.png`.

## Trang PDF 9

### Trang chỉ chứa ảnh - Kết quả tìm kiếm

- Header BookUs, từ khóa “Mắt biếc”.
- Breadcrumb Trang chủ / Sách / Kết quả: “Mắt biếc”.
- Một kết quả, sắp xếp Phổ biến nhất.
- Thẻ Mắt biếc, Nguyễn Nhật Ánh, giá 93.000đ, giá gốc 110.000đ, giảm 15%, nút Thêm vào giỏ.
- Sidebar có danh mục cha-con, khoảng giá, đánh giá, tác giả và phần đầu nhà xuất bản.
- Không có lớp text PDF; nội dung trên được đọc từ ảnh.

Ảnh: `images/S04_page_009_embedded.png`.
