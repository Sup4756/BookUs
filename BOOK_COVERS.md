# Bổ sung ảnh bìa sách BookUs

## Khóa đối chiếu và hiện trạng

[BOOK_COVER_MAPPING.csv](BOOK_COVER_MAPPING.csv) là danh sách đối chiếu, **không phải file ứng dụng tự import**.
Mỗi dòng ứng với một sách seed; khóa chính để đối chiếu là **StableKeySKU** (Books.SKU), không phải thứ tự dòng hoặc riêng tên sách.
SeedBookId giữ nhãn ID 1–9 của seed cũ. Book.Id trong database mới có thể khác sau khi dùng identity; không dùng số nhãn này để cập nhật nhầm bản ghi.
Seed hiện được định nghĩa trong [Data/SeedCatalog.cs](Data/SeedCatalog.cs); đường dẫn ứng dụng vẫn lưu ở **Books.CoverImageUrl**.

Tại lần khảo sát 14/12/2026: cả 9 file bên dưới đều chưa có. Chưa tải ảnh bên ngoài, chưa tạo bìa thay thế.
Cập nhật 15/12/2026: commit 214f3d3 của team đã bổ sung đủ 9 file tại đúng đường dẫn mapping, header khớp JPEG. Chưa có nguồn ảnh và chưa xác minh ấn bản; CSV chuyển sang “cần xác minh đúng phiên bản”. Catalog demo có thêm 48 ảnh WebP do team cung cấp, độc lập với 9 dòng CSV này.
Bản fallback chỉ hiển thị chữ “Chưa có ảnh bìa”, không phải ảnh bìa giả.
Khi có ảnh, sửa Status và SourceImageUrl trong CSV để nhóm theo dõi; ứng dụng đọc file ảnh/DB, không đọc trạng thái CSV.

## Cần tìm bìa nào

Các thông tin tác giả/NXB/năm/trang là **thông tin đang có trong seed**, chưa phải kết quả kiểm chứng thư mục sách.
Cùng tên sách có nhiều phiên bản/bìa; cần đối chiếu ISBN thật của ấn bản, tác giả/dịch giả, NXB, năm và số trang trước khi chọn.
Nếu thông tin seed không khớp sách thật, ghi “cần xác minh đúng phiên bản”; đừng chọn một ảnh giống tên rồi coi là đúng.

| SeedBookId | SKU ổn định | Sách / tác giả trong seed | NXB / năm / trang trong seed | ISBN hiện tại | File cần bổ sung |
|---|---|---|---|---|---|
| 1 | VH-0001 | Cho tôi xin một vé đi tuổi thơ — Nguyễn Nhật Ánh | NXB Trẻ / 2023 / 220 | Chưa có ISBN hợp lệ | `ve-di-tuoi-tho.jpg` |
| 2 | VH-0002 | Nhà giả kim — Paulo Coelho | NXB Hội Nhà Văn / 2022 / 228 | Chưa có ISBN hợp lệ | `nha-gia-kim.jpg` |
| 3 | KN-0001 | Đắc nhân tâm — Dale Carnegie | NXB Tổng hợp TP.HCM / 2021 / 320 | Chưa có ISBN hợp lệ | `dac-nhan-tam.jpg` |
| 4 | KT-0001 | Tâm lý học về tiền — Morgan Housel | NXB Lao Động / 2023 / 300 | Chưa có ISBN hợp lệ | `tam-ly-hoc-ve-tien.jpg` |
| 5 | VH-0003 | Rừng Na Uy — Haruki Murakami | NXB Hội Nhà Văn / 2020 / 556 | Chưa có ISBN hợp lệ | `rung-na-uy.jpg` |
| 6 | CN-0001 | Clean Code — Robert C. Martin | NXB Lao Động / 2022 / 464 | Chưa có ISBN hợp lệ | `clean-code.jpg` |
| 7 | TN-0001 | Dế Mèn phiêu lưu ký — Tô Hoài | NXB Kim Đồng / 2021 / 144 | 9786041234567 — chỉ đúng checksum, chưa xác minh ấn bản | `de-men-phieu-luu-ky.jpg` |
| 8 | VH-0004 | Mắt biếc — Nguyễn Nhật Ánh | NXB Trẻ / 2019 / 300 | Chưa có ISBN hợp lệ | `mat-biec.jpg` |
| 9 | KT-0002 | Quản trị bằng mục tiêu (bản cũ) — Morgan Housel | NXB Lao Động / 2015 / 260 | Chưa có ISBN hợp lệ | `default.jpg` |

Tám ISBN seed cũ sai checksum đã được bỏ khỏi giá trị ISBN dùng cho seed mới, không tự thay bằng số khác.
CSV giữ chúng ở cột **LegacySeedISBN_Unverified** chỉ để truy vết; không dùng cột đó làm căn cứ tìm bìa.
ISBN còn lại của TN-0001 chỉ vượt kiểm tra định dạng/checksum, **chưa chứng minh nó được cấp cho Dế Mèn phiên bản này**.
Thông tin “Quản trị bằng mục tiêu (bản cũ)”/tác giả/NXB đặc biệt cần xác minh; sách này đang bị ẩn nên không xuất hiện ở catalog công khai.
`default.jpg` hiện được gán riêng cho SKU KT-0002; không dùng nó làm ảnh mặc định của cả hệ thống.

## Tải ảnh xong làm gì

1. Tìm dòng theo SKU; xác minh đúng sách/ấn bản. Ghi URL trang nguồn ảnh vào SourceImageUrl; không điền URL suy đoán.
2. Ảnh theo mapping hiện tại phải là **JPEG thật**. Chuyển đổi sang JPEG nếu ảnh nguồn là PNG/WebP/AVIF; không chỉ đổi đuôi.
3. Đổi tên chính xác theo RequiredFileName; đặt vào `wwwroot/images/books/`. Ví dụ VH-0001 → `wwwroot/images/books/ve-di-tuoi-tho.jpg`.
4. Giữ nguyên URL `/images/books/ve-di-tuoi-tho.jpg` trong bản ghi Books.CoverImageUrl. Khi đúng tên/đường dẫn, **chỉ thêm file là đủ**; không cần sửa seed, chạy migration hoặc xóa DB.
5. Đổi trạng thái CSV sang “đã có ảnh” sau khi đã xem đúng trên giao diện; dùng “cần xác minh đúng phiên bản” nếu còn nghi ngờ ấn bản.

Tất cả URL và đường dẫn repo cần bổ sung đều có sẵn trong CSV. URL bắt đầu `/images/...`; file vật lý bắt đầu `wwwroot/images/...`.
Tên file không dấu, chữ thường; giữ đúng chữ hoa/thường để còn dùng được khi chuyển môi trường.
Không cần dịch vụ lưu trữ hoặc bảng quản lý bìa mới.

## Nếu giữ định dạng khác hoặc đổi tên file

Có thể dùng JPEG (.jpg/.jpeg), PNG hoặc WebP ở thư mục này.
Ví dụ giữ PNG thật cho VH-0001:

- File vật lý: `wwwroot/images/books/ve-di-tuoi-tho.png`.
- URL trong Books.CoverImageUrl: `/images/books/ve-di-tuoi-tho.png`.
- Sửa ba cột URL/path/filename và RequiredImageFormat tương ứng trong CSV.
- Sửa CoverFile của đúng SKU trong SeedCatalog để database tạo mới về sau dùng cùng tên.
- Với **bản ghi đã tồn tại**, vào Admin → Quản lý sách, tìm SKU VH-0001 → Sửa → URL ảnh bìa, đổi URL và Lưu. Các SKU khác cũng làm tương tự.

**Seed không ghi đè đường dẫn ảnh của bản ghi đã có.** Chỉ sửa seed rồi chạy lại sẽ không đổi CoverImageUrl trong DB hiện tại.
Có thể xem lại bản ghi bằng truy vấn chỉ đọc `SELECT Id, SKU, Title, CoverImageUrl FROM Books WHERE SKU = N'VH-0001';` trên đúng DB đang chạy.
Nếu cần cập nhật bằng SQL, dùng câu lệnh tham số hóa và điều kiện SKU duy nhất trong transaction; UI quản trị là cách ưu tiên.
Không hardcode Book.Id = 1 vì ID có thể khác giữa các database; không cập nhật chỉ theo Title.

Đổi tên ảnh là thay tài nguyên, **không phải lý do xóa/recreate DB**. Migration cho Identity/đơn hàng là công việc nâng schema riêng, xem [IMPLEMENTATION_NOTES.md](IMPLEMENTATION_NOTES.md).

## Kiểm tra trên giao diện

1. Giữ/chạy đúng project và database bạn đang kiểm tra. Mở URL ảnh trực tiếp trên cùng origin, ví dụ `https://localhost:<cổng>/images/books/ve-di-tuoi-tho.jpg`.
2. Kiểm tra trình duyệt hiển thị ảnh, HTTP 200 và Content-Type đúng định dạng; file 200 nhưng không giải mã được có thể vẫn sai định dạng.
3. Mở danh sách sách, trang chi tiết và trang quản trị của cùng SKU. Mở form Sửa để xem URL đang lưu; đối chiếu CSV.
4. Nếu chưa thấy: kiểm tra thư mục, tên/đuôi file thật, URL trong DB và sách có bị ẩn/ngừng bán không. Kiểm tra Network: 404 thường do sai đường dẫn; lỗi giải mã thường do dữ liệu/định dạng file.
5. Reload trang, Ctrl+F5 hoặc tắt cache trong DevTools nếu vừa thay nội dung cùng tên file. Thẻ ảnh có version theo file khi render lại; server cũng phục vụ file mới từ wwwroot sau build.
6. Khi publish sang nơi khác, phải đưa cả file mới vào gói triển khai hoặc thư mục wwwroot thực tế; file vừa copy ở máy phát triển không tự sang máy demo.

Đối với ảnh trong form tạo/sửa, thay URL để xem preview; ảnh thiếu/hỏng phải trả về thông báo dự phòng.
Không thấy KT-0002 ở danh mục công khai là đúng trạng thái ẩn hiện tại; kiểm tra nó bằng tài khoản Admin, không tự bật bán chỉ để kiểm ảnh.

## Cập nhật bản ghi cũ và ISBN

Với DB đã có sách: thay ảnh chỉ cần file đúng URL hoặc cập nhật CoverImageUrl qua UI như trên.
Bản vá ISBN seed không tự chạy lúc mở app. Khi người dùng chủ động chạy khởi tạo/seed trên schema phù hợp, seed chỉ bỏ giá trị ISBN lỗi còn khớp chính xác SKU + fixture cũ, giữ ISBN/URL đã được người dùng sửa.
Nếu chỉ muốn sửa ảnh, không chạy khởi tạo/seed cho việc này.

