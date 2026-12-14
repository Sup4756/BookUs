# BookUs — TEST_BACKLOG

## Chỉ thị hiện hành 15/12/2026

Ưu tiên bản demo hoạt động trước, hoãn kiểm thử tự động. Lượt này chỉ build và thao tác nhanh giao diện ứng dụng thật; không viết/chạy unit/integration/E2E, runner hoặc CI test. Các kết quả 14/12 bên dưới là lịch sử, không phải lệnh chạy lại hay bằng chứng đã kiểm thử các sửa lỗi hôm nay. Ca mới TB-37–42 ở cuối tài liệu.

## Kết quả mới 14/12/2026 theo yêu cầu kiểm thử hiện hành

- Bản kiểm tra quyền Identity tiếp theo: Release build **0 warning/0 error**; runner **157/157** trên SQLite RAM + TestServer. Bao gồm seed role idempotent, bootstrap/demo account không ghi đè, mật khẩu yếu bị từ chối, nâng cấp OrderStaff→Staff, alias tương thích đến lần initialize, ma trận truy cập URL Customer/Staff/Moderator/Admin/Guest, owner-only order, và chặn Moderator/Staff khỏi quản trị trái quyền. Không chạy LocalDB smoke/VNPAY thật.

- Runner `dotnet run --project Tests/BookUs.Checks.csproj --no-launch-profile --no-restore -p:BaseOutputPath=D:\BookUs\artifacts\checks3\`: **79/79**, SQLite RAM + TestServer. Ca mới: hồ sơ/địa chỉ của chủ, địa chỉ mặc định duy nhất, từ chối sửa/xóa của người khác, từ chối tên trắng/email trùng, chặn guest và cho chủ mở trang hồ sơ.
- `Tests/LocalDbSmoke.csproj` trên database riêng `BookUs_Codex_20261214` (SQL Server LocalDB 17): **đạt** COD, guard thu tiền, receipt/điểm, hủy và hoàn tồn/điểm, lưu hồ sơ/địa chỉ. Migration mới đã chạy trên DB này. Chưa chạy ca đồng thời trên SQL Server.
- Các dòng “hoãn/chưa chạy” phía dưới là lịch sử của chỉ thị cũ; không áp dụng để phủ định kết quả mới trên. Các tình huống chưa có bằng chứng vẫn tiếp tục ở backlog.

Cập nhật 14/12/2026. Nguồn scope: [handoff](ProjectContext/Handoff/BOOKUS_HANDOFF.md), hai Word, FR/BR/NFR và ma trận quyền được dẫn trong đó.
**Tất cả các ca dưới đây đang HOÃN / CHƯA CHẠY trong lượt cập nhật tài liệu.** Không phải kết quả PASS hoặc code test mới.
Theo chỉ thị hiện hành: không viết/chạy unit, integration, E2E; không dựng scaffold, coverage hoặc CI test; không chạy runner có sẵn để kiểm tra tổng quát. Chỉ thực hiện kiểm thử ở lượt sau khi được yêu cầu.
Build/chạy app/kiểm tra UI nhanh luồng vừa làm được phép trong lượt triển khai, phải ghi kết quả riêng, không đổi tất cả backlog thành PASS.

Bộ runner có sẵn tại Tests/Program.cs đã từng qua 71 kiểm tra trên SQLite RAM + TestServer trước chỉ thị hoãn. Giữ lại runner, không tự chạy lại. Bằng chứng đó không thay thế các ca SQL Server/concurrency/Sandbox thật bên dưới.
Mỗi ca sau này cần ghi ngày, commit, môi trường/provider, dữ liệu, kết quả thực, lỗi/bằng chứng; không ghi secret hoặc mật khẩu.

## P0 — Nền tảng, quyền và luồng mua hàng

| ID | Nguồn | Kịch bản / đầu vào cần chuẩn bị | Kết quả mong đợi |
|---|---|---|---|
| TB-01 | G1, NFR-08 | Clone đúng Thinh, cấu hình riêng, dựng DB SQL Server mới trên máy khác bằng migrations + initialize; khởi động HTTPS | Chạy đúng provider, đủ role/seed hợp lệ; đếm bảng được tính từ schema thật, tối thiểu 25 theo quy ước; không nhầm số vật lý. |
| TB-02 | G1, mục DB handoff | DB cũ EnsureCreated có Books nhưng chưa migration history; DB có dữ liệu tùy chỉnh | Guard từ chối initial mù, dữ liệu giữ nguyên; sau khi có kế hoạch upgrade được duyệt thì nâng đúng schema/quan hệ, không xóa DB/chèn lịch sử giả. |
| TB-03 | Seed, FR-08 | Initialize/seed nhiều lần; thiếu liên kết; đã sửa cover/giá/tồn/ISBN | Không trùng, bổ sung thiếu đúng phạm vi, không reset dữ liệu người dùng; identity/FK đúng; không seed rating/nhãn mua giả. |
| TB-04 | FR-04/14, P03/30/31 | Đăng ký đúng/sai/duplicate email, giả role ở request, login sai nhiều lần, bootstrap email đã thuộc khách | Customer đúng; unique/validation; khóa đăng nhập theo policy; không tự nâng public account lên Admin, không lộ password/secret. |
| TB-05 | Ma trận P01–P35 | Guest/Customer/Staff/Moderator/Admin/multi-role gọi trực tiếp các endpoint được bảo vệ | Bổ sung thêm endpoint/đa-role và xác minh trên SQL Server thật; các route chính và quyền backend đã có runner SQLite/TestServer bao phủ; Moderator không xử lý đơn/khóa tài khoản; quyền cá nhân vẫn owner-only. |
| TB-06 | FR-14 | Khóa/đổi role khi đã có cookie; bỏ/khóa Admin cuối cùng; hai admin cập nhật cùng lúc | Phiên cũ mất quyền ngay theo thiết kế; Admin khả dụng cuối cùng được bảo vệ; audit đủ người/thời gian/lý do, không cập nhật một phần. |
| TB-07 | P04/07/09/10/12/15/16, NFR | Đổi ID để đọc/sửa tài nguyên cá nhân, đơn, điểm, review/comment, profile/address/list người khác | Ownership luôn kiểm phía server; không lộ private kể cả follower/Admin/Moderator; không ghi actor từ client. |
| TB-08 | Security/NFR | Request POST cookie không/giả CSRF; tên category/review/comment chứa dấu nháy, HTML/script; lỗi DB/provider | Chặn CSRF; encode đúng ngữ cảnh; không XSS; thông báo hữu ích và log không lộ secret; không coi lỗi kỹ thuật là thành công. |
| TB-09 | FR-01–03/08 | Tìm/lọc/phân trang, sách ẩn/ngừng bán/hết hàng; SKU mới/posted sửa; ISBN null/sai checksum/trùng cả soft-deleted | Catalog/chi tiết đúng visibility, hết hàng vẫn theo yêu cầu hiển thị; SKU unique bất biến; ISBN-13 hợp lệ; quan hệ FK hợp lệ. |
| TB-10 | FR-05 | Giỏ guest qua đăng nhập/đăng ký; có giỏ account sẵn, quantity vượt tồn khi merge, số âm/0/sách ngừng bán | Giữ/hợp nhất một lần, không âm thầm mất quantity; xóa/cập nhật đúng; cookie không lộ token, ownership đúng. |
| TB-11 | FR-06, H-02 | Double click checkout, retry cùng ticket/nội dung, cùng ticket đổi thông tin, ticket hết hạn/sai user | Một đơn với nội dung cũ hoặc từ chối rõ; không trừ kho/điểm lặp; không đơn thiếu dữ liệu. |
| TB-12 | FR-06/18 | Giá/tồn thay đổi sau khi xem giỏ, giả subtotal/UserId/discount; exception giữa lưu đơn và ledger | Server tính/kiểm lại; yêu cầu rà lại khi thay đổi; transaction không để đơn/kho/điểm một phần. |
| TB-13 | FR-06/18, SQL Server | Hai khách mua cuốn cuối; hai request dùng cùng số dư điểm; hai request tạo giỏ/order/role đồng thời | Không oversell/âm điểm/trùng nghiệp vụ; conflict/deadlock xử lý rõ, không mất dữ liệu; đo trên SQL Server, không suy từ SQLite. |
| TB-14 | FR-07/09, H-03 | COD Pending/Unpaid → Preparing → Shipping → Completed; sai role/version/nhảy bước/bỏ xác nhận thực thu | Chỉ đúng quyền/đúng trạng thái; Completed + Paid + receipt/history/points atomic một lần. |
| TB-15 | FR-07/09, H-05 | Khách request cancel Pending; staff xử lý khi Preparing/Shipping; request chờ khi chuyển Shipping; hủy trực tiếp/lặp | Request chưa hoàn kho/điểm; kiểm điều kiện tại lúc ghi; chặn Shipping còn request chờ; hủy hợp lệ hoàn một lần và đóng request/log có lý do. |
| TB-16 | FR-18/BR-05 | 200.000đ sách + 25.000đ ship, dùng 500 điểm; số dư thiếu/điểm âm/thập phân/vượt 50%, đơn lỗi/hủy | Trả 175.000đ, Completed+Paid thưởng 15 điểm, không tính ship; trừ/hoàn/thưởng đúng một lần; giữ snapshot chính sách. |
| TB-17 | FR-07/09/15/18, P20/24/33 | Lịch sử/chi tiết đơn/điểm; lọc mã/ngày/status/phương thức/giao dịch; audit UI; sửa sách/địa chỉ sau đặt | Đúng owner/role, bộ lọc theo tài liệu; snapshot lịch sử không đổi; ledger và audit truy vết được, không sửa/xóa tay. |

## P0 — VNPAY Sandbox và hoàn tiền

Chỉ thực hiện về sau với merchant được phép dùng, secret giữ riêng và endpoint IPN HTTPS truy cập được. Không giao dịch production.

| ID | Nguồn | Kịch bản / đầu vào cần chuẩn bị | Kết quả mong đợi |
|---|---|---|---|
| TB-18 | FR-15 | Thiếu merchant/secret/ReturnUrl, URL không HTTPS, tổng tiền ngoài giới hạn Sandbox | Lỗi cấu hình/giới hạn rõ ràng; COD vẫn độc lập; không fake Paid, không tự đổi phương thức. |
| TB-19 | FR-06/15/18 | Thanh toán Sandbox thật sau dùng điểm; Return trước IPN hoặc không có IPN | Amount/reference đúng; Return không tự ghi Paid; hiển thị chưa xác nhận khi chưa có IPN hợp lệ. |
| TB-20 | FR-15 | IPN sai chữ ký/merchant/reference/amount/result; tham số trùng, provider number thiếu/trùng, người khác Return | Không ghi nhận sai tiền; response/retry phù hợp hợp đồng VNPAY; không lộ đơn/secret, không chặn COD. |
| TB-21 | FR-15, H-01 | IPN lặp, hai attempt thành công cho một đơn, attempt lỗi đến sau đã thu, thành công đến sau hủy | Không hiệu ứng trùng; giữ Paid của khoản hợp lệ; mở RefundCase thu thừa/trễ, không hồi sinh đơn hủy. |
| TB-22 | FR-15, H-01/P25 | Hoàn khoản thu thừa đơn còn hiệu lực và tiền đơn đã hủy; xử lý refund lặp/sai quyền/thiếu căn cứ | Không biến cả đơn còn hiệu lực thành Refunded; trạng thái/log/ref riêng; không tuyên bố đã hoàn production. |
| TB-23 | H-04 | Chính sách giữ kho/đơn chưa trả sau khi người dùng chốt; retry/timeout/tiền đến trễ | Ca cụ thể bổ sung theo quyết định thật; không tự coi hạn URL 15 phút là timeout đơn. |

## P1 — Cộng đồng và scope chưa tích hợp

Các chức năng chưa có phải triển khai trước; việc ghi backlog không đánh dấu chúng đã hoàn thành.

| ID | Nguồn | Kịch bản / đầu vào cần chuẩn bị | Kết quả mong đợi |
|---|---|---|---|
| TB-24 | FR-10/P10 | Tạo/sửa/xóa/khôi phục review khi chưa mua, mua đơn chưa Completed, đã Completed; sao 0/6/thập phân/nội dung trắng; tạo trùng | Backend xác minh, một user/book, 1–5 nguyên; nhãn tự động, không từ client; chỉ sửa/xóa của mình. |
| TB-25 | FR-03/10/13 | Tạo/sửa/ẩn/xóa/khôi phục review; sách ẩn/account khóa; nội dung bị moderator ẩn rồi tác giả sửa | Rating/count đúng chỉ nội dung công khai; giữ dấu vết và hidden không bị bỏ để né kiểm duyệt; dữ liệu lịch sử còn truy xuất theo quyền. |
| TB-26 | FR-11/P11 | Like/unlike sách/review/comment nhiều lần và đồng thời, target ẩn/xóa, guest | Một like đang hoạt động/user/target; tổng đúng, không tương tác target không truy cập được; đúng phạm vi bổ sung. |
| TB-27 | FR-12/P12 | Reply nhiều lượt/@người nhận, parent khác review, reply-to-reply, người khác sửa, parent bị ẩn/xóa | Một cấp dưới gốc, cùng review; không giả tác giả/độ sâu; xử lý visibility nhất quán, không mất log/quan hệ. |
| TB-28 | FR-13/P13 | Báo review/comment có/thiếu lý do, xem kết quả bản thân, đổi ID xem người báo cáo khác | Target cụ thể + người báo; không tự ẩn, không lộ danh tính/kết quả riêng; theo dõi trạng thái đúng. |
| TB-29 | FR-13/P26–29 | Moderator đóng không vi phạm/ẩn-xóa mềm thường/chuyển Admin; Admin xử lý nghiêm trọng; chuyển cấp không đủ căn cứ | Đúng phân quyền; không tự khóa khi escalate, log người/thời gian/lý do; không sửa nội dung thay tác giả; FR-13 riêng FR-10. |
| TB-30 | FR-16/P14 | Follow/unfollow/self-follow/trùng/guest; theo dõi người có list private | Không tự/trùng; follow không cấp quyền dữ liệu private, không tự sinh feed ngoài scope. |
| TB-31 | FR-17/P02/15/16 | Tạo/đổi tên/public-private/xóa list, thêm trùng sách, biết ID private, follower/Admin truy cập; sách trong list bị ẩn | Owner-only với private, public không lộ sách không được hiển thị; không xóa sách/đơn/review; mặc định theo quyết định đã chốt. |
| TB-32 | FR-04/06/P04 | Hồ sơ và nhiều địa chỉ, backend validation/ownership; đổi địa chỉ sau đơn | Quản lý đúng user, không thay snapshot đơn; phần chưa chốt phải hỏi thay vì tự chọn. |
| TB-33 | FR-08/P17–19 | CRUD tác giả/NXB/danh mục/ảnh theo scope; liên kết trùng/FK mất/sách ngừng bán/unique cạnh tranh | Dữ liệu hợp lệ, transaction và lỗi rõ; không mất quan hệ/lịch sử, không cấp inventory adjust cho sai role. |

## P2 — Tài nguyên, giao diện và bàn giao

| ID | Nguồn | Kịch bản / đầu vào cần chuẩn bị | Kết quả mong đợi |
|---|---|---|---|
| TB-34 | BOOK_COVERS/CSV | 9 SKU, file đúng/sai tên/format/404, bìa null/hỏng, preview create/edit, file thêm sau build; DB ID khác SeedBookId | Ảnh/alt/fallback đúng; URL, seed, CSV, file thật thống nhất theo SKU; không cần reset DB; KT-0002 vẫn ẩn. |
| TB-35 | NFR/UI | Mobile/desktop/bàn phím, focus/label/error/validation, JS/font lỗi; đăng ký/login/cart/checkout/admin/review | Luồng dùng được, lỗi dễ sửa, backend không lệ thuộc client JS; không bỏ accessibility để nhanh demo. |
| TB-36 | G6 | Hướng dẫn clone/config/initialize/chạy trên máy thứ hai; demo COD + Sandbox; thiếu cấu hình dịch vụ/ảnh | Chạy tái tạo được trên SQL Server, trạng thái/thiếu cấu hình nói thật; không giả tài khoản/đã trả tiền; handoff khớp source và backup gốc còn nguyên. |

## Cách cập nhật trong lượt triển khai

### Bổ sung cho bản demo 15/12/2026 — hoãn kiểm thử tự động

| ID | Nguồn | Kịch bản | Kết quả mong đợi |
|---|---|---|---|
| TB-37 | FR-15, bộ lọc giao dịch | Lọc giao dịch thành công và kết hợp mã đơn/phương thức/ngày; giao dịch đã hủy | Giá trị thành công là Succeeded; bộ lọc mã đơn áp dụng cho cả giao dịch; kết quả đúng khi kết hợp điều kiện. |
| TB-38 | FR-10/13, kiểm duyệt | Moderator xóa review, tác giả sửa/đăng lại; xóa review của chính mình rồi đăng lại | Không tự hiện lại nội dung đã bị kiểm duyệt xóa, không tăng rating công khai; việc xóa của tác giả vẫn theo nghiệp vụ hiện có; audit còn nguyên. |
| TB-39 | FR-17, bộ lọc sách | List có sách ẩn/ngừng bán; xem list công khai; chủ xóa list hoặc bỏ sách đã ẩn | Không lộ sách không còn công khai; xóa hết liên kết thuộc list kể cả sách bị lọc, không lỗi FK; không thay quyền owner. |
| TB-40 | FR-13 | Báo review/comment với lý do Spoiler và mã lý do không hợp lệ | Tiết lộ tình tiết được chọn từ UI và backend chấp nhận; mã lạ bị từ chối; báo cáo không tự ẩn nội dung. |
| TB-41 | FR-13, lịch sử kiểm duyệt | Báo cáo có nhiều action: chuyển cấp rồi Admin kết luận | Hàng đợi và người gửi thấy lý do action mới nhất theo Id; người gửi chỉ đọc lý do của báo cáo thuộc mình. |
| TB-42 | FR-17, thêm sách từ chi tiết | Từ trang sách mở tủ, tạo danh sách rồi thêm sách ngay; đổi tên hoặc xóa list khi đang chọn sách | BookId được giữ sau POST/redirect; vẫn có thao tác thêm sách đang xem, không phải quay lại trang sách. |
| TB-43 | Hợp nhất 214f3d3, UI quản trị | Dialog chuyển trạng thái/hủy/refund, điều hướng phân trang/lọc; JavaScript bị tắt | Backend và CSRF vẫn kiểm tra đầy đủ; giữ bộ lọc sau POST; không bỏ form hoặc guard COD; bàn phím/focus dùng được. |
| TB-44 | Quyết định giữ seed team | Bật/tắt Demo:Accounts:Seed trong Development/BookUs_Demo và môi trường/DB khác | Chỉ reset hai tài khoản demo khi chủ động initialize với cờ bật; giữ guard môi trường/DB; không ảnh hưởng tài khoản khác hoặc password policy đăng ký. |
| TB-45 | Nhãn trạng thái chung | Order/payment/refund/point/report và giá trị chưa biết | RefundRequired, Succeeded và các trạng thái thực tế hiển thị đúng; không còn hai bộ nhãn lệch nhau. |
| TB-46 | Tủ sách và font sau hợp nhất | Tạo nhiều list public/private; menu/tên nhất quán; mobile và form/iframe quản trị | Không có workflow ba trạng thái riêng; giữ list đã có, owner/visibility; font đồng nhất, không phụ thuộc Google Fonts. |

### Hoàn thiện UI 15/12/2026 — kiểm thử tự động tiếp tục hoãn

| ID | Nguồn | Kịch bản | Kết quả mong đợi |
|---|---|---|---|
| TB-47 | UI checkout | Tên trắng, email sai, điểm vượt số dư/50%, ticket cũ, giỏ đổi khi đang mở form, gửi lại | Hiển thị lỗi dễ sửa, giữ thông tin người nhận/ghi chú; ticket được xử lý đúng, không tạo đơn lặp; tiền và điểm do backend quyết định. |
| TB-48 | UI hồ sơ | Form hồ sơ và địa chỉ độc lập; email trùng/sai, sửa địa chỉ lỗi rồi sửa lại, xóa mặc định | Chỉ validation form đang gửi; giữ dữ liệu nhập và đúng Id địa chỉ; không thay snapshot đơn hoặc quyền sở hữu. |
| TB-49 | Quản trị sách | 0/20/21 sách, trang vượt giới hạn; bộ lọc ngừng bán/hết hàng/ẩn, ẩn/khôi phục từ trang 2 | Phân trang và thống kê đúng IsForSale/IsDeleted; giữ bộ lọc/trang; nút thao tác truy cập được desktop/mobile. |
| TB-50 | UI đơn, kiểm duyệt, tài khoản | Gửi hành động thất bại/xung đột version ở bộ lọc hiện tại; ngày theo múi giờ máy chủ | Giữ bộ lọc/phân trang sau lỗi; không mất guard COD/role/reason; lọc ngày khớp ngày hiển thị. |
| TB-51 | Trang theo dõi | Có/không profile, tài khoản khóa, tên trùng/dài; SQL Server thật | Truy vấn dịch được, sắp xếp theo tên; không hiển thị email/UserName làm tên công khai; trạng thái rỗng rõ ràng. |
| TB-52 | Responsive, bàn phím và không JS | 320/390/768/834/1440px, zoom 200%, Tab/Shift+Tab/Escape/phím mũi tên; JS tắt | Không mất nội dung hoặc hành động; dialog đúng focus, tab ARIA khớp panel; menu/form/lọc và các luồng chính vẫn truy cập được. |
| TB-53 | Trang lỗi và riêng tư | 400/403/404/500, URL giả, private list và đơn người khác, API/payment callback | Trang HTML có hướng quay lại, status đúng, không lộ dữ liệu; hợp đồng API/callback và phân quyền không đổi. |

H-04/tự hết hạn đơn được người dùng xác định ngoài scope trong phiên hiện tại. Không triển khai hoặc đưa TB-23 thành điều kiện chặn demo.

Thêm hoặc chỉnh ca liên quan luồng vừa thay đổi, dùng ID mới ổn định, ghi nguồn yêu cầu và expected behavior. Đưa câu hỏi chưa chốt vào handoff; không đoán rồi ghi expected behavior như đã chốt.
Khi được yêu cầu kiểm thử lượt sau, ưu tiên P0 trên SQL Server, tiếp đến cộng đồng/phân quyền và bàn giao; chạy lại bộ test hiện hữu nếu còn phù hợp. Chỉ lúc đó mới chọn công cụ/thêm test cần thiết, không tạo khung trước trong lượt hiện hành.
