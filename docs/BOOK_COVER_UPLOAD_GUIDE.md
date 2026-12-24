# Hướng dẫn thay ảnh bìa thật cho sách BookUs

Hướng dẫn dùng giao diện hiện tại để thay từng ảnh placeholder bằng ảnh sách thật. Không cần sửa code, chạy SQL, seed hoặc migrate. 
Khi bấm lưu, thông tin ảnh của sách trong database đang chạy sẽ được cập nhật; vì vậy cần chọn đúng môi trường trước khi làm.

## Bước 1 — Chạy với database sách của nhóm

1. Nếu đã mở Sandbox, nhấp đúp `Stop-Sandbox.bat` ở root repository và đợi dừng thành công.
2. Mở solution BookUs trong Visual Studio.
3. Chuột phải Solution → **Properties → Startup Project → Multiple startup projects**. Tên mục có thể khác nhẹ giữa các phiên bản Visual Studio.
4. Đặt `BookUs.Api` và `BookUs.Frontend` thành **Start**; đặt project Razor cũ `BookUs` thành **None**.
5. Chạy hai project với profile `https`, nhấn **F5**.
6. Mở `https://localhost:7486/Books`.

Đường chạy đúng: Frontend cổng **7486** → Backend cổng **7286** → database **`BookUs_Demo`**. Theo lần xác minh ngày 23/12/2026, DB có 57 sách, catalog công khai hiển thị 56 sách.

Nếu chỉ thấy “Sach thu thanh toan Sandbox A/B”, dừng lại và kiểm tra bước khởi động. Hai chế độ dùng chung cổng Frontend 7486; địa chỉ trình duyệt giống nhau không chứng minh đã chọn đúng database. Không chạy `Start-Sandbox.bat` trong quá trình thay ảnh cho dữ liệu nhóm.

Xem thêm [báo cáo xác minh database](DATABASE_ROUTING_VERIFICATION.md).

## Bước 2 — Chọn một sách để làm thử

1. Đăng nhập bằng tài khoản có permission **`Catalog.Manage`**. Hệ thống kiểm tra permission, không bắt buộc tên role phải là Admin.
2. Mở **Quản lý sách**, hoặc truy cập `https://localhost:7486/Admin/Books`.
3. Chọn **Sửa** ở một sách đang dùng ảnh placeholder.
4. Ghi lại ID sách trên liên kết sửa, tên sách, tác giả, ISBN nếu có và giá trị đang nằm trong ô **URL Ảnh bìa**.
5. Chưa thay đổi các trường khác. Giữ tab này để đối chiếu khi tìm ảnh.

Nên hoàn thành một sách trước, kiểm tra thành công rồi mới làm các sách còn lại.

## Bước 3 — Tìm và tải đúng ảnh bìa

1. Tìm bằng ISBN nếu sách có ISBN; nếu không, tìm theo **tên sách + tác giả + nhà xuất bản + ảnh bìa**.
2. Đối chiếu ảnh với dữ liệu sách: tên, tác giả, bản dịch/ấn bản, nhà xuất bản. Một tác phẩm có thể có nhiều bìa khác nhau.
3. Ưu tiên ảnh bạn tự chụp hoặc ảnh được nhà xuất bản/đơn vị sở hữu cho phép sử dụng. Ghi lại trang nguồn để nhóm có thể đối chiếu.
4. Mở ảnh đầy đủ rồi lưu về máy; tránh lưu thumbnail quá nhỏ hoặc ảnh có khung quảng cáo.
5. Đảm bảo file là **JPG, JPEG, PNG hoặc WebP**, dung lượng **không quá 5 MB**. Không nhận SVG, GIF, AVIF hoặc PDF ở luồng upload hiện tại.
6. Nếu cần đổi định dạng, mở ảnh bằng công cụ chỉnh ảnh rồi xuất sang JPG/PNG. Chỉ đổi đuôi tên file không chuyển đổi nội dung và sẽ bị Backend từ chối.

Gợi ý để ảnh trông rõ trên catalog: ảnh dọc, bìa trước, không méo, chiều rộng khoảng 600 px trở lên nếu có nguồn phù hợp. Đây là gợi ý chất lượng, không phải điều kiện validation bắt buộc của hệ thống.

Tạo một thư mục trên máy để lưu ảnh gốc, ví dụ `BookUs-Covers`, và đặt tên dễ nhận diện: `id-12-ten-sach.jpg` (thay 12 bằng ID thực tế). Thư mục này không bắt buộc nằm trong repository.

## Bước 4 — Upload và lưu ảnh

1. Quay lại trang **Sửa sách** đã mở ở bước 2.
2. Tại khu vực **Ảnh bìa sách**, chọn **Chọn ảnh từ máy**.
3. Chọn file vừa tải; kiểm tra ảnh xem trước có đúng sách không.
4. Giữ nguyên ô **URL Ảnh bìa** hiện tại khi dùng upload; không cần dán đường dẫn máy tính hoặc URL trang bán sách vào ô này.
5. Nếu chọn nhầm, bấm **Bỏ ảnh vừa chọn** rồi chọn lại.
6. Kiểm tra tên sách, giá, trạng thái cho phép bán và các trường khác vẫn giữ nguyên.
7. Bấm nút lưu của biểu mẫu và chờ trang tải xong.

Frontend sẽ gửi dữ liệu qua API. Ảnh được upload bằng `POST /api/admin/books/{id}/cover`, Backend kiểm tra quyền, dung lượng và nội dung định dạng trước khi cập nhật `CoverImageUrl`.

Ảnh mới được lưu với tên riêng dạng `/images/books/upload-<mã-ngẫu-nhiên>.jpg` (đuôi phụ thuộc file). Không cần tự ghi đè ảnh placeholder cũ hoặc sửa database bằng tay.

## Bước 5 — Xác nhận đã lưu thật

Ảnh xem trước trước khi lưu chỉ là file cục bộ trên trình duyệt; cần thực hiện đủ các kiểm tra sau:

1. Mở lại trang **Sửa** của chính sách đó.
2. Kiểm tra ô **URL Ảnh bìa** đã đổi sang đường dẫn `/images/books/upload-...` và ảnh vẫn hiển thị.
3. Mở catalog `/Books`, tìm sách vừa sửa và xem ảnh trên thẻ sách.
4. Mở trang chi tiết sách để kiểm tra ảnh lớn.
5. Tải lại trang bằng **Ctrl+F5** nếu còn thấy ảnh cũ.
6. Kiểm tra tên, giá và thông tin sách vẫn đúng. Không cần đặt hàng để kiểm tra ảnh.

Nếu sách đang ẩn khỏi catalog, kiểm tra ở trang quản lý; không tự bật bán hoặc khôi phục sách chỉ để xem ảnh công khai.

## Bước 6 — Làm lần lượt cho toàn bộ catalog

Sau khi sách đầu tiên đã lưu đúng, lặp lại bước 2–5. Có thể dùng bảng theo dõi riêng như sau; đây là bảng thủ công, không phải file import được hệ thống tự đọc:

| ID thực tế | Tên sách | ISBN / ấn bản | File ảnh | Trang nguồn | URL bìa cũ | Đã upload | Đã kiểm tra catalog/chi tiết |
|---|---|---|---|---|---|---|---|
| Điền từ trang sửa | Điền từ BookUs | Nếu có | Tên file | Link trang nguồn | Sao chép trước khi sửa | Có/Chưa | Có/Chưa |

Với sách chưa tìm được đúng bìa, ghi “Chờ xác minh” và giữ ảnh hiện tại. Không chọn bừa ảnh của tác phẩm hoặc ấn bản khác để đủ số lượng.

## Xử lý lỗi thường gặp

| Hiện tượng | Cách xử lý |
|---|---|
| Chỉ thấy hai sách Sandbox | Dừng Sandbox, chạy lại API 7286 và Frontend bằng Visual Studio theo bước 1. |
| Không vào được Quản lý sách hoặc bị từ chối | Kiểm tra tài khoản có `Catalog.Manage`; nhờ người có quyền quản trị cấp đúng quyền, không tự sửa DB. |
| Báo quá dung lượng | Xuất/nén ảnh xuống tối đa 5 MB rồi chọn lại file. |
| Báo nội dung file không đúng định dạng | Mở và xuất lại ảnh thành JPG/PNG/WebP thực sự; không chỉ đổi tên đuôi. |
| “Thông tin đã lưu; ảnh chưa lưu…” | Thông tin sách và ảnh được gửi qua các request riêng. Đọc lỗi ảnh, chọn lại file và lưu lại; chưa đánh dấu hoàn tất. |
| Biểu mẫu có lỗi validation | Xem thông báo; nếu trang tải lại sau lỗi, cần chọn lại file. Không thay giá hoặc ISBN tùy tiện để vượt validation. |
| Xem trước đúng nhưng mở lại vẫn ảnh cũ | Kiểm tra đã bấm lưu và có lỗi upload không; làm lại bước 5. |
| Hiện “Chưa có ảnh bìa” | Kiểm tra Backend còn chạy và URL ảnh. Với đường dẫn `/images/books/...`, mở `https://localhost:7286/images/books/...` bằng đường dẫn thực tế để kiểm tra. |
| Đã upload nhầm bìa | Upload lại ảnh đúng cho cùng sách. Nếu muốn quay lại ảnh cũ, điền URL bìa cũ đã ghi lại vào ô URL, không chọn file mới, rồi lưu; cách này cần file ảnh cũ vẫn tồn tại. |

Nếu vẫn lỗi, ghi lại ID sách, thông báo lỗi và thao tác đã làm để kiểm tra tiếp. Không chia sẻ token đăng nhập, password hoặc cấu hình secret.

## Giữ ảnh khi bàn giao cho thành viên khác

- Trong cấu hình chạy thường hiện tại, Backend mặc định dùng kho ảnh chung `wwwroot/images/books` tại root repository nếu thư mục `wwwroot` tồn tại. Cấu hình `Media:RootPath` có thể thay vị trí này; Sandbox có kho ảnh riêng trong artifacts.
- Ảnh nằm trên filesystem, còn liên kết ảnh nằm trong database. Để máy khác hiển thị giống máy bạn, cần bàn giao cả **file ảnh** và **dữ liệu liên kết tương ứng** theo phương án đồng bộ DB của nhóm.
- Commit source hoặc gửi thư mục ảnh riêng không tự cập nhật `CoverImageUrl` trong database máy khác. Không copy/reset DB của thành viên khác để xử lý việc này.
- Giữ bản ảnh gốc và bảng đối chiếu. Không xóa thư mục ảnh, chạy lại script tạo placeholder hoặc seed lại catalog sau khi đã thay bìa.

## Checklist kết thúc

- [ ] Đang dùng dữ liệu nhóm `BookUs_Demo`, không phải Sandbox.
- [ ] Đã đối chiếu đúng tên sách, tác giả và ấn bản/ISBN nếu có.
- [ ] File JPG/PNG/WebP hợp lệ, tối đa 5 MB.
- [ ] Đã lưu, mở lại trang sửa và kiểm tra URL ảnh mới.
- [ ] Đã kiểm tra catalog và trang chi tiết đối với sách công khai.
- [ ] Không vô tình đổi giá, tồn kho hoặc trạng thái bán.
- [ ] Đã giữ nguồn ảnh, ảnh gốc và ghi nhận những sách còn chờ xác minh.

Hướng dẫn được đối chiếu với `Frontend/Pages/Admin/Books/Edit.cshtml`, `Edit.cshtml.cs`, `Create.cshtml.cs` (shared form/upload), `Backend/Controllers/CatalogController.cs`, `Services/CatalogManagementService.cs`, `Services/BookCoverUpload.cs` và cấu hình media trong `Backend/Program.cs`.
