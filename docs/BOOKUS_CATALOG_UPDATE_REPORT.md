# BookUs — Chuẩn bị catalog thật trên database clone

**Cập nhật áp dụng DB chính 24/12/2026 (đã được người dùng cho phép):** hoàn tất 57/57 sách và 57/57 ảnh trên `BookUs_Demo`. Có 43 cập nhật đã thử, 6 cập nhật với ảnh tải lại và 8 sách thay thế ID mới; 8 bản ghi cũ được ẩn, không chuyển lịch sử/FK. Giá sách mới giữ giá demo cũ, tồn mới=0 theo xác nhận của người dùng; tồn cũ giữ nguyên. Tổng DB=65, công khai=56, ẩn=9 (gồm sách nguồn ID9 giữ ẩn). Xem [mapping ID thực tế](catalog-update/MAIN_APPLIED_MAPPING.csv). Backup chính tạo đúng một lần và VERIFYONLY CHECKSUM đạt; kiểm tra catalog/57 ảnh/hiển thị/FK/ISBN đạt, các dòng tài khoản/đơn/giao dịch/phân quyền và lịch sử được bảo toàn. Không tạo clone mới, không chạy lại regression/API smoke toàn bộ; không thay AI/Sandbox, không commit/push. Receipt, backup và bằng chứng local: `artifacts/catalog-main-20261224/`.

**Các phần bên dưới là mốc chuẩn bị clone trước khi được phép áp dụng chính; các blocker ảnh và trạng thái chờ ghi chính ở mốc đó đã được giải quyết như trên.**

Ngày thực hiện: **24/12/2026**, Windows / SQL Server LocalDB. Branch **`master`**, checkpoint giữ nguyên **`05e98b459584b60879371a2c97d86b961cab67a5`**. Không commit, push hoặc chỉnh sửa implementation ứng dụng.

## Kết luận và phạm vi đã thực hiện

Đã đọc đầy đủ `BOOKUS_CATALOG_MAPPING_57.csv` và `BOOKUS_CATALOG_CODEX_HANDOFF.md`, xác nhận 57/57 dòng APPROVED và SHA-256 mapping **`fb6891824aba50c8c0d5f251492459ef718a21e9c2de0be096ea72a921507bc7`**. Không yêu cầu duyệt lại lựa chọn sách/bìa đã duyệt.

Đã backup, restore thật, lập kế hoạch và thử cập nhật trên **`BookUs_CatalogUAT_20261224_110007`**:

| Nội dung | Kết quả |
|---|---:|
| Dòng được duyệt trong mapping | 57 |
| Dòng áp dụng trên clone sạch | **43 UPDATE** |
| Dòng giữ nguyên, bị chặn | **14** |
| Cần phương án ID mới vì có lịch sử/tham chiếu | **8** |
| Ảnh tải thành công, MIME + signature + decode hợp lệ | **51/57** |
| Ảnh lỗi truy cập/DNS/TLS, không đổi URL | **6** |
| Tổng sách trước / sau trên clone | **57 / 57** |
| Public / ẩn trên clone | **56 / 1** |
| Sách mới được INSERT / FK được chuyển sang tác phẩm khác | **0 / 0** |
| ISBN đã đối chiếu được ghi trong 43 dòng | **17** |

**`BookUs_Demo` và VNPAY Sandbox không bị cập nhật.** Fingerprint dữ liệu toàn bộ hàng/ID và schema 42 bảng của từng DB khớp trước/sau. AI/NodeTrail, cấu hình Sandbox, ảnh gốc, source ứng dụng và file mapping đầu vào giữ nguyên; tổng **859 file được bảo vệ** có SHA-256 không thay đổi.

Chưa đủ điều kiện chuyển toàn bộ 57 lựa chọn vào DB chính: 14 dòng đang giữ dữ liệu cũ và metadata của nhiều ấn bản còn thiếu. Clone pass chỉ là kiểm tra tập cập nhật an toàn, không phải nghiệm thu catalog hoàn chỉnh hoặc toàn hệ thống.

## Tài liệu và kế hoạch từng dòng

- [Kế hoạch JSON và field diff](catalog-update/CATALOG_UPDATE_PLAN.json): đủ 57 dòng, dữ liệu Old, Fields, FieldDiff, thay đổi tác giả/NXB, dependencies, tài nguyên và nguồn đối chiếu. Giá trị JSON `null` là quyết định chưa ghi metadata không đủ bằng chứng trên clone, không phải điền 0 hoặc chuỗi rỗng.
- [Mapping sau đối chiếu — 57 dòng](catalog-update/BOOKUS_CATALOG_VERIFIED_57.csv): giữ Proposed* gốc để truy vết, bổ sung Verified* và trạng thái kế hoạch. **Proposed* không phải giá trị đã được import**; dùng Verified*/JSON để xem kết quả thử.
- [Dry-run](catalog-update/DRY_RUN.csv): UPDATE / INSERT_AND_ARCHIVE, READY / BLOCKED, lý do và metadata còn thiếu.
- [Các trường cần tiếp tục xác minh](catalog-update/FIELD_REVIEW.csv).
- [Danh sách asset và SHA-256](catalog-update/ASSET_MANIFEST.csv): URL đã duyệt, URL trang nguồn, file tải xuống, file staging, MIME, kích thước và hash.
- [Tham chiếu gián tiếp](catalog-update/DEPENDENCY_REVIEW.csv): đơn, thanh toán, hoàn tiền, lịch sử, hủy, review, comment/like/report theo BookId. Tham chiếu trực tiếp nằm trong từng dòng JSON.
- [Catalog sau thử trên clone](catalog-update/CLONE_CATALOG_AFTER.csv).

Các CSV là UTF-8 BOM. Khi dùng Excel, import ISBN/barcode dưới dạng **Text** để tránh mất định dạng. Chúng là tài liệu đối chiếu, không được ứng dụng tự import.

## Bảo toàn danh tính sách và dữ liệu nhóm

Đã đối chiếu trực tiếp 57 ID với OldTitle, OldAuthors, OldISBN, OldPublisher, OldCoverPath trong DB; tất cả khớp. ID 9 đang ẩn. Kiểm tra schema, unique SKU/ISBN, nullable metadata, quan hệ tác giả/NXB/danh mục và tất cả bảng có cột BookId, kể cả khi không có FK được khai báo bằng EF.

Các tác phẩm cũ sau đây **không được thay trực tiếp**, kể cả trên clone:

| OldBookId | Tham chiếu trực tiếp đang có | Quyết định |
|---:|---|---|
| 11 | OrderItems: 1 | INSERT_AND_ARCHIVE, chờ quyết định riêng |
| 12 | OrderItems: 1; BookReviews: 1 | INSERT_AND_ARCHIVE, chờ quyết định riêng |
| 13 | OrderItems: 1 | INSERT_AND_ARCHIVE, chờ quyết định riêng |
| 14 | OrderItems: 4; BookReviews: 2; CartItems: 1; ReadingListItems: 3 | INSERT_AND_ARCHIVE, chờ quyết định riêng |
| 20 | OrderItems: 1; BookReviews: 1 | INSERT_AND_ARCHIVE, chờ quyết định riêng |
| 29 | OrderItems: 1; BookReviews: 1 | INSERT_AND_ARCHIVE, chờ quyết định riêng |
| 34 | OrderItems: 1; BookReviews: 1 | INSERT_AND_ARCHIVE, chờ quyết định riêng |
| 40 | OrderItems: 1; BookReviews: 1 | INSERT_AND_ARCHIVE, chờ quyết định riêng |

Phương án đề xuất: giữ record cũ và toàn bộ FK, ẩn lưu trữ sau khi thống nhất cách xử lý các đơn/giỏ/reading list liên quan; tạo tác phẩm mới bằng ID/SKU mới. **Chưa INSERT hoặc archive tám record này.** Giá, tồn đầu kỳ và trạng thái bán của tác phẩm mới phải được duyệt; không sao chép giá/tồn từ sách demo. Vì vậy NewBookId hiện để trống, chưa có mapping ID mới để công bố. Tổng số sách có thể vượt 57 sau bước này.

ID 1–8 vẫn là cùng tác phẩm. Đơn hàng dùng `OrderItems.TitleSnapshot`, `SkuSnapshot`, `UnitPriceSnapshot`, nên cập nhật metadata không viết lại các snapshot đó. Đơn hàng và giao dịch gắn ID 1, giỏ gắn ID 1/7 giữ nguyên. Liên kết từ lịch sử sang trang sách sẽ hiển thị metadata/bìa hiện tại của cùng tác phẩm; đây là tác động cần biết, không phải chuyển lịch sử sang tác phẩm khác.

ID 9 không có tham chiếu nghiệp vụ; thay tác phẩm được thử tại cùng ID trên clone, **giữ IsDeleted=true**, không bật bán/khôi phục. Tất cả 57 ID, SKU, giá, tồn kho, trạng thái ẩn/bán, rating/review count, ngày tạo và category joins giữ nguyên. SKU `DEMO-*` của các record thay tại chỗ cũng được giữ để bảo toàn định danh; không tự đổi SKU chỉ vì nhãn cũ có chữ DEMO.

Không tìm thấy bảng reading progress riêng trong schema hiện tại. Không suy đoán đã kiểm tra một tính năng/bảng không tồn tại. Những dữ liệu đọc/community thực sự có trong DB đã được kiểm tra theo schema.

## Metadata: kết quả xác minh và giới hạn

Đã thử đọc các nguồn metadata/nguồn bìa trong mapping: **99 request trang tham chiếu thành công**; một số trang trả 403/404, DNS/TLS/timeout. Con số này là số request, không phải số ấn bản đã nghiệm thu. Nội dung trang được lưu trong artifacts để đối chiếu, không đưa vào source ứng dụng.

Quy tắc áp dụng:

- Dữ liệu work/title/author và ảnh giữ đúng lựa chọn APPROVED; không tìm tác phẩm hoặc bìa khác để thay.
- ISBN chỉ dùng khi có chứng cứ nguồn đúng tác phẩm/ấn bản, không chỉ checksum. Không ghi barcode 893 vào ISBN; không giữ ISBN mô phỏng khi một record được thay tác phẩm.
- Năm/trang/NXB đang tranh chấp hoặc thiếu bằng chứng được để NULL theo schema. Không lấy thông tin của lần in khác để lấp chỗ trống. Với record BLOCKED, chưa sửa bất kỳ trường nào, nên dữ liệu demo cũ của chúng vẫn còn nguyên.
- Publisher chỉ chứa NXB; không đưa Nhã Nam, PACE Books, Alpha Books… vào NXB chỉ vì là đơn vị phát hành. Imprint, language, barcode và credit minh họa/biên soạn giữ trong tài liệu vì schema không có trường vai trò tương ứng. Tác giả chính/nhiều tác giả theo mapping được lưu qua BookAuthors; không biến người minh họa thành tác giả chính khi không có mô hình vai trò.
- Không đổi mô tả sang nội dung dài sao chép từ nguồn; dùng mô tả ngắn đã được duyệt trong mapping.

Một số đối chiếu đáng chú ý:

| ID | Phát hiện / quyết định |
|---:|---|
| 2 | Trang Nhã Nam ghi 228 trang/2020, trang bìa Neta ghi 227 trang/01-2026. Dùng 227/2026 của trang gắn đúng ảnh đã duyệt; ISBN chưa xác minh → NULL. |
| 3 | Trang nguồn 404; ảnh tải được và nhận diện tác phẩm/tác giả đã duyệt. Không suy đoán NXB/năm/trang/ISBN của lần in → NULL trên clone. |
| 4 | Neta gắn ảnh đã duyệt xác nhận NXB Dân Trí, 384 trang, 03-2021; không giữ Lao Động từ fixture cũ. |
| 6 | Trang Fahasa ghi tác giả Nguyễn Văn Trung, ảnh thực ghi Robert Cecil Martin. Giữ tác giả đã duyệt/hiển thị trên bìa; không nhập credit mâu thuẫn, NXB/năm/trang/ISBN chưa chốt → NULL. |
| 7 | Trang Tiki của ảnh xác nhận 192 trang, phát hành 07/02/2019. Loại ISBN cũ chưa chứng minh thuộc bản này, để NULL. |
| 8 | Ảnh thực có nhãn lần in 49 và nguồn NXB mô tả lần in 49/2022, 298 trang. Giữ ISBN NULL vì chưa xác nhận mã của file bìa bằng barcode/ấn bản đầy đủ. |
| 10 | Ảnh ghi lần in 38, nguồn NXB/nhà bán hiện ghi lần 55/2025. Không gán metadata lần 55 vào bìa lần 38; năm/trang/ISBN chưa chốt → NULL. |
| 13 | Nguồn 142/148/200 trang không thống nhất; chưa áp dụng vì còn lịch sử đơn, kế hoạch cũng không chốt số trang. |
| 19 | Nguồn Alpha Books khổ nhỏ hiện ghi 2025, 580 trang; bổ sung hai trường này, không tự gán ISBN. |
| 32 | Metadata Packt xác nhận ISBN 9781836206637, 828 trang, tháng 11/2025, 10th Edition; không dùng bản .NET 9. |
| 36 | Nguồn NXB Kim Đồng hiện ghi bản 2025, 28 trang và ISBN đề xuất; đã bổ sung năm còn thiếu. |
| 38–39 | Nguồn có credit minh họa; schema chưa lưu vai trò, không tự mở rộng model. Giữ primary authors như mapping, credit còn lại để truy vết. |
| 41 | Đề xuất 568 trang nhưng trang Fahasa của bìa hiện ghi 572. Chưa chốt đúng lần in nên Pages=NULL. |
| 42 | Thư viện/NXB tham chiếu có khác biệt ấn bản; không tự gán năm/trang/NXB/ISBN của bản thư viện vào bìa khác. |
| 48 | Nguồn copyright Cambridge xác nhận tác giả, ISBN 9781107620698 và 2014; chưa chốt page count nên NULL. |
| 51 | Library ghi 2023/ISBN đề xuất; trang MCBooks hiện ghi 2019 và credit khác. Năm/ISBN chưa chốt → NULL; 378 trang được các nguồn hỗ trợ. |
| 57 | Metadata Norton được đối chiếu riêng; trang cung cấp ảnh tự ghi không do tác giả/NXB vận hành. Giữ đúng ảnh đã duyệt, không coi trang đó là nguồn xác nhận metadata hay quyền sử dụng thương mại. |

Nguồn bổ sung: [Packt](https://www.packtpub.com/en-gb/product/c-14-and-net-10-modern-cross-platform-development-fundamentals-tenth-edition-9781836206637/chapter/writing-debugging-and-testing-functions-4/section/writing-functions-ch04lvl1sec32), [No Starch Press](https://nostarch.com/python-crash-course-3rd-edition), [copyright Cambridge](https://assets.cambridge.org/97811076/20698/copyright/9781107620698_copyright_info.pdf), [Norton](https://wwnorton.co.uk/books/9780393541212-the-wok). Các nguồn từng dòng khác nằm trong JSON/mapping gốc và asset manifest.

Trong toàn bộ kế hoạch 57 dòng còn **94 trường metadata thiếu/chưa chốt ở 42 dòng**. Trong 43 dòng đã thử, có **32 dòng còn thiếu metadata**, tổng **66 trường**: ISBN 26, năm 20, trang 14, NXB 6. Đây là giá trị NULL có chủ đích, không đánh dấu catalog đầy đủ chỉ vì lưu được theo schema. FIELD_REVIEW có thêm ghi chú mâu thuẫn, nên số dòng CSV đó không bằng số trường NULL.

## Ảnh đã duyệt và danh sách bị chặn

51 ảnh tải từ đúng `ApprovedCoverImageUrl`; có timeout, giới hạn 5 MB, kiểm Content-Type, magic bytes và decode trong Edge. Đã xem trực quan đủ 51 ảnh trên năm sheet; không tải ảnh khác, không bỏ kiểm tra chứng chỉ, không hotlink runtime. Không có ảnh cần chuyển định dạng trong lần chạy này.

Các bản tải và staging lưu ở **`artifacts/catalog-update-20261224/`**, ngoài kho ảnh thường. File staging có tên `approved-<OldBookId>-<sha12>.<ext>`; ảnh gốc tại `wwwroot/images` không bị ghi đè. Clone phục vụ qua static media của Backend với `Media:RootPath` riêng. Các ảnh dạng chụp sản phẩm/3D/branding đã được duyệt giữ nguyên, không crop hoặc chỉnh nội dung.

| BookId | Ảnh bị chặn | Quyết định |
|---:|---|---|
| 26 | Neta, HTTP 404 | Giữ record/ảnh cũ; cần URL ảnh được duyệt thay thế hoặc nguồn sửa link |
| 33 | No Starch Press, HTTP 403 khi tải ảnh | Không vượt hạn chế truy cập, không chọn bìa khác |
| 44 | sachkhaitri.com: DNS không phân giải | Chưa có file ảnh để áp dụng |
| 47 | Galaxus: HTTP 404 | Không thay bằng bản chỉ in/ISBN khác |
| 52 | vietthubooks.com: certificate verify failed | Không tắt xác minh TLS |
| 56 | prodimage.images-bn.com: DNS không phân giải | Không tự lấy ảnh tìm kiếm khác |

URL đầy đủ và lỗi theo ID nằm trong DRY_RUN/ASSET_MANIFEST và `artifacts/catalog-update-20261224/fetch-results.json`. Các lỗi là kết quả tại thời điểm kiểm tra, không khẳng định URL hỏng vĩnh viễn. Chỉ sáu trường hợp này cần duyệt riêng nếu phải thay URL/ảnh; không cần duyệt lại 51 lựa chọn đã nhận.

## Backup, transaction, idempotency và rollback

- Backup chính: `artifacts/catalog-update-20261224/BookUs_Demo_20261224_110007.bak`, tạo với **COPY_ONLY, CHECKSUM**, kiểm `RESTORE VERIFYONLY` và restore thực sang clone mới. Không reset/migrate/seed DB nhóm.
- Backup media: `artifacts/catalog-update-20261224/media-original-20261224_110007/`.
- Clone restore khớp toàn bộ dữ liệu/schema, không chỉ số lượng bảng/bản ghi.
- `scripts/Update-BookUsCatalog.ps1`: `Check`, `DryRun`, `Apply`; tất cả đều chỉ nhận đúng catalog clone trong kế hoạch. **Không có switch cho phép ghi BookUs_Demo hoặc VNPAY Sandbox.**
- Guard mapping SHA, snapshot đủ 42 bảng, 57 source IDs, asset SHA/path, validation metadata; transaction Serializable, khóa/đối chiếu identity và recheck mọi business reference trước từng thay tác phẩm.
- Allowlist chỉ cập nhật Title/ISBN/Description/Pages/PublishYear/PublisherId/CoverImageUrl và tác giả tương ứng. Không ghi bảng nghiệp vụ hoặc category joins.
- Đã chạy rehearsal toàn bộ 43 UPDATE rồi **ROLLBACK**, fingerprint trở lại đúng baseline; sau đó mới APPLY thật lên clone. Chạy APPLY lần nữa trả `NO_CHANGE` và không thay dữ liệu.
- `-RollbackAfterApply` là **rehearsal trước lần commit đầu tiên**, không phải lệnh undo clone đã commit. Clone đã có receipt sẽ chỉ trả NO_CHANGE.
- Sau một lần APPLY đã commit, cách quay lại an toàn là giữ clone hiện tại để đối chiếu và restore `.bak` đã kiểm sang **một clone mới với tên/file vật lý khác**. Không restore đè DB chính, không xóa clone/backup và không dùng `WITH REPLACE` trên DB chính. Khi cần thao tác restore mới, kiểm tra FILELISTONLY và guard tên đích trước; không có rollback chính vì lượt này chưa ghi DB chính.

Backup/probe/log/private settings nằm trong artifacts đã Git ignore; chứa dữ liệu tài khoản của bản clone, không đưa lên GitHub.

## Build và kiểm chứng

| Kiểm tra | Kết quả / phạm vi |
|---|---|
| Backend + Frontend Release build | Thành công riêng từng project, 0 warning / 0 error |
| Regression hiện có | **229/229**, SQLite in-memory/in-process HTTP |
| API smoke hiện có | **49/49**, DB riêng `BookUs_ApiSmoke_20261224_111023_632`; không gọi VNPAY thật |
| Catalog/API/Frontend trên clone catalog | **445 PASS**: metadata của 42 dòng public được cập nhật, blocked giữ nguyên, ảnh bytes/hash, tác giả, tìm theo tên/tác giả/ISBN, filter, phân trang, URL API origin; ID 9 ẩn |
| Luồng commerce trên clone thứ hai | **14 PASS**: guest cart, login/merge, JWT, invalid/stale reviewToken, quote, COD, chống gửi lặp, tồn giảm một lần, tổng server, ETA, title snapshot, 401/403, logout |
| Script guard | **8 PASS**: chặn DB chính/Sandbox/clone khác, idempotency, snapshot drift, asset sửa hash, field không hợp lệ; các lệnh bị từ chối không đổi DB |
| Trực quan FE/API | **6 ảnh kiểm tra** catalog/detail ở 1440/390/320px; ảnh local thực giải mã được, không tràn ngang |
| Schema/FK/unique | DBCC CHECKCONSTRAINTS không lỗi; không trùng ISBN; ID/category/visibility và snapshot giữ nguyên |
| Bảo toàn chính + Sandbox | Hai fingerprint đủ 42 bảng giữ nguyên; 859 file được bảo vệ giữ nguyên hash |

Luồng mua thử dùng sách **còn hàng** trên **`BookUs_CatalogUAT_20261224_110007_2`**; clone catalog sạch không bị checkout làm đổi tồn. Sách ID 28 dùng để kiểm tra catalog/ảnh vẫn hết hàng đúng stock cũ; không tự tăng tồn để chạy test. Trong quá trình viết probe, đã sửa giả định của probe theo contract thực: token sai định dạng trả 400, token hợp lệ nhưng stale trả 409; không sửa implementation hay test gốc để bỏ qua lỗi.

Không khẳng định đã kiểm thử mua tất cả 43 sách, mọi tổ hợp filter hay toàn bộ 55 tiêu chí qua UI. Không sửa/nâng trạng thái ma trận nghiệm thu toàn hệ thống từ kết quả catalog này. VNPAY Sandbox và AI/E2E giữ trạng thái nghiệm thu trước đó.

Bằng chứng kỹ thuật: `artifacts/catalog-update-20261224/` (`catalog-checks.json`, `commerce-checks.json`, `guard-checks.json`, `visual-uat-results.json`, `preservation-final.json`, `final-summary.json`, build/regression/API log, backup, receipt và các screenshot). Process UAT/Edge do kiểm tra tạo đã dừng; không mở ngrok hoặc AI runtime.

## File được tạo và phần giữ nguyên

Tạo mới: `scripts/CatalogDatabase.ps1`, `scripts/Update-BookUsCatalog.ps1`, `Tests/CatalogUpdateChecks.ps1`, báo cáo này và `docs/catalog-update/` (plan, verified mapping, field/dependency/asset/dry-run/clone exports, hướng dẫn). Ảnh/backup/cache/probe staging chỉ tạo trong artifacts; không thêm ảnh vào media thường.

Không sửa source C#/Razor/CSS/JS, migrations, schema, config normal/Sandbox, AI/NodeTrail, ảnh gốc hoặc hai file handoff/mapping gốc. Giữ nguyên thay đổi ngoài phạm vi sẵn có ở `BookUs.csproj`, `ProjectContext/Response.md` và các export/hướng dẫn ảnh của lượt trước. Không stage/commit/push.

## Cách kiểm tra và bước tiếp theo cần duyệt

Xem [hướng dẫn chạy và kiểm tra](catalog-update/RUNBOOK.md). **Visual Studio bình thường vẫn đọc DB chính với catalog cũ**, vì chưa được phép cập nhật chính. Không chạy Start-Sandbox.bat để xem thử catalog mới.

Trước khi áp dụng chính cần:

1. Xử lý sáu ảnh lỗi bằng cách nguồn hiện tại truy cập được hoặc nhận URL/file thay thế được duyệt riêng; không đổi tác phẩm đã duyệt.
2. Duyệt phương án tám tác phẩm có tham chiếu: ID/SKU mới, giá/tồn/trạng thái khởi tạo và cách ẩn record cũ trong khi giữ lịch sử/giỏ/list đúng tác phẩm.
3. Chốt hoặc chấp nhận việc để NULL các metadata chưa xác minh; ưu tiên các mâu thuẫn ID 6, 10, 41, 42, 51. Không coi SOURCE_MATCH trong handoff là kết luận tự động cho mọi field.
4. Nếu đồng ý áp dụng tập 43 dòng hiện tại trước, xác nhận rõ phạm vi này và các NULL trong verified mapping. Lượt sau phải kiểm tra lại snapshot/backup, chuẩn bị chuyển **asset mới** vào media chính, thử kế hoạch đã được duyệt và chỉ ghi chính sau xác nhận. Không tự bỏ guard của script clone để chạy chính.
5. Sau khi catalog chính được cập nhật và kiểm tra invariant, mới nghiệm thu đầy đủ chức năng đăng ký. Chưa thực hiện Docker/CI/CD/AWS hoặc thay đổi AI.

**Đang chờ xác nhận kế hoạch, chưa ghi BookUs_Demo.**
