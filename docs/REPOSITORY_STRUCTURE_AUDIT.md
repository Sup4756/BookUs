# Audit cấu trúc và deployment readiness BookUs — 23/12/2026

## Kết luận để quyết định

**Không cần viết lại project hoặc bắt buộc tái cấu trúc toàn repo để Docker hóa.** Frontend/Backend đã độc lập ở mức project, compile và HTTP API. Backend và fallback cùng tái sử dụng một assembly nghiệp vụ, không có hai bản `OrderService`/`PaymentService` khác nhau.

Việc cần làm trước Docker/deploy chủ yếu là **configuration, TLS/proxy, persistence, build context và môi trường kiểm thử**. Di chuyển Models/Data/Services/Security vào Core sẽ dễ bảo trì hơn, nhưng là P2, có thể làm riêng sau khi được duyệt; hiện vẫn build được bằng context root. Không tách thêm Domain/Application/Infrastructure/microservices chỉ để cây thư mục đẹp.

Trong lượt này chỉ triển khai launcher Sandbox theo yêu cầu; **không di chuyển/đổi tên/xóa project/file nguồn, không sửa UI/AI/nghiệp vụ/database, không tạo Dockerfile/workflow/cloud resource, không commit/push**.

## 1. Phương pháp và snapshot

- Working tree `master`, HEAD `adc9877c48b990af1327f6e1eb3536b209ee757c`; còn source của các lượt VNPAY/PaymentReturn chưa commit và thay đổi local của người dùng. Audit dựa trên working tree, không mặc định HEAD trên GitHub chứa toàn bộ code này; không fetch/pull/merge.
- Liệt kê toàn bộ cấu trúc source và project; loại `.git`, `.vs`, `bin`, `obj`, `artifacts`, runtime/cache. Manifest đầu lượt có 848 file; source tree có 125 directory khi giữ cả vendor `lib/*/dist` được dùng như static asset. Không coi thư mục vendor dist đã checked-in là cache ứng dụng.
- Đọc entry point, project references, shared source, config loader, session/API client, key/media/migration/health code; lấy **MSBuild evaluated Compile/ProjectReference/Content** thay vì đoán từ tên thư mục. Kiểm publish thật hai project.
- Scan source production về DB/Identity, role checks, đường dẫn Windows và logging; dùng owning source để phân biệt false positive (`https://` không phải đường dẫn ổ đĩa).
- Chỉ đọc `pyproject.toml`, `package.json`, Compose trong ZIP AI để biết ranh giới đóng gói; không extract/run/build/patch/nâng dependency AI, không đọc prompt/model/inference để refactor.
- Artifact kiểm chứng: `artifacts/repository-structure-20261223/`: manifest, cây đầy đủ, MSBuild items, publish logs, known-private-value scan, source hashes, fingerprint DB. Artifact có private data/config nên không upload.

## 2. Cây hiện tại và trách nhiệm

Cây rút gọn theo trách nhiệm; toàn bộ directory inventory trong `directory-tree-full.txt`. Các thư mục feature được liệt kê ở phần dưới. Bỏ build/cache, không bỏ source tham khảo chỉ vì không chạy.

```text
BookUs/
  BookUs.slnx                         solution:4 project chính
  BookUs.csproj + Program.cs          Razor host cũ/fallback, cookie Identity
  appsettings*.json, Properties/      cấu hình và profile của fallback
  Controllers/                       API cookie/return cũ của fallback
  Pages/                             Razor cũ, kể cả ReadingLists/Readers/DemoPayment
  wwwroot/                           static fallback + media mặc định Backend dùng
  Core/
    BookUs.Core.csproj                shared assembly; source link từ4 thư mục root bên dưới
  Models/                            entity/enum/input/model persistence
  Data/
    ApplicationDbContext*.cs          EF/Identity mappings
    DesignTimeDbContextFactory.cs     factory của EF tooling, phụ thuộc CWD/config
    IdentitySeed.cs, SeedData.cs,...   bootstrap/catalog/demo có điều kiện
    Migrations/                      9 migration + designers + snapshot
  Services/                          nghiệp vụ commerce/community/profile/catalog/permission helpers
  Security/                          actor, permission/policy, role defaults
  Backend/
    BookUs.Api.csproj + Program.cs    host API JWT, tham chiếu Core
    Controllers/                     Auth/Access/Catalog/Commerce/Profile/Community/Callbacks
    Contracts/Responses.cs           response contracts/schema
    TokenService.cs                  JWT, refresh/session/revocation trong DB
    ApiErrors.cs, ApiOpenApi.cs,...   transport/ProblemDetails/OpenAPI
    appsettings*.json, Properties/   API config riêng
  Frontend/
    BookUs.Frontend.csproj            Razor độc lập, không ProjectReference/EF package
    Program.cs, Properties/          entry point/config riêng
    Infrastructure/                 ApiClient, VisitorSession, mapping, binding filter
    Models/ViewDtos.cs               DTO/view model thủ công, không persistence
    Presentation/OrderLabels.cs      nhãn trình bày
    Pages/                          Pages + PageModels HTTP adapters
    wwwroot/{css,js,images,lib}/      UI mới/static riêng, kể cả PaymentReturn
  Tests/
    BookUs.Checks.csproj              console regression, reference fallback → Core
    LocalDbSmoke.csproj               SQL-specific console checks
    ModelDiff.csproj                  diff model/migration, reference Core
    *.ps1,*.py                       SQL/API/frontend/browser/Sandbox probes
  scripts/
    Start-VnpaySandbox.ps1            Check/Prepare/manual modes + All/Stop
    SandboxProcess.ps1               receipt/ownership/readiness/cleanup/log helper mới
    vnpay-ipn-policy.json             policy IPN đã duyệt, không thay đổi
    prepare_vnpay_catalog.py          seed DB Sandbox riêng qua API, không checkout
    generate_demo_covers.py           công cụ tạo ảnh fixture, phụ thuộc font Windows/Pillow
  Start-Sandbox.bat, Stop-Sandbox.bat Windows entry point mới
  integrations/nodetrail/
    NodeTrail-source.zip             gói của teammate, giữ nguyên
    prepare_runtime.py, .env.example adapter/runtime instructions hiện có, giữ nguyên
    bookus-ui/                       các adapter UI của NodeTrail, giữ nguyên
  docs/                             contract, OpenAPI, traceability và báo cáo theo mốc
    openapi/bookus-api-v1.json        export schema ~3,51MB
  ProjectContext/
    BaoCao/                          báo cáo/slides/assets/tiến độ, không phải runtime
    DesignReview/Originals/           mô hình thiết kế tham khảo
    Handoff/                         bàn giao
    Unconfirmed/                     prototype React và PDF/source tham khảo
    VNPAY/                           email riêng được ignore; không đưa vào publish/image
  .agents/, .codex/, .impeccable/     công cụ agent/design, không phải dependency ứng dụng
  BOOK_COVER_MAPPING.csv, *.md       mapping/durable context/demo/test backlog
```

`Frontend/Pages`: Account; Admin/{Accounts,Books,Categories,Orders,Partners,Roles}; Books; Categories; Moderation; Orders; Reports; Shared; Home/Cart/Checkout/Learn/Privacy. `Pages` fallback có thêm DiscountCodes, Readers, ReadingLists, DemoPayment. Prototype React dưới Unconfirmed không phải framework của Frontend đang chạy.

`artifacts/` không vẽ sâu: chứa profile secrets, DB fingerprint/backup, output build/publish, runtime, cookie/test context và log. Đây là dữ liệu local nhạy cảm, không phải thư mục có thể xóa tùy tiện vì tên là artifacts; lượt này không xóa gì.

## 3. Dependency thực tế và độ độc lập

MSBuild evaluated items trong lượt này:

| Project | Compile items | ProjectReference | Trách nhiệm / kết luận |
|---|---:|---|---|
| Frontend | 34 | Không | Razor/API adapter độc lập; không có PackageReference bên ngoài framework |
| Backend | 13 | `../Core/BookUs.Core.csproj` | API host/auth/session/transport; không reference Razor root |
| Core | 71 | Không | Link `../Models/**/*.cs`, `../Data/**/*.cs`, `../Services/**/*.cs`, `../Security/**/*.cs`; vẫn cần source ngoài directory Core khi build |
| BookUs root | 33 | `Core/BookUs.Core.csproj` | Fallback Razor/controllers; compile excludes Core/Data/Models/Services/Security/Backend/Frontend theo cấu hình |

Ba console test project tồn tại ngoài solution4 project. `BookUs.Checks` và `LocalDbSmoke` reference root fallback, `ModelDiff` reference Core. Vì vậy fallback chưa thể xóa mà vẫn giữ nguyên test harness.

```mermaid
flowchart LR
  Browser -->|HTTPS, opaque cookie + CSRF| FE[Frontend Razor]
  FE -->|HttpClient HTTPS + Bearer JWT| API[Backend API]
  Browser -->|HTTPS read-only images at PublicOrigin| API
  API --> Core[BookUs.Core shared assembly]
  Legacy[Razor fallback + old controllers] --> Core
  Core --> SQL[(SQL Server + Identity + commerce)]
  API --> Media[(book media filesystem)]
  API --> ApiKeys[(API DataProtection ring)]
  FE --> Memory[(per-visitor IMemoryCache)]
  FE --> FeKeys[(Frontend DataProtection ring)]
  Browser -. /Learn link; separate session .-> AIWeb[NodeTrail Next.js]
  AIWeb --> AIAPI[NodeTrail FastAPI + worker]
  AIAPI --> PG[(separate PostgreSQL/pgvector)]
  AIAPI --> TEI[embedding service + provider APIs]
```

### Frontend → API đã tách thực sự

- `Frontend/BookUs.Frontend.csproj`: không Core/EF/Identity store reference. Source scan Frontend không `DbContext`, `UserManager`, `SignInManager` hoặc EF namespace. Publish không `BookUs.Core.dll`/EF assemblies; appsettings không ConnectionStrings.
- `Frontend/Program.cs`: typed HttpClient; `UseCookies=false`, không CookieContainer dùng chung; Razor authentication scheme riêng.
- `Infrastructure/ApiClient.cs`: token/request guest cookie theo VisitorSession; refresh rotation, đọc ProblemDetails/204; không truy vấn DB. `SessionMiddleware` lấy `/api/auth/me`, tạo permission claims mỗi request động.
- `Pages/Checkout.cshtml.cs` lấy quote và tạo order bằng API; PaymentReturn chỉ đọc authenticated own-order API, không tự quyết định Paid. `ViewDataMapper` dựng DTO hiển thị, không chứa EF business mutation.
- Getter như DiscountPercent/IsOutOfStock của DTO chỉ dùng trình bày; giá/tồn/ownership/status cuối cùng nằm ở Backend. Không coi các getter đó là bản sao nghiệp vụ checkout.

### Core và legacy

Core **đang được dùng**, không phải dead project. Nó là shared application/data/security library thực dụng, không phải clean-domain library thuần vì chứa EF, Identity, HttpContext, MVC ProblemDetails và migrations. Cách này đáp ứng tái sử dụng hiện tại; không bắt buộc tách thêm layer.

Fallback là legacy ở **vai trò giao diện**, nhưng vẫn có code active: được build/test, dùng chung services và còn ReadingLists/Follow/points/coupon/demo ngoài ưu tiên API mới. Root `Controllers/OrdersController` có `/api/orders` với cookie auth/shape cũ; Backend `CommerceController` có route tương tự với JWT/shape mới. Không route hai host như một API thay thế lẫn nhau. Sự trùng adapter không phải hai PaymentService độc lập, nhưng dễ nhầm host và là chi phí bảo trì.

## 4. Những vấn đề có dẫn chứng và ưu tiên

Không phát hiện P0 hiện hữu có đủ bằng chứng trong phạm vi cấu trúc/config hiện tại. Điều này không thay thế pentest, quét lịch sử Git hoặc security audit AI. Những rủi ro dưới đây phải xử lý đúng thời điểm, không phải lý do dừng demo.

| ID / mức | Vấn đề và bằng chứng source | Lợi ích sửa / rủi ro / dependency |
|---|---|---|
| D01 **P1 trước image** | Không có Dockerfile/`.dockerignore`/BookUs Compose trong source. `.gitignore` bỏ artifacts nhưng Docker context không dựa vào Git ignore. Root context chứa profile/backup/log/cache của máy | Cần allow/exclude build context rõ ràng trước image. Không bake secrets; vẫn phải giữ Core+4 shared source dirs. Không cần đổi nghiệp vụ |
| D02 **P1** | Backend defaults LocalDB, Trusted_Connection/TrustServerCertificate; `DesignTimeDbContextFactory` đọc config theo CWD, khác thứ tự config host API | Override TCP SQL connection/credential/TLS đúng deployment; explicit migration job/DB-name guard/backup. Rủi ro chọn nhầm DB nếu dùng factory mặc định; không sửa migration IDs/FK/snapshot |
| D03 **P1** | `Backend/Program.cs` reject mọi request không IsHttps; không UseForwardedHeaders. Frontend UseHttpsRedirection/Secure cookies. AllowedHosts localhost. BaseUrl/PublicOrigin defaults localhost; HttpClient chưa validate BaseUrl scheme tại startup | Chọn TLS end-to-end hoặc trusted-proxy scheme đúng trước reverse proxy/ALB; không trust mọi proxy. Phải giữ/validate HTTPS BaseUrl: API từ chối HTTP không thể thu hồi password/JWT mà client đã gửi qua HTTP trước đó. CORS không phải blocker cho server HttpClient; không tắt HTTPS để Compose chạy |
| D04 **P1** | API AddDataProtection chỉ SetApplicationName, chưa đọc `DataProtection:KeyPath`; Frontend có optional KeyPath. `OrderService` protector `BookUs.Checkout.v1`, `CartService` `BookUs.CartReview.v1` | Persist/share API keys theo app, giữ app name/purpose và JWT key ổn định. Checkout ticket TTL2h/reviewToken TTL15m không được mất chỉ vì recreate. Key Windows/at-rest protection chuyển Linux cần kiểm chứng |
| D05 **P1 trước deploy cần continuity/scale** | `VisitorStore` IMemoryCache giữ JWT/refresh, **raw guest-cart cookie và PaymentOrders mapping**; browser chỉ có opaque session ID14d | Restart không chỉ logout: guest cart mất liên kết truy cập dù row DB còn, và return mất mapping order. Cart user/đơn khôi phục khi login; persist DataProtection keys riêng không phục hồi cache này. Chọn continuity strategy phù hợp; multi-instance cần affinity/shared state/refresh coordination. Không bắt buộc Redis cho demo single instance |
| D06 **P1** | API tìm `../wwwroot` trên checkout; publish Backend không mang media root của repo. `BookCoverUpload` ghi filesystem dưới WebRootPath/images/books | Mount media bền vững, seed/copy public covers có kiểm soát, configure PublicOrigin; không để upload trong ephemeral image layer. S3 adapter là lựa chọn sau, không bắt buộc ngay |
| D07 **P1 trước parallel CI** | MSBuild xác nhận Checks và ModelDiff cùng `obj/Debug/net10.0`, `bin/Debug/net10.0`, UseAppHost=true. LocalDbSmoke chỉ tách intermediate riêng | Tách outputs hoặc test directories trước build song song; chạy managed DLL và kiểm dòng/check count, không chỉ exit0. Di chuyển test cần sửa content-root path `../../../../` trong ChecksFactory |
| D08 **P1** | SQL/API/browser harness dùng PowerShell Windows, LocalDB, Edge path. 229 checks là console SQLite/in-process; không phải `dotnet test` suite tự discover | CI rõ hai tầng: portable regression và SQL/HTTP test thực. Chọn Windows runner kiểm tool hoặc port harness sang SQL TCP/Linux; không coi SQLite PASS là SQL Server concurrency chứng minh đầy đủ |
| D09 **P1** | `/health` ở cả host trả ok, không kiểm DB/media/dependency. API log lỗi500 có type/trace; raw IPN không được giữ, đã thiếu bằng chứng callback lịch sử | Bổ sung readiness/observability phù hợp trước deploy; receipt metadata không secret, không log HashSecret/JWT/payload nhạy cảm. Liveness hiện tại dùng được cho startup, chưa đủ production readiness |
| D10 **P1** | appsettings.Local/env profile, production TLS/public URLs chưa có topology đã kiểm; VNPAY PaymentUrl whitelist chỉ Sandbox | Production config/secret provider và stable IPN/Return URL cần chốt. Không gọi payment production-ready hoặc tự thêm live merchant trong scope môn học |
| M01 **P2** | Core chỉ có csproj, source ở root qua linked globs | Dời vật lý4 nhóm nguồn vào Core nếu cần build context gọn. Giữ assembly/namespace/migrations/schema; sửa compile excludes và factory/tests đồng thời. Không cần chuyển ngay để Docker hóa |
| M02 **P2** | Root fallback và Frontend có137 static path overlap,103 file byte-identical; root media vẫn phục vụ API, Frontend lấy book URL theo API origin | Xác định nguồn chuẩn từng nhóm trước giảm trùng; không xóa toàn bộ root wwwroot hoặc thay cover URL. Hai UI độc lập có thể cần cùng icon/vendor file |
| M03 **P2** | `Frontend/Models/ViewDtos.cs` là một file chứa nhiều shape gần entity, navigation/defaults; labels trùng một phần với Services/OrderLabels nhưng Role mapping khác | Chia DTO theo feature/contract dần, contract tests; tránh share Core vào Frontend chỉ để dùng DTO. Không refactor serializer/API field name tùy tiện |
| M04 **P2** | `Books.IndexModel` optional rating filter và một số admin filter tải đầy đủ API results rồi lọc; source có shortcut comment | Hợp dataset đồ án; sau này thêm API query phù hợp, paging server-side và tránh N+1. Chưa có benchmark đủ để kết luận hiệu năng production |
| M05 **P2** | Không page Frontend nào reference `_ValidationScriptsPartial`; chỉ partial đó reference jQuery. Không có Bootstrap reference trong Frontend Pages đã scan. Backend chỉ register ReadingService, không controller nào dùng nó | Candidate unused asset/registration; chưa xóa. ReadingService vẫn dùng ở fallback nên không phải dead cả repo. Cần runtime coverage trước bỏ vendor/partial |
| M06 **P2** | Root evaluated Content có7 JSON tài liệu/prototype như ProjectContext/Unconfirmed/.../package.json, schema/manifest | Exclude reference content khỏi fallback publish khi còn dùng. Không tự kết luận chúng public qua HTTP: StaticFiles chỉ phục vụ wwwroot. Backend/Frontend publish độc lập không bị các root content này kéo theo |
| M07 **P2** | Hai host có return validators/adapters riêng, labels/DTO trình bày lặp; nhiều file C# compact nhiều statement/line. Dated docs giữ nhiều mốc trạng thái | Ưu tiên contracts/format phần chạm tới và một entry guide hiện tại; không reformat toàn repo, không gộp auth cookie/JWT, không xóa báo cáo lịch sử chỉ vì khác mốc |
| M08 **P2** | Tests hardcode Edge dưới Program Files; generator covers dùng C:/Windows/Fonts/arial*.ttf. Không thấy D:/ absolute path trong runtime production đã scan | Tool portability, không phải frontend/core coupling. Những script này chưa Linux-ready; runtime app dùng Path.Combine/config nên không phụ thuộc checkout ở D:/ |
| M09 **P2** | Launcher giữ profile directory có ngày20261222 và các cổng/domain Sandbox đã đăng ký | Có chủ đích để không làm mất profile đang dùng. Sau này có thể chuẩn hóa SettingsPath/profile nhưng phải migrate private files có backup, không tự đổi hiện tại |
| X01 **P3** | Tách nhiều project clean architecture, đổi namespace/assembly theo tên đẹp, bỏ Razor fallback ngay | Rủi ro test/migration/merge lớn mà không giúp nghiệm thu hiện tại; hoãn |
| X02 **P3** | Kubernetes, microservices, event bus, API gateway/BFF riêng, unify SQL Server với PostgreSQL AI | Không cần cho đồ án; không tạo thêm thành phần vận hành hoặc đụng AI chỉ để thống nhất cây |

### Dead code: phân biệt chắc chắn với nghi ngờ

Không gọi Models/Migrations/Pages/DI services là dead chỉ vì search ít reference: EF, Razor routing và DI có cơ chế discovery. Có candidate cụ thể ở M05; ngoài ra Unconfirmed là reference có chủ đích, không phải source để compile/deploy. ReadingLists/coupon/demo ở fallback là chức năng còn tồn tại, không được xóa trong audit này.

Không phát hiện bản sao độc lập của nghiệp vụ trừ/hoàn kho hoặc thanh toán giữa hai host: cả hai reference Core và dùng cùng service. Duplication ở validators return/DTO/label/static cần quản lý drift, không mặc định phải viết lại.

## 5. Configuration và security

| Môi trường | Nguồn config thực tế / yêu cầu |
|---|---|
| Development thường | Root fallback có appsettings.Development DetailedErrors và7186/5144; API có7286, FE7486. API default BookUs_Demo, FE BaseUrl7286; root fallback default DB khác nếu chưa có override. Không lẫn file config giữa host |
| Sandbox | Launcher đọc ignored `artifacts/vnpay-sandbox-20261222/appsettings.Local.json`; guard LocalDB+BookUs_VnpaySandbox_*; environment override; API7296, FE7486, ngrok4040 và chỉ public IPN. All không migrate/seed, không AI |
| Production tương lai | Không có profile deployment được nghiệm thu. Không dùng LocalDB/dev cert/localhost/TrustServerCertificate mặc định. URL/AllowedHosts/TLS/key/media/database/secrets phải truyền theo môi trường; không nhét private appsettings vào image |

API loader đọc parent root local JSON rồi Backend local JSON, sau đó env/CLI. Frontend chỉ đọc local file của chính project rồi env/CLI. `Data/DesignTimeDbContextFactory` không có cùng parent-resolution logic; phải chỉ rõ CWD/connection trong migration job.

JWT: `Backend/TokenService.cs` dùng Identity check, JWT chuẩn, session trong SQL, refresh hash/rotation/revocation và security stamp; token không chứa password. Permission thực tế từ DB/claims; scan không thấy RequireRole/IsInRole authorization ở các source đã kiểm. Role defaults có tên hệ thống là default catalog, không phải giới hạn tên role tùy chỉnh.

Frontend giữ per-visitor token trong memory, không browser storage; dùng HttpOnly/Secure cookie riêng và Razor CSRF. Điều này không đồng nghĩa multi-instance đã sẵn sàng. `VisitorSession.GuestCart` và `PaymentOrders` cũng chỉ nằm trong cache: sau restart, raw guest credential/mapping không còn; không thể coi việc row giỏ vẫn ở DB là người khách chưa login khôi phục được giỏ. Đây là giới hạn có sẵn, chưa sửa trong audit. API yêu cầu HTTPS, không phải mã hóa payload riêng; JWT signature và password hash không thay thế TLS.

### Git và dữ liệu riêng

- `.gitignore` bỏ `appsettings.Local.json`, `.env`, artifacts, bin/obj, .vs, logs directories, pfx, email merchant riêng. Scan836 tracked files không thấy private/build/backup filename dạng đã kiểm; exact-match6 giá trị private hiện có trong tracked content: **0 hit**, không in giá trị.
- Đây không phải quét lịch sử Git/AI ZIP/mọi dạng credential; chưa khẳng định repo không thể có secret khác. File `.env.production`, backup/log đặt tùy tiện ngoài các pattern hiện tại vẫn cần được kiểm trước stage/image; Git ignore không phải data-loss-prevention.
- Local profiles là plaintext development files, output build có thể copy cấu hình local dù publish đã loại; artifacts còn có cookies/test data/DB snapshots. Chỉ upload log/report đã kiểm/che dữ liệu, không upload cả thư mục run.
- Report/slides/reference prototype khá lớn (file tracked lớn nhất~7,79MB). Có giá trị học phần; không phải lý do tự xóa/move hoặc cần Git LFS ngay. Deployment context phải loại chúng, còn Git repo có thể giữ theo yêu cầu nhóm.

### Chạy trên máy khác

API/Frontend không hardcode D:/; script dùng PSScriptRoot/Join-Path, bat dùng `%~dp0`. Cần .NET10, SQL Server/local profile đúng và dev cert trusted. Windows Sandbox thêm Python/ngrok/curl và SQL LocalDB; máy mới chạy Prepare rõ ràng rồi tự nhập merchant secret, không copy DB chính để test. Publish độc lập không mang source AI hoặc dependency Node/Python vào runtime BookUs.

## 6. Deployment readiness

| Thành phần | Đánh giá có điều kiện |
|---|---|
| Frontend | **Publish độc lập đạt**:279 file, không Core/EF, không private appsettings.Local.json. Cần config/API DNS/TLS/keys/session strategy trước deploy; chưa chạy Linux container |
| Backend | **Publish độc lập đạt**:92 file, có Core/EF đúng mục đích, không private appsettings.Local.json. Build cần root shared source; cần SQL TCP/media/key ring/proxy decision trước Linux |
| Core | Tái sử dụng tốt, không phụ thuộc Razor PageModel/View/TempData; có ASP.NET/EF infrastructure. Chưa self-contained về source directory, không phải runtime service riêng |
| Root Razor | Fallback/test/reference, không nên đưa thành production frontend thứ hai. Publish content còn reference JSON; giữ để không mất behavior/test, chưa retire |
| SQL | Schema/migrations giữ nguyên, không reset. LocalDB/Integrated Security hiện tại là dev Windows; cloud phải configure SQL Server endpoint/auth/TLS, migration/backup/restore ngoài normal startup |
| Media | Filesystem upload, cần durable volume/shared storage. Không tự thay S3 hoặc URL schema; API PublicOrigin tách server-to-server origin và browser image origin |
| API/DataProtection | P1 trước rolling/recreate; secret JWT ổn định, key ring share đúng app, không lấy FE key directory làm API config vì API chưa đọc KeyPath |
| Test/CI | Không có workflow hiện tại. Publish trên Windows không chứng minh Linux runtime; kiểm SQL/native/case-sensitive path/cert, test outputs và data fixture riêng trước CI |
| Health/logging | Liveness đã có; launcher bổ sung preflight DB+readiness+service logs. Production còn cần readiness DB và correlation/receipt audit bảo vệ secrets |
| Docker/AWS | **Chưa Docker-ready theo nghĩa đã nghiệm thu**, nhưng không có bằng chứng cần đổi stack hoặc viết lại. Cấu hình/packaging D01–D10 là backlog chính |

### AI/NodeTrail — chỉ audit ranh giới

ZIP `NodeTrail-source.zip` có `SenaEmpire36/apps/api/pyproject.toml`: Python>=3.12, FastAPI, psycopg; `apps/web/package.json`: Next.js/React và scripts build/start/lint/typecheck/test. Compose trong ZIP cung cấp PostgreSQL/pgvector và TEI CPU, volume, ports54322/8080; **không phải** Compose hoàn chỉnh cho BookUs/AI web/api/worker. Docs hiện có mô tả API8000/web3000 và worker qua run_live.py.

`Frontend/Pages/Learn.cshtml` chỉ dựng link từ NodeTrail:WebUrl, cho HTTPS hoặc HTTP loopback hợp lệ. Không gọi AI bằng API BookUs, không SSO, không DB chung. Provider API key và identity của NodeTrail thuộc hệ riêng. Không đánh dấu AI runtime/E2E đã nghiệm thu từ sự tồn tại của ZIP.

Trước container/deploy AI cần teammate xác nhận start commands/image/resource requirements/worker readiness/upload persistence/provider secrets và network access. Không assume image architecture/RAM hoặc provider credentials; không đổi ports/models/prompts/locks/launcher AI trong lượt này. BookUs có thể chạy độc lập khi AI chưa sẵn sàng.

### Docker Compose và AWS đơn giản

Giai đoạn đầu: hai image BookUs (FE context riêng; API context root), SQL Server endpoint/volume phù hợp, reverse proxy/TLS đã chốt; public FE, đúng IPN ingress và đường đọc media có chủ đích, không publish thẳng toàn REST backend hay database. `ApiClient.Image` phát URL theo PublicOrigin nên browser cần đọc được covers: có thể dùng proxy read-only `/images/*` tới media API hoặc public object storage/CDN. Nếu backend private hoàn toàn mà không có media route thay thế thì ảnh sẽ hỏng. Đây là thiết kế cloud tương lai, **không mở thêm route nào trên ngrok Sandbox hiện tại**. AI giữ một deployment boundary riêng, có thể chưa chạy cùng host nếu chưa đo tài nguyên.

Với đồ án, có thể bắt đầu một EC2 chạy Compose và registry ECR, persistent volumes+backup, config secrets ngoài image; đây là đề xuất vận hành, chưa tạo tài nguyên hoặc khẳng định mức giá. RDS for SQL Server là tùy chọn quản trị DB khi cần, không buộc đổi EF/schema sang engine khác; [AWS mô tả SQL Server/backup/VPC trên RDS](https://docs.aws.amazon.com/AmazonRDS/latest/UserGuide/CHAP_SQLServer.html). Cần cân nhắc license/cost/quy mô trước chọn.

ECS/Fargate là bước sau nếu cần managed container; [Fargate chạy container mà không quản lý EC2 server](https://docs.aws.amazon.com/AmazonECS/latest/developerguide/AWS_Fargate.html), nhưng task/network/storage/secrets vẫn cần thiết kế. Không cần Kubernetes cho yêu cầu này.

CI đề xuất: GitHub → restore/build FE/API → console regression kiểm đủ assertions → SQL HTTP smoke trên DB test → publish/image → ECR → deploy theo image tag commit → health/smoke/rollback. SQL/browser tests hiện Windows-dependent; không bỏ chúng để chạy Linux xanh. Callback ngân hàng thật chỉ chạy attended/opt-in, không tự giao dịch trong PR CI. Chọn branch phát hành nhóm đã chốt, hiện làm trên master; không tự đổi main/master.

AWS access cho Actions nên theo [GitHub OIDC với trust policy giới hạn repo/ref](https://docs.github.com/en/actions/how-tos/secure-your-work/security-harden-deployments/oidc-in-aws), tránh access key dài hạn trong workflow. Rollback pin image cũ và schema tương thích; không mặc định chạy Down migration hoặc restore đè DB. Chưa có pipeline/rollback rehearsal nào trong lượt này.

## 7. Cây mục tiêu — đề xuất, chưa tạo

Giữ tên project/assembly và kiến trúc HTTP; chỉ gom source thật sự dùng chung nếu được duyệt. Fallback tạm ở root để không đổi discovery/test/content root trong cùng bước.

```text
BookUs/
  BookUs.slnx
  Backend/BookUs.Api.csproj           giữ API host/contracts/controllers
  Frontend/BookUs.Frontend.csproj     giữ Razor + HTTP client, không Core reference
  Core/BookUs.Core.csproj             giữ assembly name
    Models/                          dời từ root: P2, không đổi entity/schema
    Data/Migrations/                 dời vật lý: giữ namespace/IDs/snapshot
    Services/
    Security/
  BookUs.csproj, Program.cs           fallback tạm, ghi rõ reference/test-only
  Pages/, Controllers/, wwwroot/     chỉ retire khi đủ coverage + được duyệt
  Tests/
    Checks/                          tùy chọn; hoặc chỉ tách obj/bin bằng project props
    SqlSmoke/
    ModelDiff/
    scripts/                         có thể gom dần, không cần đổi mọi path ngay
  scripts/                           launcher/tooling; giữ entry point bat ởroot
  integrations/nodetrail/            nguyên boundary của teammate
  docs/, ProjectContext/             giữ tài liệu chính thức + tham khảo
  deploy/                            tương lai: Docker/Compose/proxy/env examples đã review
  .github/workflows/                 tương lai: CI/CD sau khi chốt environments
  Start-Sandbox.bat, Stop-Sandbox.bat
```

Khác hiện tại: Core chứa source tự thân; test outputs không va nhau; deployment assets tách khỏi reference docs; không thêm business layer hoặc đổi DB. `deploy`/workflow chỉ là cây đề xuất, **chưa tạo**. Di chuyển fallback sang Legacy là tùy chọn sau, không phải bước bắt buộc.

## 8. Thứ tự thực hiện sau khi duyệt

| Bước | Việc / nghiệm thu | Rủi ro và dependency |
|---|---|---|
| 0 | Duyệt audit/phạm vi; checkpoint riêng khi được cho phép, kiểm chính xác file stage | Không dùng git add . để vô tình đưa artifacts/email/backup |
| 1 P1 | Chốt secret/env/TLS/public-private routes/media/key persistence; thiết kế migration job đúng DB | Liên quan quote/reviewToken/JWT và URL ảnh/IPN, không đổi nghiệp vụ |
| 2 P1 | Build container context đúng; test Linux FE/API + SQL TCP trên DB riêng, no AI mutation | Có thể làm mà chưa dời Core source; kiểm private files không ởimage và key/media qua recreate |
| 3 P1 | Tách test outputs, CI recipe + SQL/HTTP assertions + health/rollback evidence | Không dùng dotnet test exit0 thay229 assertions; giữ SQL concurrency coverage |
| 4 P2 | Nếu cần, dời4 shared source dirs vào Core trong commit riêng, cập nhật glob/factory/test paths | Giữ assembly/migration IDs/FK/snapshot, schema/model diff0, build và nghiệp vụ không đổi; không gộp UI/AI merge vào cùng bước |
| 5 P2 | Dọn DTO/style/reference content/unused static từng phần có coverage | Không xóa chức năng fallback còn cần hoặc root images API đang dùng |
| 6 tùy nhu cầu | Deploy demo AWS đơn giản, image version/backup/rollback; AI boundary do teammate xác nhận | Chưa provision, chưa CI/CD, không ép Redis/Fargate/Kubernetes hoặc unifying identity |

## 9. Những phần giữ nguyên và giới hạn audit

Giữ database/Identity/migrations, Core business rules N01–N06, API contract, Frontend HTTP-only, explicit cart acknowledgement/reviewToken, checkout snapshots/idempotency, JWT/session/permission guards, payment/IPN signature checks và ngrok allowlist; toàn bộ AI ZIP/adapter/dependency/prompt/model/config không chỉnh. Giữ tài liệu đăng ký gốc, báo cáo/slides và các thay đổi local của người dùng.

Launcher mới được triển khai và kiểm chứng riêng trong runbook. Không dùng các test startup/health để nâng tiêu chí nghiệp vụ hoặc tuyên bố AI/production đã hoàn tất. Không chạy Linux/Docker/AWS, không audit lịch sử Git/CVE toàn bộ dependencies, không deep-audit AI hoặc click-test lại mọi chức năng UI ở lượt cấu trúc này.

Bằng chứng cuối lượt: All thực và hai bat đạt13/13 public checks;11 lifecycle checks,26 preparation checks; startup failure/port conflict/operation lock/duplicate Start/Stop lặp đã kiểm. Publish riêng FE/API đạt. So396 file nguồn/config được bảo vệ không đổi; fingerprint42 bảng chính và các bản ghi tài chính Sandbox giữ nguyên, không tạo giao dịch. Kết thúc kiểm thử để trạng thái Stopped, không giữ service đang chạy ngầm cho người dùng.

**Quyết định đề xuất:** tiếp tục trên kiến trúc hiện tại; xử lý P1 về deployment trước. Chỉ làm refactor P2 khi có mục tiêu cụ thể và được người dùng duyệt. Chưa thực hiện bất kỳ bước di chuyển/tái cấu trúc nào trong cây đề xuất.
