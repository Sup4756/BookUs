# BookUs — audit sau triển khai Backend

Ngày kiểm tra: **21/12/2026**. Nhánh **`feature/backend-api`**, HEAD **`791a7d277ef51ddd3c937fc84131f6e967d35f2c`**; implementation Backend vẫn là thay đổi chưa commit. Đây là kiểm tra lại code và chạy lại bằng chứng, không mặc định kết luận của người triển khai đúng. Không đổi implementation/config, không commit/push/merge/reset/stash, không áp migration hoặc seed trên DB chính.

## A. Executive Summary

**Backend có nền tảng chạy độc lập và đủ để tiếp tục phát triển, nhưng chưa nên bàn giao dưới nhãn “Backend hoàn tất, sẵn sàng tích hợp/chấm lại”.** API JWT, role tùy chỉnh, các luồng COD/order/review/moderation và migration có bằng chứng chạy thực tế. Hai vấn đề cần xử lý trước là **quyền bị thu hồi vẫn dùng được qua Razor cũ** và **cảnh báo giá/tồn bị xóa khi đổi số lượng giỏ**.

Kết quả quan trọng:

- Đọc trực tiếp DOCX: **55 gạch đầu dòng / 15 nhóm**. Ma trận B giữ nguyên nội dung từng gạch; không tự suy thành điểm của giảng viên.
- Chạy lại Release build: **0 warning, 0 error**. Chạy lại runner **212/212** và API smoke **49/49** đều đạt. Các con số này có thật, nhưng không chứng minh mọi tiêu chí đều đạt.
- Thực hiện thêm **60 probe tập trung** trên SQL Server riêng: **53 khớp kỳ vọng, 7 không khớp**. Hai probe tái hiện cùng lỗi quyền, hai probe tái hiện overflow pagination, hai probe là lỗi contract; không phải bảy lỗi độc lập. Một số probe chỉ ghi nhận cấu hình, ví dụ CORS chưa bật, không phải nghiệm thu tính năng.
- **P0/N01:** user vẫn có tên role Admin nhưng đã mất cả `Catalog.Manage` và `Role.Manage` không sửa sách được bằng API (403), vẫn ẩn được sách bằng cookie qua Razor `SoftDelete`. Cần host Razor cũ đang chạy và đăng nhập hợp lệ; không phải guest tự lên Admin hoặc JWT bị phá.
- **P1/N02:** giá100.000→90.000 làm cart báo changed; chỉ PUT đổi quantity thì changed biến mất và quote200, dù chưa acknowledge.
- Backup trước migration đã **RESTORE thật sang DB riêng**, không chỉ VERIFYONLY; áp8→9 migrations, giữ nguyên toàn bộ cột cũ của38 bảng, DBCC không lỗi. Dữ liệu chính được đọc đối chiếu và không bị đổi.
- Publish riêng và chạy **Production trên máy local** thành công, không Razor view/app assembly hoặc local secret trong publish. Đây chưa phải nghiệm thu deployment/certificate công khai.
- **VNPAY thật, UI mới và AI mới chưa nghiệm thu.** Các callback có key fixture và VNPAYDEMO không được tính là giao dịch Sandbox thật. `/Learn` hiện là trang mở dịch vụ ngoài, không chứng minh AI hoạt động.

**Đề nghị về commit:** chưa commit/bàn giao như một bản Backend đã hoàn tất. Có thể checkpoint WIP trên branch riêng nếu cần, nhưng phải ghi rõ N01/N02 và các blocker. Trước commit bàn giao, sửa N01/N02, thống nhất lại lỗi/contract đang sai và chạy lại kiểm tra tương ứng. Không nhất thiết phải đợi UI/AI hoặc merchant để commit phần Backend độc lập đã sửa đúng; vẫn phải ghi trạng thái BLOCKED của phần tích hợp. Lượt audit này không thực hiện commit.

Trước chấm lại cần: quyền nhất quán trên mọi bề mặt còn được chạy; cảnh báo checkout không bị mất; UI hiển thị ETA và các bước xác nhận/return thực tế; UI/AI được đồng bộ, audit và nối API; có bằng chứng Sandbox thật; chốt giảng viên có yêu cầu mã hóa payload ngoài HTTPS hay không.

### Nguồn và cách đánh giá

Nguồn chính thức là [Nhóm 7 Danh Sách Đăng Ký Chức Năng.docx](<../ProjectContext/Nhóm 7 Danh Sách Đăng Ký Chức Năng.docx>). Đã đọc XML nội dung Word trực tiếp, phân tách đúng I.1–I.6/II.1–II.9, không sửa file. Các yêu cầu bổ sung ưu tiên hơn chính sách role cố định cũ.

Đã đối chiếu [reassessment](../artifacts/BOOKUS_REASSESSMENT_20261220.md), [báo cáo triển khai](BACKEND_IMPLEMENTATION_20261221.md), [hướng dẫn chạy](BACKEND_API.md), [contract](API_CONTRACT.md), [traceability cũ](BACKEND_TRACEABILITY.md) với source hiện tại. Không xem tên controller, tài liệu hoặc tổng số test là bằng chứng hoàn thành. Các báo cáo cũ được giữ nguyên, điểm khác được ghi tại đây.

Audit tập trung vào project/entry point, toàn bộ controller API, shared service/model/context/migration liên quan chức năng bắt buộc, bề mặt Razor cũ có thể xung đột, cấu hình và test. Ảnh/slides/PDF tham khảo không được dùng làm bằng chứng implementation. Không xác nhận code local là phiên bản mới nhất trên máy teammate; không fetch/merge source mới trong lượt này.

Quy ước:

- **PASS:** hành vi trong gạch đăng ký có bằng chứng code và kiểm tra đạt ở bề mặt được nêu, gồm API hoặc Razor hiện có. Không đồng nghĩa giao diện mới/E2E/production đã nghiệm thu.
- **PARTIAL:** thiếu một phần tiêu chí, có lỗi đã tái hiện, hoặc chỉ xong Backend của tương tác UI.
- **FAIL:** yêu cầu hoạt động sai hoặc thiếu hẳn; có bằng chứng cụ thể.
- **UNVERIFIED:** có implementation nhưng chưa có đủ bằng chứng xác minh.
- **BLOCKED:** điều kiện ngoài như source/merchant/callback chưa có.

PASS có fixture thanh toán chỉ áp dụng quy tắc xử lý dữ liệu của Backend, không áp dụng việc kết nối VNPAY thật. Các tiêu chí yêu cầu vòng giao dịch thật được tách BLOCKED.

## B. Ma trận chi tiết chức năng đăng ký

| PASS | PARTIAL | FAIL | UNVERIFIED | BLOCKED | Total |
|---:|---:|---:|---:|---:|---:|
| 42 | 10 | 1 | 0 | 2 | 55 |

Đường dẫn API trong bảng dùng prefix **`/api/`**, trừ `/images`, các đường dẫn Razor và dòng ghi rõ khác. Ký hiệu code: `*Controller` ở `Backend/Controllers`; `TokenService` ở `Backend`; các `*Service`, `PaymentRules`, `CatalogRules` ở `Services`; `PermissionAccess/PermissionHandler/CurrentActor` ở `Security`; ràng buộc DB ở `Data/ApplicationDbContext.cs`, `.Commerce.cs`, `.Api.cs` và các model/migration tương ứng.

Bằng chứng **R** = runner `Tests/Program.cs` 212 checks, đã chạy lại; **S-core/payment/edges** = `Tests/api_smoke.py` 30/10/9 checks, đã chạy lại; **A/E/C/L** = probe mới trong chính lượt audit. Mã A01 có hai biến thể, A07 có bốn, E01/E08 có hai; xem tên đầy đủ trong log/JSON. Cột cuối phân biệt điều đã chạy, giới hạn và vấn đề còn thiếu.

<!-- MATRIX_START -->

| Mã | Nội dung đăng ký (nguyên gạch Word) | API | Implementation | Logic / validation / permission / ownership / DB | Bằng chứng đã chạy lại / probe audit | Trạng thái | Kết quả thực tế / thiếu sót |
|---|---|---|---|---|---|---|---|
| I.1.1 | Người dùng đăng ký, đăng nhập và đăng xuất. Mật khẩu được lưu bằng cơ chế băm phù hợp của nền tảng; hệ thống không lưu mật khẩu dạng văn bản thuần. | POST auth/register, login, logout; GET auth/me | AuthController.Register/Login/Logout; TokenService.LoginAsync/LogoutAsync; Identity UserManager | Register chỉ Customer; password policy/Identity hash; logout theo session. AspNetUsers unique email; ApiSessions/RefreshTokens có FK/hash unique. | R: register/login, weak password, password không bị seed đổi; S-core: JWT/refresh/logout; E06/E07 | **PASS** | JWT chuẩn 3 đoạn; logout-all làm cả hai access token và refresh trả401. Không đồng nghĩa browser token strategy đã chốt. |
| I.1.2 | Phân biệt ba vai trò: Quản trị viên (Admin), Nhân viên xử lý đơn và Kiểm duyệt viên (Moderator). Mỗi vai trò chỉ được xem và thực hiện các chức năng được cấp quyền. | GET auth/me; admin/roles; các route admin/moderation | PermissionAccess.ForUserAsync; PermissionHandler; root Program policies | API union permission DB, role mặc định Admin/Staff/Moderator. Legacy còn RequireRole theo tên. | S-core custom role/403; A32/A33; L01 | **PARTIAL** | API đúng; legacy Admin đã mất Catalog.Manage/Role.Manage vẫn thực hiện mutation. N01. |
| I.1.3 | Kiểm tra quyền ở phía máy chủ đối với thao tác quản trị, cập nhật đơn và kiểm duyệt. | admin/books/{id}/visibility; Razor Admin/Books?handler=SoftDelete; admin/orders; moderation/reports | CatalogController.Hide; Pages/Admin/Books/IndexModel.OnPostSoftDeleteAsync; Program.cs:77 | API policy Catalog.Manage; service order/moderation kiểm live permission. Handler ẩn sách legacy chỉ dựa role Admin và ghi DB trực tiếp. | A35, L01; S-core worker/moderator | **FAIL** | Đã tái hiện: API403 nhưng cookie legacy vẫn ẩn sách, kể cả không còn Role.Manage. N01/P0; không phải guest hay phá JWT. |
| I.1.4 | Admin tìm tài khoản, khóa hoặc mở khóa tài khoản theo chính sách; lưu người thực hiện, thời gian và lý do. Khóa tài khoản không xóa đơn hàng hoặc đánh giá cũ. | GET admin/users?q=; PUT admin/users/{id}/lock; GET admin/account-audit | AccessController.Users/Lock/AccountAudit; RoleManagementService.SetUserAsync | Account.Manage, reason bắt buộc; đổi IsLocked/SecurityStamp và audit trong transaction, không xóa account/orders/reviews. Guard admin khả dụng cuối. | R: locked cookie, last admin, role mutation; S-core lock/unlock and revoked JWT; A34 audit | **PASS** | User bị khóa bị401, mở khóa/login lại được; audit có actor/time/reason. Data-preservation38 bảng cũng được xác minh riêng. |
| I.2.1 | Hiển thị danh sách, tìm kiếm và xem chi tiết sách; tạo mới, cập nhật thông tin, ẩn sách hoặc chuyển sách sang trạng thái ngừng bán. | GET books, books/{id}; GET/POST/PUT admin/books; PUT admin/books/{id}/visibility | CatalogController; CatalogManagementService.SaveAsync; global Book filter | Catalog.Manage cho admin API; q/title/SKU, soft hide/ngừng bán; public chỉ sách được bán. Không xóa lịch sử. | S-core create/update/search; A10 visibility; R catalog UI/save | **PASS** | CRUD/visibility hoạt động khi có quyền; lỗi thu hồi quyền ở bề mặt legacy được ghi riêng tại I.1.3/N01. |
| I.2.2 | Quản lý tên sách, ảnh bìa, mô tả, tác giả, nhà xuất bản, ISBN hoặc SKU, danh mục và giá bán. ISBN/SKU không được trùng khi trường này được sử dụng. | POST/PUT admin/books; POST admin/books/{id}/cover; GET books/{id} | BookWriteInput; CatalogManagementService.SaveAsync; BookCoverUpload.SaveAsync; CatalogRules | Catalog.Manage; ISBN-13 tùy chọn/unique; SKU server sinh và immutable; kiểm giá/ID tham chiếu; upload extension/header/5MB. DB ISBN/SKU unique. | R ISBN/author/upload invalid; S-core book relations; A06-A09 | **PASS** | ISBN trùng/sai bị400; sửa metadata không đổi SKU/tồn; ảnh upload lấy lại được qua HTTPS. Không kiểm chứng UI mới. |
| I.2.3 | Thêm, sửa hoặc xóa danh mục, tác giả và nhà xuất bản không làm mất liên kết cần thiết của sách đang kinh doanh. | POST/PUT/DELETE admin/categories; admin/partners/{authors\|publishers} | CatalogManagementService.SaveCategory/DeleteCategory/SavePartner/DeletePartnerAsync | Catalog.Manage; chống chu trình; chặn xóa khi có con/sách; FK NO ACTION/Restrict giữ liên kết; kiểm ID/name. | S-core linked category/author guards; R cycle/maxlength; E01-E03 | **PASS** | API tạo/sửa/xóa tác giả và NXB chưa liên kết; parent cycle/delete bị400; NXB còn sách bị400. |
| I.3.1 | Xem tồn kho của từng sách; cập nhật số lượng khi nhập thêm hoặc điều chỉnh tồn, đồng thời lưu số lượng mới trong cơ sở dữ liệu. | GET books/{id}; GET/POST admin/books/{id}/inventory | InventoryService.AdjustAsync; CatalogController.Adjust/Adjustments | Inventory.Adjust; delta khác0, reason; lưu Before/Delta/After/Actor/Time. DB check số lượng và FK. | R stock/audit row; S-core stock22; E04 | **PASS** | Đã kiểm tra ledger thật:5 +3 =8, actor/time/reason có; dữ liệu stock truy vấn lại đúng. S49 một mình chưa chứng minh history. |
| I.3.2 | Từ chối giá bán âm, tồn kho âm và dữ liệu số lượng không hợp lệ; thông tin tồn được dùng để hiển thị tình trạng còn hàng cho khách. | POST/PUT admin/books; POST inventory; PUT cart/items | BookWriteInput; InventoryService.AdjustAsync; CartService.SetAsync | Giá/tồn không âm; checked overflow; quantity int; limit điều chỉnh. CK_Books_Amounts/CartItems_Quantity/InventoryAdjustments_Amounts. | R invalid ISBN/negative inventory; A07; E04/E08 | **PASS** | Giá âm, tồn âm, số lượng âm và1.5 bị400; underflow không đổi stock. |
| I.3.3 | Kiểm tra tồn kho tại thời điểm khách đặt hàng. Việc ghi đơn và cập nhật tồn phải nhất quán; nếu bước thiết yếu thất bại thì không để lại đơn thiếu dữ liệu. | POST checkout/quote; POST orders | OrderService.CreateAsync; CartService; CommerceController.Quote | Auth/owner; transaction Serializable, cập nhật stock có điều kiện, order+items+points đồng transaction; check constraints/FK/unique code. | R stock recheck/rollback; S-edges last-copy; A20 | **PASS** | Hai buyer tranh bản cuối chỉ một thành công; checkout hai dòng có một dòng hết hàng không tạo đơn, không trừ dòng còn đủ. |
| I.3.4 | Khi đơn bị hủy theo quy tắc hệ thống, khôi phục số lượng đã giữ hoặc trừ tồn theo cách nhất quán để không làm sai số liệu kho. | POST admin/orders/{id}/cancel; admin/cancellation-requests/{id}/decision | OrderService.CancelCoreAsync/DecideCancelAsync | Order.Cancel; chỉ Pending/Preparing; version/state chống lặp; hoàn từng dòng trong cùng transaction; request Pending unique. | R cancel restores once; S-payment cancel; A16/A19 | **PASS** | Stock20 sau hủy và vẫn20 sau retry decision; không hoàn tồn lần hai. |
| I.4.1 | Nhân viên được phân quyền xem hàng đợi đơn mới; tìm hoặc lọc đơn theo ngày đặt, mã đơn và trạng thái. | GET admin/orders?q=&status=&date=&page= | CommerceController.Queue; live Order.Read policy | Order.Read; mã/status/ngày UTC; page20. Không yêu cầu tên Staff; offset chưa bảo vệ overflow. | R orders paginate>100; S-core custom worker; E13; A01-orders | **PARTIAL** | Filter mã/status/ngày đúng; page=2147483647 gây500. N03/P2; boundary chưa đạt, không ảnh hưởng happy path đã kiểm tra. |
| I.4.2 | Xem chi tiết đơn gồm thông tin khách hàng, địa chỉ giao hàng đã chốt, sách, số lượng, đơn giá tại thời điểm đặt, phí giao hàng, tổng tiền và phương thức thanh toán. | GET admin/orders/{id} | CommerceController.StaffDetail/Details; Order/OrderItem snapshot | Order.Read; trả receiver/address, items/quantity/unit snapshot, shipping/total/method, history/refunds; FK giữ lịch sử. | S-core COD detail; A12/A15; E10/E13 | **PASS** | Đơn giữ đơn giá90.000 và tên cũ sau khi sách đổi giá/tên; không lấy lại giá/địa chỉ live để thay snapshot. |
| I.4.3 | Cập nhật trạng thái theo luồng: Chờ xác nhận → Đang chuẩn bị → Đang giao hàng → Hoàn tất; đơn có thể chuyển sang Đã hủy theo điều kiện được phép. | POST admin/orders/{id}/status; /cancel | OrderService.MoveAsync/CancelCoreAsync; PaymentRules | Order.Process/Order.Cancel; chỉ Pending→Preparing→Shipping→Completed; online phải Paid; COD explicit receipt. Version concurrency token. | R state/COD; S-core completed; A17/A18/A22; E12/E13 | **PASS** | Nhảy trạng thái và hủy sau Shipping bị400; COD đi đủ luồng và có transaction Succeeded. |
| I.4.4 | Hệ thống không cho nhảy trạng thái trái quy trình. Nhân viên ghi nhận lý do khi hủy; mỗi lần đổi trạng thái lưu người thực hiện, thời gian và trạng thái trước/sau. | POST status/cancel; GET orders/{id} history | OrderService.MoveAsync/ChangeStatus; OrderStatusHistory | Permission nghiệp vụ; kiểm version/state; hủy cần reason; history lưu from/to/actor/UTC. FK order/user NO ACTION. | R skip/stale/receipt; A17; E10/E11 | **PASS** | History Pending→Preparing có actor đúng và UTC; stale bị chặn. HTTP stale400 khác contract409 là N04, không phải guard bị bỏ. |
| I.4.5 | Khách chỉ gửi yêu cầu hủy khi đơn còn chờ xác nhận; nhân viên có thể hủy trước khi đơn chuyển sang đang giao hàng. | POST orders/{id}/cancellation-requests; POST admin/cancellation-requests/{id}/decision; /cancel | OrderService.RequestCancelAsync/DecideCancelAsync/MoveAsync | Owner yêu cầu chỉ Pending; nhân viên Order.Cancel chỉ trước Shipping; pending request phải được xử lý trước giao. | R foreign/cancel; A16-A19/A22; E12 | **PASS** | Yêu cầu trùng chỉ một pending; khách Preparing/Shipping bị từ chối; Shipping bị chặn khi còn request chưa xử lý. |
| I.5.1 | Xem phương thức và trạng thái thanh toán gắn với từng đơn; tra cứu giao dịch theo mã đơn, phương thức, thời gian hoặc trạng thái. | GET orders/{id}; GET admin/payments?q=&method=&status=&date=&page= | CommerceController.Details/Transactions; PaymentTransaction | Owner hoặc Payment.Read; query mã đơn/reference/method/status/ngày UTC; projection không thông tin thẻ; page20. | R payments paginate>100; S-payment; E13 | **PASS** | Query mã đơn+COD+Succeeded+ngày trả đúng một receipt và amount bằng total. Boundary page overflow cùng N03 cần sửa. |
| I.5.2 | Với COD, đơn được ghi nhận là thanh toán khi nhận hàng/chưa thu tiền cho đến khi nhân viên cập nhật đã thu theo nghiệp vụ được nhóm triển khai. | POST orders (COD); POST admin/orders/{id}/status | OrderService.CreateAsync/MoveAsync; PaymentRules.CanComplete | COD ban đầu Unpaid/Pending; Completed chỉ khi confirmCod=true; unique merchant ref COD-code và version chống thu lặp. | R COD unpaid/receipt/repeat; S-core; E13 | **PASS** | Thiếu confirmCod bị chặn; sau hoàn tất Paid và có receipt COD đúng tiền. |
| I.5.3 | Với VNPAY, lưu mã tham chiếu giao dịch, số tiền, thời điểm tạo và kết quả giao dịch; chỉ ghi nhận đã thanh toán sau khi kết quả được xác nhận hợp lệ từ VNPAY. | POST orders/{id}/payment; GET payments/vnpay/ipn | PaymentService.StartAsync/ReceiveAsync; VnpayProtocol; PaymentCallbacksController | Owner tạo attempt; callback public dùng xác minh protocol/reference/amount/merchant; trạng thái và FK/index ghi nhận đúng. | R/S-payment/C01 chỉ fixture; config-audit.json | **BLOCKED** | Chưa có merchant/HashSecret và IPN công khai phù hợp để giao dịch Sandbox thật. Dữ liệu test không phải xác nhận từ gateway thật. N07. |
| I.5.4 | Theo dõi các trạng thái phù hợp: Chờ thanh toán, Thành công, Thất bại hoặc Đã hủy. Không đánh dấu thành công chỉ vì khách quay lại trang website sau khi thanh toán. | GET orders/{id}; GET payments/vnpay/return, /ipn; GET admin/payments | PaymentService.ReceiveAsync; PaymentCallbacksController.Return | Return không settle; transaction Pending/Succeeded/Failed/Cancelled; order Paid chỉ khi receive hợp lệ; unique/version/FK. | S-payment return staysPending; C01-Failed/Cancelled; R late/callback | **PASS** | Kiểm tra quy tắc Backend bằng fixture: Failed/Cancelled và order Unpaid; return không ghi Paid. Riêng kết nối gateway thật vẫn BLOCKED tại I.5.3. |
| I.5.5 | Không tạo ghi nhận thanh toán trùng khi VNPAY gửi lại kết quả; không lưu số thẻ hoặc thông tin bảo mật thẻ của khách trong hệ thống. | GET payments/vnpay/ipn; GET admin/payments | PaymentService.ReceiveAsync; PaymentTransaction model; commerce constraints | Callback protocol riêng, không JWT; reference unique, provider(Method,No) unique, same receipt→02; không model/store card secret. | R duplicate/second receipt; S-payment replay; C01 repeats; schema-delta | **PASS** | Fixture lặp trả02, không có đường lưu thẻ trong DTO/model đã đọc. Không dùng kết quả này để tuyên bố gateway thật đã nghiệm thu. |
| I.5.6 | Nếu đơn đã thanh toán VNPAY bị hủy, ghi nhận trạng thái cần xử lý hoàn tiền | POST cancel/decision; GET refunds; POST admin/refunds/{id}/resolve | OrderService.CancelCoreAsync; PaymentService.ResolveRefundAsync | Order.Cancel/Refund.Resolve; receipt thành công tạo RefundCase unique/payment; Paid cancel→RefundRequired; manual reference/note khi xử lý. | R extra receipt/refund/live-order; S-payment paid cancel/refunded | **PASS** | Backend tạo và theo dõi case đúng trong fixture. Không tự gọi refund ngân hàng, và đăng ký chỉ bắt buộc ghi nhận cần xử lý hoàn tiền. |
| I.6.1 | Kiểm duyệt viên xem danh sách báo cáo, nội dung bị báo cáo, người gửi và lý do; lọc theo trạng thái hoặc loại nội dung. | GET moderation/reports?status=&kind=; GET moderation/reports/{id} | ModerationService.QueueAsync; CommunityController.ReportDetails | Report.ReadQueue; raw report có reporter/reason; detail có nội dung/action; FK đến người gửi/target. | R queue filter; S-core moderator; C03 | **PASS** | API filter Resolved/comment và detail trả reporter ID, nội dung, reason, actor/time xử lý. Không cần Account.Manage để làm nghiệp vụ moderator. |
| I.6.2 | Đóng báo cáo hoặc ẩn đánh giá/bình luận vi phạm theo quyền. Việc nhận báo cáo không tự động đồng nghĩa nội dung đã vi phạm. | POST moderation/reports/{id}/decision; POST reports | ModerationService.SubmitAsync/DecideAsync | ReadQueue + Handle hoặc HandleEscalated; decision/reason/version; report không tự ẩn. Transaction giữ audit/rating. | R close/escalate/hidden; S-core; A26/A27; C03 | **PASS** | Submit còn2 comment công khai; hide root mới làm root/reply biến mất. Moderator/Admin theo workflow Pending/Escalated đúng. |
| I.6.3 | Lưu trạng thái báo cáo, người xử lý, thời gian và lý do xử lý. Nội dung bị ẩn không xuất hiện với khách công khai nhưng dấu vết kiểm duyệt vẫn được lưu. | GET moderation/reports/{id}; GET books/{id}/reviews | ModerationService.DecideAsync; BookService.RecalculateRatingAsync; public projection | Lưu ModerationActions(actor/time/reason/from/to), report version/status; public lọc review/comment/parent hidden/deleted; FK không cascade. | R hide/audit/aggregate; S-core hidden edit; A27/A28; C03 | **PASS** | Hide có dấu vết lý do; sửa nội dung bị hide không làm nó công khai trở lại. |
| II.1.1 | Đăng ký, đăng nhập và đăng xuất; xem, cập nhật tên hiển thị, email hoặc số điện thoại. | auth/register/login/logout; GET/PUT profile; profile/addresses | AuthController; ProfileController; ProfileService.SaveProfileAsync | Auth/owner từ principal, không nhận userId khách gửi; displayName/email/phone validation; normalized email unique/default address unique. | R profile/default/email/owner; S-core profile/logout; E07 | **PASS** | Profile mutation và owner-only được kiểm tra; DTO không trả hash/stamp. Browser token storage mới vẫn chờ source nhưng không phủ nhận Backend flow đã có. |
| II.1.2 | Khách vãng lai được xem danh mục sách và nội dung cộng đồng công khai. Người dùng phải đăng nhập để đặt hàng hoặc tạo tương tác cộng đồng. | GET books, books/{id}/reviews; POST orders/review/comments/reports | Public AllowAnonymous; Authorize; CurrentActor.RequireUserAsync | Guest chỉ public/catalog/cart; đặt hàng và tạo tương tác cần Identity user; session invalid→401; owner service guard. | R public/unauthenticated; S-core401/403; A02/A10 | **PASS** | Public catalog/reviews hoạt động; request nghiệp vụ yêu cầu JWT khi dùng API mới. Callback VNPAY không bị ép JWT. |
| II.1.3 | Mỗi khách chỉ xem đơn hàng thuộc tài khoản của mình; thông tin lỗi không làm lộ mật khẩu, thông tin thanh toán hoặc dữ liệu riêng của tài khoản khác. | GET orders; GET orders/{id}; GET profile; comments mutations | CommerceController.Detail/MyOrders; ProfileService; ApiErrors | Owner lọc UserId; đơn khác trả404, address/comment owner lỗi403; projection che hash/stamp;500 sanitized. | R own/foreign direct URL; S-core owner/profile; A14/A25 | **PASS** | Đơn user khác404; comment user khác403. API lỗi lớn trả generic title/status/traceId, không trả SQL hoặc key. |
| II.2.1 | Hiển thị sách đang được phép bán theo danh mục, có phân trang; giữ nguyên từ khóa và điều kiện lọc khi chuyển trang. | GET books?categoryId=&q=&page=&pageSize= | CatalogController.Books; Book global filter; Razor Books/Index | Public; category filter/paging; pageSize1..100; client phải giữ query trên chuyển trang. Offset int chưa an toàn. | S-core search; E05 hai trang; R public catalog; A01-catalog | **PARTIAL** | API hai trang có cùng filtered total và item khác; page cực lớn500; hành vi giữ filter trên UI mới chưa có source để test. N03/N08. |
| II.2.2 | Tìm theo tên sách, tác giả hoặc ISBN; lọc theo danh mục và khoảng giá. Thông báo rõ khi không tìm thấy kết quả. | GET books?q=&categoryId=&minPrice=&maxPrice= | CatalogController.Books; query title/ISBN/BookAuthors | Public; min/max không âm và đúng thứ tự; q bound; server trả total0/items[] khi rỗng; UI phải thông báo rõ. | S-core title/category/minPrice; E05 empty/filter; code query author/ISBN | **PARTIAL** | SQL search/filter đã chạy; chưa test độc lập từng kết hợp author/ISBN và UI no-results của bản mới. Không nâng thành PASS chỉ từ tên endpoint. |
| II.2.3 | Chỉ hiển thị sách đang được phép bán; sách bị ẩn hoặc ngừng bán không xuất hiện trong kết quả công khai. | GET books; GET books/{id}; GET books/{id}/reviews | ApplicationDbContext Book HasQueryFilter; CatalogController | Public chỉ !IsDeleted && IsForSale; detail không tồn tại/ẩn→404; admin query IgnoreQueryFilters có permission. | R hidden seed; A10; A35/L01 sau soft-hide | **PASS** | Ngừng bán bị loại khỏi search và detail404; sách bị soft-hide qua legacy cũng không còn public. |
| II.3.1 | Trang chi tiết hiển thị tên, ảnh bìa, mô tả, tác giả, nhà xuất bản, ISBN nếu có, giá bán và trạng thái còn hàng. | GET books/{id}; GET authors/publishers; GET /images/... | CatalogController.Book; Books/Details Razor; BookCoverUpload | Public DTO có title/cover/description/authors/publisher/ISBN/price/stock; null ISBN hợp lệ; không lộ private account. | R fallback/upload; S-core book detail; A09; E14 GET trang chi tiết | **PASS** | Đã đọc projection và chạy detail/media/ảnh fallback ở UI cũ. Không phải nghiệm thu thiết kế UI mới. |
| II.3.2 | Hiển thị điểm đánh giá trung bình, số lượt đánh giá và nội dung đánh giá công khai; các số liệu được cập nhật sau khi review hợp lệ thay đổi. | GET books/{id}; GET books/{id}/reviews | ReviewService.Save/DeleteAsync; BookService.RecalculateRatingAsync; CommunityController.Get | Public chỉ review hợp lệ; update aggregate cùng transaction; DB unique user/book và rating1..5. | R recalculation/hide; A23/A30; S-core | **PASS** | Tạo/sửa giữ count1, average2; xóa→count0/average0; hide loại review khỏi aggregate/public. |
| II.3.3 | Không hiển thị thao tác mua khi sách không còn khả dụng; thông tin từ giao diện không được dùng thay cho kiểm tra tồn kho phía máy chủ. | GET books/{id}; PUT cart/items; POST orders; Razor detail | CartService.SetAsync; OrderService.CreateAsync; Details.cshtml:113-124 | Server từ chối ngừng bán/hết tồn. Razor cũ vẫn render nút mua disabled khi stock0; chưa có UI mới. | R stock recheck; S-edges; E14 hai form disabled | **PARTIAL** | Điều kiện server đạt; tiêu chí trình bày theo chữ 'không hiển thị thao tác mua' chưa xác nhận với UI mới. Không gọi disabled là đã nghiệm thu yêu cầu ẩn hoàn toàn. |
| II.4.1 | Thêm sách vào giỏ từ danh mục hoặc trang chi tiết; thay đổi số lượng, xóa từng dòng và xem số lượng, giá hiện tại cùng tiền tạm tính. | GET cart; PUT cart/items; DELETE cart/items/{bookId} | CartService.Get/Set/ResolveAsync; CommerceController.Cart | Public guest cookie Secure/HttpOnly, logged user owner; merge không mất quantity; projection current price/subtotal; unique active cart và item. | R guest cart/merge/no repeat; S-core guest cookie; A11-A12 | **PASS** | Thêm/sửa/xóa và tính lại subtotal qua API; quy tắc cảnh báo riêng bị thiếu được ghi ở II.4.3. |
| II.4.2 | Số lượng phải là số nguyên dương. Hệ thống kiểm tra sản phẩm còn bán và đủ tồn khi thêm hoặc sửa giỏ; kiểm tra lại trước khi tạo đơn. | PUT cart/items; POST checkout/quote; POST orders | CartService.SetAsync; OrderService.CreateAsync | Int quantity>0; quantity0 là lệnh xóa, không lưu dòng0; sale/stock recheck; CK cart quantity/stock + transaction. | S-edges; A07/A20; E08 -1/1.5; R stock recheck | **PASS** | Lượng âm/lẻ bị400; hết kho sau quote không tạo đơn hoặc trừ dòng khác. |
| II.4.3 | Nếu giá hoặc tồn kho thay đổi trước lúc thanh toán, thông báo cho khách rà soát giỏ và cập nhật tổng tiền trước khi xác nhận. | GET cart; PUT cart/items; POST cart/acknowledge; POST checkout/quote | CartService.SetAsync/GetAsync/AcknowledgeAsync; CommerceController.Quote | LastSeen giá/tồn nullable; GET hiển thị changed, quote chặn nếu changed; nhưng Set hiện reset cả LastSeen của dòng có sẵn. | S-core price change; S-edges stock; A11 | **PARTIAL** | Giá đổi→GET flagtrue; chỉ đổi quantity→flagfalse và quote200 không acknowledge. UI cũ cũng chưa dùng LastSeen. N02/P1. |
| II.5.1 | Khách đã đăng nhập chọn hoặc nhập địa chỉ nhận hàng, rà soát sách và số lượng, xem phí giao hàng cấu hình cùng tổng tiền trước khi xác nhận. | GET profile; POST checkout/quote; POST orders | ProfileService; CommerceController.Quote; OrderService.CreateAsync | Auth/owner; validate receiver/address; server subtotal/shipping/total; ticket gắn user/giỏ/giá. Địa chỉ là snapshot nhập/chọn phía client. | R profile/checkout; S-core quote; A12/A15 | **PARTIAL** | Backend có đủ DTO/quote/snapshot; vòng chọn địa chỉ và rà soát/xác nhận trên Frontend mới chưa được kiểm chứng. N08. |
| II.5.2 | Chọn một trong hai phương thức: COD hoặc VNPAY. Tổng tiền bản đầu tiên bằng tổng giá các dòng sách cộng phí giao hàng; chưa áp dụng mã giảm giá hoặc điểm thưởng. | POST checkout/quote; POST orders | CommerceController.Create; PaymentRules; OrderService.CreateAsync | API chỉ COD/VNPAY; UsedPoints mặc định0, DiscountCode null; CK_Orders_Amounts; server bỏ qua total khách gửi. | S-core100000=75000+25000; A12=180000+25000; A13 | **PASS** | Công thức đăng ký chạy được không cần coupon/điểm. Extras cũ còn tồn tại theo yêu cầu giữ code, không bắt buộc dùng và không được tính là scope bổ sung. |
| II.5.3 | Với COD, hệ thống tạo đơn ở trạng thái chờ xác nhận và ghi nhận khách thanh toán khi nhận hàng. | POST orders method COD; GET orders/{id}; POST staff status | OrderService.CreateAsync/MoveAsync; Order defaults | Auth/owner checkout, Staff Order.Process; COD Pending+Unpaid tới khi confirm thu tiền; receipt/version/unique ref. | R COD created unpaid/completion; S-core; E13 | **PASS** | Order COD tạo chờ xác nhận; không Paid trước receipt, chuyển đủ luồng rồi Paid đúng tiền. |
| II.5.4 | Với VNPAY, hệ thống tạo yêu cầu thanh toán đúng số tiền và mã đơn rồi chuyển khách đến trang thanh toán VNPAY. Khi giao dịch thành công, hệ thống chỉ cập nhật đã thanh toán sau khi xác thực phản hồi hợp lệ; nếu thất bại hoặc khách hủy, thông báo kết quả và không ghi nhận đã thu tiền. | POST orders/{id}/payment; GET payments/vnpay/ipn/return | PaymentService; VnpayProtocol; PaymentCallbacksController | Server amount/reference; callback verified, return không settle; Failed/Cancelled giữ Unpaid; owner URL/transaction query. | R/S/C01 chỉ callback với key fixture; config-audit | **BLOCKED** | Chưa giao dịch Sandbox thật, chưa có UI mới redirect/thông báo success/fail/cancel. Không dùng VNPAYDEMO/fixture để nghiệm thu. N07/N08. |
| II.5.5 | Sau khi quay lại BookUs, hiển thị mã đơn, phương thức và kết quả thanh toán. Có thể thử thanh toán lại theo trạng thái đơn được phép; không tạo đơn hoặc giao dịch thanh toán trùng do tải lại trang. | GET payments/vnpay/return; GET orders/{id}; POST orders/{id}/payment; POST orders | PaymentCallbacksController.Return; PaymentService.StartAsync; OrderService.MatchRetry | Return trả verified/message, không code/method/status riêng của order; client cần biết pending order rồi GET owner API; attempt Pending chặn retry15 phút. | R legacy return only; S-payment pending/idempotency; A13/A14; C02 | **PARTIAL** | Backend retry/idempotency đạt; return/handoff sang UI mới để hiển thị mã đơn/phương thức/kết quả chưa tích hợp. N07/N08. |
| II.5.6 | Kiểm tra tồn kho ngay trước khi tạo đơn. Nếu bất kỳ sách nào không còn bán hoặc không đủ số lượng, thông báo mặt hàng cần sửa và không tạo đơn một phần. | POST checkout/quote; POST orders; GET cart | OrderService.CreateAsync; CartService; CommerceController.Quote | Auth/owner; check sale/stock lại trong transaction; failed checkout rollback; GET cart chỉ ra line unavailable/changed, exception đặt đơn còn chung. | R rollback; S-edges last-copy; A20 | **PARTIAL** | Không đơn một phần đã chứng minh; thông báo cụ thể mặt hàng cần sửa phải nối GET cart và UI, chưa có bằng chứng UI mới thực hiện. N08; không suy thành lỗi transaction. |
| II.6.1 | Xem danh sách đơn đã đặt và chi tiết từng đơn: mã đơn, thời gian, sách, địa chỉ đã chốt, tổng tiền, phương thức và trạng thái thanh toán/vận chuyển. | GET orders?page=; GET orders/{id} | CommerceController.MyOrders/Detail/Details; Order snapshots | Owner lọc UserId; trả code/time/items/address/total/payment/status/history. FK và NO ACTION giữ lịch sử. | R own/foreign; S-core detail; A12/A14/A15 | **PASS** | Dữ liệu chi tiết đầy đủ, snapshot giữ nguyên; query đơn khác404. Pagination boundary cùng N03 cần khắc phục. |
| II.6.2 | Theo dõi trạng thái Chờ xác nhận, Đang chuẩn bị, Đang giao hàng, Hoàn tất hoặc Đã hủy; thời gian giao hàng chỉ là ước tính hiển thị, không kết nối hãng vận chuyển bên ngoài. | GET orders/{id}; POST checkout/quote | OrderService.CreateAsync ETA snapshot; Delivery config; UtcDateTimeConverter | Owner read; ETA3–5 ngày lịch, min/max validate khi tạo; old orders ETA null; không carrier API. | S-core ETA có; S-edges Z; E09 snapshot so với createdAt | **PARTIAL** | Backend ETA đúng cấu hình, nhưng view Razor cũ chưa dùng hai trường mới và UI mới chưa có source; chưa nghiệm thu yêu cầu hiển thị ETA. N08. |
| II.6.3 | Khách gửi yêu cầu hủy khi đơn còn chờ xác nhận; không tự sửa địa chỉ hoặc hủy qua giao diện sau khi đơn chuyển sang đang giao hàng. | POST orders/{id}/cancellation-requests; không có PUT orders/{id} | OrderService.RequestCancelAsync; CommerceController routes | Owner chỉ Pending; không API sửa địa chỉ đơn; Staff cancel trước Shipping; version/state chống lặp. | R ownership/cancel; A18/A22; E12 | **PASS** | Khách sau Preparing/Shipping bị400; PUT thay địa chỉ trả405; nhân viên hủy Shipping bị400. |
| II.6.4 | Với đơn đã thanh toán VNPAY bị hủy, hiển thị tình trạng xử lý hoàn tiền theo thông tin nhân viên cập nhật. | GET orders/{id} refunds; GET admin/refunds; POST resolve | PaymentService.ResolveRefundAsync; RefundCase model | Owner xem; Refund.Resolve xử lý reference/note; case unique/payment; refunded của đơn hủy chỉ khi hết case pending. | R excess receipt; S-payment paid cancellation/refunded | **PASS** | Backend trả tình trạng RefundRequired/Refunded và case cho owner trong fixture. Không phải xác nhận đã chuyển tiền ngân hàng thật. |
| II.7.1 | Khách đã đăng nhập tạo một đánh giá cho mỗi sách, gồm số sao nguyên từ 1 đến 5 và nội dung không để trống; được sửa hoặc xóa đánh giá của chính mình. | GET/PUT/DELETE books/{id}/review | ReviewService.SaveAsync/DeleteAsync; CommunityController.OwnReview | Auth/owner theo CurrentActor; rating int1..5, content1..5000; unique user/book; soft delete, giữ IsHidden. | R ownership/rating; S-core; A21/A23/A30 | **PASS** | Sửa không tạo review thứ hai, xóa của chủ, rate/content invalid bị chặn; không nhận userId để sửa review người khác. |
| II.7.2 | Chỉ đánh giá được tạo khi tài khoản có đơn hoàn tất chứa sách đó; hệ thống tự gắn nhãn “Đã mua sách này”, người dùng không tự chọn nhãn. | PUT books/{id}/review; GET books/{id}/reviews | ReviewService.SaveAsync; VerifiedOrderItemId; public verifiedPurchase | Auth; query OrderItem cùng user/book và Order.Completed; client không chọn badge; FK/unique. | R completed purchase rule; S-core; A21/A23 | **PASS** | Trước Completed bị400, sau COD Completed mới tạo được; badge verifiedPurchase do server gắn. |
| II.7.3 | Tính lại điểm trung bình và số lượng đánh giá sau khi tạo, sửa hoặc xóa đánh giá hợp lệ. | PUT/DELETE review; GET books/{id} | ReviewService + IBookService.RecalculateRatingAsync | Cùng transaction với review; hidden/deleted không vào aggregate; DB rating constraint hỗ trợ. | R rating/hide; A23/A30 | **PASS** | Sửa sao average2/count1; xóa average0/count0; moderation hide có recalculate. |
| II.8.1 | Người dùng đã đăng nhập thích hoặc bỏ thích đánh giá; một tài khoản chỉ có một lượt thích đang hoạt động trên cùng đánh giá. | PUT books/{id}/likes/review/{targetId} | CommunityService.SetLikeAsync/SaveLikeAsync | Auth; target public/cùng book; liked true/false idempotent; DB unique ReviewId/UserId. | R like/unlike; S-core repeated; A24 | **PASS** | Hai lần like vẫn1, unlike về0; không dựa số likes do client gửi. |
| II.8.2 | Đăng bình luận dưới đánh giá và trả lời bình luận ở một cấp; chủ bình luận được sửa hoặc xóa nội dung của mình. | POST/PUT/DELETE books/{id}/comments[/{commentId}] | CommunityService.AddComment/EditComment/DeleteCommentAsync | Auth/owner; content1..2000; reply chuẩn hóa parent root, root phải visible; FK giữ target/user; xóa mềm. | R foreign edit/delete/reply-to-reply; S-core one level; A25/A27 | **PASS** | Sửa comment người khác403; reply một cấp; hide root thì reply cũng bị lọc công khai. |
| II.8.3 | Không cho thích nội dung đã bị ẩn; nội dung bình luận không được để trống. | PUT likes/{kind}/{id}; POST/PUT comments | CommunityService visibility checks/ValidateContent | Auth; review/comment/parent hidden/deleted bị chặn; content trim không trắng. DB unique likes, FK. | R hidden likes/deleted root/blank reply; S-core; A25/A28 | **PASS** | Blank comment400; hidden target không được like/reply; sửa comment hidden không bỏ cờ hide. |
| II.9.1 | Người dùng đã đăng nhập báo cáo một đánh giá hoặc bình luận cụ thể, chọn lý do như spam, xúc phạm hoặc tiết lộ tình tiết quan trọng; có thể mô tả thêm. | POST reports | ModerationService.SubmitAsync; ReportInput | Auth; target cùng book, còn visible; Kind review/comment; ReasonCode Spam/Abuse/Hate/Spoiler/Other; description≤1000; FK. | R report reason/deleted target; S-core; A26/C03 | **PASS** | Đã gửi report bình luận/review; reason/target không hợp lệ bị chặn, có thể gửi description. |
| II.9.2 | Theo dõi trạng thái xử lý báo cáo. Gửi báo cáo không tự động làm ẩn nội dung; kết quả do kiểm duyệt viên xử lý. | GET reports; POST moderation/reports/{id}/decision | ModerationService.MyReportsAsync/DecideAsync | Owner chỉ own reports, status cập nhật sau quyết định; submit không ẩn; action có audit. GET own không trả handling reason như contract hứa. | R own pending/not other; S-core; A26/A29; C03 | **PASS** | Trạng thái Resolved và owner isolation đạt đúng đăng ký. Thiếu lý do xử lý trong response là lệch contract N05, không tự nâng phạm vi Word thành bắt buộc có field đó. |

<!-- MATRIX_END -->

Không cộng các PASS này thành “đã hoàn thành toàn project”. Đặc biệt I.1.3, II.4.3, các dòng UI/ETA và các dòng VNPAY thật còn chặn kết luận nghiệm thu. Phần B chỉ đếm gạch đăng ký; phần C có tập yêu cầu khác, không cộng lẫn.

## C. Yêu cầu bổ sung của giảng viên

| Yêu cầu | Trạng thái | Bằng chứng thực tế và phần chưa đạt |
|---|---|---|
| Phân quyền linh động | **PARTIAL** | API policy→PermissionHandler→DB; service order/catalog/inventory/moderation kiểm quyền, grant/revoke live đạt S/A32/A33. **Toàn hệ thống không đạt live revocation vì N01**; Razor vẫn RequireRole và một số mutation không có guard service. |
| Tạo role mới | **PASS — Backend** | S-core tạo `Custom fulfillment`; audit tạo tên `AuditRole_<random>` không có trong source, gán user và đọc nghiệp vụ, cập nhật/thu hồi/xóa có audit. Không restart hoặc sửa source. Chưa có role editor UI. |
| Làm lại giao diện | **BLOCKED** | Teammate báo có bản mới, chưa có source để kiểm chứng. UI Razor đang chạy và folder tham khảo không được mặc định là bản đó. |
| Tích hợp AI | **BLOCKED** | Backend chưa có endpoint/luồng inference mới được nghiệm thu. `Pages/Learn.cshtml` chỉ kiểm URL và mở NodeTrail; docs/prepare archive không phải AI đang chạy. Không dựng hoặc viết lại AI. |
| Tách riêng Frontend/Backend | **PARTIAL** | `Backend/BookUs.Api.csproj`→`Core/BookUs.Core.csproj`; build/run/publish độc lập đạt. Chưa xác minh frontend mới là project độc lập, không còn gọi PageModel/DB. |
| Frontend gọi Backend qua API | **BLOCKED** | Có61 paths/76 operations và API client chạy được; chưa có source frontend để kiểm tra call sites, DTO, token/cookie/CORS hoặc E2E. |
| API bảo vệ bằng JWT | **PASS — API mới** | Token chuẩn JWS/JWT, issuer/audience/lifetime/session được xác minh; S-core/edges/E06/E07; protected route401 khi không token,403 khi thiếu quyền; callback/public có cơ chế riêng. Không tuyên bố các route Razor cũ dùng JWT. |
| Mã hóa dữ liệu khi truyền | **PARTIAL** | HTTPS local ở Development và publish Production dùng certificate được client xác minh; HTTP listener thử nghiệm trả400. Certificate/public ingress/các hop triển khai chưa nghiệm thu. Chưa biết thầy có đòi payload encryption ngoài TLS. |
| Ý nghĩa chính xác của “mã hóa payload” | **UNVERIFIED — yêu cầu chưa rõ** | Chưa có xác nhận của giảng viên. JWT signature không mã hóa payload; password hashing không mã hóa đường truyền. Không triển khai cơ chế mới trong audit. |
| Hoàn thiện đầy đủ danh sách đăng ký | **PARTIAL** | Có ma trận55 gạch ở B, nhưng tồn tại FAIL/PARTIAL/BLOCKED; không thể kết luận hoàn tất chỉ vì212/49 pass. |

### C.1. Kiểm tra role/permission ở hai lớp

| Tiêu chí | Kết quả và dẫn chứng |
|---|---|
| Create/update/delete custom role, permission catalog hợp lệ | API đạt: A31/32/33/34; S-core role chưa gán xóa được; unknown permission400, stale role409. Reserved system role không đổi tên/xóa; role còn membership không xóa. |
| Gán/thu hồi role user | A32: token cũ401 vì SecurityStamp, login lại thấy quyền. A33: đổi quyền role làm JWT đang dùng403; không phải chờ expiry. L01 dùng role recovery tùy chỉnh giữ quản trị trong lúc thu hồi quyền của Admin. |
| Chặn tự nâng quyền trái phép | Register chỉ Customer, field roles tự gửi không làm lên Admin; POST quản lý role của customer403. Role.Manage là quyền quản trị được tin cậy, người được cấp quyền này có thể quản lý các quyền khác theo thiết kế. |
| Quản trị khả dụng cuối | S-core thử bỏ hết quyền role Admin bị400/rollback và vẫn có Role.Manage; R kiểm hạ admin cuối. Guard dùng quyền Role.Manage hiệu lực, không chỉ đếm tên Admin, bỏ user IsLocked/lockout. L01 chỉ thu hồi được khi đã có user recovery đủ quyền. |
| Audit thay đổi quyền | A34 có actor/time/reason cho create/update/membership/delete; `RoleManagementService` ghi SecurityAudits và legacy AdminAuditLogs trong transaction. Không phải chỉ log console. |
| Service-level authorization | `CatalogManagementService`, `InventoryService`, `OrderService`, `PaymentService.ResolveRefundAsync`, `ModerationService` dùng CurrentActor/PermissionAccess; R/S cho các tác nhân bị từ chối và custom worker xử lý COD. |
| Endpoint-level authorization | New controller có policy/Authorize phù hợp; public catalog/cart và signed callback được tách rõ. API visibility/cover có endpoint policy, nhưng chưa đưa toàn bộ mutation tương ứng vào shared service. |
| Không còn role cố định cản role tùy chỉnh | **Không đạt toàn hệ thống:** `Program.cs:77–80`, `_Layout`, queue/account UI còn tên role cố định; user custom chỉ có quyền vẫn không vào được một số trang legacy. Trầm trọng hơn là N01 cho quyền bị thu hồi vẫn mutation được. |

### C.2. JWT và dữ liệu nhạy cảm

`Backend/Program.cs` cấu hình JwtBearer: ValidateIssuer/Audience/Lifetime/SigningKey, thuật toán được giới hạn, không dùng inbound claim mapping mặc định; `OnTokenValidated` kiểm `TokenService.ValidSessionAsync`. Token chứa sub/sid/jti và thông tin thời hạn, không chứa danh sách quyền cũ để tin mãi. E06 giải mã cấu trúc token đã phát hành để xác minh format/claim, không phải tự viết authentication thay thư viện.

S-edges kiểm token hết hạn, sai issuer/audience; S-core kiểm token không hợp lệ, user lock, logout, refresh rotation và reuse. Refresh cũ dùng lại thu hồi session family; E07 xác minh `logout?all=true` làm hai access token và refresh cùng user bị401. Refresh expiry/session expiry được kiểm bằng điều kiện trong code; **chưa chờ hết14 ngày hoặc mô phỏng mọi race refresh trong lượt này**. Không có kết luận về mọi tình huống đồng thời chỉ từ các test tuần tự.

Đã đọc projection của auth/profile/users/orders và serializer: không trả PasswordHash/SecurityStamp/JWT signing key/merchant secret. User/role management không cho client ghi trực tiếp các trường Identity nhạy cảm. Private config đều bị Git ignore; publish không chứa `appsettings.Local.json`. Config kiểm tra không in secret ra báo cáo/log. Callback dùng key kiểm thử do runner tạo, không dùng key merchant thật.

401/403 của API mới được xác minh. Có vài lệch khác về error body/status ở N04; đó không đồng nghĩa JWT không được xác minh. Logout API thu hồi ApiSessions, không tuyên bố sign-out mọi cookie của ứng dụng legacy riêng.

### C.3. HTTPS/TLS và các khái niệm khác nhau

| Cơ chế | Đang có / kết luận |
|---|---|
| HTTPS/TLS | Profile Development chỉ HTTPS7286. Khi cố ý bind thêm HTTP5286 trên host kiểm thử, middleware trả400; HTTPS được Python client kiểm certificate/hostname. Publish Production local cũng đạt health/catalog200, protected-no-token401 và HTTP400. |
| JWT signature | Dùng để xác minh token và các claim đã phát hành. Payload JWT có thể đọc được; không coi đây là mã hóa nội dung request/response. |
| Password hashing | ASP.NET Identity quản lý password hash trong DB; không dùng password hash thay TLS và không lưu plaintext password của user đăng ký. |
| Mã hóa payload tầng ứng dụng | Chưa có yêu cầu đủ rõ và không triển khai. Cần hỏi giảng viên: HTTPS bảo vệ toàn bộ đường truyền có được chấp nhận không, hay yêu cầu body API phải mã hóa riêng? |

**Từ chối HTTP không mã hóa ngược body đã gửi bằng HTTP.** Frontend/API client phải dùng base URL HTTPS ngay từ đầu và chỉ gửi credential/token trên HTTPS. Audit HTTP chỉ dùng request công khai, không gửi token/password thật qua HTTP. Khi deploy cần certificate hợp lệ cho hostname, HTTPS trên các hop cần bảo vệ, AllowedHosts đúng domain; nếu reverse proxy kết thúc TLS cần cấu hình forwarded headers đáng tin cậy. Chưa chốt topology/CORS production khi source UI/AI chưa có.

Tracked API config hiện AllowedHosts=`localhost;127.0.0.1`, không có certificate production công khai được cấu hình sẵn. Đây là cấu hình local, không đủ để tuyên bố IPN công khai/deployment production sẵn sàng. OpenAPI chỉ được map ở Development; Production thử nghiệm trả404 như code thiết kế, không phải lỗi publish.

## D. Vấn đề phát hiện và ưu tiên

### N01 — P0: thu hồi quyền bị bỏ qua ở bề mặt Razor còn dùng chung DB

**Dẫn chứng:** `Program.cs:77–80` dùng RequireRole; `Pages/Admin/Books/Index.cshtml.cs:100–143` có SoftDelete/Restore/DeletePermanent, ghi trực tiếp IsDeleted/IsForSale/SaveChanges mà không kiểm Catalog.Manage. `Backend/Controllers/CatalogController.cs` dùng policy cho endpoint visibility; role-permission update không đổi SecurityStamp user vì API đọc quyền live.

**Tái hiện A35 và L01 trên DB riêng:** tạo một custom recovery role có Role.Manage để guard admin cuối vẫn đúng; thu hồi **cả** Catalog.Manage và Role.Manage khỏi role Admin. JWT của user cũ có hai quyền false, API role/book mutation403. Cookie legacy đã đăng nhập vẫn POST SoftDelete thành công; public book sau đó404. Recovery user khôi phục cấu hình fixture sau kiểm tra. Không đổi DB chính.

**Ảnh hưởng:** quyền thu hồi không có hiệu lực trên mọi đường ghi dữ liệu khi host legacy còn mở. P0 theo nhóm ưu tiên bảo mật của yêu cầu audit. Phải có tài khoản/cookie còn tên role Admin và host legacy truy cập được; không phải lỗi anonymous access hay chứng minh JWT bị phá.

**Nguyên nhân:** chuyển đổi chưa hoàn tất ở một số đường mutation/read legacy, với hai nguồn quyết định quyền khác nhau. Đồng thời còn duplication visibility giữa PageModel và controller; không thể nói tuyệt đối “không có logic trùng” dù order/payment/review chính đã dùng chung service.

**Khắc phục đề xuất:** dùng cùng permission handler đọc DB cho các policy legacy còn được chạy; đưa mutation sách vào một service có guard bắt buộc; rà tất cả POST/GET admin còn RequireRole. Chỉ ẩn menu hoặc chỉ đổi SecurityStamp không giải quyết quyền bị cấp lại sau login bằng tên role. Test lại với token/cookie đang đăng nhập và đăng nhập mới. Nếu chưa sửa được ngay, không cung cấp bề mặt quản trị legacy như một phương án demo đồng thời với permission động.

**Phụ thuộc UI/AI:** **không** để sửa guard Backend/legacy; menu UI mới audit sau. Không có fix nào được áp dụng trong lượt này.

### N02 — P1: thay quantity vô tình acknowledge giá/tồn

**Dẫn chứng:** `Services/CartService.cs:88–107`, SetAsync gán lại LastSeenUnitPrice/StockQuantity của dòng đã tồn tại. Trong khi `CommerceController.Quote` dùng chính hai trường đó để chặn checkout chưa rà soát. `A11` ghi nhận flagtrue→false, quote200 sau đổi quantity, không gọi acknowledge. `Pages/Checkout.cshtml.cs:27,106` của legacy gọi MakeTicket trực tiếp, các view cart/checkout cũ chưa dùng hai trường quan sát.

**Ảnh hưởng:** chưa đáp ứng trọn II.4.3 và lời hứa explicit acknowledgement. Tổng tiền vẫn tính từ server; chưa tìm thấy lỗi khiến client tự quyết giá/tổng, nhưng thông báo giá đổi có thể bị mất.

**Khắc phục đề xuất:** giữ giá/tồn đã quan sát của dòng hiện có qua thao tác đổi quantity, chỉ cập nhật khi khách được thông báo và acknowledge, hoặc có contract mutation trả change data rõ ràng. Đặt quy tắc chung ở service để các bề mặt checkout dùng nhất quán. Thêm một regression đúng chuỗi A11; kiểm lại merge guest cart có observation khác nhau.

**Phụ thuộc UI/AI:** guard/observation có thể sửa **ngay**; cách trình bày cảnh báo và bước xác nhận trên UI mới phải chờ source.

### N03 — P2: offset pagination tràn số gây500

**Dẫn chứng:** `CatalogController.cs:21,30,49`, `CommerceController.cs:59,86,106` nhân int `(page-1)*size` mà không giới hạn trên. A01-catalog/A01-orders gửi riêng lẻ page2147483647 và nhận500. ApiErrors giấu chi tiết SQL, nên không kết luận lộ SQL qua response.

**Ảnh hưởng:** boundary không hợp lệ gây lỗi server; client có thể gặp lỗi chung thay vì400/empty-page có quy ước. Không cần stress test để tái hiện.

**Khắc phục đề xuất:** validate page/offset không overflow và thống nhất quy tắc cho catalog/users/orders/payments/audit/reviews. Test các biên0, âm, lớn; không cần viết lại pagination toàn hệ thống.

**Phụ thuộc UI/AI:** **không**.

### N04 — P2: error contract chưa nhất quán

**Dẫn chứng:** A03: route `/api/unknown-audit-route` trả404 body rỗng; HTTP400 dùng `{error}`; model validation và ApiErrors có dạng khác nhau. E11: stale order version trả400 từ `OrderService.cs:146`, role stale trả409 (A33); contract mô tả chung concurrency/version409. `ModerationService.cs:66` cũng dùng InvalidOperationException cho stale version.

**Ảnh hưởng:** frontend không thể giả định mọi lỗi có JSON ProblemDetails hoặc mọi version conflict là409. Guard nghiệp vụ vẫn chặn đúng; lỗi nằm ở contract/status và cách client xử lý.

**Khắc phục đề xuất:** chọn quy ước rõ cho version/state/validation/not-found/framework status; đồng bộ middleware và contract, đảm bảo client xử lý204/rỗng và fallback trước khi freeze. Không mở rộng thành một framework exception lớn.

**Phụ thuộc UI/AI:** chuẩn hóa Backend/doc làm **ngay**; adapter UI đối chiếu sau.

### N05 — P2: GET own reports không có lý do xử lý như contract ghi

**Dẫn chứng:** `Services/ModerationService.cs:34–38` trả ModerationReport; model có ReasonCode của **người gửi**, không có Reason của quyết định. Lý do xử lý nằm ở ModerationActions; endpoint detail moderator có trả actions. A29 xác minh own status Resolved, không có handlingReason/resolutionReason/actions. `docs/API_CONTRACT.md` mô tả GET reports “cùng kết quả/lý do xử lý”.

**Ảnh hưởng:** frontend dựa tài liệu sẽ tìm field không có hoặc nhầm reason gửi report thành reason xử lý. Gạch II.9.2 chỉ bắt buộc theo dõi trạng thái và không tự ẩn, hai phần này đã đạt.

**Khắc phục đề xuất:** tối thiểu sửa contract cho đúng; chỉ bổ sung owner-safe decision DTO nếu nhóm xác định cần hiển thị lý do. Không tự mở rộng đăng ký từ lời mô tả sai trong tài liệu triển khai.

**Phụ thuộc UI/AI:** sửa mô tả đúng implementation **không** phụ thuộc; UI result fields chốt khi có source.

### N06 — P2: OpenAPI chưa đủ response DTO và bearer metadata để sinh client đầy đủ

**Dẫn chứng:** OpenAPI đã export/đối chiếu61 paths/76 operations; ví dụ GET books response chỉ `200: description OK`, chưa có schema response. Nhiều action Task<object>/object projection; components chưa có securitySchemes. Các request DTO chính có schema; `.http` và manual Bearer header dùng được.

**Ảnh hưởng:** import route được nhưng không tự sinh client response type/authorization hoàn chỉnh. Không phải bằng chứng endpoint không chạy; rủi ro nhầm field/type/paging khi teammate tích hợp.

**Khắc phục đề xuất:** ưu tiên response DTO/metadata cho auth/me, catalog, cart/quote/order và role/report thay vì refactor toàn bộ ngay; export lại contract sau thống nhất. Trong lúc chờ phải dùng shape thực tế và response mẫu, không tự suy từ schema rỗng.

**Phụ thuộc UI/AI:** DTO Backend có thể chuẩn hóa **ngay**, đối chiếu lần cuối cần source frontend.

### N07 — P1/BLOCKED: nghiệm thu VNPAY thật còn thiếu

**Dẫn chứng:** config local được đọc an toàn chỉ ghi nhận có/không; merchant và HashSecret chưa được điền. Chưa có URL IPN công khai được kiểm chứng. `PaymentService` giữ implementation chuẩn hiện có; S-payment/C01/C02 là callback fixture với key kiểm thử. Test R có tên “second real receipt” nhưng code tạo dictionary callback tại chỗ, không có giao dịch ngân hàng thật.

**Khắc phục đề xuất:** nhận merchant/secret qua kênh riêng; cấu hình ReturnUrl/IPN reachable HTTPS, AllowedHosts/domain/certificate/proxy đúng môi trường. Kiểm tra success/fail/cancel/retry/IPN lặp và return trên giao dịch Sandbox thật, ghi transaction/reference và bằng chứng an toàn. Không viết lại provider chỉ vì chưa có credential; không gọi ghi nhận reference refund là đã bank-refund tự động.

**Phụ thuộc:** merchant/network/proxy và phần điều hướng UI; tiếp tục được các task Backend khác khi chưa có.

### N08 — P1/BLOCKED hoặc PARTIAL: tiêu chí UI/AI/E2E còn chờ source

**Dẫn chứng:** `Pages/Learn.cshtml` chỉ mở NodeTrail:WebUrl; docs runtime yêu cầu archive source bên ngoài. Backend không chứng minh đã có giao diện mới/AI mới. API Return chỉ trả verified/message; frontend phải giữ/mapping pending order để hiển thị code/method/result sau quay lại. Hai trường ETA mới được trả qua API, chưa được render bởi view Razor cũ.

**Ảnh hưởng:** chưa nghiệm thu các bước UI chọn địa chỉ/rà soát/cảnh báo/chuyển trang/ETA/return, giao diện mới, AI và toàn hệ thống FE→API. II.3.3 còn điểm trình bày: Razor hiện render nút mua disabled khi hết hàng, không phải ẩn DOM; chưa khẳng định đạt cách hiểu chặt “không hiển thị”.

**Khắc phục đề xuất:** chờ source, audit call sites/token/cookie/CORS/DTO/media/ETA/return trước merge; hoàn thiện tiêu chí trên chính UI đó và chạy E2E. Không viết lại AI/UI hoặc chọn framework từ giả định. Hỏi lại cách nghiệm thu nút disabled/ẩn nếu cần, không tự tính điểm.

**Phụ thuộc UI/AI:** **có**; phần contract/guard độc lập vẫn làm được trước.

### P3 và nội dung có thể hoãn

Reading List, Follow, coupon, tích điểm, VNPAYDEMO và URL NodeTrail có test cũ nhưng không được cộng thành hoàn thành các mục bổ sung. Không mở rộng chúng. Tự hết hạn đơn, carrier tracking/API hãng vận chuyển, tự động bank-refund, OAuth/OIDC server hoặc payload encryption chưa được xác nhận không phải phần phải viết thêm trong audit này. Giữ chức năng cũ có ích, không lấy phần ngoài đăng ký che các thiếu sót bắt buộc.

## E. Bước tiếp theo

### 1. Làm ngay trước source mới

1. **Sửa N01 trước:** thống nhất quyền server-side ở mọi surface còn được chạy; service guard cho visibility; regression quyền revoked trên JWT lẫn cookie. Không cần đổi DB.
2. **Sửa N02:** observation/acknowledgement trong shared service; test giá/tồn đổi→quantity change→quote vẫn phải báo/chặn đúng. Kiểm merge guest và checkout fallback.
3. Sửa boundary N03 và chọn quy ước N04; cập nhật contract đang sai ở N05. Các thay đổi này độc lập frontend, cần có acceptance cụ thể và không sửa tài liệu đăng ký gốc.
4. Chốt DTO/response mẫu cho các luồng chính (N06); giữ contract sơ bộ nhưng phải đúng implementation, export lại OpenAPI. Không cần viết lại mọi service đang hoạt động.
5. Build/regression/API smoke lại phần ảnh hưởng; lưu kết quả và commit branch Backend khi N01/N02 đã được xử lý và giới hạn còn lại được ghi đúng. Không gọi đây là bản toàn hệ thống đã nghiệm thu.
6. Khi nhận được merchant/network dù chưa có UI mới, kiểm thử phần provider độc lập bằng API client và callback reachable; chuẩn bị phần UI return riêng để nối sau.

### 2. Chỉ làm sau khi nhận UI/AI

- Audit source thực tế trên nhánh/checkout riêng: framework/build/runtime, calls API hay PageModel/DB, migrations/Identity/seed mới, AI endpoints/background task/key handling. Không merge mù hoặc giả định tương thích.
- So request/response/enum/status/pagination/version, ngày UTC so với ngày hiển thị/lọc, cover URL theo API origin, upload multipart và fallback.
- Chốt token storage/refresh cookie/BFF/single-flight refresh, logout, session revocation; credentials/cookie guest cart, merge sau login; CORS allowlist và CSRF theo topology đã chọn. Không bật wildcard theo giả định.
- Hiển thị permission từ API, không dùng tên role cố định làm nguồn quyết định; role editor nếu cần demo qua UI.
- Nối quote/ack/cart warnings/checkout ticket/idempotency, địa chỉ snapshot, ETA, VNPAY return và own order/result/refund. Xác minh UI không hiểu `verified=true` là `Paid`.
- Audit AI quyền/ownership, cách truyền tài liệu, URL/API key và các hop HTTPS. Không để AI/browser ghi DB hoặc tự giả userId để bỏ qua service.
- Chạy E2E happy path và bị từ chối với UI/AI thật, sau đó mới cập nhật báo cáo/slides/evidence chấm lại. Xác nhận yêu cầu payload encryption trực tiếp với giảng viên.

### 3. Ngoài ưu tiên / có thể hoãn

Các mục P3 nêu trên, tối ưu/kiến trúc doanh nghiệp không cần cho demo, bộ test toàn diện mới, carrier integration, rewrite DB/Identity hoặc thay framework. Không trì hoãn sửa N01/N02 để mở rộng các phần này. Không có phân công hay kế hoạch nhân sự trong báo cáo.

## F. Database, migration và khả năng khôi phục

**Đã làm:** chỉ SELECT đối chiếu DB chính; RESTORE và migration thực hiện trên **`BookUs_AuditUpgrade_20261221_121022`**. Fresh database là **`BookUs_ApiSmoke_20261221_115906_465`**. Không drop/reset DB hoặc chạy thử migration trên BookUs_Demo.

| Nội dung | Kết quả độc lập |
|---|---|
| Backup gốc | File `BookUs_Demo_before_BackendAPI.bak` tồn tại ở thư mục prep; VERIFYONLY WITH CHECKSUM đạt; RESTORE thật sang DB riêng đạt. Không chỉ tin metadata hoặc có file.bak. |
| Dữ liệu trước nâng cấp | DB restore có8 migrations. Đối chiếu SHA-256 JSON của **mọi cột cũ, có NULL, sắp theo PK**, và số hàng từng bảng với manifest trước triển khai:38/38 khớp. Không chỉ so số bảng/hàng. |
| Nâng cấp DB cũ | Áp duy nhất migration mới trên clone8→9; toàn bộ cột cũ vẫn khớp hash/row count. Vì gồm PK/FK/password hash/snapshot/history, ID và các giá trị liên kết/lịch sử đó không đổi. |
| Tạo DB mới | Runner S tạo database tên mới và áp toàn bộ9 migrations từ rỗng, seed fixture rõ ràng;49 checks chạy trên SQL Server này. |
| Schema delta | Thêm3 bảng `ApiSessions`, `ApiRefreshTokens`, `SecurityAudits`; thêm4 cột nullable vào bảng cũ. Metadata ghi22 cột mới tổng cộng, không xóa cột cũ. |
| Cột thêm vào bảng cũ | CartItems.LastSeenUnitPrice decimal(18,2) nullable; LastSeenStockQuantity int nullable; Orders.EstimatedDeliveryFromUtc/ToUtc datetime2 nullable. Không backfill ngày/gía lịch sử bằng giá trị bịa. |
| Index/constraint | Thêm4 index thường/unique và3 PK của bảng mới =7 index. TokenHash unique; indexes SessionId/UserId/ActorUserId. Thêm3 FK NO ACTION. Không xóa/sửa các index/FK/check cũ trong metadata so sánh; không thêm check constraint mới. |
| Tính toàn vẹn clone | DBCC CHECKCONSTRAINTS và CHECKDB:0 lỗi;41 bảng ứng dụng,9 migrations. Không chạy repair. |
| DB chính | Old columns38 bảng khớp backup gốc và không đổi qua audit: Users16, Books57, Orders13, OrderItems14, PaymentTransactions8, Reviews7, Comments2; giá trị toàn bộ cột cũ cũng khớp, không chỉ các số này. |
| Rollback | Không chạy Down: Down sẽ drop session/audit và4 cột mới. Phương án recovery đã chứng minh là restore backup sang DB riêng rồi đối chiếu; nếu phục hồi thật cần dừng writer/chọn thời điểm và phê duyệt thao tác thay DB chính. |

Migration mới `Data/Migrations/20261220172256_BackendSessionsAndCartObservations.cs::Up` chỉ cộng thêm. Normal startup không migrate/seed. Không đánh đồng thành công ở DB có8 migrations với mọi DB catalog rất cũ không có history; trường hợp historyless hiện có guard dừng và **chưa thử upgrade** trong audit. Đây không phải lý do reset DB đang dùng.

Canonical snapshot khớp model (ModelDiff exit0). Linked source của Core có lưu ý EF CLI có thể sinh snapshot sai folder khi tạo migration tiếp theo; đây là rủi ro thao tác đã ghi trong hướng dẫn, chưa phải model drift hiện tại. Khi handoff phải đưa cả Models/Data/Services/Security cùng Core/Backend, không chỉ hai folder project; publish runtime riêng đã được kiểm tra.

## G. Chất lượng và phạm vi bằng chứng kiểm thử

| Bộ kiểm tra | Môi trường thực tế | Chứng minh được / không chứng minh được |
|---|---|---|
| R212 | SQLite in-memory, TestServer cho ứng dụng Razor cũ; SQL generation/model không kết nối | Có service assertions, HTTP/antiforgery/cookie/HTML, guard/cancel/review/moderation/fixtures. Không phải212 tests độc lập trên SQL Server hoặc212 tiêu chí Word; chứa seed/extras/NodeTrail link/VNPAYDEMO và nhiều status checks. |
| S49 (30+10+9) | Python HTTP client, HTTPS certificate checked, database LocalDB SQL Server mới riêng | Chứng minh API mới và một số end-to-end Backend; có SQL last-copy concurrency, JWT/role/refresh, snapshot/COD/community. Không có browser frontend/AI/gateway bank thật. |
| A39 + E16 + C4 + L1 | SQL Server cùng DB fixture S, API và Razor host riêng, fake merchant key riêng | Bổ sung60 probes, kiểm happy/reject/boundary/cross-surface;53 khớp và7 thất bại. Không phải bộ test tự động toàn diện; không sửa test/implementation tracked để làm pass. |
| DB restore/upgrade | Clone từ backup cũ, SQL Server thật; main chỉ đọc | Chứng minh backup restore được, migration8→9 và preserved old values/metadata/constraints. Không chứng minh mọi phiên bản DB không có migration history. |
| Publish Production local | Published DLL + Core, env config riêng, DB fixture, local trusted certificate | Chứng minh độc lập Razor/app secret và code environment branch; không chứng minh public DNS/cert/proxy/CORS/AI topology. |

Các ví dụ **test pass chưa đủ để kết luận theo tên**:

- S “inventory adjustment persists and has history” chỉ assert stock22; E04 mới kiểm ledger before/after/delta/actor/time/reason.
- S “ETA is snapshotted” chỉ kiểm hai field truthy; E09 mới đối chiếu createdAt+3/5 ngày theo cấu hình.
- S “catalog search/filter/pagination” dùng một kết quả/trang; E05 mới kiểm hai trang khác item nhưng cùng filtered total. UI giữ filter vẫn chưa nghiệm thu.
- S duplicate IPN chủ yếu kiểm mã phản hồi; R có thêm DB checks/refund cases, DB unique giúp bảo vệ. Tất cả vẫn dùng callback fixture, không phải merchant thật.
- R “second real receipt recorded” chỉ gọi helper dictionary ký tại chỗ. Tên test không biến fixture thành một khoản thu ngân hàng thật.
- R mở Learn/NodeTrail chỉ chứng minh URL/link và yêu cầu sign-in; không chứng minh PDF→AI inference→quiz hoạt động.
- `Reject` trong R chấp nhận nhiều loại exception; một “rejected” không tự chứng minh đúng lý do/quyền. Vì vậy audit thêm HTTP401/403, dữ liệu trước/sau và L01 khi cần phân biệt guard thật.
- Check health/OpenAPI path count hay HTTP200 không chứng minh business đúng, migration đã áp, hoặc dữ liệu không mất. Audit dùng thêm snapshot values, ledger, rollback, DBCC và restore thật.

Chưa bao phủ đầy đủ: mọi race refresh/role thay đổi đồng thời; mọi lỗi callback/network thật/retry gateway; mọi kết hợp filter/Unicode/ISBN search; browser cross-origin/cookie/token; malicious upload toàn bộ biến thể; UI mới và AI; tải lớn/production certificate. Không suy những phần này PASS chỉ từ lớp/endpoint hiện hữu, và không mở rộng thành dự án testing mới trong lượt này.

## H. Sẵn sàng tích hợp và nguồn bằng chứng

| Thành phần | Mức sẵn sàng |
|---|---|
| Backend binary/runtime | **Đã kiểm tra độc lập**; không phụ thuộc Razor View/PageModel/TempData/redirect. |
| Tái sử dụng nghiệp vụ | Order/payment/review/community/profile/inventory dùng chung; một số catalog visibility/cover còn điều phối trực tiếp và legacy mutation mâu thuẫn về quyền, không thể khẳng định không duplication tuyệt đối. |
| JWT/role API | Dùng được bằng client; N01 cần sửa/khóa surface legacy còn chạy, không chỉ hướng dẫn frontend tránh gọi nó. |
| Contract/DTO/errors | Sơ bộ, nhiều request DTO có validation; response schema/metadata và lệch N04/N05/N06 cần xử lý trước freeze. |
| Guest cart | Server cookie Secure/HttpOnly/SameSite Lax, API cookie-jar và merge đạt; browser cross-origin cần chốt credentials/SameSite/CORS theo topology thật. |
| Media/upload | A09 upload multipart và URL API tương đối hoạt động; publish phải cấu hình/copy media riêng. Không dùng frontend origin để resolve nhầm `/images`. |
| Checkout/COD | Backend core chạy được; N02 làm thiếu cảnh báo bắt buộc; cần UI quote/confirm/ticket/ack đúng. |
| VNPAY/return | Backend xử lý fixture nhất quán; merchant/network và frontend return chưa đủ để nghiệm thu. |
| UI/AI merge | Chưa thể đánh giá tương thích. Dễ conflict Program/csproj/DI/auth, shared services/models/context/snapshot, secret config, callback routes và các call sites Razor/DB. |

Bằng chứng local ở **`artifacts/post-audit-20261221-115800`** (Git ignored):

- `registered-requirements.json`, `matrix-data.json`:55 nội dung Word và mapping, dùng để kiểm số lượng/không bỏ gạch.
- `build.log`, `regression.log`, `smoke49.log`, `model-diff.log`, `nuget-audit.log`: kết quả chạy lại; NuGet Backend incl.transitive không báo vulnerable package ở nguồn hiện tại, không đồng nghĩa audit bảo mật toàn diện đã đạt.
- `api-audit-results.json`, `extra-audit-results.json`, `callback-audit-results.json`, `legacy-revoke-results.json`, các log probe tương ứng: bằng chứng60 probes, bao gồm những probe thất bại. Script có guard database prefix riêng.
- `database-audit-results.json`, `primary-old-columns-before.json`, `primary-schema.json`, `restored-*-migration.json`, `restored-schema-*.json`, `schema-delta.json`, `clone-migrate.log`: preservation/restore/migration/metadata.
- `publish.log`, `publish-probes.json`, `config-audit.json`: production-local/package/config observations. Settings và DB fixture trong artifacts không được upload vì có thông tin kiểm thử/dữ liệu backup.
- `workspace-before.json`, `workspace-preservation.json`: hashes590 file ban đầu, kiểm tra sau audit. Source/doc/config đã có giữ nguyên; file mới trong phạm vi bàn giao chỉ là báo cáo audit này. Artifacts/test logs/build outputs là bằng chứng local, không phải implementation thay đổi.

Các host kiểm thử đã được dừng; DB fixture/clone được giữ để xem lại, không tự xóa. Không sửa bất cứ vấn đề implementation nào trong báo cáo này. Không có source UI/AI mới hoặc giao dịch Sandbox thật để xác nhận toàn hệ thống sẵn sàng chấm lại.
