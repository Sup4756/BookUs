# BookUs — danh sách kiểm tra trước khi dọn repo

Ngày 29/12/2026. Đây là danh sách đề xuất, chưa xóa file hoặc nhánh nào. Kiểm tra bằng Git tại máy phát triển và `git ls-remote --heads origin` trên GitHub. Mốc so sánh là `master` tại `d26763caac9fc8268bce65343435ace0a93f3684`, trước commit tài liệu này.

## 1. Nhánh trên GitHub

`origin/HEAD` trỏ đến `master`. Cột cuối đếm commit chỉ có trên nhánh đó so với master. Số 0 nghĩa là lịch sử đã nằm trong master. Số 1 cần xem nội dung trước khi quyết định giữ hay bỏ.

| Nhánh | Commit | Commit riêng | Đề xuất |
|---|---|---:|---|
| master | d26763c | 0 | Giữ. Nhánh mặc định, chạy CI và là nguồn triển khai. |
| Thinh | ef240db | 1 | Giữ bản bàn giao báo cáo, HANDOVER.md và minh chứng. |
| main | bf34968 | 1 | Giữ nguồn giao diện/NodeTrail của thành viên. |
| Nghi | 689e168 | 1 | Đối chiếu phần giỏ hàng, đơn và tài liệu với thành viên. |
| feature/bookus-mtri | 5e21686 | 1 | Đối chiếu thay đổi giao diện và chức năng trước khi lưu trữ. |
| Thai | 65bc1f5 | 0 | Có thể lưu trữ sau khi nhóm xác nhận đã hoàn tất. |
| feature/bookus-improvements | c41fc0c | 0 | Có thể lưu trữ nếu không còn công việc đang mở. |
| trucvi | b99c78f | 0 | Đã nằm trong master. Nhánh có trên GitHub nhưng chưa có ref theo dõi local lúc kiểm tra. |

Máy hiện có 5 nhánh local. Ngoài `master` còn `Thinh` (ef240db), `main` (791a7d2), `feature/backend-api` (75962da) và `feature/frontend-integration` (adc9877). Hai nhánh feature local đã nằm trong master. **main local chậm hơn origin/main một commit**, vì vậy không dùng kết quả so sánh main local để quyết định xóa nhánh GitHub.

## 2. Dọn trên máy để giải phóng dung lượng

Các mục dưới đây đã được Git bỏ qua. Dọn chúng chỉ giải phóng dung lượng local. Đóng Visual Studio và dừng các tiến trình đang dùng file trước khi dọn.

| Đường dẫn | Khi nào có thể dọn |
|---|---|
| `bin/`, `obj/` ở root và trong `Backend/`, `Frontend/`, `Core/`, `Tests/` | Sau khi dừng ứng dụng. Build lại để tạo output mới. |
| `deploy/__pycache__/`, `artifacts/__pycache__/` | Cache Python tự tạo lại. |
| `artifacts/backend-api-publish/` | Bản publish cũ nếu không dùng để chạy hoặc bàn giao. |
| `artifacts/remote-review-20261220/` | Bản sao phục vụ xem commit cũ. Giữ phần nào có ghi chú riêng chưa lưu. |
| `artifacts/sandbox-lifecycle-checks-*/`, `artifacts/payment-return-checks-*/` | Giữ kết quả và ảnh cần cho báo cáo, dọn bản chạy cũ. |
| `artifacts/api-smoke-*/` | Có 13 thư mục. Chỉ dọn bản cũ đã hết nhu cầu. Giữ `api-smoke-20261224_111023_632/` nếu còn dùng bộ kiểm thử hiện tại. File settings có thông tin riêng. Dọn thư mục không xóa database SQL Server. |
| `.vs/` | Chỉ dọn nếu cần xử lý cache IDE. Có thể mất thiết lập chạy và trạng thái mở solution. |
| `ProjectContext/BaoCao/~$*.docx` | File khóa Word. Chỉ xử lý nếu đã đóng Word và file khóa vẫn còn. |

## 3. File đang theo dõi trong Git cần cân nhắc

| Đường dẫn | Cách xử lý |
|---|---|
| `ProjectContext/Unconfirmed/Code giao dien/` | Mẫu giao diện tham khảo. Đối chiếu với Frontend Razor đang dùng, chuyển sang kho tài liệu nếu nhóm không còn cần mẫu. |
| `ProjectContext/BaoCao/BaoCao DoAn ClothesStore_MauThamKhao.docx` | Báo cáo mẫu của đề tài khác. Có thể lưu riêng sau khi chốt báo cáo BookUs. |
| `ProjectContext/BaoCao/Báo cáo đồ án .NET – Hệ thống quản lý bán sách – Nhóm 7.docx` | Bản trước khi chỉnh bố cục ảnh. Giữ đến khi xác nhận bản `- Bo cuc anh gon.docx` đầy đủ. |
| `ProjectContext/Handoff/BOOKUS_HANDOFF_20261214_before_update.md` | Bản lưu trước cập nhật. So nội dung với bản mới trước khi bỏ. |
| `BOOKUS_HANDOFF.md` và `ProjectContext/Handoff/BOOKUS_HANDOFF.md` | Hai file khác nội dung. Chọn một bản làm tài liệu chính sau khi đối chiếu và sửa liên kết. |
| `docs/book-cover-review/BOOK_COVER_CONTACT_SHEETS.html` và `.pdf` cùng tên | Hai định dạng phục vụ duyệt ảnh. Giữ bản nhóm sử dụng và các CSV đối chiếu. |
| `ProjectContext/Response.md` | Nhật ký trao đổi. Cân nhắc lưu riêng sau khi chốt nội dung cần cho báo cáo. |

Khi bỏ file đã theo dõi, commit mới chỉ loại file khỏi phiên bản hiện tại. Lịch sử Git vẫn giữ các phiên bản cũ. Không cần viết lại lịch sử.

## 4. Giữ lại

- `artifacts/vnpay-sandbox-20261222/` và `artifacts/vnpay-main/` chứa cấu hình, trạng thái launcher và minh chứng. `scripts/Start-VnpaySandbox.ps1` dùng các đường dẫn này. Tránh xóa cả `artifacts/`.
- `artifacts/catalog-main-20261224/` có bản sao lưu trước cập nhật. `artifacts/catalog-update-20261224/` chứa dữ liệu đối chiếu và biên nhận của script cập nhật. `artifacts/report-edit/original.docx` là bản dự phòng báo cáo.
- `bookus.db`, `bookus.db-shm`, `bookus.db-wal` là bộ file SQLite. Không tách hoặc dọn như cache. SQL Server LocalDB lưu `BookUs_Demo` riêng.
- `appsettings.Local.json`, `Backend/appsettings.Local.json`, `Accounts.txt`, `ProjectContext/VNPAY/Mail.md` và file cấu hình riêng của IDE cần giữ riêng, tránh đưa vào Git.
- `wwwroot/images/books/upload-*` có thể được tham chiếu trong database dù chưa theo dõi bằng Git. Kiểm tra cả sách ẩn trước khi quyết định dọn ảnh. Giữ mapping catalog, migration và dữ liệu phục hồi.
- Giữ `integrations/nodetrail/`, file ZIP nguồn AI và công cụ trong `.agents/`. Giữ `BookUs.csproj`, `Pages/`, `Controllers/` vì ứng dụng Razor cũ còn phục vụ đối chiếu và kiểm thử.
- Giữ danh sách đăng ký gốc, bản báo cáo đang chỉnh, PDF, slides, ERD, file context và tài liệu cloud. Tại thời điểm kiểm tra có thay đổi local gồm slide 20 trang bị đánh dấu xóa và bản 17 trang chưa theo dõi. Kiểm tra bản thay thế trước khi commit riêng.

## 5. Kiểm tra trước khi chọn file

Chạy từ root BookUs trong PowerShell. Các lệnh chỉ đọc trạng thái.

```powershell
git -c core.quotepath=false status --short --branch
git ls-remote --heads origin
git branch -a --merged master
git log --oneline master..origin/Thinh
git -c core.quotepath=false ls-files --others --ignored --exclude-standard --directory
git diff --cached --name-only
```

Ưu tiên dọn output build và cache. Để nhóm duyệt riêng các tài liệu, nhánh và file ảnh trước khi thay đổi bản GitHub.
