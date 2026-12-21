# BookUs — Audit tích hợp và chuẩn bị deployment

Ngày kiểm tra: **21/12/2026**. Đây là audit source và đề xuất; **không phải kết quả tích hợp hay kiểm thử bản ghép**.

Kết luận áp dụng snapshot remote refs tại lượt fetch này; chưa xác nhận thành viên đã push hết mọi thay đổi trên máy của họ. Không coi tên commit “complete” là bằng chứng nghiệm thu.

## 1. Kết luận và phạm vi bằng chứng

**Có thể tận dụng giao diện và ảnh mới, nhưng chưa thể ghép rồi coi hệ thống đã tách Frontend/Backend.** Source cửa hàng mới vẫn là Razor Pages dùng DbContext và service trong cùng host. Chưa có client sử dụng contract JWT của Backend đã hoàn thiện. Gói NodeTrail đã xuất hiện trên `origin/main`, gỡ blocker thiếu ZIP; chưa chứng minh AI chạy được hoặc tương thích deployment.

Đề xuất: checkpoint Backend đã kiểm chứng trước; tích hợp chọn lọc thiết kế Razor mới trên branch tích hợp, giữ N01–N06; sau đó tạo **project Frontend Razor riêng**, thay phần truy cập nghiệp vụ trong PageModel bằng HTTP API client. Backend/Core/Identity/database và contract là baseline. Giữ NodeTrail thành dịch vụ độc lập do người phụ trách cung cấp bản chạy/đóng gói; không sửa AI để phục vụ việc tách cửa hàng.

Những điểm chặn quan trọng:

- Main mới giữ các kiểm tra tên role và mutation visibility trực tiếp cũ; không được lấy đè các bản sửa N01.
- Main mới chủ động trả404 cho moderation queue và sửa test để mong404. Điều này trái các chức năng kiểm duyệt đã đăng ký và đã đạt ở Backend hiện tại.
- Cart mới chưa hiển thị observation/acknowledge của N02. Ghép riêng view mới vào service hiện tại có thể tạo vòng chuyển về giỏ mà khách không có nút xác nhận.
- Dashboard mới đọc đơn, doanh thu và hoàn tiền trực tiếp, nhưng chỉ được bảo vệ bởi Catalog policy. Sau khi dùng permission động, không được mặc nhiên cho Catalog.Manage quyền xem dữ liệu đơn/thanh toán.
- Deployment chưa sẵn sàng: LocalDB, TLS/proxy, media/keys bền vững, smoke runner phụ thuộc Windows và AI runtime chưa được kiểm chứng trên Linux.

**Đã thực hiện:** đọc source local, fetch remote refs, đọc diff/tree/entry point/project/dependency, đọc manifest và ranh giới HTTP/config của ZIP AI trong bộ nhớ; tạo artifact audit và tài liệu này. **Không thực hiện:** pull/merge/rebase/reset/stash, stage/commit/push, sửa source/config/DB, restore/build/run AI, gọi provider AI, tạo Dockerfile/Compose/workflow hoặc tài nguyên AWS. Không chạy lại224/49/32 để gán kết quả cho incoming source; số đó là baseline của lượt remediation, không phải bản main mới.

Nguồn: [báo cáo remediation](BACKEND_REMEDIATION_REPORT.md), [contract](API_CONTRACT.md), [OpenAPI](openapi/bookus-api-v1.json), [traceability](BACKEND_TRACEABILITY.md), file Word đăng ký chức năng. Đã đối chiếu các mã yêu cầu còn thiếu với55 nội dung Word đã trích và kiểm chứng ở remediation; không sửa tài liệu gốc. Mọi đường dẫn **R** dưới đây chỉ source tại [commit incoming cố định bf34968](https://github.com/Sup4756/BookUs/commit/bf34968c5e1ebb9d162735e657344ed2b74403f7); **L** chỉ working tree `feature/backend-api` hiện tại, có code chưa commit.

## 2. Git, incoming commit và checkpoint

| Mục | Kết quả thực tế |
|---|---|
| Branch local | `feature/backend-api` |
| HEAD local | `791a7d277ef51ddd3c937fc84131f6e967d35f2c` |
| Backend/remediation | Modified + untracked; chưa commit; `git diff --cached --name-only` rỗng |
| Remote | `https://github.com/Sup4756/BookUs.git` |
| `origin/main` trước fetch | `791a7d2` |
| `origin/main` sau fetch | **`bf34968c5e1ebb9d162735e657344ed2b74403f7`**,21/12/2026 15:51:22 +07 |
| Nội dung commit | `Publish complete BookUs web and NodeTrail source package`; đúng **1 commit** sau HEAD local |
| Diff HEAD → incoming | **69 file**,1881 dòng thêm/1043 dòng bỏ theo git stat; có UI, PageModel, validation dùng chung, authorization composition, test và AI ZIP |
| Các nhánh khác | Đã fetch và đối chiếu toàn bộ7 branch remote: Nghi, Thai, Thinh, feature/bookus-improvements, feature/bookus-mtri, main, master. Các tip ngoài main không đổi so refs trước fetch; không merge module cũ |
| Default branch remote | `git ls-remote --symref origin HEAD` vẫn chỉ **master@8df2539**; local `origin/HEAD` cũng chỉ master. Vì vậy phải chỉ rõ **origin/main**, không dùng origin/HEAD làm baseline incoming |

Artifact: `artifacts/integration-readiness-20261221/` có `status-before.txt`, `refs-before.txt`, `workspace-before.json` (**598 file**), `git-review.json`, hai inventory tree, `incoming-files.tsv`, `conflict-analysis.json` và bằng chứng boundary AI. Artifact bị Git ignore, không phải source được cài/chạy. Full incoming tree có thể tái tạo bằng `git ls-tree -r --name-only bf34968c5e1ebb9d162735e657344ed2b74403f7`.

Phân loại thay đổi:52 file presentation/assets (Razor markup/CSS/JS/images),10 PageModel server-side,1 `Program.cs`,2 file validation shared service,1 test runner,1 tài liệu demo,2 file thuộc gói AI/tài liệu. **Không có diff** ở `Data/`, `Models/`, `.csproj`, solution, cấu hình appsettings hoặc dependency .NET của cửa hàng; incoming cũng **không có Backend/Core project**. Migrations PostgreSQL có trong ZIP AI là thành phần riêng, không phải EF migration của BookUs.

Có **14 file cùng được thay đổi local và incoming**; đây là overlap theo đường dẫn, chưa phải kết quả thử merge hoặc khẳng định Git chắc chắn báo conflict văn bản:

| File overlap | Quy tắc xử lý khi tích hợp được cho phép |
|---|---|
| `Program.cs` | Giữ project/service registration và permission policies của L; bổ sung route mới chỉ sau audit quyền |
| `Pages/Shared/_Layout.cshtml` | Lấy bố cục mới; giữ live permission, không lấy IsInRole của R |
| `Pages/Admin/Books/Index.cshtml.cs` | Giữ shared-service mutation của L; query/load-more mới cần adapter/quyền rõ |
| `Pages/Admin/Books/Edit.cshtml`, `.cshtml.cs` | Giữ quyền Catalog vs Inventory tách biệt; nhận cải tiến include/markup sau đối chiếu |
| `Pages/Admin/Accounts/Index.cshtml` | Giữ role động và Account.Manage/Role.Manage; không quay lại fieldset role cố định |
| `Pages/Admin/Orders/Index.cshtml` | Không mở lại ledger/action cho user chỉ có Order.Read; bố cục không được làm mất scope |
| `Pages/Moderation/Queue.cshtml`, `.cshtml.cs` | Giữ queue/decision đang hoạt động, không nhận handler404 hoặc role checks cũ |
| `Pages/Cart.cshtml` | Giữ cảnh báo giá/tồn/mốc null và xác nhận chủ động có reviewToken |
| `Pages/Admin/DiscountCodes/Index.cshtml.cs` | Giữ service guard; toggle/delete mới ngoài ưu tiên đăng ký, không mang mutation DB trực tiếp vào |
| `Services/CheckoutInput.cs` | Không tự nhận regex9–11 số làm thay đổi contract đang cho phép phone tối đa30 ký tự |
| `Tests/Program.cs` | Giữ224 checks và nghiệp vụ moderation; chỉ port test UI hợp lệ, không thay assertion thành404 |
| `DEMO.md` | Giữ hướng dẫn đúng từng host; cập nhật tài liệu sau bản ghép, không ghi đè phần local khác |

Ngoài14 overlap, vẫn có **conflict ngữ nghĩa**: Dashboard là file mới nên có thể merge sạch nhưng sai quyền; view Cart và PageModel/service từ hai nhánh có thể compile nhưng không đi hết flow; ProfileService không overlap local nhưng regex mới vẫn đổi validation API. Không dùng việc Git merge sạch/build đạt làm bằng chứng tương thích.

### Checkpoint an toàn đề xuất, chưa thực hiện

1. Giữ branch hiện tại; lưu manifest/diff và source chưa tracked vào backup riêng nếu cần. `.gitignore` không phải bản backup cho file local bí mật.
2. Khi được phép commit: stage **theo file/hunk** toàn bộ implementation Backend/Core, model/context/migration bổ sung, shared service/security, root project/solution/Program, các sửa Razor N01/N02, tests và docs Backend/OpenAPI. Rà đủ cả untracked; chỉ commit tracked diff sẽ làm mất phần lớn Backend trong checkpoint.
3. Không `git add .`/`git add -A` mù. Loại private appsettings, `.env`, artifacts/backup/runtime, thay đổi `.impeccable`, báo cáo/slides/Response/Handoff ngoài nội dung checkpoint nếu chưa chủ động duyệt. Những file đó vẫn giữ local.
4. Xem cached diff/name-status/check, rà secret và danh sách file trước commit. Tạo commit checkpoint trên `feature/backend-api`, ghi SHA vào handoff; chưa push nếu chưa được yêu cầu.
5. Sau checkpoint mới tạo branch tích hợp từ commit đó. Nếu dùng merge để giữ lịch sử main, phải duyệt cả file auto-merge theo bảng trên và danh sách69 file; không dùng ours/theirs cho cả thư mục. AI ZIP/docs nhận nguyên bản nếu được cho phép; không chạy prepare script. Commit UI đã port/adapt sau các acceptance checks riêng.

## 3. Directory tree và kiến trúc thực tế

Tree rút gọn giữ đúng các ranh giới project/runtime; inventory đầy đủ ở artifact. Không bao gồm bin/obj, private settings hoặc runtime sinh trong artifacts.

```text
L — working tree Backend đã remediation
BookUs.slnx
BookUs.csproj                    # Razor fallback, tham chiếu Core
Program.cs / Controllers/ / Pages/ / wwwroot/
Backend/
  BookUs.Api.csproj / Program.cs # namespace ApiProgram, entry point riêng
  Controllers/                  # Auth,Access,Catalog,Commerce,Community,Profile,PaymentCallbacks
  Contracts/Responses.cs / ApiOpenApi.cs / ApiErrors.cs / TokenService.cs
  appsettings.json / Properties/launchSettings.json
Core/BookUs.Core.csproj          # linked source, không copy nghiệp vụ
Models/                         # Commerce,Community,ApiSecurity,...
Data/                           # Context,Context.Api,migrations,seed
Services/                       # CartRules/CartService,Order,Payment,Catalog,Role,...
Security/                       # CurrentActor,Permissions,...
Tests/                          # checks,ModelDiff,smoke,remediation runners
docs/                           # baseline/contract/traceability/OpenAPI
integrations/nodetrail/          # adapter/preparer/UI assets/env example hiện có
ProjectContext/BaoCao/           # tài liệu/slides local, giữ nguyên
ProjectContext/Unconfirmed/Code giao dien/ # React/Vite mẫu cũ, không runtime cửa hàng

R — main@bf34968
BookUs.slnx / BookUs.csproj      # một project Web cửa hàng, không Backend/Core
Program.cs / Controllers/       # Identity cookie, EF và shared services trong host này
Pages/
  Admin/Dashboard/Index.cshtml{,.cs} # mới: query DB thống kê
  Admin/Index.cshtml{,.cs}          # mới: redirect dashboard
  Admin/Books/_BookRows.cshtml      # mới: load-more HTML
  Account/ / Books/ / Cart.cshtml / Checkout.cshtml / Orders/
  Moderation/Queue.cshtml.cs        # OnGet/OnPostDecide trả404
  Shared/_BookPagination.cshtml / _CheckoutSteps.cshtml / _SiteAccountMenu.cshtml
wwwroot/css/ / js/ / images/       # thiết kế và bìa mới
Models/ / Data/ / Services/ / Security/ / Tests/
docs/NODETRAIL.md
integrations/nodetrail/
  prepare_runtime.py / .env.example / bookus-ui/ / scripts/
  NodeTrail-source.zip              # mới; không giải nén dựng runtime trong audit
    SenaEmpire36/                   # tree ảo đọc trong ZIP,226 entries
      apps/api/{pyproject.toml,uv.lock,app/}
      apps/web/{package.json,pnpm-lock.yaml,app/,components/,lib/}
      scripts/run_live.py
      docker-compose.yml           # chỉ db + tei
      supabase/migrations/
```

`L Core/BookUs.Core.csproj` link `../Models/**/*.cs`, `../Data/**/*.cs`, `../Services/**/*.cs`, `../Security/**/*.cs`; cả Backend và Razor dùng cùng assembly. API không tham chiếu `BookUs.csproj`. Publish độc lập đã được kiểm tra ở remediation. Đây là độc lập **Backend**, chưa chứng minh frontend mới gọi API.

`R BookUs.csproj` vẫn `Microsoft.NET.Sdk.Web/net10.0`, EF/Identity, solution chỉ có project cửa hàng và không thêm frontend build script. Có thể build/run **toàn ứng dụng Razor** bằng project đó, nhưng không có build frontend cửa hàng độc lập với nghiệp vụ/DB. React18/Vite5 trong Unconfirmed là source tham khảo cũ, không thay đổi trong commit; StoreContext khởi tạo từ `data/books` và `initialOrders`. Next16/React19.2/pnpm10.20.0 trong ZIP là **web AI**, không phải frontend commerce mới.

```mermaid
flowchart LR
  B[Browser] --> R[Razor mới trên main]
  R --> C[PageModel và shared service]
  C --> DB[(SQL Server BookUs)]
  A[API local độc lập đã remediation] --> CORE[Core linked source]
  CORE --> DB
  R -. chưa có HTTP integration .-> A
  B --> LEARN[/Learn yêu cầu đăng nhập/]
  LEARN -->|chỉ liên kết URL| NW[NodeTrail Next web]
  NW -->|proxy server API key và learner session| NP[NodeTrail FastAPI và worker]
  NP --> PG[(PostgreSQL/pgvector)]
  NP --> TEI[TEI và provider AI]
```

`R Pages/Learn.cshtml:2–9` chỉ kiểm URL từ `NodeTrail:WebUrl` và điều kiện HTTPS/loopback, rồi mở dịch vụ; không truyền JWT, SQL user hay xác nhận SSO. `R Program.cs:38–96`, `Pages/Index.cshtml.cs:24+`, `Pages/Orders/Details.cshtml.cs` chứng minh frontend runtime còn truy cập DB/service, không chỉ suy từ tên thư mục.

## 4. API contract so với call thực tế

Đã quét Pages, JS, Controllers và composition của R. Trong frontend cửa hàng có **2 vị trí fetch**: coupon quote và admin load-more. Không thấy call commerce `/api/auth/*`, `/api/cart`, `/api/checkout/quote` hoặc client Bearer/refresh. Existing `Controllers/OrdersController` có route `/api/orders`, nhưng view/JS không gọi nó và shape/auth của controller legacy khác Backend mới.

| Nhu cầu / contract L | Call và implementation thực tế ở R | Kết luận / hướng adapter, giữ Backend |
|---|---|---|
| Login/register, JWT | Forms `/Account/Login`, `/Account/Register`; PageModel dùng SignInManager/UserManager và cookie | Chưa tích hợp API. Gọi auth/register/login, quản lý phiên frontend dựa token API; lỗi field dùng ProblemDetails |
| `GET auth/me`, permission động | `_Layout.cshtml:4–5` IsInRole Admin/Staff; `Program.cs:79–82` RequireRole; queue view check Moderator/Admin | Không tuân thủ. Quyền menu lấy permissions của auth/me, API vẫn là nơi quyết định; không cache quyền lâu theo cookie role |
| Refresh rotation/logout | Form `/Account/Logout` sign out cookie, không call API logout/refresh | Chưa có. Refresh một lần, tuần tự hóa trong cùng phiên, xử lý401/revoked; logout gọi API rồi đóng phiên UI |
| `GET books` query/paging | `/Books` GET → EF; pageIndex, PageSize4, minRating, sort và filter riêng | Map pageIndex→page, pageSize4. author/category/publisher/price/stock đã có. **minRating** chưa có API; default popular theo ReviewCount cũng khác default API. Không lọc một page rồi giả tổng đúng; chỉ bổ sung contract nếu nhu cầu được chấp thuận |
| Sách chi tiết/review | `/Books/Details/{id}` GET/POST handlers gọi BookService/ReviewService/CommunityService | Chuyển sang DTO/API tương ứng, giữ ownership/verified purchase ở Backend |
| Category/author/publisher | EF load lookup/navigation trong PageModel | API `/categories`, `/authors`, `/publishers`; dựng cây category từ parentCategoryId phía UI, không tham chiếu DbContext |
| Ảnh/upload | `_BookCover.cshtml` dùng src tương đối Model.Url, append-version từ host web; upload form qua service host đó | Resolve relative URL theo API public origin, không frontend origin. POST admin/books/{id}/cover multipart + Bearer; bỏ giả định file nằm ở web host |
| Guest cart/merge | Form POST `/Cart`, CartModel gọi CartService; cookie local hoạt động trong monolith | Backend đã có merge, nhưng chưa có cơ chế cookie qua host/API mới. Giữ cookie của đúng visitor; không dùng một CookieContainer dùng chung cho mọi người |
| `POST cart/acknowledge {reviewToken}` | Cart view chỉ kiểm hidden/not-for-sale/qty>stock; CartModel không có ack handler, không reviewToken | **Chưa hỗ trợ N02**. Hiển thị từng thay đổi và nút xác nhận chủ động; không auto-ack |
| Quote/ticket mới | `/Checkout` PageModel gọi MakeTicketAsync, form hidden Input.Ticket | Phải lấy ticket từ API quote; re-GET/ack/quote khi409/price/stock/cart đổi. Ticket từ Razor app khác application discriminator không dùng lẫn với API |
| Checkout total/order | POST `/Checkout` gọi OrderService/CreateAsync rồi RedirectToPage/Redirect paymentUrl | Chuyển sang POST orders và order payment API; tổng/giá/tồn chỉ server; giữ idempotency ticket, không duplicate mutation khi timeout |
| HTTP409/ProblemDetails | UiPage/TempData/ModelState; coupon JS đọc `{error}`, load-more đọc HTML | Chưa có status/code handler API. Stale version yêu cầu tải lại và quyết định của user; không retry mutation mù |
| HTTP204 | JS hiện đọc JSON coupon và text load-more; chưa có client CRUD API | Không có bằng chứng hỗ trợ204. API client phải xử lý NoContent trước khi parse JSON |
| GET own orders/detail, ETA | PageModel query owner từ DB; view hiển thị code/status/payment/tổng | Dùng orders DTO/owner API; hiện không render EstimatedDelivery* hoặc ETA mới |
| VNPAY return | Legacy `/payments/vnpay/return` controller xác minh rồi kiểm DB PaymentStatus và redirect detail; không settle chỉ vì return thành công | Có quy tắc an toàn ở legacy, **chưa nối** `/api/payments/vnpay/return`. Frontend phải GET own order sau return, verified không đồng nghĩa Paid |
| Admin books | `fetch(location.href + handler=More + beforeId)` tại Books/Index.cshtml:159–172 → partial HTML, batch10, cursor ID | Không phải API JSON paging. API admin/books hiện page20/q; category/status/cursor UI mới chưa tương đương contract. Thiết kế load-more có thể dùng API page; filter mới cần quyết định riêng, không tự đổi Backend |
| Coupon quote | `wwwroot/js/site.js:113` fetch `/Checkout?handler=CouponQuote&code=...&usedPoints=...` → `{amount,message/error}` | Đây là Razor JSON handler, không phải `/api/checkout/quote`. Khi cần dùng coupon, map response quote hiện có; coupon không ưu tiên ngoài đăng ký |
| Order/refund/account/catalog management | Forms POST PageModels; shared services cũ; danh sách role cố định | Giữ shape endpoint DTO và permissions của L; form chỉ thu input/hiển thị lỗi, không điều khiển trạng thái hoặc ghi DB |
| Report/moderation | Submit report qua service; queue mới OnGet/OnPostDecide404 | Giữ luồng Backend hiện tại; cần UI queue/decision hoạt động, own report reasonCode khác actions.reason của moderator |
| Dashboard | Query trực tiếp Orders/OrderItems/History/RefundCases và tính doanh thu trong PageModel | Chưa có API contract tương ứng; không chuyển thuật toán vào frontend hoặc mở endpoint chỉ để ghép UI. Hoãn phần ngoài danh sách, xác nhận nhu cầu/quyền trước nếu bổ sung |

Dữ liệu catalog/order/dashboard trong Razor là query DB thật, **không phải toàn bộ UI mock**. Hero/carousel, ảnh tĩnh và nhãn editorial là nội dung presentation (`Pages/Index.cshtml`, `wwwroot/images`); giữ chúng không chứng minh số liệu nghiệp vụ. React/Vite mẫu trong Unconfirmed có mock in-memory nhưng không phải runtime mới. Không dùng mẫu đó thay source Razor hoặc đổi framework trong lượt này.

### Bốn PARTIAL và hai BLOCKED

| Mã / baseline | Frontend incoming có gì | Còn thiếu / có cần đổi Backend? | Kết luận audit |
|---|---|---|---|
| II.3.3 PARTIAL — không hiển thị thao tác mua khi không khả dụng | Details.cshtml:104–125 vẫn render nút qty/mua với disabled khi IsOutOfStock | Yêu cầu hiển thị chưa đạt nghĩa ẩn hoàn toàn; sửa trình bày frontend, giữ server stock/sale guards | **Giữ PARTIAL** |
| II.5.1 PARTIAL — chọn/nhập địa chỉ, rà soát, phí/tổng, xác nhận | Checkout.cshtml có saved-address, trường người nhận/địa chỉ/tóm tắt; site.js gán địa chỉ đã chọn | Có khả năng trình bày ở Razor nhưng chưa build/test source này; chưa gọi profile/cart/quote API hoặc có ack mới. Backend đã đủ DTO/quote, không cần viết lại | **Giữ PARTIAL**, có UI để tận dụng |
| II.5.5 PARTIAL — return hiển thị code/method/result, retry đúng trạng thái | Legacy Return controller + Orders/Details hiển thị DB result; retry guard có sẵn | Cần adapter return theo API contract, giữ pending orderId an toàn và lấy order bằng JWT; gateway thật vẫn chưa có bằng chứng | **Giữ PARTIAL** |
| II.6.2 PARTIAL — trạng thái và ETA hiển thị | Orders views có state/payment labels; không có binding EstimatedDelivery* | UI render ETA từ DTO, xử lý null cho đơn cũ. Backend ETA đã đạt, không cần thay schema/tính toán | **Giữ PARTIAL** |
| I.5.3 BLOCKED — VNPAY ghi nhận kết quả thật | Không có thay đổi merchant/callback/config hoặc bằng chứng giao dịch trong diff | Cần cấu hình riêng, IPN HTTPS công khai và giao dịch Sandbox thật; ZIP AI không gỡ blocker này | **Giữ BLOCKED** |
| II.5.4 BLOCKED — redirect VNPAY và thanh toán được xác minh thật | Checkout/Pay legacy gọi PaymentService như trước | Nối API paymentUrl/return và nghiệm thu gateway; không dùng VNPAYDEMO/fixture để nâng trạng thái | **Giữ BLOCKED** |

Giữ nguyên baseline **49 PASS/4 PARTIAL/2 BLOCKED** cho Backend hiện tại. Không nâng trạng thái chỉ vì thấy markup và không áp số đó cho remote main. Nếu nhận nguyên trạng queue404, phần trình bày/đường truy cập I.6 và yêu cầu55 tiêu chí có thể **thoái lui** dù service Backend của L vẫn đạt. Danh sách AI/sourcezip là blocker khác, không phải hai blocker VNPAY trong ma trận55.

## 5. Ranh giới AI phải bảo toàn

- Path mới: `integrations/nodetrail/NodeTrail-source.zip`,1.043.822 bytes,226 entries dưới `SenaEmpire36/`; SHA-256 **`fb9a004abdddb311cf95787e24b8e8210a5cd3c09bec8d5640e7457d34e8de49`**. Git blob `9d47a4724277daa74908e3105a6e5e78141184e2`.
- Giữ nguyên ZIP và toàn bộ `integrations/nodetrail/**`, runtime do chủ AI chuẩn bị, model/prompt/inference/worker/workflow và lockfiles. Audit chỉ đọc tree, dependency/build manifests và boundary proxy/config/entry point; không chạy hoặc sửa chúng.
- API AI: Python>=3.12, FastAPI/Uvicorn, psycopg/PostgreSQL; pyproject và `uv.lock`. Web AI: Next16/React19.2, `pnpm@10.20.0`, scripts dev/build/start/typecheck/test và lockfile. Đây là dependency tách khỏi .NET API.
- `apps/web/app/api/backend/[...path]/route.ts:6,33–35,117+` proxy allowlist những route learners/topics/graph/review/uploads..., dùng `NODETRAIL_API_URL`, `NODETRAIL_API_KEY`, header mặc định X-API-Key và cookie `nodetrail_learner`. Đây là **API AI**, không phải Backend `/api/books/orders` hoặc BookUs JWT.
- `apps/api/app/main.py:59–72,105–108,224+` có API key check và health; `scripts/run_live.py:61–74,135–141` truyền env và bind loopback cho web/api. Không suy luận SSO, authorization BookUs hoặc cloud-ready từ việc có proxy này.
- `integrations/nodetrail/.env.example` định nghĩa API_KEY, DATABASE_URL, TEI_URL, provider/model/search keys và LOCAL_UPLOAD_DIR. `LOCAL_UPLOAD_DIR=.local/private-uploads` cần persistent private storage; không đặt PDF trong media công khai của BookUs. Không có file `.env` thật trong ZIP theo inventory; không xuất secret trong báo cáo.
- ZIP có Compose **chỉ db+tei**, không có Dockerfile/full-stack image. PostgreSQL/pgvector16 dùng volume, port host54322; TEI CPU image có volume, host loopback8080, model bge-m3 và **mem_limit8g** (giới hạn, không phải bằng chứng mức RAM tiêu thụ). Không lấy cấu hình mật khẩu postgres mặc định/host port của development để publish cloud.
- Source đã có, nhưng không chạy `prepare_runtime.py`: script hiện có gọi `normalize_upload_text`, `apply_bookus_ui` và patch/copy file vào runtime (`:44–118,156–157`). Chạy script sẽ sửa bản AI runtime, vượt giới hạn audit và cần người phụ trách xác nhận source/preparer tương thích. Audit không tự dựng runtime để vượt ràng buộc này.

Chuyển cho chủ AI: xác nhận artifact authoritative/preparer nào được phép chạy; lệnh production không bind127.0.0.1 trong container; image/entrypoint/health/dependency versions đã kiểm trên Linux; env/provider nào thực sự cần (docs/gói có ghi chú lịch sử cấu hình khác nhau), migrations/backup PostgreSQL, upload persistence, sizing TEI và access control riêng. Nếu cần thay code/dependency/lockfile/launcher của AI hoặc dùng chung chúng, **báo lại và chờ quyết định trước thực hiện**. Frontend cửa hàng có thể tiếp tục dùng liên kết HTTPS đến AI, không cần chuyển AI sang JWT BookUs trong giai đoạn này.

## 6. Docker readiness

Phân loại theo **bản source**, chưa thử Docker build hoặc Linux runtime. Không suy từ dotnet publish thành Docker-ready.

| Thành phần / bằng chứng | Phân loại | Việc cần trước container |
|---|---|---|
| Backend và Core linked source; `Core/BookUs.Core.csproj` | **Cần cấu hình packaging**, Linux chưa xác minh | Build context phải là repo root; đóng gói Backend+Core+Models+Data+Services+Security. Context chỉ Backend sẽ thiếu Core và linked source |
| Backend không cần Razor để runtime | **Cần cấu hình** | SDK10 build/publish project API riêng, runtime aspnet10; runtime chỉ cần output DLL/config, không cần C# source/Razor |
| Frontend cửa hàng mới | **Cần thay implementation** | Hiện là host monolith DB/service; tách frontend project/client trước khi gọi là image Frontend độc lập |
| Razor fallback | **Cần cấu hình**, chưa Linux-test | Có thể đóng gói host cũ riêng khi cần, nhưng vẫn là monolith fallback, không dùng để tuyên bố đạt tách FE/BE |
| LocalDB/trusted Windows login trong appsettings | **Cần cấu hình/migrate môi trường DB** | LocalDB không phải DB server Linux. Dùng SQL Server TCP, SQL credential từ secret, certificate/encryption phù hợp; giữ EF provider/schema/nghiệp vụ |
| Cover/media; `BookCoverUpload.SaveAsync`, API Program media root | **Cần cấu hình persistence** | Media__RootPath tuyệt đối, quyền ghi của runtime user và volume/backup; ship/import bìa sẵn vào đúng images/books, không ghi đè upload khi redeploy |
| DataProtection; API Program:73 | **Cần cấu hình; nên có implementation cấu hình path rõ** | SetApplicationName BookUs.Api đã có, nhưng chưa PersistKeysToFileSystem explicit/key volume. Có thể mount đúng default path của runtime user sau kiểm chứng, hoặc thêm cấu hình path nhỏ trước deploy; không giả định auto-persist |
| JWT và ApiSessions | **Cần cấu hình** | Signing key/issuer/audience ổn định từ secret, DB session bền vững; signing key riêng với DataProtection key ring |
| HTTPS/proxy; API Program:117 | **Cần cấu hình hoặc middleware nhỏ tùy topology** | HTTP bị400 trên cả health. Không dùng Kestrel HTTP sau TLS terminator rồi kỳ vọng chạy ngay; xem hai lựa chọn bên dưới |
| API health | **Cần cấu hình kiểm readiness** | GET/health là liveness, không query DB; dùng thêm kiểm catalog đọc DB trong deployment gate hoặc readiness nhỏ khi cần |
| NodeTrail API/web/worker | **Chưa đủ thông tin runtime; cần cấu hình/entrypoint do chủ AI cung cấp** | ZIP có source/lockfiles, không images; launcher bind loopback; không build hoặc sửa AI trong audit |
| NodeTrail db/tei | **Có Compose development**, chưa production-ready | Volumes/health đã có; network/credentials/ports/resource budget phải chuyển thành cấu hình deployment do chủ AI duyệt |
| `.dockerignore`/Dockerfile/workflow | **Chưa triển khai** trong source commerce | Git ignore không thay Docker ignore. Cần loại private settings/.env/.git/artifacts/bin/obj/node_modules và AI ZIP khỏi API image context cần copy |

### Build context và cấu trúc Dockerfile đề xuất

Chỉ mô tả, **chưa tạo file**:

```text
deploy/docker/Backend.Dockerfile
  stage sdk:10.0
    WORKDIR /src
    COPY Backend/BookUs.Api.csproj + Core/BookUs.Core.csproj đúng relative paths
    restore Backend/BookUs.Api.csproj
    COPY Backend/,Core/,Models/,Data/,Services/,Security/
    publish Backend/BookUs.Api.csproj Release -> /out
  stage aspnet:10.0
    WORKDIR /app; COPY /out
    non-root user, writable media/key mounts chuẩn bị đúng quyền
    ENTRYPOINT dotnet BookUs.Api.dll
    TLS/certificate và secret được mount/inject khi run, không bake trong image

deploy/docker/Frontend.Dockerfile
  chỉ tạo sau khi có project Frontend Razor độc lập
  build frontend và DTO/client riêng; không copy Core/EF/domain services vào frontend
```

Khi tạo Frontend dưới repo root, phải loại `Frontend/**` khỏi default compile/content của project Razor fallback; root `BookUs.csproj` hiện mới exclude Core/Backend/Tests/artifacts. Đây là sửa build boundary cần thiết, không phải refactor cho đẹp cây thư mục. Tài liệu Microsoft giải thích build context/multi-stage ở [hướng dẫn .NET containers](https://learn.microsoft.com/en-us/dotnet/core/docker/build-container).

Compose đề xuất: `edge`, `frontend`, `api`, `sqlserver` (hoặc DB ngoài), `migration` one-shot; AI do chủ AI cung cấp thành project/profile riêng. Public chỉ80/443; nội bộ dùng service DNS, không dùng localhost để trỏ container khác. SQL1433 private; AI API8000/web3000/PG5432/TEI80 là các port nội bộ theo image owner xác nhận,54322/8080 chỉ là host mapping development. Đối chiếu [networking Compose](https://docs.docker.com/compose/how-tos/networking/).

Hai lựa chọn TLS: (A) giữ nguyên HTTPS guard, Kestrel HTTPS nội bộ ví dụ8443 với certificate hợp lệ/mount và frontend/proxy trust đúng CA; (B) terminate TLS tại edge rồi bổ sung ForwardedHeaders **trước** HTTPS guard với trusted proxy/network rõ ràng, health checks dùng scheme phù hợp. B cần implementation/config nhỏ; không tin X-Forwarded-Proto từ Internet tùy ý. Không tắt guard để “Docker chạy được”. Topology phải được chốt trước; [ASP.NET Core proxy guidance](https://learn.microsoft.com/en-us/aspnet/core/host-and-deploy/proxy-load-balancer?view=aspnetcore-10.0) giải thích scheme/IP khi qua proxy.

### Keys, ticket, reviewToken và redeploy

Key ring API phải nằm ngoài writable layer container, giữ quyền filesystem và bảo vệ at rest phù hợp. Duy trì cùng `SetApplicationName("BookUs.Api")`, purpose strings `BookUs.Checkout.v1`/`BookUs.CartReview.v1`, key ring cũ và format payload tương thích. Persist qua restart/recreate; không xóa key cũ khi deploy. Ticket/reviewToken vẫn hết hạn theo2 giờ/15 phút, không kéo dài TTL để “giữ qua deploy”.

Phân biệt redeploy trên cùng môi trường container với lần chuyển đầu từ Windows sang Linux: chưa đọc key ring private hoặc xác minh cơ chế bảo vệ key theo OS/user của máy hiện tại, nên **chưa thể hứa ticket local tiếp tục dùng được trên Linux** chỉ bằng copy thư mục. Nếu không có phương án chuyển key được nền tảng hỗ trợ và kiểm chứng, cutover phải cho khách lấy giỏ/xác nhận/quote mới; không reset đơn hoặc đổi cơ chế bảo vệ để giữ ticket. Khi chọn key store explicit, phải cấu hình bảo vệ key at rest phù hợp, không mặc định persistence đồng nghĩa đã được mã hóa.

Nếu nhiều API instance: cùng store key ring và application name, quyền đọc/ghi phù hợp, đồng hồ đồng bộ và cùng SQL DB/JWT signing configuration. Local Docker named volume trên một host chưa giải quyết sharing nhiều EC2; cần shared key repository do team chọn, ví dụ filesystem chia sẻ phù hợp. Không chọn thêm Redis/Kubernetes chỉ vì khả năng scale tương lai. Frontend BFF/cookie và fallback có protection boundary riêng; không đổi application name hoặc chia key tùy tiện để trộn token giữa Razor/API. [Microsoft DataProtection](https://learn.microsoft.com/en-us/aspnet/core/security/data-protection/configuration/overview?view=aspnetcore-10.0) hướng dẫn key persistence, shared application isolation và hạn chế quyền key store.

### LocalDB → SQL Server/cloud và media

Backup database hiện có, restore **bản sao** vào SQL Server TCP cùng/newer compatible version, kiểm ID/FK/index/history/snapshot và hash dữ liệu, áp đúng migration nếu cần; không EnsureCreated/seed đè dữ liệu. Connection string thay bằng secret/environment (`ConnectionStrings__DefaultConnection`), không đổi provider sang PostgreSQL để tận dụng DB AI. SQL authentication và TLS thay trusted Windows connection; không đặt TrustServerCertificate=True thành mặc định production không kiểm chứng.

Có thể dùng SQL Server container trên EC2 x86-64 sau khi xác nhận version/edition/license/resource phù hợp. Microsoft chỉ hỗ trợ các image SQL Server Linux trên Intel/AMD x86-64; không chọn Graviton/ARM cho Compose chứa SQL Server này chỉ vì rẻ ([platform support](https://learn.microsoft.com/en-us/sql/linux/sql-server-linux-docker-container-deployment?view=sql-server-2017)). Sau này chuyển RDS SQL Server vẫn giữ database engine/nghiệp vụ, nhưng phải kiểm version/edition/restore constraints. RDS hỗ trợ native .bak qua S3 ([AWS backup/restore](https://docs.aws.amazon.com/AmazonRDS/latest/UserGuide/SQLServer.Procedural.Importing.html)); đó là phương án tương lai, chưa tạo/upload/restore cloud.

Media hiện dùng filesystem (`FileStream`, `Path.Combine`), không có S3 storage adapter. Không đặt `Media__RootPath=s3://...` và coi đã hỗ trợ S3. Bước đầu dùng persistent volume/EBS và backup riêng; sau này S3 là thay đổi implementation có chủ đích. AI PDF/private uploads và DB/embedding volumes tách khỏi public book covers.

## 7. CI/CD và AWS readiness

| Mục | Hiện có | Khoảng trống / cách triển khai sau này |
|---|---|---|
| Build Backend riêng | L API→Core, publish đạt từ remediation | Pin SDK10 và restore project references đúng root context; kiểm Linux image thực tế |
| Build Frontend riêng | Chưa có commerce project, chỉ Razor host; AI Next là project khác | Tạo frontend project sau port UI; pipeline frontend không tham chiếu EF/SQL/Core business |
| Dev/Production config | API có appsettings/env/CLI precedence, HTTPS guard, private signing key bắt buộc | Production không cần thêm JSON bắt buộc; inject DB/JWT/media/AllowedHosts/cert/API base URL bằng env/secrets; launchSettings/dev-cert không áp dụng Docker |
| Automated tests | R224 SQLite/in-process; S49 và M32 SQL LocalDB/HTTPS local | Chưa có bằng chứng Linux CI. Không gán PASS từ Windows local cho Linux |
| Workflows/registry | Không có `.github/workflows`/Dockerfile trong các cây commerce đã kiểm | Chưa có pipeline/image/deploy spec được quản lý trong repo; không suy luận cài đặt GitHub/AWS bên ngoài từ source |
| Secret management | local files Git ignore, API không log token/secret | Secret không vào image/build args/artifact publish; deploy inject từ store/instance credentials; signing/DP keys không sinh lại mỗi lần deploy |
| Migration/seed | Explicit command; startup không auto migrate/seed | Job migration đơn lẻ, backup và review script trước deploy; không chạy Initialize=true trong mọi container startup |
| Persistent data | SQL DB, media, API sessions/refresh, DP keys; AI có data riêng | DB/media/key backup riêng, test restore; không cùng rollback image với rollback volume |
| Health/logging | /health liveness, sanitized API errors/traceId, console logs | DB readiness/deploy gates, log rotation/retention; không ghi token/PII/query callback; AI logging do owner kiểm |
| Redeploy/rollback | Chưa có manifest image immutable | Images tag commit SHA/digest; deploy riêng frontend/api; compatible contract và migration trước khi rollback |

### Những test cần cho Linux CI

`Tests/BookUs.Checks.csproj` là console runner, phải **dotnet run**, không dùng `dotnet test` rồi coi đã chạy224 checks. SQLite fixture và ephemeral DataProtection có tiềm năng chạy Linux; test cuối chỉ dùng SQL Server `NeverConnect` để generate script/model diff, không cần LocalDB runtime. Tuy nhiên chưa chạy Linux để xác nhận case sensitivity, native SQLite và static-file/ContentRoot behavior.

224 checks vẫn chạy host Razor fallback/shared services, không phải giao diện frontend độc lập chưa tạo. Cần thêm kiểm tra integration frontend/API sau khi port. OpenAPI hiện chỉ được serve trong Development (`Backend/Program.cs:123`); CI có thể export/đối chiếu bằng môi trường kiểm thử riêng và bàn giao JSON artifact, không mặc định production phải mở tài liệu public.

`Run-ApiSmoke.ps1` dùng Get-NetTCPConnection, LocalDB, Start-Process -WindowStyle Hidden và dev HTTPS trust. `Run-BackendRemediation.ps1` tương tự; `remediation_smoke.py:40` còn gọi `powershell` để fingerprint DB. **Không chạy nguyên bộ này trên ubuntu-latest rồi mong tương đương.** Bước chuyển CI riêng cần SQL Server service TCP disposable, env override tên test DB/connection có guard, orchestration cross-platform và fingerprint query tương đương; giữ mọi business assertion, không bỏ race/ownership/revocation checks. Cấp test certificate/CA được cả .NET và Python trust, không tắt xác minh TLS. Có thể dùng Windows runner có LocalDB làm bước chuyển tiếp sau khi kiểm thực tế; không mặc định image runner nào cũng có môi trường/cert sẵn.

AI tests/build chỉ do chủ AI cung cấp pipeline hoặc artifact riêng; không đưa restore/build AI vào pipeline Backend mặc định. Backend run độc lập không cần Node/Python/TEI/AI provider; Python chỉ là dependency của smoke runner.

### Kiến trúc AWS đơn giản đề xuất

Giai đoạn demo: **một EC2 Linux x86-64 chạy Compose**, ECR lưu image frontend/api, reverse proxy TLS/public80/443, SQL Server TCP private và persistent EBS volumes. Secret dùng AWS-managed store/instance role khi thiết lập deployment; bảo vệ DB/media/keys bằng backup. Không public DB port hoặc API AI nội bộ. Đây là đề xuất để ít thành phần vận hành, **không cam kết free-tier hoặc đủ RAM trên máy nhỏ nhất**; phải kiểm budget, region, SQL+TEI RAM/disk/CPU thực tế. Ban đầu có thể giữ AI ở host riêng của người phụ trách và đặt HTTPS Learn URL.

```mermaid
flowchart TD
  GH[GitHub commit đã duyệt] --> CI[Build và test riêng]
  CI --> REG[ECR images theo SHA]
  REG --> EC2[EC2 x86-64 / Docker Compose]
  U[Browser] --> EDGE[Edge TLS]
  EDGE --> FE[Frontend Razor độc lập]
  FE -->|REST + JWT qua HTTPS| API[BookUs API]
  API --> SQL[(SQL Server private / EBS)]
  API --> MEDIA[Media và DataProtection volumes]
  FE -->|liên kết dịch vụ| AI[NodeTrail do chủ AI quản lý]
  SQL -. nâng cấp sau .-> RDS[(RDS SQL Server)]
```

Khi cần vận hành lâu hơn: đưa SQL Server sang RDS, giữ Frontend/API trên EC2 trước; chỉ thêm load balancer/multi-instance khi có nhu cầu và keys/media đã chia sẻ đúng. Không cần microservices hay Kubernetes để đáp ứng đề tài.

Pipeline tương lai: GitHub → build/API contract checks + R224 → SQL smoke/remediation trên DB disposable → image frontend/API riêng → ECR SHA tags → deploy qua EC2/SSM → readiness + luồng đọc/login kiểm tra an toàn. Dùng GitHub OIDC assume role, giới hạn trust theo repo/branch/environment, thay access key AWS dài hạn trong GitHub secret ([AWS OIDC guidance](https://docs.aws.amazon.com/IAM/latest/UserGuide/id_roles_create_for-idp_oidc.html)). Chưa cấu hình IAM/ECR/SSM/GitHub Actions ở lượt này.

Rollback: giữ digest image trước, backup DB/media/key ring, chỉ rollback image nếu schema/contract backward-compatible. Migration destructive hoặc đổi format ticket phải có kế hoạch riêng; không tự chạy migration Down hoặc restore đè DB production để rollback UI. Không rollback/khởi động lại AI do deploy frontend/API khi AI không thay đổi.

## 8. Phương án tích hợp và các phần giữ nguyên

**Giữ nguyên làm baseline:** `Backend/**`, `Core/**`, migrations/model/context của L, `Security/Permissions.cs`, CartRules/CartService/OrderService/PaymentService/RoleManagementService và các guard/DTO/error/OpenAPI đã kiểm chứng. Giữ API routes/field/status semantics trong contract; không đưa auth cookie của Razor vào API để né adapter JWT. Mọi thay đổi additive thật sự cần sau này phải có lý do, contract diff và regression.

**Nhận/chuyển chọn lọc:** CSS, ảnh, layout/card/pagination/checkout visual và improved field messages của main; include Author/navigation/query có thể tái sử dụng khi không phá quyền. Giao diện mới là đầu vào thiết kế chính, không dựng lại từ mẫu React cũ. Giữ queue đang hoạt động thay bản404; đưa style mới lên flow có permission. Preserve media filenames và API-origin mapping. Backend đã đạt không cần viết lại chỉ vì PageModel cũ khác DTO.

**Frontend độc lập đề xuất:** tạo project ASP.NET Core Razor mới trong solution, lấy markup/assets của incoming. PageModel chỉ orchestration HTTP/DTO/view state và validation trình bày; không DbContext, EF, UserManager hay shared business services. Tạo API client từ contract hoặc HttpClient đơn giản; DTO/view-model thuộc frontend/client, không import Core để lấy tiện model rồi kéo theo DB/business coupling. API vẫn thực thi toàn bộ nghiệp vụ.

Với Razor server-rendered, phương án hợp lý để xem xét là frontend làm BFF nhẹ: gọi Backend bằng JWT ở phía server, browser giữ phiên frontend HttpOnly/Secure. Đây là **đề xuất, chưa chốt storage/session design hoặc triển khai**; cần quyết định token persistence, refresh rotation/parallel requests, CSRF và logout trước coding. Không coi cookie Identity legacy là JWT. Không lưu refresh token trong singleton/global cookie jar; mỗi visitor có token/cookie bridge riêng, không lẫn guest cart. Frontend gọi auth/me để lấy permissions hiện tại, không hardcode tên role. Nếu sau này chọn browser gọi API trực tiếp, phải thiết kế credentials/CORS/CSRF/token storage khác và nghiệm thu lại; không đổi framework vì lý do này.

Giữ Razor root hiện tại làm fallback/test reference trong giai đoạn chuyển, tách khỏi public frontend mới khi nghiệm thu; không xóa trước khi các flow mandatory đã port. API và fallback có route `/api/orders` legacy trùng tên trên **host khác**; edge routing phải chỉ rõ host Backend cho `/api`, không trộn controller cũ vào API project hoặc forward đến host fallback nhầm.

## 9. Danh sách vấn đề và mức ưu tiên

| Mã | Ưu tiên | Vấn đề / bằng chứng | Phụ thuộc AI? | Xử lý đề xuất |
|---|---|---|---|---|
| INT01 | P0 khi ghép | N01 có thể quay lại: R Program role policies, Books handlers ghi DB trực tiếp, layout roles | Không | Giữ permission/shared guards của L, kiểm revoke JWT/cookie và custom role sau ghép |
| INT02 | P0 khi ghép | Dashboard mới Catalog policy nhưng đọc orders/refunds/revenue; file mới có thể auto-merge | Không | Không expose khi chỉ có Catalog.Manage; defer dashboard ngoài đăng ký hoặc thiết kế quyền/API riêng được duyệt |
| INT03 | P1 | Queue404 và tests đổi kỳ vọng404, R Pages/Moderation và Tests/Program.cs | Không | Không nhận thay đổi vô hiệu hóa chức năng; giữ API+fallback queue và tests gốc |
| INT04 | P1 | UI cart thiếu reviewToken/ack mới | Không | Port alert+explicit ack+new quote; kiểm guest/merge/legacy observation/409 |
| INT05 | P1 | Frontend commerce chưa độc lập/không gọi JWT API | Không | Project Razor frontend + HTTP client/DTO/BFF design theo contract, không viết lại Backend |
| INT06 | P1 | ETA/return/no-buy UI chưa nghiệm thu; II.3.3/5.1/5.5/6.2 | Chủ yếu không; VNPAY có blocker riêng | Port và kiểm bằng API thật; giữ trạng thái PARTIAL đến có bằng chứng |
| INT07 | P1 trước deploy | HTTP guard, AllowedHosts localhost, LocalDB, media/DP persistence chưa cấu hình cloud | Không | Docker/env/TLS/network/volume và test recreate trước deploy |
| INT08 | P1 trước nghiệm thu thanh toán | I.5.3/II.5.4 gateway thật chưa kiểm chứng | Không | Cấu hình riêng và IPN công khai; không dùng mock để nâng PASS |
| INT09 | P1 trước AI deploy | AI ZIP có nhưng runtime/images/launcher/preparer compatibility chưa xác minh | **Có** | Giao boundary findings cho chủ AI; không tự patch/build/upgrade |
| INT10 | P2 | Regex phone9–11 khác contract; minRating/sort/admin filters khác API | Không | Không nhận backend change tự động; map supported controls, tách quyết định chức năng phụ hoặc additive contract riêng |
| INT11 | P2 | Linux CI smoke orchestration phụ thuộc Windows | Không với commerce | Chuyển harness/DB/cert riêng, giữ assertion; xác minh Linux trước dùng deploy gate |
| INT12 | P3 | Coupon/dashboard mở rộng, React mẫu, multi-instance/cloud nâng cao | Không bắt buộc | Hoãn ngoài chức năng đăng ký; không kéo scope demo |

P0 ở đây là **rủi ro của bản ghép được đề xuất**, không kết luận implementation L hiện tại vừa bị regression. Audit không thực hiện merge để tái tạo các lỗi trên working tree.

## 10. Thứ tự task tiếp theo và tiêu chí qua cổng

1. **Checkpoint Backend khi được cho phép.** Cached diff đúng phạm vi, đủ untracked source, không secret/artifacts/reports ngoài ý định; lưu SHA. Không cần đợi Docker/AI để checkpoint.
2. **Duyệt integration branch/UI hunks.** Port assets/markup, giữ N01/N02 và moderation; audit cả Dashboard/phone/tests/Program auto-merge. Chưa mở Dashboard với permission thiếu. Backend API contract không đổi trừ quyết định riêng có bằng chứng cần thiết.
3. **Tạo frontend project và API boundary.** Frontend build/run riêng; không reference Core/EF/business service; cấu hình API URL rõ. Giữ root fallback; exclude project mới khỏi compile glob của fallback.
4. **Authentication và cart adapter trước flow khác.** JWT login/auth-me permissions, refresh rotation/revocation/logout, per-visitor guest cookie, explicit reviewToken acknowledge, 204/ProblemDetails/409, quote/idempotency. Kiểm bằng API thật và nhiều visitor, không dùng mock store.
5. **Port55 chức năng, tập trung phần còn thiếu.** Catalog/cover→COD order/staff completion→review/comment/report/moderation; UI ETA/không hiện mua/address confirmation/return. Chạy lại224/49/32 baseline giữ nghiệp vụ và thêm integration checks, không coi endpoint tồn tại là nghiệm thu UI.
6. **Nghiệm thu VNPAY và AI độc lập khi có điều kiện.** VNPAY merchant/callback/gateway thật; chủ AI cung cấp runtime/production contract đã kiểm, giữ ZIP/dependency/source nguyên bản. E2E mới cập nhật55 matrix/PASS theo bằng chứng.
7. **Docker sau boundary ổn định.** Root-context Dockerfile, .dockerignore, env/secrets, SQL TCP bản sao, media+keys, TLS/proxy/AllowedHosts/health; recreate container và kiểm ticket/reviewToken chưa hết hạn vẫn dùng được, dữ liệu không mất. Không làm Docker trước để che monolith chưa tách.
8. **CI trước CD.** Linux build/checks, SQL disposable smoke/cert/fingerprint tương đương; AI pipeline riêng. Image SHA tags và contract gate.
9. **AWS demo sau khi local containers đạt.** Chọn budget/sizing/domain/topology, backup/restore, rồi mới xin phép tạo tài nguyên/pipeline/deploy. Đo rollback image và persistence; mở rộng RDS/multi-instance sau nếu cần.

Thông tin còn cần từ nhóm trước các task phụ thuộc: bản AI artifact/launcher được chủ AI chấp nhận và cách deploy/health/secrets; quyết định có giữ dashboard/filter ngoài đăng ký; merchant/callback VNPAY; xác nhận giảng viên HTTPS/TLS hay payload encryption; budget/domain/AWS region và nơi host AI. Không cần các thông tin này để bảo toàn/checkpoint Backend hoặc audit source vừa xong.

## Phụ lục —69 file trong incoming commit

Danh sách A/M nguyên văn được ghi phía dưới từ git diff HEAD→bf34968, không dựa vào tên commit để suy đoán phạm vi. Mỗi path thuộc commit cố định nêu ở đầu; không phải danh sách file đã merge vào local.

| Git | Path trong commit incoming |
|---|---|
| M | `DEMO.md` |
| M | `Pages/Account/Profile.cshtml` |
| M | `Pages/Account/Register.cshtml` |
| M | `Pages/Account/Register.cshtml.cs` |
| M | `Pages/Admin/Accounts/Index.cshtml` |
| M | `Pages/Admin/Books/Create.cshtml` |
| M | `Pages/Admin/Books/Edit.cshtml` |
| M | `Pages/Admin/Books/Edit.cshtml.cs` |
| M | `Pages/Admin/Books/Index.cshtml` |
| M | `Pages/Admin/Books/Index.cshtml.cs` |
| A | `Pages/Admin/Books/_BookRows.cshtml` |
| M | `Pages/Admin/Categories/Index.cshtml` |
| A | `Pages/Admin/Dashboard/Index.cshtml` |
| A | `Pages/Admin/Dashboard/Index.cshtml.cs` |
| M | `Pages/Admin/DiscountCodes/Index.cshtml` |
| M | `Pages/Admin/DiscountCodes/Index.cshtml.cs` |
| A | `Pages/Admin/Index.cshtml` |
| A | `Pages/Admin/Index.cshtml.cs` |
| M | `Pages/Admin/Orders/Index.cshtml` |
| M | `Pages/Admin/Partners/Index.cshtml` |
| M | `Pages/Books/Details.cshtml` |
| M | `Pages/Books/Details.cshtml.cs` |
| M | `Pages/Books/Index.cshtml` |
| M | `Pages/Books/Index.cshtml.cs` |
| M | `Pages/Cart.cshtml` |
| M | `Pages/Checkout.cshtml` |
| M | `Pages/Index.cshtml` |
| M | `Pages/Index.cshtml.cs` |
| M | `Pages/Moderation/Queue.cshtml` |
| M | `Pages/Moderation/Queue.cshtml.cs` |
| M | `Pages/Orders/Index.cshtml` |
| M | `Pages/Shared/_BookCard.cshtml` |
| A | `Pages/Shared/_BookPagination.cshtml` |
| A | `Pages/Shared/_CheckoutSteps.cshtml` |
| M | `Pages/Shared/_Layout.cshtml` |
| A | `Pages/Shared/_SiteAccountMenu.cshtml` |
| A | `Pages/Shared/_UiIcon.cshtml` |
| M | `Program.cs` |
| M | `Services/CheckoutInput.cs` |
| M | `Services/ProfileService.cs` |
| M | `Tests/Program.cs` |
| M | `docs/NODETRAIL.md` |
| A | `integrations/nodetrail/NodeTrail-source.zip` |
| M | `wwwroot/css/site.css` |
| M | `wwwroot/css/ui.css` |
| A | `wwwroot/images/admin-reading-desk.png` |
| M | `wwwroot/images/books/clean-code.jpg` |
| M | `wwwroot/images/books/dac-nhan-tam.jpg` |
| M | `wwwroot/images/books/de-men-phieu-luu-ky.jpg` |
| M | `wwwroot/images/books/mat-biec.jpg` |
| M | `wwwroot/images/books/nha-gia-kim.jpg` |
| M | `wwwroot/images/books/rung-na-uy.jpg` |
| M | `wwwroot/images/books/tam-ly-hoc-ve-tien.jpg` |
| A | `wwwroot/images/books/upload-0641d6a226514b21b711a87935d29767.jpg` |
| A | `wwwroot/images/books/upload-3fcf4b07797646fdb7720b9250ca7f4e.jpg` |
| A | `wwwroot/images/books/upload-47cc84be15004971a806508bec3ba408.jpg` |
| A | `wwwroot/images/books/upload-604963e73aa84a45af2f8ff7cf0e6d1e.jpg` |
| A | `wwwroot/images/books/upload-62e4be53bce44b3db8597f2d4b3f53f7.jpg` |
| A | `wwwroot/images/books/upload-aaf618118c6b4a3b92643382e5106305.jpg` |
| A | `wwwroot/images/books/upload-dbfcc7014bfb42dda2d9ade5a7203e13.jpg` |
| A | `wwwroot/images/books/upload-df2986d21fdf4cbb9122d63dc13134eb.jpg` |
| A | `wwwroot/images/books/upload-e538050d2f4642ca8d741c06d0545bec.jpg` |
| M | `wwwroot/images/books/ve-di-tuoi-tho.jpg` |
| A | `wwwroot/images/interface.svg` |
| A | `wwwroot/images/reading-room-garden.jpg` |
| A | `wwwroot/images/reading-room-rain.jpg` |
| A | `wwwroot/images/reading-room-weekend.jpg` |
| A | `wwwroot/images/reading-room.jpg` |
| M | `wwwroot/js/site.js` |


### Kiểm tra bảo toàn cuối lượt

So SHA-256 đủ **598 file tồn tại đầu audit**: không file nào đổi hoặc mất, bao gồm source Backend/remediation, API contract/OpenAPI, tài liệu Word đăng ký, báo cáo/slides và source/adapter AI local. Branch/HEAD giữ nguyên, index không có file staged. Working tree chỉ thêm tài liệu audit này ngoài các thay đổi local đã có; artifact đọc/so sánh nằm trong thư mục Git ignore. Remote refs được cập nhật bởi fetch như đã cho phép; không đồng nghĩa local đã đồng bộ main. Không có kết quả build/runtime/DB/cloud mới được suy ra từ thao tác này.
