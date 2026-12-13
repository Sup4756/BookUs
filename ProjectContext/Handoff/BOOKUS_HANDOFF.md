# BookUs — bàn giao để tiếp tục triển khai

> Cập nhật 14/12/2026: đây là ảnh chụp hiện trạng **trước** lượt người dùng yêu cầu sửa code. Các mục “chưa có” bên dưới có thể đã được xử lý một phần. Đọc [IMPLEMENTATION_NOTES.md](../../IMPLEMENTATION_NOTES.md), [BOOK_COVERS.md](../../BOOK_COVERS.md) và bộ kiểm tra hiện tại để biết phần đã thay đổi; không dùng tài liệu khảo sát cũ thay cho nghiệm thu.

Ngày khảo sát: 13/12/2026, khoảng 23:37 (UTC+7). Workspace: `D:\Homework\DotNet\BookUs`.
Đây là tài liệu bàn giao kết quả đọc source và thiết kế, không phải biên bản nghiệm thu ứng dụng.

## 1. Đọc nhanh cho người nhận

Tiếp tục từ **nhánh Thinh** của repo [Sup4756/BookUs](https://github.com/Sup4756/BookUs). Các nhánh khác chỉ là bản nháp để tham khảo; không tự merge toàn bộ.
Dùng **Razor Pages + Service + API trong cùng một ứng dụng ASP.NET Core**, **SQL Server** làm DB chuẩn.
Tận dụng catalog đang có; bổ sung Identity/phân quyền, giỏ–đơn–COD, VNPAY Sandbox, cộng đồng, Follow/Reading List/điểm.
Không hiểu tài liệu thiết kế là các chức năng đã chạy. Phần lớn luồng ngoài catalog chưa có trên Thinh.

Trước khi lập migration: đọc mục 5 về các chi tiết thiết kế cần đồng bộ. Trước khi demo: xử lý các lỗi/rủi ro mục 6 và chạy các ca nghiệm thu mục 10.

**Không sửa danh sách chức năng đã nộp.** Không tự sửa đặc tả khi chỉ được yêu cầu review; nếu phát hiện mâu thuẫn, ghi vị trí và xin quyết định nghiệp vụ.
Không đưa secret, mật khẩu tài khoản seed, token VNPAY hoặc connection string vào tài liệu, log hay commit.

## 2. Nguồn làm chuẩn và thứ tự đọc

| Nguồn | Vai trò và cách sử dụng |
|---|---|
| [AGENTS.md](../../AGENTS.md) | Chỉ dẫn dự án. Coding dùng Ponytail full; giữ nguyên yêu cầu/validation/security/test. Impeccable không tự init/redesign. |
| [Danh sách chức năng đã nộp](../Nhóm%207%20Danh%20Sách%20Đăng%20Ký%20Chức%20Năng.docx) | Chuẩn phạm vi đăng ký, **bất biến**. Bổ sung sau này không được ghi ngược vào file này. |
| [Đặc tả đã chốt](../Dac_ta_he_thong_ban_sach_va_cong_dong_doc_sach%20(2).docx) | Quy tắc nghiệp vụ và nghiệm thu FR-01–18, BR-01–12, NFR-01–08. Phạm vi bổ sung được ghi riêng. |
| [Thông tin môn học](../ThongTinDuAn.md) | Ghi chú yêu cầu giảng viên, số bảng, tái tạo DB, báo cáo/slides; không tự coi nhận xét/ý tưởng cũ là tính năng đã chọn. |
| [Thiết kế tổng hợp](../DesignReview/BookUs_ThietKe_DeXuat.html) | Kiến trúc, schema, ma trận, trạng thái, checklist. **Còn các điểm mục 5 chưa đồng bộ vào file này.** |
| [Kiến trúc draw.io](../DesignReview/BookUs_KienTruc.drawio.xml) | Một ứng dụng, hai đầu vào Razor/API, Service dùng chung, Identity/cookie, EF Core/SQL Server, VNPAY. |
| [ERD đang làm việc](../DesignReview/BookUs_ERD.drawio.xml) | Người dùng đã chỉnh hiển thị. Dùng bản này để tiếp tục xem/xuất hình; không ghi đè bằng backup. |
| [Ma trận quyền CSV](../DesignReview/BookUs_MaTranPhanQuyen.csv) | 35 dòng P01–P35. Nội dung đối chiếu hiện khớp metadata trong HTML. Có điểm P25 cần sửa theo mục 5. |
| [ERD gốc dự phòng](../DesignReview/Originals/BookUs_ERD.original.drawio.xml) | Khôi phục từ dữ liệu đã tạo trước khi người dùng chỉnh. Chỉ là bản lưu gốc; không bao gồm sửa thiết kế về sau. |
| [Sơ đồ kiểm duyệt đã duyệt](../Unconfirmed/BookUs_Activity_KiemDuyet.drawio.xml) | Đã được người dùng duyệt; không mặc định toàn bộ thư mục Unconfirmed đều chưa duyệt. |
| [Context 7 PDF](../Unconfirmed/CODEX_PDF_CONTEXT.md) | Bản tổng hợp có nguồn/trang; sơ đồ cũ phải đối chiếu đặc tả. Không tuyên bố đã kiểm tra trực quan toàn bộ PDF từ bản chép này. Studocu không quan trọng theo người dùng. |

Không lấy file mới nhất làm nguồn đúng nhất. Nếu thiết kế/code khác yêu cầu, FR/BR và quyết định đã chốt là căn cứ đối chiếu.
Mâu thuẫn đã biết về tích điểm: danh sách đã nộp loại khỏi phạm vi đăng ký và dùng công thức tiền sách + ship; đặc tả FR-18/BR-05 bổ sung đổi điểm theo lựa chọn sau đó của người dùng. Giữ nguyên danh sách; trong báo cáo phân biệt **chức năng đăng ký** và **phần nhóm làm thêm**.

Dấu vân tay SHA-256 bản chuẩn tại lần đọc này:

- Đặc tả: `62bc89405953e8b57ebb0318e086e440b8830cda36c0c9a76deb93fad81b6f35`.
- Danh sách đã nộp: `ae90315c9b335ff49623df522379245e29591e7e844f442dd6581a9ae79890a6`.

## 3. Hiện trạng Git/GitHub

Các lệnh kiểm tra chỉ đọc: status, log/show, branch/for-each-ref, ls-tree/ls-files và ls-remote. Không fetch/pull/checkout/push.

| Mục | Kết quả |
|---|---|
| Nhánh local | Thinh, HEAD `1960bf1` — checkpoint |
| Nhánh Thinh trên GitHub tại lúc truy vấn | `e541c2278609fe7103fb0f1acc1aef80f89758d5` |
| Chênh lệch | Local ahead 1, behind 0 so với ref origin/Thinh; ref này khớp SHA vừa đọc trực tiếp từ GitHub. |
| Nội dung commit local đó | Chỉ xóa README.md 2 dòng; **không phải một commit chức năng chưa được đưa lên remote**. |
| Upstream của Thinh | Chưa cấu hình ở local. Đây là việc phối hợp Git cần thiết lập sau, không phải bằng chứng mất code. |
| Default branch trên remote | master, `ee4d7f9`; clone mặc định không vào Thinh. |
| Thay đổi tracked | Không có tại thời điểm khảo sát. |
| Untracked | .agents/, .codex/, .impeccable/, AGENTS.md, ProjectContext/. Các file mới của lượt này cũng nằm trong ProjectContext. |
| Tài liệu bàn giao trên GitHub | ProjectContext và AGENTS.md hiện untracked, nên người clone chưa nhận được chúng. Cần gửi kèm hoặc đưa vào Git có chọn lọc trong một bước được cho phép riêng. |
| README/migrations/CI | Local Thinh không có README, thư mục migrations hoặc workflow .github được track. Snapshot remote Thinh có README; không thấy migrations/workflow ở cây ref này. |
| API GitHub | GET metadata, branch protection, Actions và commit status đều trả HTTP 404 khi không đăng nhập. **Chưa xác minh repo private/public, quyền cộng tác, bảo vệ nhánh, CI/checks hoặc security alerts.** Không kết luận repo bị xóa/hỏng. |
| Kiểm tra secret có giới hạn | Không thấy mẫu private key/GitHub token/AWS access-key trong các text file đang track được quét; cấu hình đọc không có trường password/user trong connection string. Không kiểm tra toàn bộ lịch sử và không coi đây là chứng nhận không có secret. |

Người nhận cần quyền truy cập repo, chọn đúng Thinh và nhận bộ ProjectContext. Không dùng `git add .` để vô tình đưa toàn bộ cache, cấu hình agent, tài liệu không cần thiết vào repo.
Lượt này chưa commit/push hoặc gửi nội dung cho bất kỳ thành viên nào.

## 4. Quyết định nghiệp vụ đã chốt

### 4.1 Tài khoản và quyền

- Customer, OrderStaff, Moderator, Admin là vai trò cố định trong code; có tài khoản nghiệp vụ seed ban đầu.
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

## 5. Thiết kế đang dùng và các điểm bắt buộc đồng bộ

ERD hiện đề xuất **37 bảng**, **27 được tính**, **10 không tính** theo quy ước môn: tính Identity/phân quyền, không tính bảng trung gian.
Phép đếm thận trọng còn loại cả CartItems/OrderItems; không tự thêm bảng vô nghĩa để đủ số.
Có 64 quan hệ FK trong metadata; ERD chia 7 tab, quan hệ xuyên module ghi ở trường/chú thích.
Đây chưa là DB đã tạo, chưa là xác nhận giảng viên đã chấp nhận phép đếm. Sau migration phải đếm lại từ schema thật và giải thích từng bảng.

Bốn file thiết kế vẫn lưu nội dung trước vòng phản biện cuối; **không coi chúng đã đồng bộ các sửa sau**:

| Mã | Vị trí | Điều cần thực hiện trước khi dùng làm chuẩn |
|---|---|---|
| H-01 | P25 / RefundCases / luồng thu trùng | Hiện P25 chỉ cho đơn đã hủy nhưng thiết kế có thu trùng ở đơn còn hiệu lực. Cho phép hồ sơ hoàn của khoản thu trùng hoặc khoản cần hoàn do hủy. Hoàn khoản thu thừa không biến toàn bộ đơn còn hiệu lực thành Refunded. Phân biệt trạng thái khoản giao dịch/hồ sơ với thanh toán của đơn. |
| H-02 | Checkout / Orders | Chưa đặc tả cụ thể chống gửi tạo đơn lặp. Khuyến nghị thêm CheckoutRequestId + unique theo UserId; request lặp trả đơn cũ; cùng key nhưng nội dung khác phải bị từ chối. Commit khóa chống lặp cùng đơn/kho/điểm, không chỉ disable nút. Cập nhật ERD/dictionary và test. |
| H-03 | P21/P23 / Order service | Mọi đường chuyển Completed phải kiểm điều kiện tiền: COD xác nhận đã giao + thu tiền; VNPAY Paid. Không để handler chuyển trạng thái chung bỏ qua guard/cộng điểm. Hoàn tất + receipt/history + điểm trong transaction, đúng một lần. |
| H-04 | VNPAY / checkout | Làm rõ thời hạn trả tiền/giữ kho cho đơn chưa trả, điều kiện retry và kết quả khi hết hạn. Chưa có thời hạn cụ thể được người dùng chốt; không tự đặt rồi ghi là quyết định đã có. Có thể trước mắt cho nhân viên hủy hợp lệ, nhưng phải xử lý đơn treo và minh bạch trong demo. |
| H-05 | Trạng thái request/giao dịch | Định nghĩa xử lý yêu cầu hủy còn Pending khi đơn sắp Shipping; không để request treo vô hạn. Định nghĩa cách hiển thị Pending khi chưa có xác nhận tiền; một attempt lỗi không phủ định khoản đã thu. |

H-01–03 là kết luận phản biện kỹ thuật cần hoàn thiện; H-04–05 là các cạnh nghiệp vụ còn phải làm rõ trong triển khai.
Chi tiết đã khuyến nghị giữ: VNPAY Paid trước Preparing; COD giao+thu một thao tác; list mới private; tài khoản có thể nhiều role.
Không tự đổi đặc tả hoặc danh sách đã nộp để hợp thức hóa một thiết kế/code lệch yêu cầu.

## 6. Source hiện có và lỗi/rủi ro cần xử lý

Các phát hiện sau dựa vào đọc code; **chưa build/chạy để xác nhận hiện tượng runtime**.

| Ưu tiên | Căn cứ | Hiện trạng / việc cần làm |
|---|---|---|
| P0 | Program.cs; Pages/Admin/**/*.cs | Chỉ đăng ký Razor/DbContext/BookService; chưa thấy Identity/authentication và cơ chế bảo vệ Admin. Bổ sung trước khi coi khu vực quản trị an toàn. |
| P0 | Program.cs; appsettings.json | UseSqlite hiện true, trong khi đã chọn SQL Server. Chuyển có kế hoạch, không coi đổi một cờ là xong database. Không ghi connection string vào handoff. |
| P0 | Data/SeedData.cs | EnsureCreatedAsync, bỏ qua toàn bộ seed nếu đã có Categories, có nhiều SaveChanges. Cần migrations + seed lặp an toàn/khôi phục được dữ liệu thiếu, không bỏ dở nếu lần seed trước lỗi. |
| P0 | SeedData.cs, các entity Id | Đang gán Id số cụ thể. Khi chuyển SQL Server phải kiểm mapping identity và cách seed FK; có nguy cơ không phù hợp insert identity. Chưa kết luận lỗi chạy vì chưa thử. |
| P0 | Pages/Admin/Categories/Index.cshtml | Có Html.Raw tên danh mục trong thuộc tính JS onclick/onsubmit. Cần bỏ nhúng dữ liệu chưa encode vào JavaScript, dùng data attributes/encoding đúng ngữ cảnh; kiểm thử dấu nháy và XSS. |
| P1 | Pages/Books/Details.cshtml.cs | AddToCart chỉ đặt TempData rồi redirect, không ghi giỏ. Không đánh dấu giỏ hoàn thành chỉ vì có thông báo. |
| P1 | Services/BookService.cs | RecalculateRatingAsync chỉ đọc sách/log/SaveChanges; chưa query reviews để tính rating. |
| P1 | Models/Book.cs; Create/Edit PageModel | SKU nullable và nhập tay; ISBN chấp nhận 10–13 chữ số, chưa checksum. Chưa có IsForSale riêng. Chuẩn hóa theo FR-08, không chỉ đổi UI. |
| P1 | Data/SeedData.cs | Có 9 ISBN mẫu, 8 không hợp checksum ISBN-13. Số còn lại chỉ xác nhận checksum, không xác nhận ISBN thật thuộc đúng tên sách. Dùng dữ liệu kiểm chứng hoặc để null. |
| P1 | SeedData.cs; wwwroot/images | 9 đường dẫn ảnh bìa không có file tương ứng. Có fallback ở book card nhưng đó không thay thế bộ ảnh demo hoàn chỉnh. |
| P1 | SeedData.cs; BookService.cs | AverageRating/ReviewCount seed sẵn chưa có dữ liệu review chứng minh. Khi module review hoàn thành phải seed từ dữ liệu hợp lệ hoặc tính lại, không trình bày số giả như kết quả thực. |
| P1 | Create/Edit sách | Tạo/cập nhật sách và liên kết qua nhiều SaveChanges; rà transaction, FK tồn tại, danh sách ID trùng, lỗi unique do cạnh tranh. Chưa kết luận mọi thao tác này atomic. |
| P1 | BookUs.csproj | net10.0, EF Core/provider 9.0.4; đang suppress NU1903. Chưa audit dependency. Chốt bộ phiên bản tương thích có hỗ trợ, kiểm advisory thay vì coi suppression là xử lý. Không tự nâng package trong lượt bàn giao. |
| P1 | Pages/Shared/_Layout.cshtml | Link giỏ/đăng nhập là #; chưa gắn luồng thật. Footer còn chữ “mạng xã hội đọc sách”, cần chuẩn hóa theo phạm vi cộng đồng đã chọn. |
| P1 | wwwroot/lib, _Layout, partial validation | Kiểm việc nạp jQuery trước các script validation và fallback khi JS lỗi. Chưa xác minh validation phía client trong trình duyệt; backend luôn bắt buộc. |
| P2 | README/global.json/migrations/tests/CI | Chưa có hướng dẫn chạy đầy đủ tại local, chưa có bộ kiểm thử ứng dụng/workflow trên Thinh. Cần tài liệu tái tạo DB và kết quả chạy thực khi triển khai. |

Hiện có code catalog: Models gồm Books/Categories/Authors/Publishers/BookAuthors/BookCategories, DbContext, seed, trang chủ/danh mục/chi tiết và trang Admin sách/danh mục.
Chưa có trên Thinh các module hoàn chỉnh Identity/roles, cart/checkout/orders, COD/VNPAY, points, reviews/comments/likes, reports/moderation, Follow/Reading List.
Các nhánh nháp không tự chứng minh các module đó đã được tích hợp hay đúng đặc tả.

Microsoft lưu ý EnsureCreated không dùng để khởi tạo schema cùng Migrations: [Create and Drop APIs](https://learn.microsoft.com/en-us/ef/core/managing-schemas/ensure-created).
Không tự xóa DB hiện tại để chuyển đổi; trước thao tác có thể mất dữ liệu phải có kế hoạch giữ dữ liệu và quyền phù hợp.

## 7. Tài nguyên và dịch vụ bên ngoài

### Cần cho bản bàn giao

| Tài nguyên | Hiện trạng | Cách chuẩn bị |
|---|---|---|
| Ảnh bìa sách | Code/seed trỏ file local nhưng thiếu đủ 9 file. | Chuẩn bị ảnh được phép sử dụng và nguồn ghi nhận, hoặc bìa demo do nhóm tự làm; đặt trong wwwroot/images/books hoặc cập nhật mapping nhất quán. Thêm ảnh fallback thật. Không phụ thuộc hotlink khó kiểm soát. |
| Ảnh cụ thể đang thiếu | ve-di-tuoi-tho.jpg, nha-gia-kim.jpg, dac-nhan-tam.jpg, tam-ly-hoc-ve-tien.jpg, rung-na-uy.jpg, clean-code.jpg, de-men-phieu-luu-ky.jpg, mat-biec.jpg, default.jpg. | Phải khớp đường dẫn/tên/chữ hoa thường khi triển khai; kiểm cả file được Git theo dõi. |
| Google Fonts Inter | CSS @import Google Fonts, fallback sans-serif. | Chỉ là phụ thuộc hiển thị qua Internet, không phải nghiệp vụ bắt buộc. Đề xuất dùng system font hoặc đóng gói font kèm giấy phép để demo ổn định. |
| SQL Server | Provider đã tham chiếu, runtime DB chuẩn chưa thiết lập trong khảo sát. | Thống nhất SQL Server instance/LocalDB dùng chấm và cách kết nối riêng; SSMS là công cụ tùy chọn. Chuẩn bị migration + seed, không trao file DB riêng thay quy trình dựng lại. |
| VNPAY Sandbox | Phạm vi bắt buộc; chưa có tích hợp trên Thinh. | Cần cấu hình merchant thử nghiệm do nhóm có quyền dùng, secret giữ ngoài Git, tài khoản/kịch bản test và URL Return/IPN phù hợp tài liệu. Nếu chạy trên localhost, cần cách để máy chủ VNPAY gọi được endpoint IPN; không coi Return là thay thế xác nhận. |
| Bộ công cụ .NET/NuGet | net10.0; chưa kiểm môi trường Visual Studio người dùng. | Với net10.0, Microsoft nêu Visual Studio 2026 18.0 trở lên. Xác nhận phiên bản của thành viên/máy chấm, workload web và SDK phù hợp trước khi đổi framework hoặc cài gì. |

Nguồn phiên bản: [Microsoft — Install .NET on Windows](https://learn.microsoft.com/en-us/dotnet/core/install/windows).
Tài liệu tích hợp cần người triển khai đọc bản hiện hành: [VNPAY Sandbox](https://sandbox.vnpayment.vn/apis/docs/thanh-toan-pay/pay.html). Trong lượt này công cụ web không mở được trang; không giả định đã xác minh lại hợp đồng API/refund hiện hành.

### Không tự phát sinh yêu cầu

Không bắt buộc Cloudinary, CDN ảnh, AI, SMTP, đăng nhập Google, SignalR, hãng vận chuyển, production payment, microservices, Docker hoặc CI/CD.
Logo hiện là chữ BookUs/emoji, favicon local; chưa có căn cứ phải mua/tạo bộ nhận diện hay banner.
Nếu chủ động thêm upload ảnh, mới phải thiết kế giới hạn dung lượng/định dạng, tên file, đường dẫn và kiểm nội dung; chưa coi upload là scope được chọn.
Báo cáo/slides cần xuất ERD/kiến trúc/kiểm duyệt dễ đọc và ảnh chụp app thật sau kiểm thử; sơ đồ đang có không chứng minh UI đã chạy.

## 8. Thứ tự triển khai và phân công đề xuất

Tên người/commit chia việc chưa được chốt. Không gán nhiệm vụ theo comment cũ trong code như thể phân công còn hiệu lực.

1. **Một người phụ trách tích hợp nền tảng:** thống nhất VS/SDK/EF, SQL Server, IdentityDbContext và migration baseline; cập nhật H-01–03 vào thiết kế. Người này quản lý thứ tự migration và các file dùng chung.
2. **Identity + bảo vệ endpoint:** đăng ký/đăng nhập, seed role/tài khoản, backend policies, admin gán role/khóa; quyền sở hữu và refresh quyền phiên.
3. **Catalog + tài nguyên + dữ liệu chuẩn:** giữ phần phù hợp, sửa SKU/ISBN/IsForSale, ảnh bìa, encode UI, seed và dữ liệu rating.
4. **Giỏ + COD + đơn/hủy:** guest merge, checkout chống trùng, snapshot, atomic stock/points, hàng đợi đơn, trạng thái, xử lý cancel, xác nhận COD.
5. **VNPAY Sandbox:** PaymentService/attempt, IPN/Return, xác minh, retry, callback trễ/trùng, hồ sơ refund; không chờ cổng thanh toán trong transaction DB dài.
6. **Cộng đồng + kiểm duyệt:** review có bằng chứng mua, rating, comments một cấp, likes, report/escalate/log theo sơ đồ đã duyệt.
7. **Phạm vi bổ sung:** Follow, list public/private, hoàn thiện UI điểm và toàn bộ luồng cộng/dùng/hoàn điểm. Khung điểm trong checkout phải có từ bước 4, không vá công thức thanh toán ở phút cuối.
8. **Tích hợp và bàn giao:** kiểm thử theo mục 10, tái tạo DB sạch, chạy trên máy thứ hai, tài liệu hướng dẫn, báo cáo/slides và dữ liệu demo.

Các việc độc lập có thể phân chia sau khi đã thống nhất contract; đây không phải yêu cầu tự khởi chạy các agent hoặc tự merge code.

Ranh giới nên thống nhất trước: entity/enum/policy dùng chung, service interfaces/DTO, mã lỗi, ownership, transaction boundary, và ai sở hữu migration.
PageModel/Controller mỏng, gọi chung Service; không gọi HTTP vòng về API của chính app.
Không thêm repository chỉ để bọc DbContext. Không nhân đôi logic tính tiền hoặc phân quyền giữa API và Razor.

Quy trình phối hợp đề xuất: nhánh chức năng từ baseline Thinh đã thống nhất; PR nhỏ; một đầu mối merge/migrations; review bảo mật và nghiệm thu trước tích hợp.
Không push/merge vào GitHub trong lượt chuẩn bị này. Việc publish tài liệu/handoff lên repo phải được thực hiện riêng khi được yêu cầu.

## 9. Các điểm dễ bị bỏ sót khi làm

- Nhấn checkout hai lần, client retry, thông báo VNPAY lặp và hai request cùng dùng điểm/mua cuốn cuối.
- Chữ ký/mã giao dịch/số tiền/phương thức không khớp; kết quả thành công đến sau hủy hoặc sau một khoản đã thu.
- Refunded của khoản thu thừa khác với trạng thái thanh toán toàn bộ đơn. Không mất lịch sử thực thu.
- Đơn chưa trả giữ kho/điểm lâu; timeout/retry/hủy phải có hành vi hiển thị và quy tắc rõ.
- Giá/tồn đổi giữa lúc xem giỏ và đặt; thông báo cho khách xem lại, backend luôn tính lại.
- Làm tròn tiền/điểm, VND và đơn tổng tiền bằng 0; không tự gửi giá trị không hợp lệ sang VNPAY hoặc tự dựng tình trạng thu tiền.
- Khách gửi cancel khi Pending nhưng nhân viên xử lý khi đã Preparing/Shipping; điều kiện phải kiểm ở lúc ghi.
- Khóa/đổi role nhưng phiên cũ vẫn giữ quyền; chặn Admin cuối cùng.
- Đọc/sửa tài nguyên người khác qua ID; admin UI ẩn nút không thay backend policy.
- CSRF với cookie cho cả API AJAX; encode review/comment/category và không lưu/render HTML tùy ý.
- Xóa mềm/khôi phục không được tự bỏ trạng thái ẩn do kiểm duyệt; không tính review ẩn vào rating.
- Hành vi khi bình luận gốc bị xóa/ẩn và cách hiển thị reply cần nhất quán; giữ quan hệ/log, không tạo reply lồng sâu.
- Tên/ảnh sách và địa chỉ cũ trong đơn phải còn nguyên dù catalog/user thay đổi.
- Reset DB phải dựng lại được role, tài khoản demo, dữ liệu bán hàng và cộng đồng có quan hệ hợp lệ; seed không được dừng toàn bộ vì chỉ một bảng đã có dữ liệu.
- Dữ liệu demo phải tạo được review “đã mua” và điểm bằng đơn hợp lệ, không seed nhãn/điểm giả tách rời.
- Font/ảnh không tải, URL IPN không tới được, máy chấm thiếu SDK/SQL instance; chuẩn bị phương án demo và mô tả giới hạn thật.
- Phạm vi rộng so với hạn người dùng đã nêu là thứ Hai 14/12/2026. Ưu tiên luồng đầu–cuối và tích hợp sớm; không hứa hoàn thành toàn bộ hoặc tự cắt yêu cầu.
- Báo cáo viết song song với code: cập nhật thiết kế cuối, chứng cứ kiểm thử, sơ đồ và trách nhiệm từng người; không đợi xong code mới bắt đầu.

## 10. Nghiệm thu sau triển khai — chưa chạy trong lượt này

Mỗi FR/BR phải có tình huống thành công và lỗi quan trọng. Các ca dưới đây là checklist bàn giao, không phải kết quả PASS.

- [ ] Người mới clone đúng Thinh + nhận context, mở được solution, thiết lập cấu hình riêng và chạy theo hướng dẫn.
- [ ] Tạo DB SQL Server từ migrations trên DB mới; seed chạy lại không trùng, phục hồi dữ liệu thiếu theo kế hoạch; đủ ít nhất 25 bảng được tính từ schema thật.
- [ ] Guest xem catalog/review/public list, dùng giỏ; tạo đơn/tương tác gọi thẳng endpoint bị từ chối. Giỏ giữ và merge sau đăng ký/đăng nhập.
- [ ] Customer không đọc/sửa đơn, điểm, address, review/comment/list của người khác bằng đổi ID.
- [ ] OrderStaff không khóa tài khoản/gán role/kiểm duyệt; Moderator không xử lý đơn; Admin có chức năng theo role; private list chỉ chủ xem.
- [ ] Admin cuối cùng và phiên bị khóa/đổi role được xử lý đúng; password hash và không lộ secret trong lỗi/log.
- [ ] SKU tự sinh/ổn định/unique; ISBN null hợp lệ, ISBN13 sai checksum/trùng/xóa mềm bị chặn; ảnh bìa có file/fallback.
- [ ] Giỏ số lượng âm/0, sách ngừng bán, giá/tồn đổi; tạo đơn không một phần. Hai khách mua cuốn cuối chỉ có giao dịch hợp lệ thành công.
- [ ] Checkout gửi lặp trả cùng đơn; request giả giá/UserId/role/điểm bị backend bỏ qua hoặc từ chối đúng.
- [ ] COD mới Unpaid; đúng quyền mới xử lý đơn; không nhảy trạng thái. Completed + thu tiền + điểm chỉ một lần.
- [ ] VNPAY đúng số tiền sau đổi điểm; sai chữ ký/reference/amount không Paid; Return không tự xác nhận; IPN lặp/trễ/thu trùng xử lý đúng.
- [ ] Khách chỉ request cancel Pending; không hoàn điểm/kho khi mới request. Nhân viên cancel trước Shipping, đủ log và hoàn kho/điểm một lần.
- [ ] Refund có căn cứ; hoàn khoản thu thừa không hủy/hoàn cả đơn; hoàn điểm riêng tiền thực thu.
- [ ] Ví dụ 200.000đ sách + 25.000đ ship − 500 điểm = 175.000đ; chỉ Completed+Paid mới thưởng 15 điểm; tạo đơn lỗi không mất điểm.
- [ ] Chặn review nếu chưa có đơn hoàn tất chứa sách; một/user/book; rating đúng sau tạo/sửa/ẩn/xóa/khôi phục.
- [ ] Reply nhiều lượt một cấp; không gắn sang review khác; like/follow lặp không trùng, không tự follow.
- [ ] Report không tự ẩn; đủ nhánh không vi phạm/thông thường/chuyển Admin, lưu tác nhân/thời gian/lý do và kết quả cho người báo cáo.
- [ ] Reading List nhiều tên/public/private; owner-only; public không lộ sách không được hiển thị; biết ID/follow không mở private.
- [ ] Giao diện Việt/responsive, lỗi dễ hiểu; không lỗi JS ở validation, thao tác bàn phím và ảnh có mô tả phù hợp.
- [ ] Chạy kịch bản demo đủ COD và Sandbox trên máy thứ hai; ghi kết quả thật, lỗi còn lại và hướng dẫn tái tạo.

## 11. Hồ sơ cần giao ngoài source

Theo ghi chú môn học: báo cáo khoảng 70–90 trang hoặc hơn, slides khoảng 15–20 trang, sơ đồ phù hợp đặc tả và code cuối.
Cần khung báo cáo của giảng viên, tiêu chí chấm/biên bản khi có, danh sách đã nộp, phân công nhóm/cá nhân, ma trận FR–màn hình–service–bảng–test, hướng dẫn dựng lại DB và ảnh/kết quả kiểm thử.
Số trang và thứ tự phụ lục phải kiểm lại theo mẫu/tiêu chí giảng viên thực sự áp dụng; không coi ghi chú tổng hợp là bản rubric chính thức đã được xác minh toàn bộ.
Chưa tạo báo cáo/slides hoặc bộ ảnh sản phẩm trong lượt này.

## 12. Phạm vi đã thực hiện của lượt bàn giao

Đã đọc tài liệu/source, kiểm Git và remote refs, kiểm cấu trúc XML, đối chiếu matrix, file ảnh và checksum ISBN mẫu.
Chỉ tạo ERD backup và tài liệu bàn giao trong ProjectContext.
Không sửa ERD đang làm việc, ma trận, HTML, kiến trúc, hai Word, sơ đồ kiểm duyệt, source/config/dependency/DB.
Không cài dependency, build, chạy test ứng dụng, chạy app, migration, deploy, commit, push hoặc gửi tin nhắn cho thành viên.

Giới hạn: chưa render trực tiếp ERD trong draw.io/trình duyệt sau sửa; cấu trúc XML và nội dung đã được đối chiếu. Chưa có kết quả runtime và chưa truy cập được dữ liệu quản trị repo qua API GitHub.

