# BookUs — bàn giao để tiếp tục hoàn thiện sản phẩm

## Database và báo cáo đối chiếu source 5fd582b — 15/12/2026

Đã backup/VERIFYONLY và áp dụng `20261214224016_AddDiscountCodes` cho `BookUs_Demo`, hiện **38 bảng ứng dụng**. Ngay sau migration, số dòng và SHA-256 của cột cũ trên 37 bảng khớp trước cập nhật; không seed/reset. Sau đó tạo mã BOOKUS10 và một đơn VNPAYDEMO qua UI để chụp minh chứng. Chi tiết ở [DATABASE_UPDATE_20261215.md](../../docs/DATABASE_UPDATE_20261215.md).

Đã đối chiếu hai bản báo cáo tải từ Google Docs trong `ProjectContext/BaoCao`: giữ bìa/biên bản/phân công và khung chương mục; sửa phần còn mô tả ClothesStore thành BookUs. Word/Markdown cùng dùng ảnh ứng dụng sau migration, schema thực tế và trạng thái kiểm thử được phân biệt rõ. Bản gốc được lưu tại `artifacts/db-report-20261215-081359`. Bản Google Docs online chưa được chỉnh vì không có phiên tài liệu kết nối/truy cập trực tiếp.

## Bổ sung lịch sử trao đổi và nhánh master — 15/12/2026

Theo yêu cầu tiếp theo của người dùng, đưa thêm phần cập nhật trong `ProjectContext/Response.md` vào bản bàn giao và đồng bộ bản này lên cả **origin/Thinh** và **origin/master** bằng fast-forward. File Response là lịch sử trao đổi; những nhận định cũ phải được đối chiếu với source và các cập nhật mới nhất. Chỉ thị giữ Response ở local trong mục bàn giao trước đó đã được yêu cầu này thay thế. Cấu hình local, Accounts.txt và database/backup vẫn không đưa lên Git.

## Bàn giao GitHub cho team — 15/12/2026

Người dùng đã yêu cầu commit và push toàn bộ bản demo tích hợp/UI lên **origin/Thinh**. Bản này dựa trên main `214f3d3`, cộng các sửa được ghi trong DEMO.md, UI_REVIEW.md và BRANCH_ALIGNMENT.md. Prompt làm báo cáo và sửa lỗi ở [TEAM_HANDOFF.md](../../docs/TEAM_HANDOFF.md). Các câu “chưa commit/push” hoặc “không commit/push” bên dưới mô tả thời điểm/lượt làm trước, không phải trạng thái của bản bàn giao này.

`appsettings.Local.json`, `Accounts.txt`, database/backup/ảnh chụp kiểm tra và phần trao đổi mới trong `ProjectContext/Response.md` không đưa vào commit bàn giao. Trên máy khác cần cấu hình và khởi tạo DB theo DEMO.md; đơn số 12 và dữ liệu phát sinh khi thao tác nhanh chỉ có ở DB của máy hiện tại.

## Hoàn thiện giao diện — 15/12/2026

Đã rà 28 trang Razor và hoàn thiện UI chung/cửa hàng/tài khoản/checkout/cộng đồng/quản trị. Giữ font hệ thống và màu nâu/kem, nghiệp vụ/phân quyền đã chốt. Xem [UI_REVIEW.md](../../docs/UI_REVIEW.md) để biết thay đổi, bằng chứng mở trang/thao tác nhanh, giới hạn và hướng dẫn Visual Studio. Kiểm thử tự động tiếp tục hoãn; TB-47 đến TB-53 ghi các ca hồi quy UI. Không commit/push hoặc thay schema/cấu hình local trong lượt này.

## Thống nhất với main của team — 15/12/2026

Thinh local đã fast-forward tới **214f3d3**, hợp nhất lại các sửa demo local và giải quyết xong các xung đột. Đã rà source/lịch sử cả bảy nhánh trên origin; xem [BRANCH_ALIGNMENT.md](../../docs/BRANCH_ALIGNMENT.md) để biết phần nào đã có trong main, phần nào chỉ tham khảo.

Theo quyết định mới của người dùng: giữ DemoAccountSeed theo team; tủ sách là nhiều Reading List public/private, không có ba trạng thái đọc riêng; hợp nhất nhãn trạng thái vào Services/OrderLabels.cs. Giữ sửa local về giao dịch, kiểm duyệt và quyền list; dùng UI, phân trang và upload bìa mới của team. Font hệ thống đã thay Inter/Courier New, không đổi hooks/skill.

DB BookUs_Demo đã backup rồi cập nhật seed, hiện có 16 tài khoản gồm hai tài khoản demo theo team. Hướng dẫn tài khoản và cơ chế mật khẩu ở [DEMO.md](../../DEMO.md). 9 bìa theo mapping và 48 bìa demo đã có file; nguồn/ấn bản cần đối chiếu thêm.

Build Release 0 lỗi/0 cảnh báo. Kiểm thử tự động vẫn hoãn, VNPAY Sandbox thật chưa chạy. Các sửa sau 214f3d3 chưa commit/push. Phần lịch sử dưới đây chứa các mốc cũ, không dùng làm hiện trạng.

## Bản demo 15/12/2026 tại D:\Homework\DotNet\BookUs

Nguồn hiện hành là `Thinh` đã fast-forward tới `c41fc0c` (feature/bookus-improvements), cộng các sửa lỗi demo chưa commit. Dùng [DEMO.md](../../DEMO.md) để chạy, lấy thông tin tài khoản và trình diễn. Phần cập nhật này thay các nhận định thiếu module/số bảng trong ghi chú lịch sử bên dưới.

- SQL Server LocalDB `BookUs_Demo` đã được khởi tạo thật từ migrations, có **37 bảng ứng dụng** (không tính history migrations), tương ứng **27 bảng được tính** theo quy ước loại 10 bảng hiện dùng. Seed có 57 sách và 14 tài khoản. Cấu hình/mật khẩu nằm trong appsettings.Local.json được Git bỏ qua.
- Đã có hồ sơ/sổ địa chỉ, like/comment/report/moderation, Follow/Reading List, tác giả/NXB, lịch sử điều chỉnh kho và xem audit trong source được tiếp nhận. Handoff/audit ngày 14/12 chứa các mốc trung gian 27/33 bảng và trạng thái module cũ; không dùng chúng để kết luận hiện trạng.
- Release build `dotnet build BookUs.csproj -c Release --no-restore`: **0 lỗi, 0 cảnh báo**. Đã mở ứng dụng HTTPS và thao tác trình duyệt trên SQL Server thật: giỏ guest qua đăng nhập → checkout COD → nhân viên chuẩn bị/giao/hoàn tất, chặn hoàn tất khi chưa xác nhận thu tiền; tạo review sau mua, like/comment/report, Moderator xử lý và Admin xử lý chuyển cấp; hồ sơ/địa chỉ, Follow, Reading List private/public. Tài khoản khác và Admin đều nhận 404 với list private.
- Đã sửa bộ lọc giao dịch thành công/mã đơn, lý do kiểm duyệt mới nhất, giữ sách đang chọn sau khi tạo list, ẩn sách ngừng bán trong list và cho chủ xóa liên kết đầy đủ, giữ nội dung bị kiểm duyệt xóa ở trạng thái ẩn khi tác giả sửa. Thêm lý do Spoiler và nhãn tiếng Việt cho các trạng thái chính. Không đổi vai trò hoặc workflow thanh toán.
- **Chỉ thị hiện hành: ưu tiên sản phẩm; hoãn kiểm thử tự động.** Lượt này không viết/chạy suite unit/integration/E2E hoặc runner có sẵn. Các kết quả trình duyệt ở đây là kiểm tra nhanh demo, không thay nghiệm thu đầy đủ/concurrency. Ca mới TB-37–42 nằm trong TEST_BACKLOG.md.
- Tự hết hạn đơn nằm ngoài scope theo người dùng, không còn là quyết định chặn demo. Giữ code đã xử lý thu trùng/chống tạo đơn lặp/guard hoàn tất; chưa có giao dịch VNPAY Sandbox thật. VNPAY và ảnh bìa được người dùng chuẩn bị song song; fallback/mapping bìa được giữ.
- Hai Word, ERD/ma trận quyền, bản backup và thay đổi có sẵn trong Response.md được giữ nguyên. Không tạo commit mới, push hoặc deploy.

## Cập nhật thực thi 14/12/2026 tại D:\BookUs

Yêu cầu mới của người dùng đã thay chỉ thị hoãn test ở các mục bên dưới. Đã restore/build và chạy runner hiện có; sau khi thêm hồ sơ/sổ địa chỉ, runner đạt **79/79** trên SQLite RAM + TestServer. Trong lượt xác thực tiếp theo, Release build đạt 0 lỗi/0 cảnh báo và runner đạt **157/157**, gồm kiểm tra 4 role chuẩn, bootstrap/demo account an toàn, alias role cũ đến lần initialize và nâng cấp role cũ `OrderStaff` sang `Staff`. Bản Debug ở `bin` bị tiến trình BookUs.exe đang chạy giữ file, nên build Debug được xác minh qua `-p:BaseOutputPath=D:\BookUs\artifacts\newbuild\`; không dừng tiến trình của nhóm.

Đã thêm `UserProfiles`, `ShippingAddresses`, migration `AddProfilesAndAddresses`, trang `/Account/Profile`, service kiểm quyền sở hữu và chọn địa chỉ đã lưu ở checkout. Snapshot giao nhận của đơn không đổi. Database thử nghiệm **BookUs_Codex_20261214** trên SQL Server LocalDB 17 đã được tạo riêng, chạy đầy đủ migrations và seed; không truy cập DB `BookUs` của nhóm. `Tests/LocalDbSmoke.csproj` đã xác minh tạo COD Unpaid/Pending, chặn Completed khi chưa xác nhận thu COD, hoàn tất Paid/Completed với receipt/điểm một lần, hủy đơn khác và hoàn tồn/điểm; kiểm tra lưu hồ sơ/địa chỉ. SQL Server trả **27 bảng ứng dụng vật lý**, không tính `__EFMigrationsHistory`; theo quy ước đếm tĩnh trong mục 5.3 hiện là **22 bảng được tính**, chưa đạt 25. Dữ liệu thử nghiệm chỉ nằm trong DB thử nghiệm; DB này được giữ lại để nhóm kiểm tra, không tự xóa.

Chưa kiểm tra trình duyệt ngoài TestServer, cạnh tranh SQL Server, VNPAY Sandbox thật hoặc nâng cấp DB EnsureCreated cũ. H-01 (quyền hoàn khoản thu trùng trên đơn còn hiệu lực) và H-04 (thời hạn giữ đơn/kho VNPAY chưa thanh toán) vẫn chờ nhóm chốt; thay đổi lượt này không phụ thuộc hai điểm đó. Các module like/comment/report/moderation/Follow/Reading List, quản trị tác giả/NXB và audit/tra cứu giao dịch vẫn còn. Số bảng thiếu phải được bổ sung theo nghiệp vụ, không tạo bảng chỉ để đạt chỉ tiêu.

Cập nhật: 14/12/2026, workspace D:\Homework\DotNet\BookUs, nhánh Thinh, HEAD 51b36ad.
Đây là hiện trạng source và bằng chứng đã có, không phải biên bản nghiệm thu đầy đủ.
Bản khảo sát trước cập nhật được giữ nguyên tại [BOOKUS_HANDOFF_20261214_before_update.md](BOOKUS_HANDOFF_20261214_before_update.md); không dùng các mô tả “chưa có” trong bản đó làm hiện trạng.

## 1. Mục tiêu và cách tiếp tục

**Mục tiêu hiện hành:** rà soát điểm còn vướng trước khi code, sau đó ưu tiên hoàn thành sản phẩm chạy được từ giao diện đến backend và lưu dữ liệu. Kiểm thử tự động để lượt sau; không cắt yêu cầu, validation, phân quyền, xử lý lỗi hoặc tính nhất quán dữ liệu.

Tiếp tục trên Thinh; kiến trúc Razor Pages + Service + API trong một ứng dụng ASP.NET Core, EF Core, SQL Server/LocalDB. Tận dụng phần đã có, không làm lại toàn bộ và không merge nhánh nháp tùy tiện.
Các goal ở mục 8 là mục tiêu công việc trong handoff, không phải kết quả đã hoàn thành.

**Quy trình bắt buộc cho lượt triển khai tiếp theo:**

1. Đọc các nguồn mục 2 và source. Báo cáo bảng rà soát ngắn theo mục 7; chưa sửa Word/ERD/ma trận/HTML thiết kế trong giai đoạn này.
2. Sau báo cáo, nếu không có blocker thì code ngay, không hỏi lại có bắt đầu không. Nếu cần quyết định nghiệp vụ, hỏi gộp một lượt, nêu đề xuất/ảnh hưởng; trong lúc chờ vẫn làm phần độc lập. Chỉ chặn phần phụ thuộc câu trả lời.
3. Không viết/chạy unit, integration, E2E; không tạo test scaffold, coverage hoặc CI test; không chạy bộ test có sẵn để kiểm tra tổng quát. Ghi tình huống vào [TEST_BACKLOG.md](../../TEST_BACKLOG.md). Giữ nguyên test hiện hữu, không xóa để né yêu cầu. Chỉ thị hoãn test của người dùng áp dụng cho lượt này kể cả quy tắc skill mặc định đòi test mới.
4. Được build, chạy app, mở UI kiểm tra nhanh luồng vừa làm; sửa lỗi build/runtime để sản phẩm hoạt động. Bảo mật/backend validation/xử lý lỗi vẫn phải làm trong implementation.
5. Bàn giao kết quả thực tế, thiếu cấu hình, phần thiếu, backlog test và quyết định chờ chốt. Không ghi thành công giả. Chưa commit/push/deploy; không sửa bản backup gốc.

Prompt tiếp tục nguyên văn ở mục 13. File [BOOKUS_HANDOFF.md tại root](../../BOOKUS_HANDOFF.md) chỉ dẫn về tài liệu này để prompt tìm đúng nguồn.

## 2. Nguồn làm chuẩn và thứ tự đọc

| Nguồn | Vai trò/cách dùng |
|---|---|
| [AGENTS.md](../../AGENTS.md) | Ponytail full; giữ đủ behavior/security/accessibility. Không tự init/redesign bằng Impeccable. Chỉ thị trực tiếp hoãn test trong prompt ưu tiên hơn quy trình test mặc định. |
| [Danh sách chức năng đã nộp](../Nhóm%207%20Danh%20Sách%20Đăng%20Ký%20Chức%20Năng.docx) | Word thứ nhất, phạm vi đăng ký bất biến; không ghi ngược phần bổ sung vào đây. |
| [Đặc tả đã chốt](../Dac_ta_he_thong_ban_sach_va_cong_dong_doc_sach%20%282%29.docx) | Word thứ hai; FR-01–18, BR-01–12, NFR-01–08; đối chiếu cả phần bổ sung/quyết định cuối. |
| [Thông tin môn học](../ThongTinDuAn.md) | Yêu cầu môn, số bảng, báo cáo/slides. Ý tưởng/ghi chú cũ không tự thành scope. |
| [Thiết kế tổng hợp](../DesignReview/BookUs_ThietKe_DeXuat.html) | Metadata schema, quyền, workflow; còn chênh lệch H-01–05 ở mục 5, không phải source đã triển khai đủ. |
| [Kiến trúc draw.io](../DesignReview/BookUs_KienTruc.drawio.xml) | Razor/API gọi Service dùng chung, Identity/cookie, SQL Server, VNPAY. |
| [ERD hiện hành](../DesignReview/BookUs_ERD.drawio.xml) | Bản người dùng đã chỉnh hiển thị; dùng bản này khi phát triển thiết kế được phép. |
| [Ma trận quyền](../DesignReview/BookUs_MaTranPhanQuyen.csv) | P01–P35; kiểm riêng P10/FR-10, P13 và P26–29/FR-13, P25/refund. |
| [Sơ đồ kiểm duyệt đã duyệt](../BookUs_Activity_KiemDuyet.drawio.xml) | File đang ở ProjectContext root; working tree đang thể hiện chuyển khỏi Unconfirmed. Nội dung đối chiếu khớp bản tracked cũ khi chuẩn hóa xuống dòng; không tự phục hồi/xóa/di chuyển lại. |
| [ERD backup gốc](../DesignReview/Originals/BookUs_ERD.original.drawio.xml), [ghi chú backup](../DesignReview/Originals/README.md) | Chỉ để đối chiếu; tuyệt đối không ghi đè. Ghi chú lịch sử có thể chứa đường dẫn/trạng thái Git cũ. |
| [IMPLEMENTATION_NOTES.md](../../IMPLEMENTATION_NOTES.md) | Ghi chú bản sửa code 14/12; các lệnh test trong đây là tài liệu lịch sử, không phải chỉ thị chạy trong lượt tiếp theo. |
| [BOOK_COVERS.md](../../BOOK_COVERS.md), [BOOK_COVER_MAPPING.csv](../../BOOK_COVER_MAPPING.csv), [SeedCatalog](../../Data/SeedCatalog.cs) | Đối chiếu bìa theo SKU ổn định; CSV không được app tự import. |
| [Context 7 PDF](../Unconfirmed/CODEX_PDF_CONTEXT.md) | Tham khảo có nguồn/trang; không thay hai Word hay biến tài liệu cũ thành quyết định đã duyệt. Không cần ưu tiên Studocu. |
| [TEST_BACKLOG.md](../../TEST_BACKLOG.md) | Ca kiểm thử hoãn, không phải kết quả PASS hay danh sách tính năng được phép bỏ. |
| [Source](../../Program.cs), Models/Pages/Services/Security/Controllers/Data | Bằng chứng implementation hiện tại; code không có quyền tự đổi yêu cầu. |

Khi tài liệu khác nhau, chỉ áp dụng quyết định đã được người dùng chốt rõ. Nếu vẫn mâu thuẫn, ghi chính xác nguồn và hỏi gộp; không tự chọn tài liệu mới nhất hoặc lấy code làm chuẩn nghiệp vụ.
Điểm/Follow/Reading List/like sách và comment là phần bổ sung đã chọn; phân biệt với phạm vi đăng ký, không sửa danh sách đã nộp để hợp thức hóa.

SHA-256 xác nhận lại trong lượt cập nhật này:

| Tài liệu | SHA-256 |
|---|---|
| Đặc tả Word | 62bc89405953e8b57ebb0318e086e440b8830cda36c0c9a76deb93fad81b6f35 |
| Danh sách đã nộp Word | ae90315c9b335ff49623df522379245e29591e7e844f442dd6581a9ae79890a6 |
| ERD hiện hành | ac7ff45c7b0585801c00d20552ccfc1d886d576e9b66b8e4d90300a7559a6eab |
| ERD backup gốc | 9caf90e77f0f6e14d1fd7a495470b195664835dbcc35aa2636cdccaee39f8259 |

## 3. Git và phạm vi bảo toàn

| Mục | Hiện trạng đọc ngày 14/12/2026 |
|---|---|
| Nhánh làm việc | Thinh, HEAD 51b36ad — update. |
| Ref origin/Thinh và origin/master lưu local | Cùng 51b36ad tại lúc đọc; lượt cập nhật handoff không fetch/ls-remote để xác minh GitHub mới hơn. |
| master local | ee4d7f9, chậm 3 commit so với ref origin/master. Không dùng master local làm baseline source mới nhất. |
| Upstream Thinh | Chưa cấu hình theo git branch -vv. Không tự sửa cấu hình Git trong lượt tài liệu. |
| Tài liệu/code đã track | AGENTS, ProjectContext/handoff, migrations, Tests, ghi chú triển khai và mapping bìa đã có trong Git. Các nhận định “chưa track/chưa có migrations” của khảo sát cũ đã lỗi thời. |
| Thay đổi có sẵn khi bắt đầu | Xóa tracked ProjectContext/Unconfirmed/BookUs_Activity_KiemDuyet.drawio.xml và thêm untracked ProjectContext/BookUs_Activity_KiemDuyet.drawio.xml; giữ nguyên. |
| Thay đổi của lượt này | Chỉ handoff, bản lưu handoff trước cập nhật, điểm vào ở root và TEST_BACKLOG.md. |
| CI/protection/quyền GitHub | Chưa xác minh mới. Chưa có workflow .github trong phần đã khảo sát; không khẳng định bảo vệ nhánh/CI đã bật. |

Không tự commit/push/deploy, checkout/reset hoặc sửa thay đổi có sẵn. Không đưa secret/password/token vào tài liệu/log/Git; không in nội dung cấu hình riêng.
Không suy từ ref lưu local rằng người nhận đã có DB hoặc tài khoản chạy được.

## 4. Quyết định nghiệp vụ đã chốt

### 4.1 Tài khoản và quyền

- Customer, Staff, Moderator, Admin là vai trò cố định trong code; role Identity cũ `OrderStaff` được nâng cấp an toàn khi initialize.
- Admin tìm/khóa/mở khóa tài khoản và gán/thay đổi vai trò qua UI. Không có UI tạo/sửa role hoặc bật/tắt từng permission.
- Kiểm quyền ở backend; kiểm quyền sở hữu đơn, hồ sơ, comment, list và điểm. UserId lấy từ phiên, không nhận actor do client tự khai.
- Moderator xử lý vi phạm thường, ẩn/xóa mềm; Admin xử lý trường hợp nghiêm trọng và quyền tài khoản. Chuyển cấp không tự khóa tài khoản.
- Người dùng chỉ sửa nội dung của mình. Admin/Moderator xử lý kiểm duyệt, không sửa nội dung thay tác giả.
- Định hướng kỹ thuật đã được rà soát: một tài khoản có thể mang nhiều role; Admin muốn kiêm xử lý báo cáo thường được gán thêm Moderator. Các tài khoản nghiệp vụ vẫn có quyền cá nhân với dữ liệu của chính mình.
- Kiểm tra lại quyền/phiên khi tài khoản bị khóa hoặc đổi role; bảo vệ Admin cuối cùng. Hai ý này là chi tiết bảo vệ triển khai, không phải yêu cầu thêm màn hình.

### 4.2 Catalog, giỏ, đơn và hủy

- Tên sản phẩm thống nhất **BookUs**. Giữ model catalog và quan hệ phù hợp từ Thinh.
- SKU tự sinh, duy nhất, ổn định. ISBN tùy chọn; nếu nhập phải chuẩn hóa, đúng ISBN-13/checksum và không trùng kể cả sách xóa mềm. Chưa hỗ trợ ISBN-10.
- Guest được xem và thao tác giỏ, **phải đăng nhập trước tạo đơn**. Giữ/hợp nhất giỏ qua đăng nhập/đăng ký; thông báo dòng không hợp lệ thay vì làm mất giỏ.
- Chốt giá/tên/SKU và địa chỉ tại lúc đặt; thay đổi catalog/address không làm đổi lịch sử đơn.
- Luồng đơn: Pending → Preparing → Shipping → Completed; Cancelled theo điều kiện. Không khôi phục đơn đã hủy qua callback.
- Khách chỉ gửi yêu cầu hủy khi Pending. Nhân viên kiểm lại và chấp thuận/từ chối có lý do; chỉ hủy trước Shipping. Gửi yêu cầu chưa hoàn kho/điểm.
- Giao hàng mô phỏng trong đồ án; không bán tại quầy, không API hãng vận chuyển.

### 4.3 COD và VNPAY Sandbox

- Hoàn chỉnh COD trước, sau đó tích hợp VNPAY Sandbox; **cả hai đều thuộc bàn giao**.
- Trạng thái đơn độc lập trạng thái thanh toán; COD mới tạo là Unpaid.
- Tài khoản được phân quyền xác nhận giao hàng và đã thu COD; lưu người/thời gian. Chi tiết thiết kế chọn một thao tác hoàn tất COD tại Shipping để cập nhật Completed + Paid.
- VNPAY: backend xác minh kết quả theo tài liệu tích hợp, chữ ký, mã tham chiếu, số tiền và trạng thái; không chỉ tin Return URL hoặc thông báo giao diện.
- Retry thanh toán trên cùng đơn có tham chiếu lần thanh toán riêng; không tạo lại đơn hay trừ lại kho/điểm. Thông báo lặp không tạo tác động lặp.
- Đơn bị hủy đã có tiền thu: theo dõi xử lý hoàn tiền, không tự tuyên bố đã hoàn khi chưa có căn cứ.
- Sandbox không phải production. Hoàn tiền trong thiết kế là theo dõi xử lý có căn cứ, chưa tự phát sinh yêu cầu tích hợp hoàn tiền production.

### 4.4 Review, bình luận, tương tác và kiểm duyệt

- Tạo review cần đăng nhập + có đơn Completed chứa sách đó; backend xác minh; tối đa một review/user/book. Sao nguyên 1–5 và nội dung không trắng.
- Sửa/xóa mềm review của mình; rating/count công khai chỉ tính review được phép hiển thị.
- Bình luận dưới review. Mọi reply nằm một cấp dưới bình luận gốc; đối thoại nhiều lượt và @người nhận không làm tăng độ sâu.
- Like review thuộc đăng ký; like sách và comment là phần bổ sung. Mỗi đối tượng tối đa một like đang hoạt động/user; đăng nhập và đối tượng phải truy cập được.
- Báo cáo review/comment có lý do, không tự làm ẩn; người gửi theo dõi kết quả của mình.
- Kiểm duyệt có nhánh không vi phạm, vi phạm thường và chuyển cấp nghiêm trọng; có log. Xóa mềm, không xóa mất dấu vết.

### 4.5 Follow, Reading List và điểm — phần bổ sung đã chọn triển khai

- Follow/unfollow: không tự follow, không trùng, không mở quyền dữ liệu riêng tư; không phát sinh bảng tin.
- Reading List = tủ sách, nhiều danh sách có tên, public/private. Chỉ chủ quản lý; private chỉ chủ xem kể cả người khác là Admin/Moderator hoặc follower.
- Chi tiết kỹ thuật được khuyến nghị: danh sách mới mặc định private.
- Điểm vừa tích lũy/xem lịch sử, vừa đổi giảm tiền sách. 1 điểm = 100đ; tối đa 50% tiền sách, không giảm ship, làm tròn xuống giới hạn số điểm.
- Tạo đơn trừ điểm sử dụng cùng transaction với đơn/kho; lỗi tạo đơn không mất điểm.
- Thưởng `floor((Subtotal - PointDiscountAmount) / 10000)` khi Completed **và** Paid, không tính ship; mỗi đơn một lần.
- Hủy thực sự hoàn điểm đã dùng một lần. Yêu cầu hủy/attempt thanh toán thất bại chưa làm hoàn điểm.
- Điểm không đổi thành tiền mặt; tách hoàn điểm khỏi hoàn tiền thực thu. Lưu tỷ lệ quy đổi/chính sách tại lúc đặt và ledger gắn đơn.
- Ví dụ: sách 200.000đ + ship 25.000đ − 500 điểm × 100đ = 175.000đ; thưởng 15 điểm sau hoàn tất và trả tiền.

## 5. Thiết kế còn mở và chênh lệch với implementation

### 5.1 Ba điểm thiết kế bắt buộc rà lại

“Ba điểm” trong prompt là **H-01, H-02, H-03** của handoff gốc; không được bỏ vì code đã xử lý một phần.

| Mã | Thiết kế còn vướng | Code hiện tại | Việc tiếp theo |
|---|---|---|---|
| H-01 | Ma trận P25 chỉ cho hoàn tiền đơn đã hủy, trong khi trường hợp thu trùng ở đơn còn hiệu lực cũng cần hồ sơ hoàn. | PaymentService.ReceiveAsync mở RefundCase cho thu trùng/thu sau hủy; ResolveRefundAsync giữ Paid cho đơn còn hiệu lực khi hoàn khoản thu thừa. | Đối chiếu lại căn cứ đã chốt; ghi lệch P25/HTML/ERD vào bảng rà soát. Không sửa tài liệu ở giai đoạn 1; không tự thu hẹp code hoặc mở rộng scope khi còn mâu thuẫn nghiệp vụ. |
| H-02 | Thiết kế chưa cụ thể hóa chống tạo đơn lặp; CheckoutRequestId + unique theo user chỉ là phương án khuyến nghị trước đây. | OrderService dùng ticket DataProtection gắn user, mã đơn, dòng/giá; Orders.Code unique; cùng ticket/nội dung trả đơn cũ, nội dung khác bị từ chối. | Rà atomicity/idempotency và khoảng cách thiết kế–code. Không bắt buộc thêm cột mới chỉ để giống tên phương án cũ khi hành vi đã đáp ứng. Hoãn test cạnh tranh vào backlog. |
| H-03 | P21/P23 và đường chuyển Completed phải cùng guard tiền, receipt/history/điểm một lần trong transaction. | OrderService.MoveAsync và PaymentRules kiểm COD giao+thu rõ ràng hoặc VNPAY Paid; ghi history/receipt/points trong transaction. | Rà mọi caller/handler không đi vòng guard; không coi code có guard là đã nghiệm thu trên SQL Server thật. |

H-01–03 là các điểm phản biện kỹ thuật từ bàn giao cũ; việc đồng bộ tài liệu chỉ làm ở giai đoạn phù hợp sau rà soát, không ghi đè bản gốc.
Nếu đối chiếu vẫn không đủ căn cứ quyết định nghiệp vụ, hỏi người dùng một lượt; các phần độc lập vẫn tiếp tục.

### 5.2 Hai cạnh nghiệp vụ liên quan còn phải theo dõi

- **H-04 — giữ kho/đơn chưa trả:** chưa chốt thời hạn và chính sách tự hết hạn. URL attempt VNPAY hiện có hiệu lực 15 phút; đó không phải quyết định tự hủy đơn/hoàn kho sau 15 phút. Không tự thêm auto-cancel. Có thể tiếp tục luồng nhân viên hủy hợp lệ, chỉ chặn phần tự động cần chính sách.
- **H-05 — request/attempt Pending:** code chặn Shipping khi còn yêu cầu hủy Pending; nhân viên hủy trực tiếp đóng request chờ. PaymentService không để attempt lỗi phủ định khoản đã thu và giữ Pending nếu còn attempt chờ. Cần rà màn hình/trạng thái chưa xác nhận, không đánh dấu toàn bộ đã nghiệm thu.

### 5.3 Số bảng và phần thiết kế chưa thành code

ERD/metadata HTML: 37 bảng vật lý, 27 được tính, 10 không tính theo quy ước đang dùng.
InitialSecurityCommerce hiện chứa 25 lệnh CreateTable, tương ứng **20 bảng được tính** nếu đối chiếu cùng metadata. Đây là đếm tĩnh migration, chưa phải schema SQL Server đã tạo.
Không được ghi “đã đạt 25 bảng” vì thấy 25 bảng vật lý; đích môn học vẫn ít nhất 25 bảng được tính, không tính bảng trung gian.

12 bảng thiết kế chưa có trong initial migration: UserProfiles, ShippingAddresses, BookImages, Comments, BookLikes, ReviewLikes, CommentLikes, ModerationReports, ModerationActions, ReadingLists, ReadingListItems, UserFollows. Bản cập nhật đầu tài liệu đã thêm UserProfiles và ShippingAddresses trong migration kế tiếp; hiện còn 10 bảng trong danh sách này chưa triển khai.
Đây là khoảng cách thiết kế–code cần rà yêu cầu cho từng bảng, không phải mệnh lệnh tạo đủ bảng bằng mọi giá.
Đặc biệt BookImages không có nghĩa đã chốt upload nhiều ảnh/bảng quản lý bìa mới; bìa hiện dùng Books.CoverImageUrl. Không thêm bảng vô nghĩa để đủ số; khi thiết kế thừa hoặc thiếu yêu cầu thì báo nguồn/ảnh hưởng trước.

## 6. Source hiện tại: có gì và chưa có gì

Các trạng thái dưới đây là đọc source, kết hợp bằng chứng kiểm tra trước yêu cầu hoãn test; **chưa phải xác nhận tất cả luồng chạy trên LocalDB/UI thật**.

| Luồng | Đã có trong source | Còn phải hoàn thiện/xác nhận |
|---|---|---|
| Catalog FR-01–03, FR-08 | Trang chủ/list/chi tiết/danh mục, Admin sách/danh mục; SKU tự sinh và bất biến, ISBN-13/checksum/unique, IsForSale/soft delete; category encode và chống cây vòng. | CRUD tác giả/NXB và phạm vi quản lý ảnh còn phải đối chiếu FR-08; chưa có màn hình riêng tương ứng trong Pages/Admin. Rà đủ yêu cầu và chạy nhanh trên SQL Server. |
| Identity/quyền FR-04, FR-14 | Register/Login/Logout; Customer lúc đăng ký; role cố định; policy bảo vệ Admin; AccountAdminService khóa/role/audit/stamp, bảo vệ Admin cuối cùng; UI tìm email và gán role/khóa. Bản cập nhật đã thêm hồ sơ/địa chỉ của chính mình và dùng địa chỉ ở checkout. | Chưa thấy màn hình đọc audit riêng P33; chưa kiểm tra giao diện trên trình duyệt thật. Không đồng nhất có Identity với xong FR-04/14. |
| Giỏ/checkout FR-05–07 | Guest cart lưu DB với cookie Secure/HttpOnly, merge khi đăng nhập; checkout ticket, ownership, snapshot, kiểm giá/tồn/điểm và transaction; giỏ thật thay TempData giả. | Chạy luồng trình duyệt/LocalDB, xử lý các vướng runtime phát hiện; không thay lỗi nghiệp vụ bằng thông báo thành công. |
| Đơn/COD/hủy FR-07, FR-09 | Lịch sử/chi tiết đơn cá nhân, Admin/Staff tìm mã/ngày/status; chuyển trạng thái/version, COD thu tiền khi hoàn tất; request cancel, quyết định có lý do, hủy trước Shipping, hoàn tồn/điểm. | Chạy vòng COD thật trên SQL Server; rà UI tra cứu giao dịch còn thiếu bộ lọc theo phương thức/thời gian/status như P24 (hiện lấy 100 dòng mới nhất). |
| VNPAY/refund FR-15 | Start URL Sandbox, attempt riêng; IPN kiểm chữ ký/merchant/reference/amount/result; Return chỉ đọc trạng thái; xử lý lặp/trễ/thu trùng; UI xử lý RefundCase có căn cứ. | Chưa xác nhận merchant/IPN công khai hoặc giao dịch Sandbox thật. Thiếu cấu hình thì ghi rõ, không giả Paid/refund thành công; H-01/H-04 cần theo dõi. |
| Review FR-10 | Tạo/sửa/xóa mềm của mình trên trang sách; completed purchase do backend kiểm, một user/book; rating/count tính lại, bỏ hidden/deleted, giữ hidden khi sửa. | Chạy UI/LocalDB; không coi review/rating là đã có hệ thống report/moderation. |
| Like/comment FR-11–12 | Chưa thấy model/service/page tích hợp tương ứng. | Thực hiện luồng like, comment/reply một cấp, ownership, visibility, soft delete. |
| Report/moderation FR-13 | Có sơ đồ đã duyệt, ma trận và role Moderator; chưa thấy module report/action/queue trong source. | Triển khai riêng luồng report → Moderator → Admin chuyển cấp, log/lý do/kết quả người báo cáo. FR-10 không thay FR-13. |
| Follow/Reading List FR-16–17 | Chưa thấy model/service/page tích hợp. | Làm theo phạm vi bổ sung đã chốt; list private chỉ owner, follow không mở quyền private. |
| Điểm FR-18 | PointAccount/ledger; dùng điểm khi checkout, cộng/hoàn cùng nghiệp vụ; số dư/lịch sử tại /Orders. | Chạy UI/LocalDB, bảo toàn công thức; không sửa số dư tay hay tạo điểm demo không có nghiệp vụ. |
| Seed/migrations | 2 migration SQL Server và snapshot; seed theo SKU/khóa tự nhiên, không gán Id identity cố định; không EnsureCreated/seed tự động lúc mở app. | Chưa chạy migration/khởi tạo trên LocalDB thật, chưa có upgrade đã kiểm chứng cho DB cũ. |
| Bìa/tài nguyên | Partial _BookCover fallback chữ có alt/aria; path local + mapping 9 SKU, seed giữ cover đã sửa; static files phục vụ file thêm sau build. | 9 JPEG còn thiếu, wwwroot/images/books hiện chỉ có .gitkeep. Fallback được chấp nhận trong lúc chờ ảnh thật; không chặn luồng cốt lõi. |
| Runtime/packages | net10.0; EF/Identity/PKCS 10.0.16; không còn suppress NU1903; layout link tới luồng thật, validation scripts được chỉnh. | Máy người nhận cần SDK/VS/LocalDB phù hợp. Chưa có bằng chứng UI đầy đủ/triển khai sản phẩm. |

SQL Server là chuẩn. Phần SQLite còn lại có chủ đích trong appsettings.json (nhánh cấu hình phụ), Program.cs (UseSqlite), package Microsoft.EntityFrameworkCore.Sqlite và Tests/Program.cs (SQLite trong RAM/EnsureCreated cho fixture).
Không biến SQLite của bộ test thành chuẩn demo/production. Không tự xóa provider/test cũ trong lượt hoàn thiện sản phẩm; nếu cần bỏ nhánh SQLite thì đánh giá riêng phần phụ thuộc.
Cấu hình private/environment có thể override cấu hình chung; khi chạy phải xác nhận provider/database thực tế mà không in secret.

## 7. Bảng rà soát đầu vào cho người tiếp theo

Đây là danh sách gợi ý có bằng chứng hiện có, **không thay báo cáo rà soát mới sau khi đọc toàn bộ nguồn**. Người tiếp theo phải cập nhật/thêm các xung đột phát hiện được.

Nhóm 1: cần người dùng quyết định, chặn phần phụ thuộc. Nhóm 2: tự xử lý kỹ thuật trong phạm vi đã chốt. Nhóm 3: có thể hoãn, vẫn chạy sản phẩm.

| Vấn đề | Bằng chứng file/mục | Ảnh hưởng | Cách xử lý | Có chặn code không |
|---|---|---|---|---|
| Thời hạn giữ kho/đơn chưa trả chưa chốt | Mục 5/H-04; IMPLEMENTATION_NOTES, PaymentService.StartAsync | Không đủ căn cứ auto-expire/auto-cancel | Nhóm 1 nếu cần triển khai tự động: hỏi gộp thời hạn, điều kiện retry và xử lý tiền đến trễ; đề xuất tạm giữ luồng nhân viên xử lý hợp lệ | Chỉ chặn tự động hóa phụ thuộc chính sách, không chặn phần khác |
| DB cũ chưa có migration history | Program Initialize guard; IMPLEMENTATION_NOTES phần DB | Initial không nâng an toàn DB EnsureCreated cũ; mất dữ liệu nếu reset | Khảo sát schema/DB đích chỉ đọc; chuẩn bị baseline/upgrade hoặc DB mới tên riêng, giữ nguyên DB cũ; cần quyết định khi ảnh hưởng dữ liệu/chọn nguồn | Chặn chạy trên DB cũ chưa có phương án; không chặn code độc lập |
| H-01–03 chưa đồng bộ thiết kế | Mục 5; P25, OrderService, PaymentService | Nhầm quyền refund, chống trùng, Completed/points | Nhóm 2 khi căn cứ đã chốt đủ rõ; nếu vẫn mâu thuẫn nghiệp vụ thì hỏi nhóm 1; không sửa thiết kế trong giai đoạn 1 | Chỉ chặn phần có mâu thuẫn thực sự chưa giải quyết |
| FR-10 không thay FR-13 | Hai Word FR-10/13; P10, P13, P26–29; sơ đồ kiểm duyệt | Có review nhưng thiếu báo cáo/kiểm duyệt | Nhóm 2: triển khai đầy đủ FR-13 riêng, tận dụng review đã có | Không, yêu cầu đã có |
| Thiếu profile/address/community/follow/list và lệch đếm bảng | Mục 5.3/6; ERD, initial migration; FR-04/08/11–13/16–17 | Chưa hoàn thành scope/NFR-08 | Nhóm 2: nối chức năng từ UI đến DB theo yêu cầu; điểm thiết kế nào chưa có căn cứ phải báo, không tự thêm bảng | Không chặn phần rõ yêu cầu |
| P24/P33 và các trang Admin còn thiếu | Ma trận; Pages/Admin/Orders và Accounts | Chưa đủ tra cứu giao dịch/audit và quản lý catalog theo phạm vi | Nhóm 2: rà đủ FR, nối UI/backend, giữ quyền tối thiểu | Không |
| Merchant/secret/IPN Sandbox chưa xác nhận | appsettings.Local.example.json; PaymentsController; mục 10 | Không thể xác nhận giao dịch Sandbox thật | Nhóm 2 cho tích hợp; gom thông tin cần cấp, tiếp tục COD và phần độc lập | Chặn giao dịch thật, không chặn code độc lập |
| 9 ảnh bìa thật đang thiếu | CSV; SeedCatalog; wwwroot/images/books; _BookCover | Catalog dùng fallback | Nhóm 3: giữ fallback; thêm ảnh đúng phiên bản/path khi có | Không |
| Inter/Google Fonts và độ bóng UI | wwwroot/css/site.css | Phụ thuộc hiển thị, không phải nghiệp vụ lõi | Nhóm 3: giữ fallback/font hiện tại; chưa tự redesign/suppress hook | Không |
| Test chưa bao phủ SQL Server/cạnh tranh/VNPAY thực | Bằng chứng mục 11; TEST_BACKLOG | Chưa thể tuyên bố nghiệm thu đầy đủ | Nhóm 3 về lịch thực hiện: chỉ ghi backlog, không chạy/viết test trong lượt này | Không chặn code; không được hoãn security/validation |

Không hỏi lại các quyết định đã chốt ở mục 4. Câu hỏi nghiệp vụ mới phải gộp, kèm nguồn mâu thuẫn, phương án đề xuất và ảnh hưởng.
Không coi thiếu ảnh, chưa chạy test hay muốn đổi font là blocker buộc dừng toàn bộ.

## 8. Goal và thứ tự làm việc

| Goal | Kết quả cần đạt | Tình trạng/điểm bắt đầu |
|---|---|---|
| G0 — Rà soát trước code | Đọc đủ nguồn, bảng vấn đề đúng mẫu, phân nhóm 1/2/3; câu hỏi gộp nếu cần. Không sửa thiết kế ở bước này. | Bắt buộc người tiếp theo thực hiện; mục 7 là đầu vào, không phải đã hoàn tất G0. |
| G1 — Chạy được trên SQL Server | Cấu hình riêng, phương án DB an toàn, migrations/seed trên DB phù hợp; HTTPS, bootstrap Admin và hướng dẫn dựng lại. | Có code/migrations, chưa có bằng chứng chạy LocalDB. Đừng dùng SQLite để thay đích này. |
| G2 — Vòng mua hàng COD hoàn chỉnh | Catalog → guest cart → login/register giữ giỏ → checkout → đơn cá nhân → nhân viên chuẩn bị/giao/thu COD → Completed/Paid/điểm → review. Kèm hủy/hoàn tồn/điểm và lỗi backend đúng. | Tận dụng code hiện có; ưu tiên sửa vướng build/runtime/UI để nối vòng hoàn chỉnh. |
| G3 — VNPAY Sandbox hoàn chỉnh | Cấu hình thật phù hợp; tạo attempt, Return/IPN xác minh, retry/lặp/trễ/thu trùng/refund; thiếu dịch vụ phải hiển thị đúng tình trạng. | Có integration code; chưa có bằng chứng giao dịch Sandbox thật. Có thể làm G4/G5 khi chờ cấu hình. |
| G4 — Cộng đồng và kiểm duyệt | Review FR-10 → like/comment/reply FR-11/12 → report và queue FR-13 → Moderator thường/Admin nghiêm trọng, ownership, logs và kết quả người báo cáo. | Review đã có; phần còn lại chưa tích hợp. Không trộn FR-10/13. |
| G5 — Hoàn thành scope còn thiếu | Hồ sơ/địa chỉ, catalog/tra cứu/audit còn thiếu theo tài liệu; Follow, Reading List public/private; điểm/history; migrations cho nghiệp vụ hợp lệ và số bảng theo môn. | Rà từng yêu cầu, không tự thêm upload, bảng tin, policy hay bảng cho đủ số. |
| G6 — Bàn giao sản phẩm thực tế | Chức năng chạy được/chưa chạy, lệnh dựng/chạy, thiếu cấu hình, demo account nếu thực sự đã tạo, kết quả build/runtime, backlog test và quyết định còn mở; cập nhật handoff. | Không commit/push/deploy. Thiếu mục tiêu phải nói rõ; không tự báo hoàn thành toàn bộ. |
| G7 — Kiểm thử sau | Thực hiện TEST_BACKLOG và tái kiểm tra bộ test cũ khi được yêu cầu lượt sau. | **Hoãn trong lượt theo prompt này.** Không tự viết/chạy test hay CI/coverage. |

Làm từng vòng đầu–cuối, ưu tiên G1/G2, sau đó G3/G4/G5 theo phụ thuộc. Không chờ thiếu merchant để đứng yên; không coi có P0 demo là được bỏ scope bổ sung đã chọn.
Không cần approval cho từng file/kỹ thuật thông thường. Không tự spawn agent hoặc merge nhánh chỉ vì có thể chia việc.
PageModel/Controller mỏng gọi Service chung; không nhân đôi tính tiền/quyền, không gọi HTTP vòng vào chính app, không thêm repository chỉ để bọc DbContext.

## 9. Những thuộc tính bắt buộc trong implementation

- Actor từ phiên, ownership kiểm ở backend; role cố định/multi-role theo ma trận. Private list không được mở chỉ nhờ Admin/Moderator/follow.
- Backend validation, CSRF với cookie/API, encode dữ liệu theo ngữ cảnh, soft delete/visibility, thông báo lỗi và log không lộ secret là phần sản phẩm; không được đưa hết sang “test làm sau”.
- Chốt snapshot sách/giá/SKU/địa chỉ; không sửa lịch sử đơn khi catalog/profile thay đổi.
- Giá/tồn/điểm server tính lại; tạo đơn/kho/điểm nhất quán, chống gửi lặp và không cho nhảy trạng thái hoặc cộng/hoàn hai lần.
- COD mới Unpaid; chỉ người có quyền xác nhận đã giao và thực thu. VNPAY chỉ Paid sau IPN hợp lệ; Return không làm chứng cứ tiền.
- Thành công đến trễ không hồi sinh đơn hủy; thu trùng là khoản riêng, hoàn khoản thừa không làm cả đơn Refunded. Không tự khẳng định tiền đã hoàn production.
- H-04 chưa chốt thì không tự thêm timeout đơn. Một attempt lỗi không được phủ định khoản đã thu; cần hiển thị trạng thái chờ xác nhận đúng.
- Review chỉ sau đơn Completed chứa sách của mình, một/user/book, 1–5 sao, nội dung không trắng; rating bỏ hidden/deleted. Sửa/khôi phục không gỡ hidden của kiểm duyệt.
- Comment/reply một cấp cùng review; báo cáo không tự ẩn; có nhánh không vi phạm/thông thường/chuyển Admin và log. Không sửa nội dung thay tác giả.
- Điểm: 1 điểm = 100đ; giảm tối đa 50% tiền sách, không giảm ship; thưởng floor((Subtotal − PointDiscountAmount)/10000) chỉ Completed+Paid. Ví dụ 200.000đ sách + 25.000đ ship − 500 điểm = 175.000đ, thưởng 15 điểm.
- Bảo vệ Admin khả dụng cuối cùng, đổi role/khóa vô hiệu phiên cũ; không lưu plaintext password.
- Không tự thêm AI/cloud/Docker/CI/CD, SMTP, social login, production payment, hãng vận chuyển, upload hoặc bảng tin. Chức năng thật trước trau chuốt giao diện, giữ khả năng dùng bàn phím/accessibility và thông báo lỗi.
- Không tự xóa database, chèn migration history để né upgrade hay reset dữ liệu người dùng.

## 10. Hướng dẫn chạy, cấu hình và tài nguyên

Đây là hướng dẫn cho người nhận, **không phải các bước đã thực hiện trong lượt cập nhật handoff**.

### 10.1 Công cụ và cấu hình

Môi trường đã được ghi nhận: Visual Studio 2026 + SQL Server LocalDB; project net10.0.
Xác nhận .NET SDK/workload web và LocalDB trên máy người nhận; không tự đổi framework/provider để né thiếu môi trường.

Chạy từ root repo. Tạo appsettings.Local.json từ appsettings.Local.example.json nếu chưa có; giữ file local ngoài Git/publish và không ghi đè cấu hình đã có.
Điền cục bộ:

| Khóa | Mục đích |
|---|---|
| UseSqlite = false | Giữ SQL Server là provider runtime chuẩn; kiểm cả environment/CLI override. |
| ConnectionStrings:DefaultConnection | Instance LocalDB/SQL Server và DB đích đã kiểm tra; không chép secret vào handoff. Mặc định DB tên BookUs, phải kiểm xem có dữ liệu cũ không. |
| Bootstrap:AdminEmail, Bootstrap:AdminPassword | Tạo Admin mới qua initialize; mật khẩu mạnh tối thiểu 12 ký tự. Không có tài khoản/mật khẩu demo cố định. |
| Vnpay:TmnCode, Vnpay:HashSecret | Thông tin Sandbox nhóm có quyền dùng, không đưa Git/log/chat. |
| Vnpay:ReturnUrl | HTTPS về /payments/vnpay/return trên origin đang chạy. |
| Checkout:ShippingFee | Mặc định 25.000 VND; không phải tích hợp hãng vận chuyển. |

IPN đăng ký riêng ở /payments/vnpay/ipn; máy chủ VNPAY phải gọi được HTTPS endpoint. Localhost không tự là IPN công khai.
Chưa xác nhận cấu hình merchant thật hay tài khoản demo đã được tạo. Chỉ công bố email/role của demo account nếu thực sự đã tạo; mật khẩu trao qua cấu hình/kênh riêng, không ghi tại đây.
Admin có thể gán Staff/Moderator cho tài khoản đã đăng ký; không coi seed có sẵn đầy đủ các tài khoản nghiệp vụ.

### 10.2 Database an toàn

Bình thường startup không migrate, reset hoặc seed.
Với DB SQL Server mới/trống đã xác nhận đúng đích, cấu hình bootstrap trước rồi dùng:

~~~powershell
dotnet build BookUs.csproj
dotnet run --project BookUs.csproj --no-launch-profile -- --Database:Initialize=true
~~~

Initialize chạy migration + seed rồi thoát, không mở web server. Lệnh này ghi DB: **không chạy mù lên DB hiện có**.
Nếu DB catalog cũ tạo bằng EnsureCreated chưa có migration history, guard sẽ từ chối. Khảo sát schema thật và lập baseline/upgrade, hoặc dùng DB mới tên riêng giữ nguyên DB cũ rồi chuyển dữ liệu có kiểm soát. Chưa có quy trình upgrade đã kiểm chứng.
SQLite cũ chưa có quy trình chuyển sang SQL Server; không đổi provider và trỏ vào dữ liệu cũ rồi mong tự nâng cấp.
Không tự xóa/khôi phục từ backup/đánh dấu migration đã chạy để né lỗi. Migration/seed để thay schema là công việc khác với thêm ảnh.

### 10.3 Mở ứng dụng

Sau khi DB đúng schema, có role/seed phù hợp:

~~~powershell
dotnet run --project BookUs.csproj --launch-profile https
~~~

Profile hiện khai báo HTTPS https://localhost:7186 và HTTP http://localhost:5144; dùng HTTPS cho auth/guest cart do cookie Secure. Nếu thiếu dev certificate, xử lý cấu hình chứng chỉ phù hợp; chưa chạy trust cert trong lượt tài liệu.
Vào /, /Books, /Cart, /Account/Register hoặc /Account/Login, /Checkout, /Orders; Admin tại /Admin/Books, /Admin/Categories, /Admin/Accounts; xử lý đơn tại /Admin/Orders.
Build/chạy và kiểm tra UI nhanh luồng vừa sửa được phép; không gọi lệnh dotnet test hay runner Tests/BookUs.Checks.csproj trong lượt theo prompt.

### 10.4 Bìa sách và tài nguyên thiếu

Giữ fallback chữ “Chưa có ảnh bìa” trong lúc chờ 9 ảnh thật; không bắt tải/tạo ảnh mới trước khi làm nghiệp vụ.
CSV đối chiếu bằng StableKeySKU, không dùng SeedBookId làm Book.Id thực tế, không cập nhật chỉ theo tên.
Các file đang chờ: ve-di-tuoi-tho.jpg, nha-gia-kim.jpg, dac-nhan-tam.jpg, tam-ly-hoc-ve-tien.jpg, rung-na-uy.jpg, clean-code.jpg, de-men-phieu-luu-ky.jpg, mat-biec.jpg, default.jpg.

URL app /images/books/<file>; file vật lý wwwroot/images/books/<file>; SeedCatalog.CoverFile và CSV phải khớp.
Nếu giữ tên/format JPEG theo mapping thì chỉ thêm file đúng nội dung/đường dẫn; không cần migration/reset.
Nếu đổi tên/format, đồng bộ CSV + seed cho DB mới và Books.CoverImageUrl qua Admin cho DB đã có; seed không ghi đè đường dẫn đã sửa.
default.jpg chỉ thuộc SKU KT-0002 đang ẩn, không phải fallback chung. Không tự dùng ISBN mẫu để khẳng định đúng ấn bản; tám ISBN sai đã bỏ, ISBN TN-0001 chỉ hợp checksum chưa xác minh thư mục sách.

Font Inter còn phụ thuộc Google Fonts và có sans-serif fallback; không chặn triển khai, không tự đổi thiết kế trong lượt rà soát.
VNPAY: đọc tài liệu tích hợp hiện hành khi thực hiện kết nối thật, [VNPAY Sandbox](https://sandbox.vnpayment.vn/apis/docs/thanh-toan-pay/pay.html); handoff không chứng nhận hợp đồng API hiện hành đã được xác minh lại.
Không phát sinh yêu cầu Cloudinary/CDN/upload cho bìa nếu không có chỉ thị mới.

## 11. Bằng chứng thực tế và giới hạn

| Thời điểm/phạm vi | Kết quả có bằng chứng | Giới hạn |
|---|---|---|
| Lượt đánh giá push trước chỉ thị hoãn test, ngày 14/12/2026; HEAD 51b36ad | dotnet build BookUs.csproj --no-restore thành công, 0 lỗi/0 cảnh báo. | Không chứng minh ứng dụng chạy trên LocalDB/UI thật. |
| Cùng lượt đánh giá trước đó | Runner hiện hữu Tests/BookUs.Checks.csproj: 71 kiểm tra qua; SQLite trong RAM + TestServer, SQL Server script/snapshot sinh không kết nối. | Đây là lịch sử, không chạy lại trong lượt handoff và không cho phép chạy test trong lượt tiếp theo. Không thay test SQL Server/concurrency/VNPAY thật. |
| Cùng lượt đánh giá trước đó | Audit NuGet không báo package có lỗ hổng theo nguồn lúc chạy. | Không phải chứng nhận bảo mật toàn bộ hay đảm bảo advisory mãi không đổi. |
| Lượt cập nhật handoff này | Đọc tài liệu/source, trích hai Word, checksum tài liệu, đối chiếu path ảnh/SKU, kiểm đếm tĩnh migration/thiết kế, trạng thái Git và sơ đồ chuyển vị trí. | Chỉ sửa tài liệu; không build/chạy app/test, không kết nối/migrate DB, không gọi giao dịch VNPAY thật. |

**Chưa có bằng chứng:** khởi tạo/chạy SQL Server LocalDB thật, nâng cấp DB EnsureCreated cũ, kiểm tra trình duyệt đầy đủ, cạnh tranh SQL Server, IPN/giao dịch Sandbox thật, nghiệm thu toàn bộ đồ án, chạy máy thứ hai hoặc deploy.
Không viết “đã kiểm thử đầy đủ”, “đã chạy toàn bộ tính năng” hoặc “master an toàn production” từ các kết quả trên.

Hồ sơ môn học còn cần: báo cáo theo khung thực tế giảng viên (ghi chú hiện có khoảng 70–90 trang), slides khoảng 15–20 trang, phân công, ma trận FR–màn hình–service–bảng–kịch bản test, sơ đồ cuối và hướng dẫn dựng DB. Đối chiếu khung/rubric thật, không coi số trang ghi chú là đã được xác nhận mới.
Chưa tạo báo cáo/slides/ảnh chụp sản phẩm trong lượt này.

## 12. Checklist bàn giao cuối lượt triển khai tiếp theo

- Nêu goal nào đạt/chưa đạt và chức năng đã chạy được thực tế; phân biệt có source, build qua, đã mở UI và dịch vụ chưa xác nhận.
- Ghi lệnh build/chạy, kết quả thực, provider/DB đích không kèm secret, cấu hình cần điền và demo account nếu thực sự đã tạo.
- Cập nhật phần còn thiếu, mâu thuẫn chưa chốt, H-01–05 và bảng vấn đề; không tự ghi quyết định thay người dùng.
- Cập nhật TEST_BACKLOG với kịch bản/đầu vào/kết quả mong đợi, liên hệ FR/BR và phần vừa thay đổi. Không ghi PASS nếu chưa chạy.
- Giữ test hiện có, không thêm/chạy test/coverage/CI test. Không dùng test bị hoãn để bỏ validation/security/accessibility.
- Giữ nguyên hai Word chuẩn và ERD backup gốc; giai đoạn 1 không sửa thiết kế. Nếu triển khai đòi đồng bộ thiết kế, chỉ làm sau báo cáo trong phạm vi được cho phép và ghi rõ căn cứ.
- Không commit/push/deploy. Giữ nguyên thay đổi có sẵn của người dùng, không gộp chúng vào phần việc của mình.
- Cập nhật tài liệu này theo source/bằng chứng mới, không sửa bản handoff lưu trước cập nhật hay bản ERD gốc.

## 13. Prompt tiếp tục nguyên văn

Sao chép toàn bộ khối dưới vào phiên làm việc tại root D:\Homework\DotNet\BookUs. BOOKUS_HANDOFF.md tại root dẫn đến handoff này; TEST_BACKLOG.md nằm tại root.
Khối này là chỉ thị dành cho lượt triển khai tiếp theo; lượt cập nhật handoff hiện tại chỉ chuẩn bị tài liệu, không tự thực hiện G0–G7.

~~~text
Tiếp tục project BookUs với mục tiêu: kiểm tra các điểm còn vướng,
sau đó ưu tiên hoàn thành sản phẩm chạy được. Phần kiểm thử làm sau.

GIAI ĐOẠN 1 — RÀ SOÁT TRƯỚC KHI CODE

Đọc BOOKUS_HANDOFF.md, tài liệu được dẫn trong handoff, hai file Word,
ERD hiện hành, ma trận quyền và source code.

Đối chiếu để tìm:
- Yêu cầu mâu thuẫn, thiếu điều kiện hoặc chưa chốt.
- Chức năng có trong đặc tả nhưng thiếu trong ERD/ma trận quyền,
  hoặc ngược lại.
- Luồng nghiệp vụ không đủ dữ liệu hay trạng thái để triển khai.
- Quyền thao tác chưa rõ hoặc không thống nhất.
- Chênh lệch giữa thiết kế và code hiện tại.
- Cấu hình, tài nguyên và dịch vụ bên ngoài còn thiếu.
- Ba điểm thiết kế còn mở đã được ghi trong handoff.

Kiểm tra riêng:
- FR-10 và FR-13 không bị trộn chức năng.
- SQL Server là chuẩn đã chọn; xác định phần cấu hình SQLite còn lại.
- Phạm vi COD/VNPAY phải theo quyết định hiện hành trong tài liệu.
- Ảnh bìa thiếu có thể dùng fallback trong lúc chờ ảnh thật.
- Đường dẫn ảnh và bảng ánh xạ đã chuẩn bị phải thống nhất.

Lập một bảng ngắn:
Vấn đề | Bằng chứng file/mục | Ảnh hưởng | Cách xử lý | Có chặn code không

Phân biệt:
1. Chặn triển khai, cần tôi quyết định.
2. Có thể tự xử lý bằng kỹ thuật trong phạm vi đã chốt.
3. Có thể hoãn mà sản phẩm vẫn chạy được.

Không coi code hiện tại là căn cứ để tự đổi yêu cầu.
Không tự chọn một phía khi tài liệu nghiệp vụ còn mâu thuẫn.
Chưa chỉnh tài liệu thiết kế trong giai đoạn rà soát.

GIAI ĐOẠN 2 — TRIỂN KHAI SẢN PHẨM

Sau khi báo cáo rà soát:
- Nếu không có vấn đề chặn, tiếp tục code ngay, không cần hỏi lại
  “có bắt đầu không”.
- Nếu cần quyết định nghiệp vụ, gom câu hỏi thành một lượt,
  nêu phương án đề xuất và ảnh hưởng.
- Trong lúc chờ, tiếp tục các phần độc lập, không phụ thuộc câu trả lời.
- Không hỏi xác nhận cho từng file hoặc từng thay đổi kỹ thuật thông thường.

Cách triển khai:
- Khảo sát và tận dụng code hiện có; không tự làm lại toàn bộ.
- Làm theo từng luồng nghiệp vụ hoàn chỉnh, từ giao diện đến backend
  và lưu dữ liệu, ưu tiên các luồng cốt lõi trong handoff.
- Hoàn thành chức năng thật trước khi trau chuốt giao diện.
- Phân quyền, kiểm tra dữ liệu phía backend và xử lý lỗi thuộc phần
  triển khai bắt buộc, không được hoãn cùng phần test.
- Dịch vụ thiếu cấu hình phải được ghi rõ; không hiển thị thành công
  giả hoặc coi giao dịch chưa xác minh là thanh toán thành công.
- Giữ phạm vi theo tài liệu đã chốt, không tự thêm tính năng.

GIAI ĐOẠN 3 — HOÃN KIỂM THỬ

Trong lượt này:
- Không viết hoặc chạy unit test, integration test, E2E test.
- Không tạo bộ khung test, không làm coverage hoặc cấu hình CI test.
- Không chạy lệnh test có sẵn chỉ để kiểm tra tổng quát.
- Ghi các kịch bản cần kiểm thử vào TEST_BACKLOG.md để thực hiện sau.

Được phép build, chạy ứng dụng và mở giao diện kiểm tra nhanh
các luồng vừa làm bằng công cụ sẵn có.
Nếu phát hiện lỗi khi build/chạy, sửa để sản phẩm hoạt động.
Không tuyên bố “đã kiểm thử đầy đủ”.

BÀN GIAO

Cung cấp:
- Chức năng đã chạy được và phần còn thiếu.
- Hướng dẫn chạy, cấu hình cần điền và tài khoản demo nếu đã tạo.
- Kết quả build/chạy thực tế; ghi rõ bước chưa thực hiện.
- Danh sách kiểm thử đã hoãn.
- Các quyết định còn cần tôi chốt.

Cập nhật handoff theo hiện trạng thực tế.
Không ghi đè bản backup gốc.
Chưa commit, push hoặc deploy.
~~~

