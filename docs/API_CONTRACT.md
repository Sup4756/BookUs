# API contract sơ bộ — BookUs v1

Ngày 21/12/2026, cập nhật sau sửa N01–N06. Contract dựa trên Backend hiện có, chưa giả định framework/frontend/AI của teammate. [OpenAPI export](openapi/bookus-api-v1.json) chứa route, request/response schema và Bearer metadata. Các projection chính được mô tả bằng response DTO trong `Backend/Contracts/Responses.cs` và đối chiếu với response chạy thật. Xem [báo cáo sửa lỗi](BACKEND_REMEDIATION_REPORT.md) để biết phạm vi kiểm chứng.

Base development: `https://localhost:7286`. JSON camelCase, ngoại lệ IPN là `RspCode`/`Message` đúng protocol. DateTime UTC có hậu tố `Z`; tiền là VND decimal, không làm tròn bằng float phía client. ID sách/danh mục/tác giả/NXB là int; đơn/review/comment/report/địa chỉ là long; user/role là Identity string ID.

## Quy ước chung

- Public chỉ các action ghi public dưới đây; phần còn lại cần `Authorization: Bearer <accessToken>`.
- 400: dữ liệu đầu vào/validation không hợp lệ. 401: thiếu/sai/hết hạn token, session bị thu hồi hoặc user bị khóa. 403: token hợp lệ nhưng thiếu quyền/ownership ở service. Một số tài nguyên owner-only trả 404 để tránh lộ sự tồn tại. 409: version cũ, trạng thái đơn/thanh toán xung đột, giỏ cần rà soát, dữ liệu trùng hoặc write conflict. 500 trả thông báo chung, không trả SQL/stack trace/secret.
- Lỗi dùng `application/problem+json`: `{type:"about:blank",title,status,instance,code,traceId}`; model binding/validation có `errors:{field:[message]}`; lỗi giỏ có thể có `items` mô tả từng sách. `instance` chỉ chứa path, không chứa query nhạy cảm. 404 route không tồn tại, 405, 413 và 415 cũng dùng envelope này. IPN VNPAY giữ protocol riêng. Dùng `status`/`code`, không phân nhánh theo câu tiếng Việt. Mutation thường trả 204 không body.
- Các danh sách catalog/user/order/payment phân trang. Catalog hỗ trợ `page=1&pageSize=20` (size 1–100), các queue khác size cố định 20; audit 50. Tất cả API phân trang yêu cầu `page>=1` và offset `(page-1)*pageSize <= 2147483647`, tính bằng long trước khi chuyển int. Sai biên trả 400/`invalid_pagination`, không clamp âm/0 và không trả 500 do overflow. Trang hợp lệ vượt tổng trả danh sách rỗng. Razor dự phòng giữ quy tắc clamp theo tổng trang hiện có. Frontend giữ query/filter khi chuyển trang. Report/refund/cancellation có giới hạn theo service; không suy đoán `items` khi endpoint trả array.
- `version` role là Identity concurrency stamp string; `version` đơn/report là int. Khi xung đột, GET dữ liệu mới trước khi người dùng quyết định gửi lại. Không tự lặp mutation mù.
- API không nhận userId hoặc giá client để xác định chủ giỏ, chủ đơn, số tiền thanh toán hay quyền hiệu lực.

## Tài khoản và hồ sơ

| Method /api/... | Request chính | Response / điều kiện |
|---|---|---|
| POST auth/register (public) | `email,password,confirmPassword` | 201 `{id,email}`; chỉ Customer, bỏ qua field roles lạ; password 12–128, đủ nhóm ký tự Identity; email duy nhất |
| POST auth/login (public) | `email,password` | 200 `{accessToken,refreshToken,expiresAt,tokenType:"Bearer"}`; sai thông tin trả 401, có Identity lockout |
| POST auth/refresh (public) | `refreshToken` | TokenResponse mới; refresh cũ mất hiệu lực, dùng lại thu hồi cả session |
| POST auth/logout?all=false | không body | 204; thu hồi session hiện tại, `all=true` thu hồi tất cả API sessions của chủ token |
| GET auth/me | — | `{id,email,roles:[name],permissions:[code]}`, không passwordHash/stamp/token DB |
| GET profile | — | `{id,email,phone,displayName,addresses:[{id,receiverName,receiverPhone,address,isDefault}]}` của chính mình |
| PUT profile | `displayName,email,phone?` | 204; tên 1–100, email hợp lệ/duy nhất, phone ≤30 |
| POST profile/addresses | `receiverName,receiverPhone,address,isDefault` | 204; tên ≤100, phone ≤30, địa chỉ ≤1000; GET profile lấy ID mới |
| PUT/DELETE profile/addresses/{id} | PUT như POST | 204; bắt buộc owner, giữ một địa chỉ mặc định theo service |

Refresh qua body là phần backend độc lập; chưa chốt cách browser lưu token/cookie/BFF. Auth response no-store. Không lưu token thật vào `.http` đã commit hoặc localStorage theo giả định chưa được thống nhất.

## Catalog public

| Method /api/... | Query / response |
|---|---|
| GET books | `q,categoryId,authorId,publisherId,minPrice,maxPrice,inStock,sort,page,pageSize`; sort `priceAsc/priceDesc/rating`, mặc định mới nhất; `{page,pageSize,total,items}` |
| GET books/{id} | `{id,title,isbn,sku,description,coverImageUrl,originalPrice,salePrice,stockQuantity,pages,publishYear,publisherId,publisher,averageRating,reviewCount,authors,categories}` |
| GET categories | array `{id,name,parentCategoryId}` |
| GET authors | array `{id,fullName,bio}` |
| GET publishers | array `{id,name}` |
| GET books/{id}/reviews?page=1 | `{total,bookLikes,bookLiked,items:[{id,userId,rating,content,createdAt,verifiedPurchase,displayName,likes,liked}],comments:[{id,reviewId,userId,parentCommentId,replyToUserId,content,createdAt,displayName,likes,liked}]}`; `liked` là trạng thái của người đang đăng nhập, false với guest |

Global query filter loại sách ẩn/ngừng bán. Chi tiết không khả dụng trả 404. Review/comment ẩn/xóa không nằm trong public result; reply của parent bị ẩn cũng không hiển thị. `stockQuantity=0` còn có thể hiển thị để báo hết hàng, server từ chối mua. URL ảnh resolve theo API origin. Không có field HTML tin cậy: phía UI render nội dung như text.

## Giỏ hàng, checkout, đơn của khách

| Method /api/... | Input / output chính |
|---|---|
| GET cart (public) | `{id,items:[{bookId,title,quantity,unitPrice,lastSeenUnitPrice,stock,lastSeenStockQuantity,priceChanged,stockChanged,observationMissing,available}],subtotal,needsAcknowledgement,reviewToken}` |
| PUT cart/items (public) | `{bookId,quantity,add:false}`; quantity 0 xóa dòng; add=true tăng thêm; 204 |
| DELETE cart/items/{bookId} (public) | 204 |
| POST cart/acknowledge (public) | **Body bắt buộc** `{reviewToken}` lấy từ GET cart vừa hiển thị; 204 khi snapshot còn khớp. Thiếu/sai token 400; snapshot hết hạn hoặc giỏ thay đổi 409/`cart_review_stale` |
| POST checkout/quote | `{usedPoints:0,discountCode:null}` hoặc `{}`; trả `{ticket,subtotal,shippingFee,pointDiscount,couponDiscount,total,eta:{minDays,maxDays}}` |
| POST orders | `{receiverName,receiverPhone,receiverEmail?,address,note?,method:"COD" hoặc "VNPAY",ticket,usedPoints:0,discountCode:null}`; trả `{id,code,orderStatus,paymentStatus,totalAmount,version,estimatedDeliveryFromUtc,estimatedDeliveryToUtc}` |
| GET orders?page=1 | `{total,items:[{id,code,orderStatus,paymentStatus,paymentMethod,totalAmount,createdAt,version,estimatedDeliveryFromUtc,estimatedDeliveryToUtc}]}` chỉ chủ sở hữu |
| GET orders/{id} | `{order,history,cancellationRequests,transactions,refunds}`; order gồm item snapshot, người nhận/địa chỉ đã chốt, tiền và ETA; không lấy địa chỉ live thay snapshot |
| POST orders/{id}/cancellation-requests | `{reason}` tối đa 500; 204, chỉ chủ đơn và Pending |
| POST orders/{id}/payment | không body; `{paymentUrl}` redirect đến VNPAY; chỉ chủ đơn đủ điều kiện |

Giỏ guest dùng cookie do server phát (`HttpOnly`, HTTPS); API client cần giữ cookie jar. Khi đăng nhập, service gộp giỏ theo cơ chế cũ. Cross-origin browser/cookie integration phải audit cùng source UI trước khi chọn CORS/SameSite; chưa có cam kết cấu hình frontend.

Khi giá/tồn đổi: GET cart, hiển thị cảnh báo, khách chỉnh số lượng nếu cần, GET lại snapshot vừa hiển thị rồi **khách chủ động xác nhận**, POST acknowledge với `reviewToken`, sau đó quote mới. Đổi số lượng không tự ghi nhận giá/tồn mới. Token rà soát được DataProtection bảo vệ, gắn giỏ/user hoặc guest, số lượng, giá, tồn và trạng thái bán; hết hạn sau 15 phút. Không tự acknowledge thay khách. Gộp giỏ giữ cảnh báo; observation cũ null được thể hiện bằng `observationMissing=true`, không tự coi đã chấp nhận (`priceChanged/stockChanged` chỉ true khi có mốc cũ khác hiện tại).

Quote không tạo đơn; ticket gắn user, giỏ, giá, **tồn kho** và nonce, hiệu lực hai giờ. POST orders kiểm lại observation và snapshot ticket trong transaction, trừ kho có điều kiện, lưu snapshot. Thay đổi sau acknowledge hoặc sau quote vẫn bị chặn. Re-acknowledge không làm ticket cũ hợp lệ trở lại: phải quote mới. Ticket chưa tạo đơn từ phiên bản cũ thiếu stock cũng cần quote lại. Retry ticket đã tạo đơn với cùng payload vẫn trả cùng đơn, không trừ kho lần hai; đổi payload trả 409/`checkout_reused`. `total` client thêm vào bị bỏ qua.

Lỗi checkout không tạo đơn một phần. Khi có sách không khả dụng, response 409 gồm `items:[{bookId,title,reasons,quantity,currentUnitPrice,currentStock,observedUnitPrice,observedStock}]`, đủ để UI đánh dấu sách cần sửa theo II.5.6. `reasons` gồm `price_changed`, `stock_changed`, `observation_missing`, `not_for_sale`, `insufficient_stock`; so ticket có thể trả `checkout_changed` hoặc `removed_from_cart`. Mã lỗi chính: `cart_review_required`, `cart_review_stale`, `cart_unavailable`, `checkout_changed`. Tổng tiền/tồn luôn được server xác minh.

Không dùng mã/điểm: `total = Σ(salePrice × quantity) + shippingFee`. Hệ thống vẫn giữ các chức năng điểm/coupon cũ nhưng không bắt buộc sử dụng.

## API quản trị: permission và vai trò

| Permission | Nghiệp vụ |
|---|---|
| Account.Manage | Tìm/xem tài khoản, khóa/mở và account audit |
| Role.Manage | Role/permission/membership và security audit |
| Purchase.Create | Giỏ hàng của tài khoản, checkout/đặt đơn và khởi tạo thanh toán; guest vẫn có giỏ trước đăng nhập |
| Catalog.Manage | Nội dung sách, bìa, danh mục, tác giả, NXB |
| Inventory.Adjust | Điều chỉnh tồn và xem lịch sử điều chỉnh |
| Order.Read | Hàng đợi và chi tiết đơn của nhân viên |
| Order.Process | Chuyển đơn Preparing/Shipping/Completed |
| Order.Cancel | Hủy hoặc xử lý yêu cầu hủy |
| Payment.Read | Tra cứu giao dịch |
| Refund.Resolve | Xem/ghi nhận xử lý case hoàn tiền |
| Report.ReadQueue | Xem queue/detail báo cáo |
| Report.Handle | Xử lý báo cáo Pending |
| Report.HandleEscalated | Xử lý báo cáo đã chuyển cấp |

Role mặc định: Customer có Purchase.Create; Staff có nhóm order/payment/refund; Moderator có ReadQueue/Handle; Admin có các quyền quản trị còn lại và xử lý báo cáo chuyển cấp, **không có Purchase.Create mặc định**. Role tùy chỉnh vẫn có thể được cấp/thu hồi quyền mua. Permission hợp theo union các role; không có deny cứng theo tên role. Không có API tạo permission code tùy ý: danh sách nghiệp vụ cố định, role và tập quyền của role thay đổi được không cần code.

Database hiện có cần áp dụng migration `20261224230000_CustomerPurchasePermission`: chỉ thêm claim mặc định cho Customer, không đổi schema hay dữ liệu tài khoản/đơn; database mới được seed mặc định theo permission mới. Startup thường vẫn không tự migrate/seed. Claim đã thu hồi sau khi migration chạy không bị startup cấp lại.

Đăng ký trùng email trả HTTP400 `code=email_exists`, `title=Đã tồn tại tài khoản gắn với email này`.

| Method /api/admin/... | Permission | Input / output |
|---|---|---|
| GET permissions | Role.Manage | array permission code |
| GET roles; GET roles/{id} | Role.Manage | RoleDto `{id,name,version,isSystem,permissions}` (array khi GET list) |
| POST roles | Role.Manage | `{name,permissions:[],reason}` → `{id,name,version}` |
| PUT roles/{id} | Role.Manage | `{name,permissions:[],reason,version}` → `{id,name,version}` |
| DELETE roles/{id} | Role.Manage | JSON body `{reason,version}` → 204 |
| PUT users/{id}/roles | Role.Manage | `{roles:["Customer","RoleName"],reason}` → 204; thay toàn bộ, `[]` thu hồi hết nếu không vi phạm admin cuối |
| GET users?q=&page=1; GET users/{id} | Account.Manage | list `{page,pageSize,total,items:[{id,email,isLocked}]}`; detail `{user,roles}` |
| PUT users/{id}/lock | Account.Manage | `{locked:true/false,reason}` → 204 |
| GET account-audit?userId=&page=1 | Account.Manage | array audit account cũ, role/locked trước và sau |
| GET security-audit?page=1 | Role.Manage | array actor/action/target/reason/details/time; không có credential |

Name role 1–100, permission thuộc catalog, reason 1–500. Không đổi tên/xóa role hệ thống; không xóa role còn membership. Guard quản trị cuối và audit cùng transaction serializable; thất bại rollback thay đổi. Permission role cập nhật có hiệu lực ngay; thay membership/lock làm JWT hiện tại mất hiệu lực (401), yêu cầu login lại.

## API quản lý catalog và tồn

| Method /api/admin/... | Permission | Input / output |
|---|---|---|
| GET books?q=&page=1; GET books/{id} | Catalog.Manage **hoặc** Inventory.Adjust | bao gồm sách ẩn/ngừng bán; detail gồm trường editable và selectedAuthorIds/selectedCategoryIds; không cấp quyền sửa metadata |
| POST books | Catalog.Manage | BookWriteInput → `{id,sku}` |
| PUT books/{id} | Catalog.Manage | BookWriteInput → 204; không ghi đè tồn hoặc SKU bằng form sửa |
| PUT books/{id}/visibility | Catalog.Manage | `{isDeleted,isForSale}` → 204; soft hide, không xóa lịch sử |
| POST books/{id}/cover | Catalog.Manage | multipart `file` JPG/JPEG/PNG/WebP ≤5MB, kiểm header/extension, tên server tạo; `{coverImageUrl}` |
| GET/POST books/{id}/inventory | Inventory.Adjust | GET array lịch sử; POST `{delta,reason}` → 204, kiểm tồn không âm |
| POST/PUT categories[/{id}] | Catalog.Manage | `{name,parentCategoryId?}` → 204; chống vòng cây/trùng tên cùng cấp |
| DELETE categories/{id} | Catalog.Manage | 204, từ chối nếu còn sách/con liên kết |
| POST/PUT partners/{kind}[/{id}] | Catalog.Manage | kind=`authors`/`publishers`; `{name,bio?}` → 204 |
| DELETE partners/{kind}/{id} | Catalog.Manage | 204; từ chối khi còn liên kết sách |

BookWriteInput: `title` 1–500; `isbn?` ISBN-13 hợp lệ duy nhất; `description?` ≤5000; `coverImageUrl?` qua CoverPath validator; `originalPrice` 1000..100000000; `salePrice` 0..100000000 và ≤originalPrice; `stockQuantity` 0..1000000 chỉ tạo; `pages?` 1..10000; `publishYear?` 1800..2100; `publisherId?`; `selectedAuthorIds:[]`, `selectedCategoryIds:[]` tồn tại; `authorNames?` tùy chọn theo helper hiện có; `isDeleted=false`, `isForSale=true`. SKU sinh server và immutable; sửa tồn qua inventory endpoint. Không tạo image CDN/AI mới trong lượt này.

## Nhân viên: đơn, giao dịch, hoàn tiền

| Method /api/admin/... | Permission | Input / output |
|---|---|---|
| GET orders?q=&status=&date=&page=1 | Order.Read | q tìm mã, date ngày UTC; `{total,items}` |
| GET orders/{id} | Order.Read | detail giống shape order khách nhưng có quyền nghiệp vụ đọc mọi đơn |
| POST orders/{id}/status | Order.Process | `{version,next,confirmCod:false,reason?}` → 204 |
| POST orders/{id}/cancel | Order.Cancel | `{version,reason}` → 204; next không dùng, server buộc Cancelled |
| GET cancellation-requests?status=Pending | Order.Cancel | array tối đa 100 |
| POST cancellation-requests/{id}/decision | Order.Cancel | `{accept,reason}` → 204 |
| GET payments?q=&method=&status=&date=&page=1 | Payment.Read | `{total,items}`; q mã đơn hoặc merchant reference, không thông tin thẻ |
| GET refunds | Refund.Resolve | array tối đa 100, case/amount/status/reference/note |
| POST refunds/{id}/resolve | Refund.Resolve | `{reference,note}` → 204; ghi nhận nhân viên đã xử lý, không gọi bank refund API |

OrderStatus: `Pending -> Preparing -> Shipping -> Completed`; `Cancelled` chỉ trước Shipping. VNPAY chưa Paid không Preparing. COD chỉ Completed khi `confirmCod=true`, lưu receipt một lần. Callback/thu trùng tạo case hoàn tiền theo nghiệp vụ có sẵn; không biến đơn đã hủy thành đã giao. Version stale bị từ chối; GET lại.

## Cộng đồng, báo cáo và kiểm duyệt

| Method /api/... | Điều kiện / body |
|---|---|
| GET books/{id}/review | own review kể cả hidden/deleted để edit; 404 nếu chưa có |
| PUT books/{id}/review | `{rating:1..5,content}` 1–5000; account có Completed order chứa sách; một review/user/book |
| DELETE books/{id}/review | chỉ chính chủ; soft delete và tính lại rating |
| PUT books/{id}/likes/{kind}/{targetId} | kind=`review`/`comment`; `{liked:true/false}`, idempotent, không like nội dung hidden |
| POST books/{id}/comments | `{reviewId,replyToCommentId?,content}` 1–2000; service chuẩn hóa reply một cấp |
| PUT books/{id}/comments/{commentId} | `{content}`, owner, không tự bỏ moderation hide |
| DELETE books/{id}/comments/{commentId} | owner, soft delete |
| POST reports | `{bookId,kind:"review"/"comment",targetId,reasonCode,description?}`; reasonCode `Spam/Abuse/Hate/Spoiler/Other`, description ≤1000 |
| GET reports | array tối đa 100 báo cáo của chính người gửi: `{id,reporterUserId,reviewId,commentId,reasonCode,description,status,assignedToUserId,createdAt,resolvedAt,version}`. `reasonCode/description` là **lý do người dùng gửi**; `status/resolvedAt` là kết quả/thời gian xử lý. Response này không có `targetType` hoặc lý do quyết định của moderator; xác định loại target bằng reviewId/commentId khác null |
| GET moderation/reports?status=&kind= | Report.ReadQueue; array queue của service |
| GET moderation/reports/{id} | Report.ReadQueue; `{report,review,comment,actions}` |
| POST moderation/reports/{id}/decision | Report.ReadQueue **và** Handle/HandleEscalated theo trạng thái; `{version,action,reason}`, action `close/hide/delete/escalate`, reason 1–1000 |

Tự báo cáo bình luận của chính mình bị từ chối HTTP400 `self_report_not_allowed`; người khác vẫn báo cáo nội dung hiển thị được. Reply luôn quy về comment gốc, tối đa một cấp.

Khởi tạo thanh toán mới khi có yêu cầu hủy Pending trả HTTP409 `cancellation_pending`, không tạo transaction mới. Sau khi yêu cầu hủy bị từ chối, có thể thanh toán nếu các điều kiện khác còn đạt. IPN của giao dịch đã khởi tạo vẫn được xử lý theo chữ ký/số tiền/trạng thái hiện có, không bị chặn bởi quyền mua hay yêu cầu hủy.

Các mutation cộng đồng trả 204. Submit report không tự ẩn nội dung. Author sửa review hidden không làm nội dung hiện lại. ReviewCount/AverageRating loại review hidden/deleted.

Lý do moderator xử lý nằm trong `actions[].reason` của GET moderation/reports/{id}, cần Report.ReadQueue. Không dùng lý do người gửi để thay thế lý do xử lý; không tự bổ sung dữ liệu quản trị vào GET reports.

## Thay đổi contract cần phía Frontend chú ý

- Breaking: POST cart/acknowledge bắt buộc body `{reviewToken}`; client cũ POST rỗng phải cập nhật.
- Breaking: các lỗi stale order/role/moderation dùng 409/`stale_version`; lỗi chuyển trạng thái và giỏ thay đổi cũng dùng 409 thay 400. Validation vẫn 400. Client cần xử lý 409 bằng tải lại/rà soát, không retry mù.
- Lỗi được chuẩn hóa ProblemDetails, thêm `type/instance/code`; validation `errors`, checkout `items` có schema rõ ràng. Route và shape thành công cũ được giữ, chỉ bổ sung trường giỏ nêu trên.
- Ticket chưa tạo đơn cấp bởi bản cũ cần quote mới; ticket đã tạo đơn vẫn giữ retry idempotent.
- N05 chỉ sửa tài liệu GET reports cho khớp dữ liệu hiện có, không thêm field hoặc đổi nghiệp vụ.
- Razor dự phòng và API cùng tra permission DB hiện tại: role tùy chỉnh truy cập nghiệp vụ theo quyền. Tên role hệ thống chỉ còn cho tương thích mặc định/quy tắc quản lý role.

## Callback riêng của VNPAY

`GET /api/payments/vnpay/ipn?...`: public, query theo protocol VNPAY, phải xác minh chữ ký/reference/merchant/amount. Từ chối duplicate query keys. HTTP 200 body **`{"RspCode":"00","Message":"Confirm received"}`** cho nhận kết quả; duplicate `02`, sai signature `97`, amount `04`, lỗi retry `99`, các trường hợp khác theo service. Không gửi JWT cho gateway; không được biến endpoint này thành route chỉ auth.

`GET /api/payments/vnpay/return?...`: xác minh kết quả trình duyệt, trả `{verified:true,message}`; **không ghi Paid**, không lộ id/địa chỉ/owner. Frontend lấy lại own order bằng JWT sau đó. Mapping điều hướng về frontend phải đối chiếu source mới. Chưa nghiệm thu gateway thật.

## Phải audit khi nhận UI/AI

Đối chiếu field/name/enum/response projection, cookie guest cart và địa chỉ ảnh; chiến lược token refresh và revocation; CORS/origin/TLS; error handling/version/idempotency; UI báo giá/tồn và xác nhận checkout; callback navigation. AI phải gọi API bằng danh tính/quyền hợp lệ, không giữ connection string/merchant/signing key phía browser, không ghi SQL trực tiếp để vượt service. Chưa thể kết luận tương thích hoặc hoàn thành full-stack khi source chưa có.
