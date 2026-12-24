# BookUs — Bàn giao cập nhật catalog 57 sách
Ngày: 24/12/2026 (UTC+7)

## 1. Phạm vi và trạng thái

- Nguồn đối chiếu: snapshot BOOK_COVER_REVIEW.csv từ BookUs_Demo, ngày 24/12/2026; 57 sách, trong đó ID 9 ẩn; 48 SKU demo (ID 10–57) là dữ liệu mô phỏng.
- Người dùng đã duyệt đủ 57/57 lựa chọn sách và ảnh: 1–8; 10–21; 22–33; 34–45; cuối cùng 9 và 46–57. Không cần duyệt lại các lựa chọn này.
- Mapping: 8 sửa metadata/bìa của cùng tác phẩm, 1 thay thế có điều kiện và giữ ẩn, 48 thay sách mô phỏng có điều kiện. Không thay sách bằng tựa khác hoặc ảnh khác không duyệt.
- 57 dòng, đủ ID 1–57, không trùng ID; 25 ISBN-13 đề xuất có checksum hợp lệ, không trùng, không dùng barcode 893 làm ISBN. Checksum không chứng minh ISBN thuộc ấn bản, vẫn phải đối chiếu. 32 dòng để trống ISBN đề xuất; không bịa hoặc giữ ISBN giả để lấp chỗ trống.
- Trạng thái metadata: SOURCE_MATCH 16, PARTIAL 20, EDITION_RECHECK 21.
- Nguồn ảnh và nguồn metadata ghi theo từng dòng. Không cam kết tất cả URL tiếp tục truy cập được; ảnh chưa được tải/kiểm checksum ở máy BookUs. Không có quyền sử dụng thương mại nào được xác nhận. Không có thao tác ghi DB/source trong lần bàn giao.
- SHA-256 mapping: `fb6891824aba50c8c0d5f251492459ef718a21e9c2de0be096ea72a921507bc7`.

## 2. Cách đọc CSV

UTF-8 BOM, cột ISBN và barcode đọc dạng chuỗi. Đây là **mapping đề xuất có kiểm soát**, không phải CSV import trực tiếp.

- Old*: dữ liệu snapshot dùng để xác thực đúng bản ghi. Không khớp thì dừng dòng đó và báo cáo thay đổi, tuyệt đối không dùng số dòng CSV làm khóa.
- Proposed*: dữ liệu đề xuất, không mặc định coi là đã xác minh tuyệt đối. Cột trống là chưa đủ chứng cứ; không phải lệnh ghi chuỗi rỗng hay số 0. Kiểm tra ràng buộc thực của schema, nếu cho phép nullable thì dùng null cho trường dữ liệu demo chưa xác định, nếu bắt buộc thì xử lý bằng cách xác minh hoặc block dòng. Không bịa. Các thông tin năm/trang/NXB ở EDITION_RECHECK có thể là thông tin bản tham chiếu, KHÔNG nhập nếu chưa xác nhận đúng ấn bản.
- SOURCE_MATCH: đã tìm thấy metadata phù hợp ở nguồn tham chiếu; vẫn xác thực tệp ảnh thực tải về, không đồng nghĩa đã nghiệm thu DB.
- PARTIAL: tác phẩm/bìa đã chọn, còn trường không đủ bằng chứng (thường là năm, trang, ISBN).
- EDITION_RECHECK: có khác biệt lần in hoặc thông tin xuất bản; cần xác minh đúng bìa trước khi ghi trường gây tranh chấp. Mọi ISBN tham chiếu ở Notes không phải ISBN đã chốt.
- ProposedPublisher là nhà xuất bản; ProposedImprint là đơn vị phát hành/nhãn sách. Không nhập đơn vị phát hành thành NXB nếu schema không có trường này. Tác giả nhiều người phân cách bằng dấu chấm phẩy; giữ vai trò minh họa/biên soạn nếu schema hỗ trợ. Không ép ngôn ngữ vào schema không có trường.
- SourceBarcode chỉ dùng tra cứu; không ghi vào ISBN. Description là mô tả tóm tắt mới, không copy nội dung dài từ trang bán.
- Category đề xuất theo nhóm demo; kiểm tra category thật bằng DB. KEEP_EXISTING giữ thể loại của ID 1–9. VisibilityPolicy PRESERVE không thay đổi trạng thái hiện tại; KEEP_HIDDEN bắt buộc ẩn.
- ApprovedCoverImageUrl là ảnh đã duyệt, CoverSourcePageUrl là trang chứa/giới thiệu ảnh. Nếu link chết, CDN trả HTML, ảnh khác, hoặc phải thay bìa, báo cáo và xin duyệt riêng; không lén thay bằng kết quả tìm kiếm khác.

## 3. Prompt cho Codex (copy từ đây)

Bạn đang làm việc trên repo BookUs tại D:\Homework\DotNet\BookUs. Tôi đã duyệt đủ 57/57 lựa chọn sách và ảnh trong BOOKUS_CATALOG_MAPPING_57.csv. Đọc thêm file BOOKUS_CATALOG_CODEX_HANDOFF.md này và repo hiện tại. Mục tiêu: chuẩn bị catalog thật cho nghiệm thu đồ án trên DB nhóm BookUs_Demo; không đụng vào VNPAY Sandbox hoặc AI/NodeTrail.

### A. Kiểm tra trước, xác định đúng môi trường

1. Kiểm tra git status, branch, checkpoint gần nhất, cấu hình startup và connection string thực tế của Backend; không in secrets. Xác nhận DB nhóm BookUs_Demo, không phải BookUs_VnpaySandbox_20261222_222428. Đối chiếu snapshot 57 ID, old title, tác giả, ISBN, NXB và cover path; xác nhận ID 9 đang ẩn. Nếu khác, báo rõ và không chạy import tự động.
2. Đọc model/EF schema, khóa ngoại, quan hệ Books-Authors-Publishers-Categories, SKU, uniqueness, nullability, độ dài field, cơ chế ảnh hiện tại (static file/uploads/Frontend-API). Không chạy seed/migration hay tái cấu trúc lớn để phục vụ mapping.
3. Kiểm tra toàn bộ tham chiếu theo từng BookId: order/order item/transaction/refund/cart/wishlist/review/rating/reading progress, favorite, báo giá/stock/history và các quan hệ khác theo schema thực. Đặc biệt ID 9–57 là thay tác phẩm. Không làm lịch sử đơn hàng, review hoặc dữ liệu người dùng bị gán sang sách khác. Nếu có tham chiếu nghiệp vụ, giữ record cũ/ẩn lưu trữ và thêm sách mới với ID/SKU mới theo cơ chế có sẵn, hoặc đề xuất phương án và dừng trước khi áp dụng; không xóa hay chuyển FK/review sang sách mới. Báo mapping OldBookId → NewBookId nếu cần và số record cuối có thể hơn 57. ID 9 giữ ẩn kể cả thay bằng record mới. ID 1–8 chỉ chỉnh cùng tác phẩm; nếu lịch sử không snapshot metadata, vẫn đánh giá tác động và báo.

### B. Metadata / ảnh

4. Đối chiếu trường đề xuất với nguồn trong CSV, ưu tiên NXB, thư viện có ISBN, sau đó nhà phát hành/nhà bán đúng ấn bản. Kiểm tra SOURCE_MATCH, PARTIAL, đặc biệt EDITION_RECHECK. Xác minh ISBN theo tác phẩm, ngôn ngữ, bản in, không chỉ checksum, không lấy mã 893, không dùng ISBN DEMO hoặc tự sinh. Nếu không tìm được, để null khi schema cho phép hoặc block và báo; không dùng metadata sai. Chỉ sửa description theo mapping hoặc viết lại trung thực nếu cần. Bảo toàn category gốc nếu không có hướng dẫn đổi; không tạo category trùng.
5. Tải ảnh chính xác theo ApprovedCoverImageUrl vào thư mục tạm trước. Dùng timeout, giới hạn kích thước nội dung, kiểm MIME + magic bytes + decode, tránh HTML/placeholder/watermark, xác minh hình thực mở được, tiêu đề tác giả đúng, ảnh không phải combo. Lưu URL, file hash SHA-256, kích thước và kết quả xác nhận. Không bypass hạn chế truy cập của nguồn. Nếu tệp không tải được hoặc khác ảnh đã duyệt, đưa vào blocked list không tự chọn ảnh mới. Không hotlink ảnh trong runtime: lưu local asset theo cơ chế repo hiện có, tên file rõ ràng duy nhất, đúng chữ hoa/thường trên Linux; không overwrite ảnh gốc trước khi có backup. Nếu cần chuyển định dạng, kiểm tra ảnh sau chuyển không cắt nội dung.
6. Không tự thay giá, stock, discount, trạng thái bán, quyền, tài khoản hoặc nghiệp vụ; giữ dữ liệu thương mại và lịch sử có liên quan. Nếu sách mới phải dùng ID mới, không sao chép stock/giá/order/review một cách tùy tiện; đề xuất cách xử lý và báo cáo trước.

### C. Chạy thử an toàn, báo cáo trước khi áp dụng DB nhóm

7. Tạo backup DB nhóm và ảnh gốc, kiểm tra restore thật vào DB clone riêng (ví dụ BookUs_CatalogUAT_<timestamp>), không dùng lại Sandbox. Lưu fingerprint dữ liệu/schema trước. Lập dry-run plan theo 57 source BookId: UPDATE/INSERT_AND_ARCHIVE/NO_CHANGE/BLOCKED, field diff, dependencies, ảnh status, lý do. Script update idempotent, transaction, rollback, có guard DB name và snapshot; không ghi DB chính ở lượt này.
8. Áp dụng thử mapping chỉ trên DB clone khi metadata/ảnh hợp lệ; giữ lại record chưa đủ chứng cứ theo kế hoạch. Đối chiếu FK, số lượng public/hidden, ID, ISBN uniqueness, author/publisher joins, không còn placeholder ở catalog mới hợp lệ, ảnh có thể truy cập FE/API. Kiểm tra ảnh đa thiết bị, catalog/filter/search/detail, giỏ/checkout kiểm tra không thay đổi nghiệp vụ. Thực hiện build, test liên quan và các test hồi quy phù hợp; không cần triển khai tính năng mới.
9. Báo cáo rõ: 57 dòng duyệt, số applied trên clone, blocked, số metadata thiếu, số ảnh tải thành công, sách phải tạo ID mới, số record trước/sau, trạng thái ẩn, bằng chứng DB chính và Sandbox không thay đổi, file/scripts/photos tạo/chỉnh và hướng dẫn rollback. Báo cáo ảnh lỗi kèm BookId để tôi duyệt riêng. Không coi việc DB clone pass là nghiệm thu toàn hệ thống.
10. Đợi tôi xác nhận kế hoạch trước khi thực thi lên BookUs_Demo. Không sửa AI/NodeTrail, không đổi kiến trúc FE/API, không mở ngrok, không chạy seed trên DB nhóm, không commit/push hoặc Docker/deploy trong lượt này. Khi được duyệt và áp dụng DB nhóm, bảo toàn backup, xác nhận lại các invariant và bàn giao checkpoint sau khi tôi yêu cầu.

### D. Deliverables mong muốn
- docs/BOOKUS_CATALOG_UPDATE_REPORT.md
- Mapping cuối đã đối chiếu và danh sách trường/ảnh BLOCKED theo BookId; file nguồn/kết quả dry-run
- Script cập nhật có chế độ Check/DryRun/Apply và backup/rollback phù hợp repo, kèm danh sách asset local (nếu cần)
- Hướng dẫn tôi boot Visual Studio ở chế độ thường và kiểm tra catalog nhóm, không dùng Start-Sandbox.bat.

## 4. Sau khi Codex trả kết quả

Đọc báo cáo clone và các trường BLOCKED. Nếu kế hoạch bảo toàn dữ liệu đạt, xác nhận riêng việc áp dụng vào DB BookUs_Demo. Chạy Visual Studio BookUs.Api + BookUs.Frontend profile https, kiểm tra Backend 7286/Frontend 7486, xác minh catalog thật. Sau đó nghiệm thu 55 tiêu chí đăng ký + yêu cầu bổ sung; chỉ đi Docker/CI/CD/AWS sau khi xử lý lỗi còn lại, AI runtime và các điều kiện nghiệm thu cần thiết.
