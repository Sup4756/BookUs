# Module 3 – Kịch bản demo đặt hàng COD

**Thời lượng:** ~12 phút (8 phút luồng chính + 4 phút các ca lỗi). **Người demo:** 1 người thao tác, 1 người nói (hoặc tự nói).
**Phạm vi:** giỏ hàng → đặt hàng COD → lịch sử đơn → hủy đơn theo trạng thái (+ voucher, + phía quản trị xử lý đơn).

---

## 0. Chuẩn bị (làm trước giờ demo, ~3 phút)

| # | Việc | Lệnh / cách làm | Kết quả mong đợi |
|---|---|---|---|
| 1 | Chạy test tự động | `dotnet test` trong thư mục `BookUs-master` | Tất cả test **xanh** (76 phương thức kiểm thử) |
| 2 | Xóa CSDL cũ để dữ liệu demo sạch | Xóa `bookus.db`, `bookus.db-shm`, `bookus.db-wal` (nếu có) | — |
| 3 | Chạy web | `dotnet run` → mở `http://localhost:5144` | Trang chủ hiện bình thường, mục **Sách** có dữ liệu mẫu |
| 4 | Dùng **cửa sổ ẩn danh** (hoặc xóa cookie `bookus_cid`) | — | Giỏ & lịch sử đơn trống = khách mới |
| 5 | Mở sẵn tab thứ hai: `http://localhost:5144/Admin/Orders` | — | Dành cho vai nhân viên cửa hàng |

> **Vì sao dùng ẩn danh:** hệ thống chưa có đăng nhập (Module 1) nên giỏ và đơn gắn với cookie `bookus_cid` của trình duyệt.
> Cửa sổ ẩn danh khác = khách khác (cũng là cách chứng minh "khách A không xem được đơn của khách B").

**Dữ liệu mẫu dùng trong demo** (tự tạo khi chạy lần đầu):

| Sách | Giá bán | Tồn kho | Dùng để |
|---|---|---|---|
| Cho tôi xin một vé đi tuổi thơ | 76.000đ | 42 | Luồng chính |
| Đắc nhân tâm | 88.000đ | 120 | Luồng chính |
| Mắt biếc | 93.000đ | **3** | Ca vượt tồn kho |
| Nhà giả kim | 69.000đ | **0** | Ca hết hàng |
| Clean Code | 272.000đ | 15 | Ca voucher đơn lớn |

Phí giao hàng **25.000đ**, **miễn phí** khi tạm tính ≥ **300.000đ**.
Voucher: `WELCOME10` (−10%, tối đa 50.000đ) · `GIAM20K` (−20.000đ, đơn ≥ 150.000đ) · `BOOKUS50K` (−50.000đ, đơn ≥ 400.000đ) · `HETHAN` (hết hạn) · `HETLUOT` (hết lượt).

---

## 1. Luồng chính: xem sách → giỏ → COD → lịch sử đơn (≈ 8 phút)

### Bước 1 – Xem sách và thêm vào giỏ
1. Vào **Sách** (`/Books`). Chỉ ra: sách còn hàng có nút **🛒 Thêm vào giỏ**; *Nhà giả kim* hiện **Hết hàng** và nút bị khóa.
2. Mở *Cho tôi xin một vé đi tuổi thơ* → chọn số lượng **2** → **Thêm vào giỏ**.
   → Thông báo xanh: `Đã thêm 2 cuốn “Cho tôi xin một vé đi tuổi thơ” vào giỏ hàng.` Biểu tượng giỏ trên đầu trang hiện **badge 2**.
3. Quay lại danh sách, bấm **Thêm vào giỏ** ngay trên thẻ *Đắc nhân tâm* (1 cuốn). Trang vẫn ở lại danh sách; badge thành **3**.

### Bước 2 – Giỏ hàng: sửa / xóa / tổng tiền
4. Bấm biểu tượng 🛒 → trang **Giỏ hàng** hiện 2 dòng.
   - Tạm tính **240.000đ** · Phí giao hàng **25.000đ** · Tổng **265.000đ**.
   - Gợi ý: `🚚 Mua thêm 60.000đ để được miễn phí giao hàng.`
   - Dòng chữ cố định: `💵 Thanh toán khi nhận hàng (COD)`.
5. Bấm **+** ở *Đắc nhân tâm* (1 → 2). Tạm tính **328.000đ** ≥ 300.000đ ⇒ phí giao hàng đổi thành **Miễn phí**, tổng **328.000đ**.
6. **Nói:** "Mọi con số đều do server tính; công thức: *Tổng = Tạm tính − Giảm giá + Phí giao hàng*."

### Bước 3 – Voucher
7. Nhập `giam20k` (cố tình chữ thường) → **Áp dụng**.
   → `Đã áp dụng mã GIAM20K: giảm 20.000đ.` Dòng giảm giá **−20.000đ**, tổng còn **308.000đ**.

### Bước 4 – Đặt hàng COD
8. Bấm **Tiến hành đặt hàng →**. Trang **Đặt hàng** có 3 khối:
   - **Thông tin người nhận** (họ tên, SĐT, email tùy chọn).
   - **Địa chỉ giao hàng** (Tỉnh/TP, Quận/Huyện, Phường/Xã, Số nhà – tên đường, ghi chú).
   - **Phương thức thanh toán**: **💵 Thanh toán khi nhận hàng (COD)** đã chọn sẵn; "Chuyển khoản / Ví điện tử" ghi *Sắp ra mắt* và bị khóa.
9. Điền: `Nguyễn Văn An` · `0912345678` · `TP. Hồ Chí Minh` · `Quận 1` · `Phường Bến Nghé` · `12 Nguyễn Huệ` · ghi chú `Gọi trước khi giao`.
10. Cột bên phải ghi `Bạn sẽ thanh toán 308.000đ khi nhận hàng.` → bấm **Đặt hàng (COD)**.
11. Màn **Đặt hàng thành công!** hiện **mã đơn** dạng `BUyyyyMMdd-XXXXX`, số tiền phải trả, SĐT sẽ được gọi xác nhận, và toàn bộ chi tiết đơn. **Ghi lại mã đơn** để các bước sau.

### Bước 5 – Lịch sử đơn
12. Bấm **Lịch sử đơn hàng** (hoặc 📦 *Đơn hàng* ở đầu trang).
    - Có đúng 1 đơn, badge **Chờ xác nhận**, dòng `Thanh toán khi nhận hàng (COD) · Chưa thanh toán`, tổng **308.000đ**.
    - Giỏ hàng giờ **trống** (`Giỏ hàng của bạn đang trống`) và badge giỏ biến mất.
13. Bấm **Xem chi tiết**: thanh tiến trình (Đặt hàng → Đã xác nhận → Đang giao → Đã giao & thu tiền COD), người nhận, địa chỉ, sản phẩm, voucher `GIAM20K`, tổng.

### Bước 6 – Phía cửa hàng xử lý đơn (tab Admin)
14. Tab Admin → `/Admin/Orders` → mở đơn vừa tạo (tìm theo mã). Bấm lần lượt:
    **✔ Xác nhận đơn** → **🚚 Giao cho đơn vị vận chuyển** → **✅ Đã giao & thu tiền COD** (hộp thoại hỏi xác nhận thu 308.000đ).
15. Quay lại tab khách, tải lại chi tiết đơn: trạng thái **Đã giao**, thanh toán chuyển thành **Đã thanh toán** (COD thu tiền khi giao), có mốc giờ ở từng bước.
    Khối cuối trang ghi: `Đơn đã giao thành công và đã thanh toán, nên không thể hủy.`

---

## 2. Các ca lỗi & hủy đơn theo trạng thái (≈ 4 phút)

> Làm ngay sau luồng chính, trong cùng cửa sổ khách. Mỗi ca ghi sẵn **thao tác → thông báo kỳ vọng**.

| Ca | Thao tác | Kết quả kỳ vọng |
|---|---|---|
| **Giỏ trống** | Gõ thẳng `/Checkout` trên thanh địa chỉ khi giỏ trống | Bị chuyển về **Giỏ hàng** + `Giỏ hàng đang trống – hãy chọn sách trước khi đặt hàng.` |
| **Hết hàng** | Mở *Nhà giả kim* | Nút "Thêm vào giỏ"/"Mua ngay" bị khóa, nhãn **Hết hàng** |
| **Vượt tồn kho (thêm)** | Thêm *Mắt biếc* ×3; sau đó thêm ×1 nữa | `Giỏ của bạn đã có 3 cuốn “Mắt biếc” – bằng số lượng còn trong kho (3).` |
| **Vượt tồn kho (sửa)** | Trong giỏ, gõ số lượng `5` cho *Mắt biếc* (Enter) | `Kho chỉ còn 3 cuốn “Mắt biếc”, không thể đặt 5 cuốn.` Nút **+** tự khóa khi đã bằng tồn kho |
| **Tồn kho giảm sau khi đã thêm** | Admin → Quản lý sách → Sửa *Mắt biếc* → tồn = 1. Quay lại giỏ | Dòng *Mắt biếc* viền cảnh báo `Chỉ còn 1 cuốn trong kho – vui lòng giảm số lượng.`; nút **Tiến hành đặt hàng** bị khóa |
| **Thiếu thông tin nhận hàng** | Ở trang Đặt hàng để trống mọi ô → **Đặt hàng (COD)** | Lỗi đỏ dưới từng ô: `Vui lòng nhập họ tên người nhận.`, `Vui lòng nhập số điện thoại.`, `Vui lòng nhập Tỉnh / Thành phố.`… **không** tạo đơn |
| **SĐT sai** | Nhập `0123456789` (đầu 01 không phải di động VN) | `Số điện thoại không hợp lệ. Nhập 10 số, bắt đầu bằng 03, 05, 07, 08 hoặc 09.` |
| **Voucher sai** | `HETHAN` / `HETLUOT` / `ABC` / `BOOKUS50K` khi tạm tính < 400.000đ | `Mã giảm giá đã hết hạn.` / `Mã giảm giá đã hết lượt sử dụng.` / `Mã giảm giá không tồn tại hoặc đã ngừng áp dụng.` / `Đơn tối thiểu 400.000đ mới được dùng mã BOOKUS50K.` |
| **Bấm đặt 2 lần** | Đặt hàng rồi bấm Back và gửi lại | Chỉ có 1 đơn trong lịch sử; lần 2 bị chặn vì giỏ đã trống |

### Hủy đơn theo đúng trạng thái
Đặt một đơn mới (ví dụ 1 cuốn *Đắc nhân tâm* = 88.000 + 25.000 = **113.000đ**), rồi:

| Trạng thái đơn | Khách thấy gì ở trang chi tiết | Kết quả |
|---|---|---|
| **Chờ xác nhận** | Khối **Hủy đơn hàng** có ô *Lý do hủy* + nút **Hủy đơn hàng** | Bấm hủy → `Đã hủy đơn BU…`; badge **Đã hủy**; **kho được hoàn lại**; voucher (nếu có) được hoàn lượt |
| **Đã xác nhận** (admin vừa bấm ✔) | `Không thể tự hủy đơn` – "Đơn đang ở trạng thái “Đã xác nhận” nên bạn không thể tự hủy…" | Không có nút hủy; cố gửi lệnh hủy thẳng lên server vẫn bị chặn |
| **Đang giao / Đã giao** | Như trên / `Đơn hàng đã hoàn tất` | Không thể hủy |
| **Đã hủy** | `Đơn hàng đã hủy` – hủy "theo yêu cầu của bạn" hoặc "bởi cửa hàng" | Lọc **Đã hủy** ở lịch sử đơn thấy đơn này |

Điểm nhấn: kiểm tra trạng thái được làm **ở server** (`OrderStatusRules`), giao diện chỉ phản ánh lại – nên không "lách" được bằng cách sửa HTML.

---

## 3. Kịch bản trình bày Module 3 (gợi ý 5 slide / ~4 phút nói)

1. **Mục tiêu & phạm vi** – Module 3 = *Giỏ hàng · Đặt hàng COD · Lịch sử đơn · Voucher*. Ghi rõ: chưa có đăng nhập (Module 1) nên tạm dùng cookie `bookus_cid` để gắn giỏ/đơn; khi có tài khoản thì thêm `UserId`.
2. **Luồng người dùng** – sơ đồ một dòng:
   `Xem sách → Thêm giỏ → Giỏ hàng → Đặt hàng (COD) → Thành công → Lịch sử đơn → Chi tiết / Hủy`
3. **Thiết kế dữ liệu & công thức tiền** – 5 bảng `Cart, CartItem, Order, OrderItem, Voucher`; đơn lưu "ảnh chụp" tên/giá lúc đặt (đổi giá sau không ảnh hưởng đơn cũ); `Tổng = Tạm tính − Giảm giá + Phí giao hàng`, miễn ship từ 300.000đ.
4. **Các lớp bảo vệ** – giỏ trống · vượt tồn kho · thiếu thông tin nhận hàng · lệch tổng tiền (client vs server) · đặt 2 lần · 2 người mua cuốn cuối · hủy sai trạng thái · xem đơn người khác. Mỗi mục đều có test tự động (xem `Module3_KiemThu.md`).
5. **Demo trực tiếp + kết quả kiểm thử** – chạy mục 1 & 2 của tài liệu này; kết thúc bằng màn hình `dotnet test` xanh.

**Câu hỏi thường gặp & trả lời ngắn:**
- *Vì sao trừ kho ngay khi đặt?* Để hai khách không cùng mua cuốn cuối; hủy đơn thì hoàn kho. Việc trừ kho là một câu lệnh `UPDATE … WHERE tồn ≥ số lượng` trong một transaction.
- *Voucher là bắt buộc?* Làm sẵn nhưng có công tắc `Shop:EnableVoucher` trong `appsettings.json`; đặt `false` thì ô nhập mã biến mất và mã không được áp.
- *Sao chưa có thanh toán online?* Phạm vi Module 3 chỉ COD; giao diện đã để chỗ "Chuyển khoản / Ví điện tử – sắp ra mắt".

---

## 4. Phương án dự phòng khi demo
- **Web không lên / lỗi CSDL:** xóa `bookus.db*` rồi `dotnet run` lại (CSDL cũ từ trước Module 3 chưa có bảng giỏ/đơn).
- **Đã demo xong muốn làm lại từ đầu:** mở cửa sổ ẩn danh mới (khách mới) – kho sách vẫn là trạng thái sau lần demo trước; xóa `bookus.db*` để reset hoàn toàn.
- **Mạng/ảnh bìa không tải:** giao diện tự hiện biểu tượng 📖 thay ảnh, không ảnh hưởng demo.
