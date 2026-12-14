# Module 4 — Mai Văn Minh Trí (mtri), tuần 3–9

## Chức năng và trang

- `/Reading/Shelf`: tủ sách riêng, ba trạng thái Muốn đọc/Đang đọc/Đã đọc, đổi trạng thái, xóa, lọc, phân trang 12 sách. Thêm từ thẻ sách hoặc chi tiết sách.
- `/Reading/Mine?kind=review` và `?kind=quote`: nội dung của tài khoản hiện tại, trạng thái, lý do từ chối, sửa/xóa, phân trang 12 mục.
- `/Reading/Edit?kind=review&bookId=3`: tạo/sửa Review chính thức duy nhất cho User–Book. Quote dùng `kind=quote`; khi sửa truyền thêm `id`.
- `/Books/Details/3#community`: Review và Quote Card công khai, chỉ Đã duyệt/chưa xóa, phân trang riêng 10 mục mỗi loại.
- `/Admin/Content`: kiểm duyệt Review/Quote, lọc loại/trạng thái, xem toàn bộ nội dung, duyệt, từ chối có lý do, ẩn. Lưu mã người duyệt và thời gian UTC.

Nội dung dài 10–5000 ký tự sau khi trim, Review 1–5 sao; trang Quote tùy chọn, 1–100000 và không vượt số trang sách nếu có. Sửa đưa nội dung về Chờ duyệt và xóa thông tin duyệt cũ. Razor encode nội dung và lý do, không render HTML người dùng.

## Phụ thuộc hiện còn thiếu

Repo chưa có model tài khoản, đăng nhập, authentication scheme hoặc bảng đơn hàng. Vì thế **chưa thể chạy luồng thành viên/Admin bằng tài khoản thật trong bản hiện tại**. Không có đăng nhập, người dùng hay quyền Admin giả lập.

`ReadingAccess.UserId` chỉ đọc `ClaimTypes.NameIdentifier` từ principal đã xác thực; role `Admin` phải do Module 1 cấp từ server. `ReadingMemberAttribute` bảo vệ cả GET và POST của trang thành viên; thiếu tài khoản trả 401, thiếu role ở trang kiểm duyệt trả 403. Không dùng challenge vì hiện chưa có authentication scheme. Khi tích hợp Module 1, dùng middleware xác thực thật trước authorization; đối chiếu kiểu/độ dài khóa người dùng và ánh xạ helper với khóa thật. Hiện `UserId`/`ModeratorId` là khóa tham chiếu chuỗi tối đa 450 ký tự, **chưa có FK đến tài khoản vì chưa có entity đích**. Nếu Module 1 dùng int/Guid hoặc kiểu khác, sửa kiểu và migration trước khi tích hợp; không tạo bảng Users thứ hai.

Chưa có nhãn Verified Purchase. Khi Module 3 có đơn hàng, cần truy vấn tài khoản thật + BookId + đơn hoàn tất hợp lệ, loại các đơn hủy/hoàn tiền theo quy tắc nhóm. Không dựa vào form, không seed đơn mua và không chặn Review thường vì thiếu module đơn hàng.

## Cấu hình và migration (thao tác thủ công)

Không có migration Module 2 trong repo; database hiện được tạo bằng `EnsureCreated` trong seed cũ. Migration mới `20261027000100_MtriReadingContent` **chỉ bổ sung ba bảng** vào database đã có các bảng Module 2; không phải initial migration tạo toàn bộ ứng dụng.

1. Dừng ứng dụng, sao lưu database và kiểm tra đúng connection string. Không xóa/reset database. Với database trống: chạy cơ chế khởi tạo hiện có trên database mới riêng trước; model mới sẽ tạo đầy đủ schema, **không chạy lại migration tạo bảng** lên schema đã được EnsureCreated. Với database mới này, cần thống nhất baseline migration với nhóm trước khi dùng EF migrations lâu dài.
2. Database cũ phải có bảng `Books`, chưa có `BookshelfEntries`, `BookReviews`, `BookQuotes`. Nếu đã có bảng Module 4 do EnsureCreated, dừng lại để đối chiếu baseline, không áp dụng mù quáng. Nếu nhóm có migration riêng chưa push, đối chiếu lịch sử trước khi áp dụng.
3. Dùng `dotnet-ef` **9.0.4** hoặc EF Tools cùng phiên bản đã cài; không nâng package dự án. Factory `ReadingDesignTimeFactory` đọc appsettings + biến môi trường, không chạy Program/seed khi dùng tooling.

SQLite mặc định, trên database Module 2 cũ đã sao lưu:

```powershell
dotnet ef migrations script 0 20261027000100_MtriReadingContent --output mtri-sqlite.sql
# Đọc kỹ script trước khi áp dụng. Khi đúng baseline:
dotnet ef database update 20261027000100_MtriReadingContent
dotnet run --launch-profile http
```

SQL Server: đặt `UseSqlite=false` và `ConnectionStrings__DefaultConnection` trỏ đến database Module 2 đúng. Migration có kiểu cột/identity riêng cho từng provider.

```powershell
$env:UseSqlite = 'false'
# Đặt ConnectionStrings__DefaultConnection bằng cấu hình riêng của máy.
dotnet ef migrations script 0 20261027000100_MtriReadingContent --output mtri-sqlserver.sql
```

Đọc và áp dụng script SQL Server bằng công cụ quản trị trên database đã sao lưu. Snapshot được scaffold cho SQLite mặc định; không dùng `database update` SQL Server khi EF báo model khác provider, không tắt cảnh báo để bỏ qua. Khi nhóm chọn SQL Server làm provider chính, scaffold snapshot/migration tiếp theo bằng provider đó và đối chiếu SQL trước khi áp dụng. Chưa chạy kiểm chứng trên SQL Server thật.

Migration tạo FK BookId, chỉ mục duy nhất User–Book cho tủ/Review, User–SubmissionKey cho Quote, CHECK trạng thái/sao/trang. Migration đưa điểm mẫu Module 2 về 0 vì trước đó chưa có Review thật; không xóa sách hay dữ liệu danh mục. Seed sách mới cũng dùng điểm 0. Down chỉ gỡ ba bảng và đưa điểm về 0, không khôi phục các điểm giả cũ. Không chạy Down lên dữ liệu cần giữ.

Nếu chưa áp dụng migration, trang chi tiết sách vẫn mở; khu vực cộng đồng thông báo chưa sẵn sàng. Thao tác thành viên trả 503 nếu schema thiếu. Không tự migrate lúc khởi động.

## Quy tắc dữ liệu, quyền và điểm

- Mọi truy vấn sửa/xóa cá nhân lọc theo khóa tài khoản lấy từ server; đổi `id`, `bookId`, `UserId` hay role trong POST không cấp quyền.
- Review xóa mềm vẫn giữ unique User–Book; viết lại dùng bản ghi cũ và trở về Chờ duyệt. Quote có mã gửi riêng để POST lặp không tạo bản sao. Tủ sách là upsert theo User–Book.
- Mã phiên bản `Revision` là concurrency token. Bản sửa/duyệt/xóa dùng phiên bản đã xem; xung đột yêu cầu tải lại, tránh duyệt nội dung vừa bị sửa. Các form POST dùng antiforgery mặc định Razor Pages.
- Sách không tồn tại/đã xóa mềm không nhận nội dung hay tủ mới; dữ liệu cũ không hiển thị công khai. FK cascade chỉ tác động khi chức năng xóa vĩnh viễn sách sẵn có được sử dụng.
- Review sửa/xóa/đổi trạng thái và tính lại `Books.AverageRating`/`ReviewCount` nằm trong cùng giao dịch Serializable. `IBookService` dùng chung quy tắc chỉ Đã duyệt/chưa xóa. Danh sách/lọc/sắp xếp/thẻ sách Module 2 tiếp tục đọc hai trường này.

## Demo Development (có thể chạy lại)

Chỉ bật trên **database SQLite riêng có tên `bookus-module4-demo.db`**, environment Development và `Module4:EnableDemoSeed=true`. Ví dụ biến môi trường cho cửa sổ terminal demo:

```powershell
$env:ASPNETCORE_ENVIRONMENT = 'Development'
$env:UseSqlite = 'true'
$env:ConnectionStrings__SqliteConnection = 'Data Source=bookus-module4-demo.db'
$env:Module4__EnableDemoSeed = 'true'
dotnet run --launch-profile http
```

Seed hiện có tạo sách trên database demo mới. Sau khi Module 1 được tích hợp và đăng nhập bằng tài khoản thật, mở tủ sách, bấm “Chuẩn bị dữ liệu demo của tôi”. `SeedData.SeedReadingDemoAsync` thêm tối đa ba sách theo ba trạng thái, một Review và một Quote minh họa Chờ duyệt, không tạo tài khoản/mật khẩu/quyền/đơn hàng. Gọi lại không trùng; không ghi đè nội dung đã có. Không chạy khi tên database khác, Production, chưa đăng nhập hoặc chưa bật cấu hình. Không tự seed vào database đang dùng. Quote demo được ghi rõ là minh họa, không phải trích dẫn thật từ sách.

## Hướng dẫn và kịch bản nghiệm thu khi có tài khoản thật

1. Thành viên A mở danh sách/chi tiết sách, thêm vào tủ, đổi Muốn đọc → Đang đọc → Đã đọc; lọc từng trạng thái, xóa và thêm lại. Gửi lặp không tạo hai bản ghi.
2. Từ chi tiết sách viết Review 4 sao và Quote có trang; trong mục cá nhân thấy Chờ duyệt. Khách chưa thấy nội dung/điểm mới.
3. Admin vào Kiểm duyệt nội dung, chọn từng loại, mở chi tiết, duyệt. Khách tải lại chi tiết thấy Review, điểm và Quote Card.
4. A sửa Review đã duyệt: trở về Chờ duyệt, biến mất công khai và không còn tính điểm. Admin thử duyệt từ tab cũ: phải yêu cầu tải lại.
5. Admin từ chối kèm lý do; A thấy lý do, sửa/gửi lại. Admin duyệt rồi ẩn: nội dung mất khỏi công khai, điểm cập nhật lại. Quote làm tương tự.
6. A xóa nội dung: công khai không còn, Review không tính điểm. Quote/Review sách đã xóa mềm không được đăng/sửa/công khai.
7. A và B đăng nhập hai trình duyệt riêng: B lấy `id`, `bookId`, `revision` của A rồi gọi GET Edit, POST Edit/Delete/Remove. Phải 404 hoặc không thay đổi dữ liệu A; tủ Save chỉ sửa tủ B. POST thêm `UserId=A` không có tác dụng. Thử giả role bằng form: vẫn 403 ở Admin.
8. Khách gọi trực tiếp GET/POST trang cá nhân/Admin: 401 (POST thiếu CSRF có thể bị 400 trước). Thành viên thường gọi cả handler Moderate: 403. POST thiếu/sai antiforgery: 400.
9. Kiểm tra 0/6 sao, nội dung trắng/quá dài, trang âm/vượt sách, kind/status sai, BookId không tồn tại, POST lặp và hai tab đồng thời; không tạo dữ liệu sai/duyệt nhầm phiên bản.

Các kịch bản có tài khoản/Admin/đơn hàng thật chưa được chạy do phụ thuộc chưa tồn tại. Không chạy E2E, full suite, lint hay build toàn dự án trong đợt triển khai này.

## Kiểm tra đã thực hiện

- Biên dịch tối thiểu bằng target `Compile` của MSBuild (bao gồm Razor source generator), không chạy target Build toàn dự án.
- EF xác nhận model/snapshot SQLite không có thay đổi còn thiếu; sinh script cho cả SQLite và SQL Server, kiểm tra kiểu cột/identity riêng từng provider.
- Harness tạm trong `obj/`, không thêm project test: kiểm tra filter 401/403, claims không xác thực không cấp danh tính; quyền sở hữu Review/Quote/tủ; unique User–Book; CHECK số sao; chỉ điểm đã duyệt/chưa xóa; ẩn Review cuối đưa điểm về 0; concurrency token từ chối phiên bản cũ; seed mặc định bị tắt. Principal trong harness là đầu vào kiểm tra filter, không tạo tài khoản/quyền đăng nhập trong ứng dụng.
- Thực thi script migration SQLite trên database **in-memory độc lập** có baseline Books tối thiểu; không chạy trên database đang dùng. SQL Server mới kiểm tra script, chưa thực thi trên server thật.
- `git diff --check`; không commit, merge, push hoặc áp dụng migration vào database của dự án.
