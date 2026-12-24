# Chuẩn bị nghiệm thu VNPAY Sandbox — 22/12/2026

**Cập nhật sau giao dịch:** người dùng đã thanh toán Sandbox; xem [nghiệm thu và PaymentReturn mới](VNPAY_SANDBOX_ACCEPTANCE.md). Nội dung bên dưới là mốc chuẩn bị trước giao dịch, không phải kết luận nghiệm thu hiện tại.

## Chạy catalog thật BookUs_Demo với VNPAY Sandbox — 24/12/2026

**Đây vẫn là merchant VNPAY Sandbox, không phải thanh toán Production.** Không chuyển đơn, tài khoản hoặc giao dịch từ database Sandbox sang database chính. Source PaymentReturn, JWT, giỏ hàng và nghiệp vụ đang dùng chung, không có bản triển khai riêng cần chép lại.

- Cấu hình merchant riêng được đặt tại `Backend/appsettings.Local.json` (Git ignore), giữ nguyên connection string `BookUs_Demo` và JWT hiện có. Chỉ nhận TmnCode, HashSecret, PaymentUrl, ReturnUrl từ cấu hình Sandbox đã xác nhận; thêm `Vnpay:IpnUrl` cho launcher. Không commit file này.
- **Cách đơn giản:** dừng Debug trong Visual Studio, nhấp đúp `Start-BookUs.bat`. Launcher cũ chạy với `-TargetEnvironment Main`: Backend **7286** → Frontend **7486** → ngrok IPN **7286** → 13 boundary checks. Chỉ mở trình duyệt khi đạt đủ. Dừng bằng `Stop-BookUs.bat`.
- **Dùng Visual Studio:** chạy hai startup projects `BookUs.Api` và `BookUs.Frontend` bằng profile HTTPS; sau đó nhấp đúp `Start-Vnpay-IPN.bat`. Script chỉ tạo tunnel tới Backend **7286**, tự chạy 13 boundary checks; không nhận quyền sở hữu hoặc dừng process Visual Studio. `Stop-BookUs.bat` chỉ dừng tunnel do script tạo.
- Chỉ có một tunnel merchant hoạt động cùng lúc. Dừng phiên Sandbox cũ bằng `Stop-Sandbox.bat` trước khi chạy Main, hoặc ngược lại. Không chạy hai launcher cùng lúc: cả hai dùng Frontend7486/ngrok4040 và cùng domain IPN.
- `Start-Sandbox.bat` vẫn dùng database `BookUs_VnpaySandbox_*`, Backend **7296**, ảnh/tài khoản/JWT riêng. Các file cấu hình Sandbox cũ được giữ nguyên.
- Sau bản sửa quyền mua ngày24/12: `BookUs_Demo` đã áp dụng migration dữ liệu `20261224230000_CustomerPurchasePermission`. **Database Sandbox cũ giữ nguyên theo lựa chọn của người dùng, chưa áp dụng migration này.** Launcher Sandbox sẽ từ chối khi thiếu migration; không tự chạy Prepare/migrate để vượt qua. Lượt này nghiệm thu bằng `Start-BookUs.bat`; nâng cấp quyền Customer cho Sandbox cần được cho phép riêng.
- Allowlist Internet giữ nguyên: chỉ HTTPS **GET `/api/payments/vnpay/ipn`**; Main sinh policy từ bản đã ghim hash, chỉ đổi Host `localhost:7296` thành `localhost:7286`. Không public catalog, auth, OpenAPI hoặc API quản trị. TLS verification bật, inspector tắt; ngrok/Frontend không nhận secret Backend.
- Main không cho phép `-Mode Prepare`, không migrate/seed. Khởi chạy và boundary checks không tạo đơn hay giao dịch. Khi người dùng tự checkout trên Main, đơn/giao dịch thử sẽ được ghi vào **BookUs_Demo**, không phải database Sandbox.
- Log và receipt Main: `artifacts/vnpay-main/runs/<timestamp>/`, `artifacts/vnpay-main/launcher-state.json`; tách hoàn toàn receipt Sandbox. Không upload artifacts vì có thể chứa cấu hình riêng trong build output.

Kiểm tra cấu hình không in secret:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/Start-VnpaySandbox.ps1 -TargetEnvironment Main -Mode Check
```

Nếu Visual Studio dừng ở `BusinessException`, đọc nội dung lỗi trước: đây có thể là lỗi nghiệp vụ trả 400/409 đã được API xử lý, không phải ứng dụng crash. Không tắt validation để tránh debugger dừng. Sau khi sửa cấu hình private, Stop Debug rồi chạy lại Backend để chắc chắn đã nạp cấu hình mới.

Kiểm chứng ngày 24/12 sau khi nối Main: build Backend/Frontend 0 warning/error; chạy All với catalog nhóm và ảnh bìa thành công; **13/13 public boundary checks** đạt trên upstream7286. Chạy độc lập bằng cấu hình JSON như Visual Studio rồi mở riêng tunnel cũng **13/13**, **7/7 kiểm tra tích hợp cấu hình/ownership** đạt: Stop và Stop lặp lại không tắt hai host độc lập. **33/33 preparation checks** và **11/11 lifecycle checks** đạt. Không thực hiện giao dịch; số sách/đơn/giao dịch Main trước và sau vẫn **65/14/8**. Việc thanh toán mới trên Main vẫn cần người dùng tự nghiệm thu; giao dịch Sandbox cũ không được chuyển sang Main. Một lượt probe đã thất bại và launcher dừng tunnel đúng cơ chế; lượt chạy lại đạt. Lỗi probe hiện lưu riêng `boundary-error.log`, không bỏ qua assertion hoặc mở browser khi probe thất bại.

## Cách dùng hiện tại: nhấp đúp Start / Stop — 23/12/2026

Sau khi đã điền HashSecret và rà cấu hình local:

1. Tại root repo, **nhấp đúp `Start-Sandbox.bat`**. Không cần mở4 terminal. File bat gọi launcher cũ với `-Mode All -ConfigurationConfirmed`.
2. Launcher kiểm config/merchant/JWT, database Sandbox+migrations, tools và ports7296/7486/4040. Nó kiểm policy IPN đúng bản đã duyệt (chuẩn hóa LF/CRLF), không mở tunnel với policy khác. Không tự migrate/seed, không chạy AI hoặc giao dịch.
3. Build riêng → Backend7296 HTTPS health ready → Frontend7486 HTTPS health ready → ngrok đúng domain/upstream/inspect=false ready → **13 public boundary checks**. Readiness kiểm HTTPS thực và port thuộc PID đã tạo trên loopback, polling có deadline60giây/service, không chờ một khoảng sleep cố định rồi giả định đã chạy.
4. **Chỉ khi13/13 PASS và IPN unsigned trả97**, launcher mới mở browser `https://localhost:7486`. Lỗi bất kỳ lúc startup: in nguyên nhân đã che private values, không mở browser, dừng process nó vừa tạo và giữ log để kiểm tra. Không tắt TLS hoặc bỏ policy để thử lại.
5. Kết thúc, **nhấp đúp `Stop-Sandbox.bat`**. Stop chỉ dừng PID có start-time và executable path khớp receipt của đúng workspace; không kill toàn bộ dotnet/ngrok, không kill theo port. Chạy Stop lần nữa vẫn an toàn. Browser không bị đóng, database không bị xóa.

Nếu các terminal thủ công/Visual Studio đang chiếm port, All **từ chối**, không nhận quyền sở hữu hoặc dừng chúng. Tự Ctrl+C các phiên cũ một lần trước khi chuyển sang cách mới. Stop chỉ quản lý phiên All, không tự đoán các process cũ là Sandbox. Nếu copy workspace/receipt sang nơi khác hoặc PID đã được tái sử dụng, Stop từ chối/skip thay vì dừng nhầm process.

Cửa sổ Start có thể còn mở trong lúc ghi log các service; không cần nhập lệnh khác, dùng Stop khi xong. All là launcher cho startup, không phải Windows Service/supervisor tự restart service sau khi đã Ready. Restart Frontend yêu cầu login lại; đơn/giỏ gắn tài khoản vẫn ở Backend. **Giỏ guest và mapping return hiện chỉ giữ credential/liên kết trong memory Frontend**, nên mất liên kết khi restart dù DB row có thể còn; audit ghi P1 để quyết định persistence trước deploy. Launcher không thay đổi session/business logic để che giới hạn này.

Lệnh tương đương để debug:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/Start-VnpaySandbox.ps1 -Mode All -ConfigurationConfirmed
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/Start-VnpaySandbox.ps1 -Mode Stop
```

Kiểm thử tự động không mở browser dùng `-NoBrowser`. Các mode Check/Prepare/Backend/Frontend/Ngrok cũ vẫn giữ; Prepare không tự chạy trong All. Mode Stop không cần đọc merchant secrets/database, nên vẫn dùng được nếu file settings mất/hỏng.

### Log, receipt và bảo vệ cấu hình

Profile vẫn ở `artifacts/vnpay-sandbox-20261222/appsettings.Local.json`; không chuyển/ghi đè file hiện có. Log mỗi lần ở `artifacts/vnpay-sandbox-20261222/runs/<timestamp>/`:

- `Backend-build.log`, `Frontend-build.log` và output build riêng.
- `Backend.log`/`Backend-error.log`, `Frontend.log`/`Frontend-error.log`, `Ngrok.log`/`Ngrok-error.log`.
- `ngrok-config.log`, `boundary.log`, `boundary-results.json` (phải có checksPassed13/unsignedIpnCode97).
- `boundary-error.log` chứa stderr của probe nếu có lỗi; launcher dừng tunnel và giữ log khi bất kỳ kiểm tra nào thất bại.
- `launcher-state.json` ở thư mục profile ghi workspace, run directory, service PID/start-time/executable, không JWT/HashSecret. `launcher.lock` chặn Start/Stop chạy đồng thời.

Secrets không đi qua command arguments/receipt. Frontend và ngrok không kế thừa DB/JWT/merchant secrets từ môi trường Backend. Logging request/SQL/HttpClient giữ mức warning, không bật sensitive logging; startup scan phát hiện private values trước khi mở browser, failure đóng service rồi redact log. Ngrok credentials được lấy vào bộ che trong memory, không in file config của ngrok. Mọi file profile/log/output/test data đều ở artifacts được Git ignore; **không upload cả thư mục run** vì build output có thể chứa local configuration. Không tự sửa `.gitignore` rộng hoặc public toàn Backend.

Boundary probe tái sử dụng đúng13 checks trong `Tests/vnpay_public_boundary.py`; thêm `--transport curl --output ...` để dùng TLS Windows chuẩn và có evidence JSON. Transport urllib mặc định vẫn giữ. Không `--insecure`, không follow redirect, không gửi signed IPN hoặc khởi tạo order/payment.

### Bằng chứng kiểm thử launcher

- All thực khởi động Backend→Frontend→ngrok và13/13 public checks đạt, unsigned97; chạy với NoBrowser nên không phát sinh checkout hoặc giao dịch.
- Start lần2 bị từ chối, phiên đầu giữ nguyên; Stop dừng đúng3 PIDs, giải phóng ports; Stop lặp lại an toàn.
- Test port conflict giữ nguyên listener không thuộc launcher; operation lock từ chối Stop đồng thời.
- Cố ý thiếu development certificate: All exit khác0, cleanup receipt về Stopped/không active PID, không mở browser. Lần phát hiện lỗi đọc log còn mở cũng đã cleanup đủ3 process; đã sửa reader dùng FileShare.ReadWrite.
- `Tests/SandboxLifecycleChecks.ps1`: **11/11** kiểm PID/start-time/path, stale PID, khác workspace, không đủ quyền xác minh identity, idempotent Stop, readiness timeout, ngrok credential collection và redaction.
- `Tests/vnpay_preparation_checks.py`: **26/26**, giữ25 checks cũ và thêm All phải có xác nhận. Không thay13 boundary assertions để đạt.
- Fault injection bằng CURL_CA_BUNDLE không gây lỗi trên transport Windows trong lần thử, nên **không tính** đó là test failure-cleanup đạt; thay bằng certificate thiếu và ghi đúng kết quả.
- Hai bat được kiểm trực tiếp qua CMD: Start chỉ dispatch browser mặc định sau13 PASS; Stop dùng receipt để dừng service, không đóng browser. Chỉ mở trang chủ, không checkout/giao dịch. Các lần automated khác dùng NoBrowser.

Chạy unit checks của lifecycle khi không muốn mở tunnel:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File Tests/SandboxLifecycleChecks.ps1
python Tests/vnpay_preparation_checks.py
```

Chi tiết audit cấu trúc/config/deployment riêng tại [REPOSITORY_STRUCTURE_AUDIT.md](REPOSITORY_STRUCTURE_AUDIT.md). Không có refactor hoặc triển khai Docker/CI/AWS trong lượt này.

Đã chuẩn bị, **chưa thực hiện giao dịch và chưa mở ngrok**. HashSecret trong profile thử nghiệm vẫn rỗng. AI/UI không thay đổi; không commit/push. Branch hiện tại `master`, baseline `adc9877`.

## Việc đã làm và kết quả

- Giữ implementation VNPAY hiện có. Phát hiện `PaymentService.StartAsync` hardcode host Sandbox cũ; thêm cấu hình `Vnpay:PaymentUrl`, mặc định giữ host cũ để không phá caller/test cũ. Chỉ chấp nhận hai URL HTTPS Sandbox đã biết, không query/fragment/userinfo/port lạ. Không đổi canonicalization, signing, IPN, return, retry, transaction, ownership, tồn kho hay hoàn tiền.
- Database mới **`BookUs_VnpaySandbox_20261222_222428`** trên `(localdb)\MSSQLLocalDB`: 9 migration, 2 sách có tồn kho, tài khoản admin/customer riêng; **0 Orders, 0 PaymentTransactions** sau chuẩn bị. Không clone tài khoản/dữ liệu riêng của database chính. Catalog được seed qua API nội bộ; prepare không gọi endpoint checkout/orders/payments và chủ động để HashSecret rỗng.
- Database chính `BookUs_Demo`: so fingerprint **42 bảng**, dữ liệu/ID/schema trước–sau không đổi. Các private config đang dùng và source AI giữ hash; thay đổi `BookUs.csproj` do người dùng thêm folder VNPAY được giữ nguyên.
- Build Backend đạt 0 warning/error; **229/229 regression** = giữ nguyên 224 kiểm tra + 5 kiểm tra URL mới/URL sai/no payment mutation. Tất cả SQLite/in-process, không gọi merchant thật. **25/25 preparation checks**: chốt xác nhận, ignore, policy, parser ngrok. Đây không phải bằng chứng giao dịch Sandbox thật.
- ngrok có sẵn: **3.39.11-msix-stable**. `ngrok config check` chấp nhận schema endpoint/policy local. Chưa xác minh entitlement của tài khoản, domain đang thuộc tài khoản hay enforcement thực tế trên cloud vì chưa mở tunnel.

Bằng chứng local nằm trong `artifacts/vnpay-sandbox-20261222/` (được ignore): `prepared.json`, `regression.log`, `preparation-checks.json`, `ngrok-validation.log`, fingerprint chính và protected-source hashes. Không upload thư mục này; chứa credential thử nghiệm và thông tin database.

## Cấu hình chính xác

Mở **`artifacts/vnpay-sandbox-20261222/appsettings.Local.json`**, chỉ điền giá trị thật vào `Vnpay.HashSecret` đang là `""`. Dán nguyên giá trị, không gửi lên chat/ảnh màn hình/Git. Đây là profile do launcher đọc rồi truyền bằng environment vào process, **không phải** file API tự load khi bấm F5 thông thường.

| Key JSON | Environment variable Backend | Giá trị / vai trò |
|---|---|---|
| `Vnpay:TmnCode` | `Vnpay__TmnCode` | `E1I886RM` |
| `Vnpay:HashSecret` | `Vnpay__HashSecret` | Bạn tự nhập; không có secret thật trong source |
| `Vnpay:PaymentUrl` | `Vnpay__PaymentUrl` | `https://sandbox.vnpaytest.vn/paymentv2/vpcpay.html` — cấu hình mới |
| `Vnpay:ReturnUrl` | `Vnpay__ReturnUrl` | `https://localhost:7486/Orders/PaymentReturn` |
| `ConnectionStrings:DefaultConnection` | `ConnectionStrings__DefaultConnection` | Database Sandbox riêng trong file local |
| `Jwt:SigningKey` | `Jwt__SigningKey` | Key ngẫu nhiên riêng đã sinh, không dùng HashSecret làm JWT key |
| `Bootstrap:AdminEmail/AdminPassword` | `Bootstrap__AdminEmail/AdminPassword` | Tài khoản quản trị database test, mật khẩu ngẫu nhiên lưu riêng |

`Sandbox:IpnUrl` chỉ là thông tin kiểm tra của launcher. **PaymentService không đọc biến `Vnpay:IpnUrl` và không cần gửi IPN URL trong query thanh toán**. URL đã đăng ký với merchant là `https://footprint-shorty-drove.ngrok-free.dev/api/payments/vnpay/ipn`. Backend route thật: `GET /api/payments/vnpay/ipn`.

`SandboxCustomer.Email/Password` trong cùng file là tài khoản khách để đăng nhập UI thử nghiệm. Giữ file riêng. `.gitignore` bảo vệ `artifacts/`, mọi `appsettings.Local.json` và thêm riêng `ProjectContext/VNPAY/Mail.md` để email onboarding không bị `git add .` đưa lên Git. Không sửa nội dung email của bạn.

Frontend chỉ nhận `Backend__BaseUrl` và `Backend__PublicOrigin=https://localhost:7296/`; không cần merchant secret hoặc connection string. Launcher cũng xóa các env credential API phổ biến khỏi process frontend.

## Đối chiếu tài liệu và giới hạn

Đã tải trực tiếp [giới thiệu VNPAY](https://sandbox.vnpaytest.vn/apis/docs/gioi-thieu/) và [kết nối thanh toán](https://sandbox.vnpaytest.vn/apis/docs/thanh-toan-pay/pay.html). Trang tài liệu vẫn có ví dụ host `sandbox.vnpayment.vn`; profile merchant dùng host mới theo thông tin onboarding bạn cung cấp. Chưa gọi payment URL để thử giao dịch.

| Nội dung | Implementation / kết luận |
|---|---|
| Protocol | `vnp_Version=2.1.0`, `vnp_Command=pay`, GET redirect, VND, locale vn |
| Số tiền | Giá trị server nhân 100, số nguyên invariant; tổng tiền không lấy từ client |
| Thời gian | GMT+7, `yyyyMMddHHmmss`; payment attempt 15 phút |
| Reference | GUID alphanumeric riêng mỗi attempt; không dùng orderId làm reference dùng lại |
| Checksum | `VnpayProtocol`: tham số vnp_ có giá trị, sort ordinal, URL encode, HMAC-SHA512; loại SecureHash/HashType, so sánh constant-time. Giữ nguyên implementation đã có test key giả |
| IPN | Không JWT; kiểm chữ ký, merchant, amount/reference và trạng thái. `PaymentCallbacksController` trả JSON đúng tên `RspCode`/`Message`; code `00`, `02`, `97`, `01`, `04`, `99` theo trường hợp. Duplicate không ghi nhận khoản thu thứ hai |
| Return | Xác minh response nhưng không cập nhật Paid. Frontend đọc đơn own-only qua JWT và hiện mã đơn/phương thức/trạng thái hiện tại; có thể Pending nếu IPN chưa tới |
| Retry | Chặn attempt đang Pending trong 15 phút; callback lặp/idempotency có regression. Chưa phát sinh retry từ merchant thật |
| Refund | Tạo/giải quyết refund case theo nghiệp vụ hiện có; chưa có API hoàn tiền ngân hàng. Ghi nhận case Resolved không chứng minh tiền ngân hàng đã hoàn |
| IP khách | Backend hiện thấy địa chỉ kết nối của Frontend (có thể loopback/IPv6 localhost), chưa phải IP browser thực. Với demo local cần quan sát kết quả thực tế; nếu gateway báo sai dữ liệu IP thì lưu mã lỗi để xử lý, không mở trust toàn bộ forwarded headers |

Chưa có bằng chứng merchant/gateway chấp nhận cấu hình, return localhost hoặc IP thực tế cho đến giao dịch thật. Thẻ/OTP thử nghiệm lấy từ hướng dẫn Sandbox/email merchant, không dùng thẻ thật. Không coi VNPAYDEMO hoặc callback fixture là nghiệm thu.

## Ngrok: chỉ mở IPN

File **`scripts/vnpay-ipn-policy.json`** dùng [ngrok Traffic Policy](https://ngrok.com/docs/gateway/traffic-policy/actions/deny): deny 404 nếu không phải **HTTPS + GET + path/raw_path chính xác `/api/payments/vnpay/ipn`**. Root, health, catalog, auth, admin, OpenAPI, return, POST/HEAD/OPTIONS và alias/trailing slash đều bị chặn. Query IPN được giữ nguyên. Rule sau [ghi đè Host](https://ngrok.com/docs/gateway/traffic-policy/actions/add-headers) về `localhost:7296` để Backend vẫn giữ AllowedHosts cũ, không cho phép public host chung.

Tunnel upstream HTTPS local với `--upstream-tls-verify`; không tắt kiểm certificate. `--inspect=false` tắt local request inspector, không có nghĩa traffic không đi qua dịch vụ ngrok hay cloud account không có observability. Return đi thẳng browser về localhost, không mở Return API hoặc Frontend qua ngrok. Không thêm Basic Auth/JWT ở IPN làm VNPAY không gọi được; signature verification vẫn ở Backend.

Nếu policy bị ngrok từ chối vì cú pháp/gói tài khoản/domain/TLS, **dừng lại và báo lỗi**, không chạy lại bằng lệnh tunnel trần. Chưa chứng minh enforcement Internet khi chỉ có local config check.

## Cách khởi chạy thủ công để debug (tùy chọn, không cần khi dùng All)

Tạm dừng Frontend cũ trong Visual Studio để trống 7486. Backend Sandbox dùng cổng riêng **7296**, khác Backend thường 7286, để Frontend test không vô tình gọi database chính; cổng 7296 cũng phải trống. Mở ba terminal PowerShell tại root repo. Các lệnh dưới dùng launcher để tránh vô tình chọn DB chính khi bấm F5.

1. Điền `HashSecret` trong file local trên. Chạy kiểm tra không lộ secret:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/Start-VnpaySandbox.ps1 -Mode Check
```

Xác nhận database đúng `BookUs_VnpaySandbox_20261222_222428`, merchant/URL đúng bảng trên, `HashSecretConfigured: True`, `PrivateSettingsIgnored: True`. Kiểm tra này chỉ xác nhận có secret, không xác thực secret với VNPAY.

2. **Sau khi đã tự xác nhận**, terminal 1 chạy Backend:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/Start-VnpaySandbox.ps1 -Mode Backend -ConfigurationConfirmed
```

3. Terminal 2 chạy Frontend:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/Start-VnpaySandbox.ps1 -Mode Frontend
```

Mở `https://localhost:7486`, đăng nhập bằng `SandboxCustomer` trong file local. Hai sách test có giá 20.000/50.000đ, tồn 50; phí/tổng cuối lấy từ quote thực tế. API health local là `https://localhost:7296/health`.

4. Terminal 3 mở đúng tunnel hạn chế:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File scripts/Start-VnpaySandbox.ps1 -Mode Ngrok -ConfigurationConfirmed
```

Máy đã có ngrok và config local hợp lệ. Nếu ngrok yêu cầu authtoken, nhập tại máy bằng cơ chế cấu hình riêng của ngrok theo dashboard; không chép token vào source. Đảm bảo domain hiển thị đúng domain đã đăng ký merchant. Chứng chỉ .NET cần được trust: nếu cần chạy `dotnet dev-certs https --trust`, rồi khởi động lại. Không dùng cờ bỏ kiểm chứng chỉ.

5. **Trước khi thanh toán**, mở terminal thứ tư, chạy probe chỉ kiểm ranh giới và IPN không có chữ ký:

```powershell
python Tests/vnpay_public_boundary.py --confirm-tunnel
```

Kỳ vọng 13 HTTP probes đạt: các URL/method khác 404, GET IPN rỗng HTTP200 và JSON `RspCode="97"`, không tạo/cập nhật giao dịch. Nếu sai, nhấn Ctrl+C ngrok và dừng nghiệm thu; kiểm policy/Host/TLS/gói tài khoản. Probe này chưa chạy trong lượt chuẩn bị.

Không mở tunnel khác tới Backend bằng lệnh `ngrok http 7296`. Kết thúc thử nghiệm, Ctrl+C cả ba terminal; launcher khôi phục environment của process nó chạy, không đổi file local API đang dùng bình thường. Không reset/drop database test để giữ bằng chứng.

## Checklist nghiệm thu giao dịch Sandbox thật — chưa đánh dấu đạt

| ID | Thao tác | Kỳ vọng / bằng chứng cần giữ riêng |
|---|---|---|
| S0 | Xác nhận merchant, HashSecret, DB, URL và tunnel policy | Check đúng profile; public boundary 13 probes đạt; DB chính không được chọn; không lộ secret |
| S1 | Đăng nhập customer Sandbox, thêm sách, rà soát/ack nếu có, checkout VNPAY | Tổng từ API quote; đơn/attempt nằm trong DB test; redirect đúng host mới, merchant E1I886RM và return localhost; ghi mã đơn/reference/amount |
| S2 | Thanh toán thành công bằng phương tiện test chính thức | Merchant portal có giao dịch; IPN hợp lệ được API nhận; transaction Succeeded, response00/provider number có thật từ Sandbox; order Paid, số tiền/stock đúng; lưu thời điểm và ảnh đã che dữ liệu riêng |
| S3 | Browser quay lại Frontend | Hiện mã đơn, VNPAY và trạng thái hiện tại; nếu IPN chưa đến vẫn Pending, sau refresh/đọc lại thành Paid; verified=true không tự làm Paid |
| S4 | Hủy tại trang VNPAY với một đơn thử khác | Không Paid, không ghi nhận thu thành công; failed/cancelled attempt và order payment state đúng. Hủy thanh toán không tự hủy đơn/khôi phục kho, vì luồng hủy đơn riêng |
| S5 | Reload return/nhấn lại nút thanh toán; quan sát IPN retry nếu có | Reload return không tạo receipt/attempt mới; attempt Pending bị chặn retry ngay. Callback trùng nếu merchant thực sự gửi thì xử lý idempotent, không trừ kho/thu tiền lần hai; không tuyên bố đã có retry thật nếu chỉ có test local |
| S6 | IPN sai/thiếu chữ ký từ boundary probe | 97, không thay đổi đơn/giao dịch; đã có regression về sai amount/reference/duplicate. Không tự giả lập callback để gọi đó là giao dịch Sandbox thật |
| S7 | Theo dõi và xử lý đơn đã trả | Payment Paid tách OrderStatus; staff xử lý theo quyền, không sửa Paid qua browser; ownership JWT vẫn bảo vệ xem đơn |
| S8 | Nếu cần nghiệm thu hủy/hoàn tiền | Yêu cầu hủy + staff duyệt khôi phục kho đúng một lần; tạo RefundRequired/case tương ứng. Hoàn ngân hàng thực tế cần thao tác/căn cứ merchant riêng; không coi ResolveRefund như ngân hàng đã trả tiền |
| S9 | Tổng hợp bằng chứng | Đối chiếu reference/amount/providerNo/trạng thái giữa portal, DB test và UI; kiểm DB chính không bị chọn; ghi rõ kết quả thất bại/blocker, không lưu HashSecret/JWT/OTP trong report công khai |

Chỉ sau khi có bằng chứng S1–S3 và các điều kiện liên quan mới đánh giá lại I.5.3/II.5.4 đang BLOCKED và II.5.5 đang PARTIAL. Không nâng ma trận 55 tiêu chí trong lượt chuẩn bị này.

## Các file thay đổi

- `Services/PaymentService.cs`: URL cấu hình + validation trước khi ghi attempt.
- `Tests/Program.cs`: thêm 5 assertions, giữ nguyên 224 assertions cũ.
- `.gitignore`: thêm đúng email onboarding riêng, không ignore cả thư mục source.
- `scripts/Start-VnpaySandbox.ps1`: chuẩn bị/check/run bằng DB test guard, chốt xác nhận, restore env.
- `scripts/prepare_vnpay_catalog.py`: seed metadata/tài khoản bằng API local, không gọi commerce.
- `scripts/vnpay-ipn-policy.json`: allowlist chính xác IPN.
- `Tests/vnpay_preparation_checks.py`, `Tests/vnpay_public_boundary.py`: kiểm tra offline và probe public do user chủ động chạy sau xác nhận.
- Tài liệu này; credential/media/logs/schema snapshot chỉ ở artifacts ignored. Không có migration mới hoặc thay đổi API DTO/route/contract.

Lưu ý vận hành: không dùng startup Visual Studio thông thường cho lần nghiệm thu này vì cấu hình đó vẫn trỏ DB đang dùng trước đó. Launcher là đường chạy đã chuẩn bị để tách DB. Không chỉnh AI, không dựng lại UI, không mở public toàn bộ Backend.
