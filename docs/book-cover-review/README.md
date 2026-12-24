# Duyệt ảnh bìa catalog BookUs — 24/12/2026

## File để sử dụng

- [BOOK_COVER_REVIEW.csv](../../BOOK_COVER_REVIEW.csv): toàn bộ 57 sách, đúng 7 cột được yêu cầu. UTF-8 có BOM để Excel hiển thị tiếng Việt; ISBN được giữ nguyên từ DB, ISBN rỗng vẫn để rỗng.
- [Contact sheet PDF — 3 trang](BOOK_COVER_CONTACT_SHEETS.pdf): 20 + 20 + 17 sách; mỗi ảnh có BookId, tên sách, SKU và nhãn phân loại. Sách đang ẩn được đánh dấu.
- [Contact sheet HTML đầy đủ](BOOK_COVER_CONTACT_SHEETS.html): có thể nhấp đúp mở bằng Edge/Chrome, không cần chạy ứng dụng. Ảnh được nhúng trong file, không gọi Backend hoặc tải ảnh Internet.
- PNG từng trang: [1](CONTACT_SHEET_01.png), [2](CONTACT_SHEET_02.png), [3](CONTACT_SHEET_03.png).
- [Chi tiết đối chiếu](BOOK_COVER_REVIEW_DETAILS.csv): bổ sung SKU, lý do phân loại, trạng thái mapping, nguồn ảnh nếu có, trạng thái ẩn/bán, năm/trang, kích thước ảnh và SHA-256. Không phải file import.

Đây là snapshot phục vụ tìm kiếm và duyệt ảnh, **không có cơ chế tự import hoặc cập nhật database**. Không sửa file mapping gốc trong lượt xuất này.

## Nguồn dữ liệu và phạm vi

Truy vấn SELECT trực tiếp database SQL Server LocalDB **`BookUs_Demo`**, lúc **09:32:25 ngày 24/12/2026 (UTC+7)**. Đọc `Books`, `BookAuthors`, `Authors`, `Publishers`; không dùng API catalog vì API công khai loại sách đang ẩn. Một dòng cho mỗi sách, nhiều tác giả nếu có được ghép bằng dấu `; `.

Có **57 sách**, gồm **56 sách công khai và 1 sách đang ẩn**: BookId 9, SKU `KT-0002`, “Quản trị bằng mục tiêu (bản cũ)”. Giữ nguyên ID, tên sách, ISBN và đường dẫn ảnh từ database; không tự thay ISBN bằng giá trị trong tài liệu.

Đã đối chiếu:

1. [BOOK_COVER_MAPPING.csv](../../BOOK_COVER_MAPPING.csv): 9 dòng, ghép bằng `StableKeySKU` với `Books.SKU`, không dùng số dòng hoặc `SeedBookId` làm khóa.
2. [BOOK_COVERS.md](../../BOOK_COVERS.md): quy tắc mapping, trạng thái nguồn ảnh và cảnh báo ISBN/ấn bản.
3. [Data/SeedCatalog.cs](../../Data/SeedCatalog.cs): 9 fixture seed.
4. [Data/DemoSeed.cs](../../Data/DemoSeed.cs) và [scripts/generate_demo_covers.py](../../scripts/generate_demo_covers.py): 48 sách demo và template bìa mẫu. Chỉ đọc, không chạy seed hoặc generator ghi ảnh.
5. [Hướng dẫn upload](../BOOK_COVER_UPLOAD_GUIDE.md) và ghi chú handoff hiện có để phân biệt CSV đối chiếu với cơ chế upload thực tế.

Chín sách ghép theo SKU đều khớp tên, tác giả, ISBN hiện tại, NXB, năm, số trang và đường dẫn ảnh mapping. 48 sách còn lại không có dòng trong mapping gốc; không tự thêm chúng vào mapping.

## Ý nghĩa CoverStatus và kết quả

| CoverStatus | Cách hiểu trong lượt duyệt này | Số sách |
|---|---|---:|
| Valid | Có đủ bằng chứng ảnh đúng sách/ấn bản; file mở được đơn thuần chưa đủ | 0 |
| Placeholder | Bìa mẫu, xác nhận bằng xem ảnh và đối chiếu template hiện có | 49 |
| Missing | Không có đường dẫn/file hoặc ảnh không giải mã được | 0 |
| SuspectedWrong | Có ảnh nhưng thiếu bằng chứng xác minh đúng ấn bản; không khẳng định chắc chắn sai | 8 |

- **BookId 9–57**: 49 ảnh placeholder. BookId 9 dùng `default.jpg`; BookId 10–57 dùng `demo-0001.webp` đến `demo-0048.webp`. Đã xem đủ ba contact sheet, các ảnh này có footer “BOOKUS / SÁCH MẪU”.
- **BookId 1–8**: ảnh minh họa có tên/tác giả phù hợp để nhận diện sơ bộ; mapping hiện ghi “cần xác minh đúng phiên bản”, không có `SourceImageUrl`. Chưa có bằng chứng đối chiếu bìa của ấn bản thật nên giữ `SuspectedWrong`, không tự chuyển `Valid`.
- Cả **57/57 ảnh giải mã thành công** bằng trình duyệt; không tải ảnh mới hoặc sửa nội dung ảnh gốc. Contact sheet chỉ thu nhỏ ảnh để trình bày.

Không dùng tên file hoặc việc HTTP trả 200 để kết luận ảnh đúng ấn bản. Trong trường hợp này, phân loại placeholder đã được kiểm tra trực quan, không chỉ dựa vào tên `demo-*`/`default`.

## Lưu ý trước khi tìm ảnh thật

**48 sách SKU `DEMO-0001`–`DEMO-0048` là dữ liệu mô phỏng**, không phải danh mục 48 ấn bản thật đã được xác minh. `Data/DemoSeed.cs` tạo ISBN theo công thức và mô tả rõ thông tin xuất bản/ISBN là mô phỏng. ISBN có checksum hợp lệ không chứng minh số đó được cấp cho sách trong dòng CSV. Không nên kỳ vọng tìm được bìa thật chỉ bằng ISBN hoặc tên của những dòng demo này.

CSV hiện có **49 ISBN được điền và 8 ISBN rỗng**. Trong 49 ISBN được điền, 48 thuộc dữ liệu demo nói trên; ISBN còn lại của “Dế Mèn phiêu lưu ký” cũng được tài liệu mapping ghi là chưa xác minh ấn bản. Không lấy cột `LegacySeedISBN_Unverified` làm ISBN tìm kiếm chính thức.

Khi duyệt:

1. Mở PDF/HTML và lọc CSV theo `CoverStatus` hoặc BookId.
2. Với BookId 1–8, tìm bìa theo tên/tác giả/NXB và xác minh ấn bản, ghi lại trang nguồn.
3. Với 48 sách demo, cần nhóm quyết định sẽ tiếp tục dùng dữ liệu mô phỏng hay thay bằng thông tin sách thật trước khi chọn bìa. Lượt này chưa thực hiện việc thay dữ liệu.
4. Giữ BookId 9 ở trạng thái ẩn hiện tại; không bật bán chỉ để duyệt ảnh.
5. Ghi quyết định và nguồn ảnh vào một bản làm việc riêng; không coi thay đổi CSV này là đã thay ảnh trong ứng dụng.

## Bằng chứng bảo toàn và giới hạn

- SQL dùng trong xuất catalog chỉ gồm SELECT, connection khai báo `ApplicationIntent=ReadOnly`; không khởi động ứng dụng, migration hoặc seed.
- Fingerprint giá trị toàn bộ hàng/ID và schema của **42 bảng DB chính** khớp trước/sau lượt xuất.
- SHA-256 của ảnh gốc dưới `wwwroot/images`, mapping và tài liệu bìa gốc giữ nguyên.
- CSV đã đọc lại để đối chiếu đủ 57 ID và từng trường được chọn với kết quả SELECT.
- Contact sheet kiểm tra đủ 57 ảnh mở được, không tràn hoặc cắt phần tên, PDF gồm 3 trang; đã xem trực quan cả ba PNG.
- Bằng chứng kỹ thuật nội bộ nằm trong `artifacts/book-cover-review-20261224/` (Git ignored), không chứa secret trong các file bàn giao.

Chưa tra cứu Internet để xác minh bản quyền, nguồn ảnh hoặc ấn bản; vì vậy chưa có dòng nào đạt `Valid`. Không sửa database, ảnh gốc, source ứng dụng hoặc AI. Không stage, commit hay push.
