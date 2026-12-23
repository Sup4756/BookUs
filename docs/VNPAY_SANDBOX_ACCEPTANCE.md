# VNPAY Sandbox và giao diện kết quả thanh toán — 22/12/2026

## Kết luận

Đã kiểm tra độc lập dữ liệu của giao dịch Sandbox mà người dùng thực hiện và hoàn thiện riêng `/Orders/PaymentReturn` trong Frontend độc lập. Database lưu đúng một khoản thu VNPAY **65.000đ**, đơn được ghi nhận Paid; số tiền, snapshot và tồn kho nhất quán. Không tạo giao dịch thật mới, không sửa dữ liệu giao dịch đó, không thay database chính, AI, Backend payment logic hoặc policy ngrok.

**Giới hạn quan trọng:** không còn URL trả về hoặc raw IPN/log của giao dịch lịch sử; ngrok đang chạy với inspector tắt. Không thể kiểm lại trực tiếp chữ ký lịch sử, source IP hoặc response IPN của chính giao dịch đó. `VerifiedAt`/state machine và code chỉ ra đường xử lý IPN hợp lệ, nhưng không thay thế bằng chứng raw callback. Không dựng lại chữ ký từ dữ liệu DB rồi gọi đó là bằng chứng VNPAY.

Ma trận hiện tại: **53 PASS, 2 PARTIAL, 0 BLOCKED**. I.5.3 và II.5.4 chuyển BLOCKED → PARTIAL; II.5.5 chuyển PARTIAL → PASS trong phạm vi bằng chứng nêu dưới đây. Không suy thành điểm chấm, không gọi toàn bộ VNPAY/AI/project đã nghiệm thu.

## A. Giao dịch Sandbox thực tế

Đọc bằng SQL SELECT trên đúng database `BookUs_VnpaySandbox_20261222_222428`, khác `BookUs_Demo`. Bằng chứng lưu riêng ở `artifacts/payment-return-acceptance/`, được Git ignore. Không đưa HashSecret/JWT/OTP/cookie/URL ký đầy đủ vào báo cáo.

| Thuộc tính | Kết quả quan sát |
|---|---|
| Order ID / mã đơn | `1` / `17a99a005a6a42c08be03d2dd0c0bcd3` |
| Payment ID / merchant reference | `1` / `766e0810eede4087a8aea80cb247b6c1` |
| ProviderTransactionNo | `15777972` |
| Method / currency | VNPAY / VND, không phải VNPAYDEMO |
| Số tiền | 65.000đ ở cả order và payment; tương ứng wire amount 6.500.000 |
| Công thức | 2 × 20.000đ + phí giao 25.000đ − giảm điểm 0 − coupon 0 = 65.000đ |
| Snapshot | Một dòng sách, số lượng 2, unit price 20.000đ, subtotal 40.000đ |
| Payment | `Succeeded`, `ResponseCode=00`, `VerifiedAt` có giá trị, `ConfirmedByUserId=null`, Version=1 |
| Order | PaymentStatus=Paid; OrderStatus=Pending; Version=2 — thanh toán tách biệt xử lý giao hàng |
| Kho | Sách 1: 50 → 48 theo số lượng mua; sách 2 còn 50; không trừ kho ở bước nhận IPN |
| Trùng/hoàn tiền | Một payment, một order, chưa có refund case hoặc hủy đơn; không có bằng chứng thu trùng |
| Thời gian | SQL UTC: tạo `2026-12-22T16:05:21.6714956`, xác minh `2026-12-22T16:06:28.0598663`; tương ứng 23:05:21 → 23:06:28 giờ Việt Nam. Không suy timezone từ JSON `/Date(...)` của Windows PowerShell |

`sandbox-transaction-before.json` và `sandbox-transaction-after.json`: Orders, Payments, Items, Stock, History, Refunds giữ nguyên sau lượt làm việc. `acceptance-evidence.json` ghi các kiểm tra công thức/snapshot/amount/reference và bảo toàn dữ liệu. Snapshot chỉ chứa dữ liệu cần đối chiếu; không public artifacts.

### IPN so với ReturnUrl

- `Services/PaymentService.ReceiveAsync`: Settings → `VnpayProtocol.Verify` và merchant → reference/amount/currency/order → trạng thái/provider number → transaction. Chỉ success `vnp_ResponseCode=00` **và** `vnp_TransactionStatus=00` mới ghi Succeeded/Paid; dữ liệu sai bị từ chối trước ghi nhận.
- `Backend/Controllers/PaymentCallbacksController.Ipn`: GET anonymous có cơ chế chữ ký riêng, bảo vệ query trùng, trả `RspCode/Message`. Không thay bằng JWT hoặc bỏ signature check.
- `PaymentCallbacksController.Return`: xác minh return, đọc payment, kiểm số tiền; **không gọi SaveChanges/ReceiveAsync**, không cập nhật Paid.
- Luồng COD và VNPAYDEMO có điều kiện riêng; không có API mutation cho client tự đặt Paid đối với VNPAY. Payment Version=1, Order Version=2 và VerifiedAt/provider number nhất quán với Start → Receive, không phải browser return.
- Regression và integration riêng xác minh callback sai bị chặn, valid return khi chưa nhận IPN vẫn Pending, reload không mutate, IPN fixture mới chuyển Paid. Đây là kiểm chứng đường xử lý hiện tại bằng key giả, **không phải kiểm lại MAC của callback lịch sử**.

Kết luận: **DB chứng minh khoản thu đã được lưu và dữ liệu nhất quán; nguồn code/test chứng minh Return không quyết định Paid.** Tuy nhiên, không có raw callback để tái xác minh chữ ký/nguồn gửi/thời điểm HTTP và `RspCode=00` thực tế của giao dịch đã qua. Người dùng xác nhận không còn URL hoặc log. Không đánh dấu mục kiểm tra chữ ký lịch sử PASS.

### Tunnel và log

Đọc ngrok local API: domain đã đăng ký trỏ `https://localhost:7296`, `inspect=false`, không có IPN request lưu trong inspector. Backend đang chạy từ Debug executable, không có log callback lịch sử đã lưu để đọc; người dùng cũng xác nhận không còn log. Không thay inspector/policy hay khởi động lại Backend/ngrok để tạo bằng chứng giả.

Chạy lại public boundary: Python urllib gặp lỗi transport sau hai request, không tính lần đó đạt. Dùng **Windows curl với kiểm TLS chuẩn**, đủ **13/13**: root/health/catalog/auth/admin/OpenAPI/return, POST/HEAD/OPTIONS IPN và alias/trailing slash đều 404; GET đúng IPN không chữ ký HTTP200/RspCode97. `public-boundary-curl.json` ghi kết quả, không có giao dịch thanh toán mới.

## B. PaymentReturn mới

Giữ nguyên header/footer, font Segoe UI, màu rừng/kem và các token/component hiện có. Một thẻ kết quả với icon cùng phong cách nét, tiêu đề và hướng dẫn khách hàng; không đưa thuật ngữ IPN/JWT/verified hoặc raw error code lên UI. Không sửa global CSS, AI hoặc HTML tài liệu VNPAY gốc.

| Trạng thái | Nguồn quyết định / hành vi |
|---|---|
| Thành công | Order.PaymentStatus=Paid từ API own-only; không lấy `vnp_ResponseCode` trên URL để tự suy thành công |
| Thất bại | Transaction.Status=Failed; thông báo chưa thành công, retry chỉ khi order/service còn cho phép |
| Bị hủy | Transaction.Cancelled hoặc order đã hủy; không đồng nhất hủy thanh toán với hủy đơn |
| Đang chờ | Transaction/Order pending; tối đa 6 GET trong khoảng 35 giây, mỗi request timeout tối đa 5 giây; dừng khi hết giới hạn/lỗi/session hết hạn; không retry mutation |
| Không truy xuất được | Mất mapping, callback sai, foreign/missing order hoặc lỗi đọc API: thẻ phục hồi và link đơn hàng, không lộ detail |
| Hoàn tiền | Hiện thông tin hoàn tiền và dẫn về chi tiết đơn; không tự khẳng định ngân hàng đã hoàn tiền |

Thông tin mã đơn, phương thức, tổng tiền, thời gian lấy từ API. Mã đơn có hàng riêng, `white-space:nowrap`, không còn giới hạn dd 16ch; kiểm chứng không tràn hoặc ngắt ở 1440/390/320px. Thời gian hiển thị giờ Việt Nam UTC+7; không phụ thuộc timezone của máy publish. Khi có dữ liệu, có nút chi tiết và mua tiếp; retry có CSRF và kiểm lại điều kiện trước gọi API.

### Ranh giới bảo mật

- Có query `vnp_*`: luôn gọi API return để xác minh như trước, bao gồm giữ query duplicate để Backend từ chối. Reference phải nằm trong transactions của đúng order; không ghép callback của đơn A với mã đơn B.
- Link không có callback có thể dùng `?orderId=...` để xem lại **đơn của chính tài khoản đang đăng nhập**, thông qua JWT/API. Đây không phải callback và không settle payment. Không bypass việc xác minh query ký nếu query đó hiện diện.
- `GET ?handler=Status&orderId=...&reference=...` cũng đọc API own-only, response chỉ state/canRetry, Cache-Control no-store. Không đưa token xuống browser; lỗi phiên/dữ liệu dừng polling. Chuyển trạng thái chỉ reload trang để đọc lại từ server.
- Retry là POST có antiforgery; kiểm lại trạng thái bằng API rồi dùng `PaymentNavigation.Start`/payment API sẵn có. Backend vẫn quyết định cuối cùng, giữ guard Pending 15 phút, ownership/idempotency; không retry HTTP409 hoặc biến lỗi mạng thành lệnh thanh toán mới tự động.
- Nếu restart Frontend, session memory/mapping có thể mất; khách đăng nhập lại rồi xem đơn. Không sửa session architecture trong scope trang này.

## C. Kết quả kiểm chứng

| Kiểm tra | Kết quả / bằng chứng |
|---|---|
| Build Frontend riêng | 0 warning/error, output riêng; không ghi đè binary process user đang chạy |
| Regression | 229/229, `artifacts/payment-return-acceptance/regression.log`; giữ nguyên assertions cũ |
| API smoke | 49/49 trên DB mới `BookUs_ApiSmoke_20261222_232459_384`, không gọi VNPAY thật |
| Backend remediation | 32/32 cùng fixture riêng, N01–N06 không regression |
| Trang mới Frontend → API | **24/24**, `frontend-checks-passed.log`; valid return chưa IPN, failed/cancel, paid, CSRF/ownership, reference sai, replay/retry, không mutate khi reload |
| Edge thật | 15 screenshots = 5 trạng thái × 1440/390/320px; không tràn trang, mã đơn một dòng, touch targets ≥42px; đã xem ảnh desktop/mobile |
| Polling thực trong Edge | Đếm đúng 6 fetch GET, dừng/disable ở giới hạn; IPN **fixture** tới thì refresh Pending → Paid; không mock trạng thái trong production UI |
| Internet boundary | 13/13 qua Windows curl, TLS chuẩn, IPN unsigned97 |
| Dữ liệu chính | Fingerprint 42 bảng, values/ID/schema không đổi |
| Bảo toàn | 107 file source/config được bảo vệ giữ hash, gồm Backend/Core/business/AI/policy/config riêng và hai HTML VNPAY; không stage/commit/push |

Fixture UI cuối: `artifacts/payment-return-checks-20261222-233425/`: `payment-return-results.json`, `payment-browser-results.json`, `poll-evidence.json`, ảnh và log build. Tests tạo tài khoản/đơn/callback ký bằng **key fake trong DB smoke**, không gửi request tới payment gateway và không ghi vào DB Sandbox giao dịch thật.

Các lần thử harness thất bại được giữ lại: HTTP400 CSRF không body bị test nhầm; CDP array enumeration trong PowerShell; tiếng Việt bị mất dấu qua native pipe làm assertion polling không khớp. Đã sửa harness, giữ nguyên kiểm tra status/no mutation/sáu GET, không sửa nghiệp vụ hoặc bỏ assertion để đạt.

Đổi phương thức hiển thị từ text cố định sang property API sau lần Edge cuối cho cùng dữ liệu VNPAY; build cuối đạt, layout/text không đổi. Không mở rộng kiểm thử toàn website hay nghiệm thu AI/production/TLS cloud/AWS/refund ngân hàng.

## D. Ma trận VNPAY và các việc còn thiếu

| Mã | Trước | Hiện tại | Bằng chứng và giới hạn |
|---|---|---|---|
| I.5.3 | BLOCKED | **PARTIAL** | Đã có receipt thật, reference/amount/time/result nhất quán và code/test xác minh chỉ IPN settle. Chưa có raw callback/log để kiểm lại trực tiếp chữ ký lịch sử |
| II.5.4 | BLOCKED | **PARTIAL** | Đã có success thật và state/amount đúng; UI/API test riêng chứng minh failure/cancel không Paid. Chưa có giao dịch fail/cancel qua merchant thật hoặc raw response của success lịch sử |
| II.5.5 | PARTIAL | **PASS** | User return thành công trên Sandbox; trang mới đọc code/method/result từ authenticated API; retry hợp lệ và reload không trùng được kiểm trực tiếp Frontend→API, ownership/CSRF và polling đều đạt |

Để đóng hai PARTIAL: thực hiện lượt Sandbox có người dùng chủ động với bằng chứng callback được giữ riêng ngay từ đầu; ghi validation result/reference/amount/provider number/RspCode, che dữ liệu nhạy cảm. Kiểm success và fail/cancel thật. Không cần sửa thuật toán chữ ký hoặc tự giả lập callback để thay bằng chứng merchant.

Ma trận đủ 55 dòng bên dưới giữ các kết luận đã có của lượt integration cho 52 tiêu chí khác; không giả vờ audit lại toàn bộ từng biến thể UI trong lượt hẹp này. Nội dung đăng ký được đối chiếu lại DOCX và không sửa.

## E. Files và cách xem bản mới

- `Frontend/Pages/Orders/PaymentReturn.cshtml` và `.cshtml.cs`.
- `Frontend/wwwroot/css/payment-return.css`, `Frontend/wwwroot/js/payment-return.js`: chỉ scope trang kết quả.
- `Tests/Run-PaymentReturnChecks.ps1`, `Tests/payment_return_checks.py`, `Tests/PaymentReturnBrowserProbe.ps1`.
- Báo cáo này; các tài liệu traceability/integration/runbook thêm liên kết cập nhật, giữ nội dung mốc lịch sử.
- Backend/Services/Security/API contract/OpenAPI, AI/NodeTrail và traffic policy không thay đổi trong lượt này. Các thay đổi cũ chưa commit của người dùng/vòng chuẩn bị được bảo toàn.

Process Frontend 7486 đang chạy của người dùng giữ nguyên binary cũ; không dừng phiên của bạn giữa lúc kiểm tra. Để dùng UI mới: Ctrl+C **terminal Frontend** rồi chạy lại:

```powershell
powershell -File scripts/Start-VnpaySandbox.ps1 -Mode Frontend
```

Giữ Backend Sandbox7296 và ngrok đang chạy. Có thể cần đăng nhập lại vì session nằm trong memory. Xem đơn hàng của mình; link `/Orders/PaymentReturn?orderId=1` chỉ hoạt động khi tài khoản đó là chủ đơn, không dùng admin để bypass ownership.

Tái chạy bộ test trang mới, không dùng DB thật:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File Tests/Run-BackendRemediation.ps1
# Lấy smoke-settings.json từ DB smoke mới vừa tạo, không đưa file chứa secret này vào Git.
powershell -NoProfile -ExecutionPolicy Bypass -File Tests/Run-PaymentReturnChecks.ps1 -SettingsPath artifacts/api-smoke-20261222_232459_384/smoke-settings.json
```

Runner dùng7286/7497/CDP9228 và chỉ dừng process do nó tạo; không đụng7296/7486/4040 của người dùng. Windows/LocalDB/Edge/dev cert trust vẫn là dependency của harness; chưa tuyên bố Linux CI PASS.

## F. Ma trận 55 tiêu chí hiện tại

| Mã | Nội dung đăng ký | Mốc integration | Hiện tại | Bằng chứng / giới hạn |
|---|---|---|---|---|
| I.1.1 | Người dùng đăng ký, đăng nhập và đăng xuất. Mật khẩu được lưu bằng cơ chế băm phù hợp của nền tảng; hệ thống không lưu mật khẩu dạng văn bản thuần. | PASS | PASS | Inherited Frontend integration evidence; unchanged Backend229/API49/remediation32. No claim of exhaustive new UI audit. |
| I.1.2 | Phân biệt ba vai trò: Quản trị viên (Admin), Nhân viên xử lý đơn và Kiểm duyệt viên (Moderator). Mỗi vai trò chỉ được xem và thực hiện các chức năng được cấp quyền. | PASS | PASS | Inherited Frontend integration evidence; unchanged Backend229/API49/remediation32. No claim of exhaustive new UI audit. |
| I.1.3 | Kiểm tra quyền ở phía máy chủ đối với thao tác quản trị, cập nhật đơn và kiểm duyệt. | PASS | PASS | Inherited Frontend integration evidence; unchanged Backend229/API49/remediation32. No claim of exhaustive new UI audit. |
| I.1.4 | Admin tìm tài khoản, khóa hoặc mở khóa tài khoản theo chính sách; lưu người thực hiện, thời gian và lý do. Khóa tài khoản không xóa đơn hàng hoặc đánh giá cũ. | PASS | PASS | Inherited Frontend integration evidence; unchanged Backend229/API49/remediation32. No claim of exhaustive new UI audit. |
| I.2.1 | Hiển thị danh sách, tìm kiếm và xem chi tiết sách; tạo mới, cập nhật thông tin, ẩn sách hoặc chuyển sách sang trạng thái ngừng bán. | PASS | PASS | Inherited Frontend integration evidence; unchanged Backend229/API49/remediation32. No claim of exhaustive new UI audit. |
| I.2.2 | Quản lý tên sách, ảnh bìa, mô tả, tác giả, nhà xuất bản, ISBN hoặc SKU, danh mục và giá bán. ISBN/SKU không được trùng khi trường này được sử dụng. | PASS | PASS | Inherited Frontend integration evidence; unchanged Backend229/API49/remediation32. No claim of exhaustive new UI audit. |
| I.2.3 | Thêm, sửa hoặc xóa danh mục, tác giả và nhà xuất bản không làm mất liên kết cần thiết của sách đang kinh doanh. | PASS | PASS | Inherited Frontend integration evidence; unchanged Backend229/API49/remediation32. No claim of exhaustive new UI audit. |
| I.3.1 | Xem tồn kho của từng sách; cập nhật số lượng khi nhập thêm hoặc điều chỉnh tồn, đồng thời lưu số lượng mới trong cơ sở dữ liệu. | PASS | PASS | Inherited Frontend integration evidence; unchanged Backend229/API49/remediation32. No claim of exhaustive new UI audit. |
| I.3.2 | Từ chối giá bán âm, tồn kho âm và dữ liệu số lượng không hợp lệ; thông tin tồn được dùng để hiển thị tình trạng còn hàng cho khách. | PASS | PASS | Inherited Frontend integration evidence; unchanged Backend229/API49/remediation32. No claim of exhaustive new UI audit. |
| I.3.3 | Kiểm tra tồn kho tại thời điểm khách đặt hàng. Việc ghi đơn và cập nhật tồn phải nhất quán; nếu bước thiết yếu thất bại thì không để lại đơn thiếu dữ liệu. | PASS | PASS | Inherited Frontend integration evidence; unchanged Backend229/API49/remediation32. No claim of exhaustive new UI audit. |
| I.3.4 | Khi đơn bị hủy theo quy tắc hệ thống, khôi phục số lượng đã giữ hoặc trừ tồn theo cách nhất quán để không làm sai số liệu kho. | PASS | PASS | Inherited Frontend integration evidence; unchanged Backend229/API49/remediation32. No claim of exhaustive new UI audit. |
| I.4.1 | Nhân viên được phân quyền xem hàng đợi đơn mới; tìm hoặc lọc đơn theo ngày đặt, mã đơn và trạng thái. | PASS | PASS | Inherited Frontend integration evidence; unchanged Backend229/API49/remediation32. No claim of exhaustive new UI audit. |
| I.4.2 | Xem chi tiết đơn gồm thông tin khách hàng, địa chỉ giao hàng đã chốt, sách, số lượng, đơn giá tại thời điểm đặt, phí giao hàng, tổng tiền và phương thức thanh toán. | PASS | PASS | Inherited Frontend integration evidence; unchanged Backend229/API49/remediation32. No claim of exhaustive new UI audit. |
| I.4.3 | Cập nhật trạng thái theo luồng: Chờ xác nhận → Đang chuẩn bị → Đang giao hàng → Hoàn tất; đơn có thể chuyển sang Đã hủy theo điều kiện được phép. | PASS | PASS | Inherited Frontend integration evidence; unchanged Backend229/API49/remediation32. No claim of exhaustive new UI audit. |
| I.4.4 | Hệ thống không cho nhảy trạng thái trái quy trình. Nhân viên ghi nhận lý do khi hủy; mỗi lần đổi trạng thái lưu người thực hiện, thời gian và trạng thái trước/sau. | PASS | PASS | Inherited Frontend integration evidence; unchanged Backend229/API49/remediation32. No claim of exhaustive new UI audit. |
| I.4.5 | Khách chỉ gửi yêu cầu hủy khi đơn còn chờ xác nhận; nhân viên có thể hủy trước khi đơn chuyển sang đang giao hàng. | PASS | PASS | Inherited Frontend integration evidence; unchanged Backend229/API49/remediation32. No claim of exhaustive new UI audit. |
| I.5.1 | Xem phương thức và trạng thái thanh toán gắn với từng đơn; tra cứu giao dịch theo mã đơn, phương thức, thời gian hoặc trạng thái. | PASS | PASS | Inherited Frontend integration evidence; unchanged Backend229/API49/remediation32. No claim of exhaustive new UI audit. |
| I.5.2 | Với COD, đơn được ghi nhận là thanh toán khi nhận hàng/chưa thu tiền cho đến khi nhân viên cập nhật đã thu theo nghiệp vụ được nhóm triển khai. | PASS | PASS | Inherited Frontend integration evidence; unchanged Backend229/API49/remediation32. No claim of exhaustive new UI audit. |
| I.5.3 | Với VNPAY, lưu mã tham chiếu giao dịch, số tiền, thời điểm tạo và kết quả giao dịch; chỉ ghi nhận đã thanh toán sau khi kết quả được xác nhận hợp lệ từ VNPAY. | BLOCKED | PARTIAL | Actual Sandbox receipt65000/provider15777972 + source/state/amount tests; historical raw signature unavailable. |
| I.5.4 | Theo dõi các trạng thái phù hợp: Chờ thanh toán, Thành công, Thất bại hoặc Đã hủy. Không đánh dấu thành công chỉ vì khách quay lại trang website sau khi thanh toán. | PASS | PASS | Inherited Frontend integration evidence; unchanged Backend229/API49/remediation32. No claim of exhaustive new UI audit. |
| I.5.5 | Không tạo ghi nhận thanh toán trùng khi VNPAY gửi lại kết quả; không lưu số thẻ hoặc thông tin bảo mật thẻ của khách trong hệ thống. | PASS | PASS | Inherited Frontend integration evidence; unchanged Backend229/API49/remediation32. No claim of exhaustive new UI audit. |
| I.5.6 | Nếu đơn đã thanh toán VNPAY bị hủy, ghi nhận trạng thái cần xử lý hoàn tiền | PASS | PASS | Inherited Frontend integration evidence; unchanged Backend229/API49/remediation32. No claim of exhaustive new UI audit. |
| I.6.1 | Kiểm duyệt viên xem danh sách báo cáo, nội dung bị báo cáo, người gửi và lý do; lọc theo trạng thái hoặc loại nội dung. | PASS | PASS | Inherited Frontend integration evidence; unchanged Backend229/API49/remediation32. No claim of exhaustive new UI audit. |
| I.6.2 | Đóng báo cáo hoặc ẩn đánh giá/bình luận vi phạm theo quyền. Việc nhận báo cáo không tự động đồng nghĩa nội dung đã vi phạm. | PASS | PASS | Inherited Frontend integration evidence; unchanged Backend229/API49/remediation32. No claim of exhaustive new UI audit. |
| I.6.3 | Lưu trạng thái báo cáo, người xử lý, thời gian và lý do xử lý. Nội dung bị ẩn không xuất hiện với khách công khai nhưng dấu vết kiểm duyệt vẫn được lưu. | PASS | PASS | Inherited Frontend integration evidence; unchanged Backend229/API49/remediation32. No claim of exhaustive new UI audit. |
| II.1.1 | Đăng ký, đăng nhập và đăng xuất; xem, cập nhật tên hiển thị, email hoặc số điện thoại. | PASS | PASS | Inherited Frontend integration evidence; unchanged Backend229/API49/remediation32. No claim of exhaustive new UI audit. |
| II.1.2 | Khách vãng lai được xem danh mục sách và nội dung cộng đồng công khai. Người dùng phải đăng nhập để đặt hàng hoặc tạo tương tác cộng đồng. | PASS | PASS | Inherited Frontend integration evidence; unchanged Backend229/API49/remediation32. No claim of exhaustive new UI audit. |
| II.1.3 | Mỗi khách chỉ xem đơn hàng thuộc tài khoản của mình; thông tin lỗi không làm lộ mật khẩu, thông tin thanh toán hoặc dữ liệu riêng của tài khoản khác. | PASS | PASS | Inherited Frontend integration evidence; unchanged Backend229/API49/remediation32. No claim of exhaustive new UI audit. |
| II.2.1 | Hiển thị sách đang được phép bán theo danh mục, có phân trang; giữ nguyên từ khóa và điều kiện lọc khi chuyển trang. | PASS | PASS | Inherited Frontend integration evidence; unchanged Backend229/API49/remediation32. No claim of exhaustive new UI audit. |
| II.2.2 | Tìm theo tên sách, tác giả hoặc ISBN; lọc theo danh mục và khoảng giá. Thông báo rõ khi không tìm thấy kết quả. | PASS | PASS | Inherited Frontend integration evidence; unchanged Backend229/API49/remediation32. No claim of exhaustive new UI audit. |
| II.2.3 | Chỉ hiển thị sách đang được phép bán; sách bị ẩn hoặc ngừng bán không xuất hiện trong kết quả công khai. | PASS | PASS | Inherited Frontend integration evidence; unchanged Backend229/API49/remediation32. No claim of exhaustive new UI audit. |
| II.3.1 | Trang chi tiết hiển thị tên, ảnh bìa, mô tả, tác giả, nhà xuất bản, ISBN nếu có, giá bán và trạng thái còn hàng. | PASS | PASS | Inherited Frontend integration evidence; unchanged Backend229/API49/remediation32. No claim of exhaustive new UI audit. |
| II.3.2 | Hiển thị điểm đánh giá trung bình, số lượt đánh giá và nội dung đánh giá công khai; các số liệu được cập nhật sau khi review hợp lệ thay đổi. | PASS | PASS | Inherited Frontend integration evidence; unchanged Backend229/API49/remediation32. No claim of exhaustive new UI audit. |
| II.3.3 | Không hiển thị thao tác mua khi sách không còn khả dụng; thông tin từ giao diện không được dùng thay cho kiểm tra tồn kho phía máy chủ. | PASS | PASS | Inherited Frontend integration evidence; unchanged Backend229/API49/remediation32. No claim of exhaustive new UI audit. |
| II.4.1 | Thêm sách vào giỏ từ danh mục hoặc trang chi tiết; thay đổi số lượng, xóa từng dòng và xem số lượng, giá hiện tại cùng tiền tạm tính. | PASS | PASS | Inherited Frontend integration evidence; unchanged Backend229/API49/remediation32. No claim of exhaustive new UI audit. |
| II.4.2 | Số lượng phải là số nguyên dương. Hệ thống kiểm tra sản phẩm còn bán và đủ tồn khi thêm hoặc sửa giỏ; kiểm tra lại trước khi tạo đơn. | PASS | PASS | Inherited Frontend integration evidence; unchanged Backend229/API49/remediation32. No claim of exhaustive new UI audit. |
| II.4.3 | Nếu giá hoặc tồn kho thay đổi trước lúc thanh toán, thông báo cho khách rà soát giỏ và cập nhật tổng tiền trước khi xác nhận. | PASS | PASS | Inherited Frontend integration evidence; unchanged Backend229/API49/remediation32. No claim of exhaustive new UI audit. |
| II.5.1 | Khách đã đăng nhập chọn hoặc nhập địa chỉ nhận hàng, rà soát sách và số lượng, xem phí giao hàng cấu hình cùng tổng tiền trước khi xác nhận. | PASS | PASS | Inherited Frontend integration evidence; unchanged Backend229/API49/remediation32. No claim of exhaustive new UI audit. |
| II.5.2 | Chọn một trong hai phương thức: COD hoặc VNPAY. Tổng tiền bản đầu tiên bằng tổng giá các dòng sách cộng phí giao hàng; chưa áp dụng mã giảm giá hoặc điểm thưởng. | PASS | PASS | Inherited Frontend integration evidence; unchanged Backend229/API49/remediation32. No claim of exhaustive new UI audit. |
| II.5.3 | Với COD, hệ thống tạo đơn ở trạng thái chờ xác nhận và ghi nhận khách thanh toán khi nhận hàng. | PASS | PASS | Inherited Frontend integration evidence; unchanged Backend229/API49/remediation32. No claim of exhaustive new UI audit. |
| II.5.4 | Với VNPAY, hệ thống tạo yêu cầu thanh toán đúng số tiền và mã đơn rồi chuyển khách đến trang thanh toán VNPAY. Khi giao dịch thành công, hệ thống chỉ cập nhật đã thanh toán sau khi xác thực phản hồi hợp lệ; nếu thất bại hoặc khách hủy, thông báo kết quả và không ghi nhận đã thu tiền. | BLOCKED | PARTIAL | Actual Sandbox receipt65000/provider15777972 + source/state/amount tests; historical raw signature unavailable. |
| II.5.5 | Sau khi quay lại BookUs, hiển thị mã đơn, phương thức và kết quả thanh toán. Có thể thử thanh toán lại theo trạng thái đơn được phép; không tạo đơn hoặc giao dịch thanh toán trùng do tải lại trang. | PARTIAL | PASS | User actual return +24 Frontend/API checks,15 Edge screens,retry/ownership/CSRF/no-duplicate/polling6GET. |
| II.5.6 | Kiểm tra tồn kho ngay trước khi tạo đơn. Nếu bất kỳ sách nào không còn bán hoặc không đủ số lượng, thông báo mặt hàng cần sửa và không tạo đơn một phần. | PASS | PASS | Inherited Frontend integration evidence; unchanged Backend229/API49/remediation32. No claim of exhaustive new UI audit. |
| II.6.1 | Xem danh sách đơn đã đặt và chi tiết từng đơn: mã đơn, thời gian, sách, địa chỉ đã chốt, tổng tiền, phương thức và trạng thái thanh toán/vận chuyển. | PASS | PASS | Inherited Frontend integration evidence; unchanged Backend229/API49/remediation32. No claim of exhaustive new UI audit. |
| II.6.2 | Theo dõi trạng thái Chờ xác nhận, Đang chuẩn bị, Đang giao hàng, Hoàn tất hoặc Đã hủy; thời gian giao hàng chỉ là ước tính hiển thị, không kết nối hãng vận chuyển bên ngoài. | PASS | PASS | Inherited Frontend integration evidence; unchanged Backend229/API49/remediation32. No claim of exhaustive new UI audit. |
| II.6.3 | Khách gửi yêu cầu hủy khi đơn còn chờ xác nhận; không tự sửa địa chỉ hoặc hủy qua giao diện sau khi đơn chuyển sang đang giao hàng. | PASS | PASS | Inherited Frontend integration evidence; unchanged Backend229/API49/remediation32. No claim of exhaustive new UI audit. |
| II.6.4 | Với đơn đã thanh toán VNPAY bị hủy, hiển thị tình trạng xử lý hoàn tiền theo thông tin nhân viên cập nhật. | PASS | PASS | Inherited Frontend integration evidence; unchanged Backend229/API49/remediation32. No claim of exhaustive new UI audit. |
| II.7.1 | Khách đã đăng nhập tạo một đánh giá cho mỗi sách, gồm số sao nguyên từ 1 đến 5 và nội dung không để trống; được sửa hoặc xóa đánh giá của chính mình. | PASS | PASS | Inherited Frontend integration evidence; unchanged Backend229/API49/remediation32. No claim of exhaustive new UI audit. |
| II.7.2 | Chỉ đánh giá được tạo khi tài khoản có đơn hoàn tất chứa sách đó; hệ thống tự gắn nhãn “Đã mua sách này”, người dùng không tự chọn nhãn. | PASS | PASS | Inherited Frontend integration evidence; unchanged Backend229/API49/remediation32. No claim of exhaustive new UI audit. |
| II.7.3 | Tính lại điểm trung bình và số lượng đánh giá sau khi tạo, sửa hoặc xóa đánh giá hợp lệ. | PASS | PASS | Inherited Frontend integration evidence; unchanged Backend229/API49/remediation32. No claim of exhaustive new UI audit. |
| II.8.1 | Người dùng đã đăng nhập thích hoặc bỏ thích đánh giá; một tài khoản chỉ có một lượt thích đang hoạt động trên cùng đánh giá. | PASS | PASS | Inherited Frontend integration evidence; unchanged Backend229/API49/remediation32. No claim of exhaustive new UI audit. |
| II.8.2 | Đăng bình luận dưới đánh giá và trả lời bình luận ở một cấp; chủ bình luận được sửa hoặc xóa nội dung của mình. | PASS | PASS | Inherited Frontend integration evidence; unchanged Backend229/API49/remediation32. No claim of exhaustive new UI audit. |
| II.8.3 | Không cho thích nội dung đã bị ẩn; nội dung bình luận không được để trống. | PASS | PASS | Inherited Frontend integration evidence; unchanged Backend229/API49/remediation32. No claim of exhaustive new UI audit. |
| II.9.1 | Người dùng đã đăng nhập báo cáo một đánh giá hoặc bình luận cụ thể, chọn lý do như spam, xúc phạm hoặc tiết lộ tình tiết quan trọng; có thể mô tả thêm. | PASS | PASS | Inherited Frontend integration evidence; unchanged Backend229/API49/remediation32. No claim of exhaustive new UI audit. |
| II.9.2 | Theo dõi trạng thái xử lý báo cáo. Gửi báo cáo không tự động làm ẩn nội dung; kết quả do kiểm duyệt viên xử lý. | PASS | PASS | Inherited Frontend integration evidence; unchanged Backend229/API49/remediation32. No claim of exhaustive new UI audit. |
