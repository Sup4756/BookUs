# Xác minh database và checkpoint tích hợp — 2026-12-23

## Kết luận

Cấu hình chạy thường và Sandbox đang tách đúng database. Không sửa cấu hình, không migrate/seed/reset hoặc chuyển dữ liệu trong lượt kiểm tra này.

| Cách chạy | Frontend | Backend | Database thực tế | Sách |
|---|---|---|---|---|
| Project độc lập, profile `https` / Development tương ứng Visual Studio | `https://localhost:7486` | `https://localhost:7286` | `BookUs_Demo` | 57 trong DB; 56 trả về catalog công khai |
| `Start-Sandbox.bat` / launcher `-Mode All` | `https://localhost:7486` | `https://localhost:7296` | `BookUs_VnpaySandbox_20261222_222428` | 2 sách mẫu Sandbox |

Một sách của DB chính bị ẩn khỏi catalog công khai; chênh lệch 57/56 không phải mất dữ liệu. Hai sách Sandbox là “Sach thu thanh toan Sandbox A” và “Sach thu thanh toan Sandbox B”.

Hai chế độ dùng cùng cổng Frontend 7486, nên không thể chạy đồng thời. Việc xem lại cửa sổ Frontend Sandbox có thể giải thích catalog hai sách. Không có đủ log của lần chạy người dùng trước đó để khẳng định chính xác process nào phục vụ lần xem đó.

## Cấu hình và bằng chứng runtime

- `Backend/Properties/launchSettings.json`: profile `https`, cổng 7286, Development.
- `Frontend/Properties/launchSettings.json`: profile `https`, cổng 7486, Development.
- `Frontend/appsettings.json`: `Backend:BaseUrl` và `Backend:PublicOrigin` trỏ cổng 7286. Không có `Frontend/appsettings.Local.json` tại thời điểm kiểm tra.
- `Backend/Program.cs`: tải cấu hình local ở root, local của Backend, rồi environment và command line. `Backend/appsettings.json` và cấu hình root local đang chọn `BookUs_Demo`; file local Backend không ghi đè connection string.
- Razor host cũ (`Program.cs`, cổng HTTPS 7186 theo profile) cũng tải root local; cấu hình hiệu lực chọn `BookUs_Demo`. Đây là đối chiếu cấu hình; không dùng host cũ thay Frontend mới trong kiểm tra runtime.
- `scripts/Start-VnpaySandbox.ps1`: chỉ đọc profile riêng trong `artifacts/vnpay-sandbox-20261222/appsettings.Local.json`; đặt connection string và URL API bằng environment cấp process, khôi phục trong `finally`. `All` không gọi `Prepare` và đặt `Database:Initialize=false`.
- Không có override liên quan DB/API/initialization tại environment Process, User hoặc Machine khi kiểm tra. SHA-256 của ba file cấu hình local giữ nguyên trước/sau.

Lúc bắt đầu, Visual Studio đang mở nhưng không có host BookUs lắng nghe các cổng liên quan. Vì vậy không khẳng định đã quan sát trực tiếp một phiên F5 trong GUI Visual Studio. Thay vào đó, kiểm tra runtime bằng cùng entry point, content root, Development và HTTPS URL của hai project, không override connection string hoặc bật initialization:

1. GET catalog API: tổng 56 sách công khai của nhóm.
2. GET `/Books` trên Frontend: hiển thị sách thật của nhóm.
3. TCP của process Frontend kết nối cổng Backend 7286.
4. `SELECT DB_NAME(database_id)` trong `sys.dm_exec_sessions`, lọc theo PID Backend: `BookUs_Demo`.

Sau đó chạy launcher thật `-Mode All -ConfigurationConfirmed -NoBrowser` (tương đương BAT, chỉ không mở browser):

1. Backend, Frontend và ngrok sẵn sàng; 13/13 public boundary checks đạt, unsigned IPN trả mã 97.
2. API và Frontend trả hai sách Sandbox; TCP Frontend kết nối cổng 7296.
3. SQL session của PID Backend xác nhận database Sandbox riêng.
4. Dừng đúng ba process do launcher tạo, receipt trở về `Stopped`; không tạo giao dịch hoặc gọi checkout.

## Đối chiếu dữ liệu read-only

Truy vấn `COUNT_BIG(*)` trên toàn bộ 42 bảng của mỗi database và đọc mẫu catalog; không chạy DML.

| Bảng | `BookUs_Demo` | Sandbox |
|---|---:|---:|
| Books | 57 | 2 |
| AspNetUsers | 16 | 2 |
| AspNetRoles | 4 | 4 |
| Authors | 19 | 1 |
| Categories | 12 | 1 |
| Publishers | 11 | 1 |
| Orders | 13 | 1 |
| OrderItems | 14 | 1 |
| PaymentTransactions | 8 | 1 |
| RefundCases | 0 | 0 |
| Carts | 13 | 1 |
| CartItems | 3 | 0 |
| BookReviews | 7 | 0 |
| Comments | 2 | 0 |
| InventoryAdjustments | 0 | 0 |

DB chính có các sách như “Cho tôi xin một vé đi tuổi thơ”, “Nhà giả kim”, “Đắc nhân tâm”, “Clean Code”. Fingerprint giá trị toàn bộ hàng (bao gồm ID), cùng columns/index/FK/check constraint của 42 bảng, khớp mốc audit cấu trúc trước đó và giữ nguyên trước/sau các kiểm tra runtime hiện tại. Đây là bằng chứng mạnh hơn việc chỉ so sánh số lượng bản ghi; không thay thế backup hay xác minh lịch sử trước mốc audit.

Bằng chứng máy cục bộ nằm trong `artifacts/database-routing-checkpoint-20261223/`: `database-counts.json`, `normal-runtime-proof.json`, `sandbox-runtime-proof.json`, fingerprint `main-before.json`/`main-after.json`, log riêng. Artifacts và cấu hình riêng được Git ignore, không đưa vào checkpoint.

## Thao tác chạy đúng chế độ

### Visual Studio — dữ liệu nhóm

1. Nếu đã chạy Sandbox, nhấp `Stop-Sandbox.bat` và đợi thông báo dừng thành công.
2. Trong Visual Studio, chọn startup nhiều project: `BookUs.Api` và `BookUs.Frontend`, cùng profile `https`. Không chọn host Razor gốc làm Frontend mới.
3. F5; Backend ở 7286, Frontend ở 7486. Mở `https://localhost:7486/Books`, tải lại trang để bỏ nội dung cũ.

### Sandbox — chỉ dữ liệu thử VNPAY

1. Dừng phiên debug Visual Studio bằng Shift+F5.
2. Nhấp `Start-Sandbox.bat`; chỉ tiếp tục khi launcher báo đủ 13/13 kiểm tra.
3. Hai sách mẫu là dữ liệu đúng của chế độ này. Nhấp `Stop-Sandbox.bat` trước khi quay về chế độ thường.

Nếu cổng đang bị chiếm, không bỏ qua lỗi để dùng cửa sổ browser đang mở; xác định và dừng đúng phiên mình đã chạy. Launcher không tự dừng process không thuộc receipt.

## Phạm vi checkpoint

Branch kiểm tra: `master`; baseline `adc9877c48b990af1327f6e1eb3536b209ee757c`. Checkpoint bảo toàn phần tích hợp đã có: PaymentReturn, cấu hình URL cổng Sandbox, launcher, kiểm thử và tài liệu liên quan. Lượt này chỉ thêm tài liệu xác minh và chạy kiểm tra read-only, không sửa implementation, UI hoặc AI.

Stage bằng danh sách file cụ thể, kiểm tra staged diff và đối chiếu nội dung với secret local trước commit. Không stage artifacts, backup, credential hoặc cấu hình riêng. Giữ ngoài commit hai thay đổi không thuộc phạm vi: `BookUs.csproj` (folder metadata do người dùng thêm) và `ProjectContext/Response.md` (lịch sử trao đổi).

Các bộ kiểm thử từ lượt triển khai trước được ghi trong báo cáo hiện có; lượt này không chạy lại toàn bộ vì không sửa implementation. Kiểm tra mới là database routing thực tế, catalog qua Frontend/API, 13 boundary checks của launcher và bảo toàn dữ liệu/cấu hình. Không nghiệm thu thêm giao dịch VNPAY.
