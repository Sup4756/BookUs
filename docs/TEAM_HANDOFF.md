# Prompt bàn giao cho team BookUs

Cập nhật 15/12/2026: bản bàn giao cùng lịch sử trao đổi `ProjectContext/Response.md` được đồng bộ lên cả `Thinh` và `master` theo yêu cầu người dùng. Nhánh `Thinh` vẫn là nền làm việc được chọn trong prompt bên dưới; không nhầm các nhận định lịch sử trong Response với hiện trạng.

Bản nguồn: nhánh **Thinh** của https://github.com/Sup4756/BookUs. Nhánh này đã tích hợp main `214f3d3`, các sửa demo và UI. Đối chiếu commit thực tế bằng `git log -1`; không lấy main/master hoặc nhánh cũ làm nền rồi vô tình bỏ các sửa trên Thinh. Khi cập nhật máy có thay đổi riêng, kiểm tra `git status` và bảo toàn chúng trước khi pull; không dùng reset/clean để ép đồng bộ.

Sao chép prompt dưới đây cho người hoặc agent nhận bàn giao:

```text
Bạn tiếp nhận project môn học BookUs (.NET 10, Razor Pages + Service + API, ASP.NET Core Identity, SQL Server LocalDB). Nguồn hiện hành là nhánh Thinh trên https://github.com/Sup4756/BookUs.

Mục tiêu: giúp team hoàn thiện báo cáo đúng bản demo hiện tại; nếu phát hiện lỗi thật làm cản demo thì xác minh và sửa gọn, giữ nghiệp vụ đã chốt. Ưu tiên có bản demo ổn định, không mở rộng scope hoặc thay kiến trúc.

Trước khi làm, kiểm tra nhánh/commit và trạng thái local, đọc AGENTS.md cùng các skill áp dụng. Sau đó đọc BOOKUS_HANDOFF.md ở root, các cập nhật mới nhất trong ProjectContext/Handoff/BOOKUS_HANDOFF.md, DEMO.md, docs/UI_REVIEW.md, docs/BRANCH_ALIGNMENT.md và TEST_BACKLOG.md. Những mục lịch sử bên dưới handoff có thể đã lỗi thời; dùng source và ứng dụng đang chạy để xác minh.

Nguồn báo cáo:
- ProjectContext/BaoCao/Khung_Bao_Cao_LTDOTNET_2026_hoanchinh.docx là khung cần đối chiếu. Báo cáo ClothesStore chỉ tham khảo bố cục, không sao chép nghiệp vụ.
- ProjectContext/Nhóm 7 Danh Sách Đăng Ký Chức Năng.docx là bản đăng ký đã nộp: không sửa. Đối chiếu thêm bản đặc tả Dac_ta_he_thong_ban_sach_va_cong_dong_doc_sach (2).docx và các quyết định mới nhất trong handoff.
- ProjectContext/Unconfirmed và PDF Studocu chỉ là tài liệu tham khảo, không lấn át yêu cầu đã chốt. Khi nguồn mâu thuẫn, ghi rõ thay vì tự thêm tính năng.

Các quyết định phải giữ:
- Bốn vai trò Customer/Staff/Moderator/Admin. Staff/Moderator/Admin vẫn dùng được cửa hàng và chức năng cá nhân; quyền nghiệp vụ kiểm tra ở backend. Admin gán vai trò; không có trình sửa quyền động.
- Guest xem nội dung công khai. Hồ sơ của tôi là thông tin riêng của người đăng nhập; Trang độc giả là trang công khai của một user. Reading List riêng tư chỉ chủ sở hữu xem, kể cả đối với Admin.
- Tủ sách là nhiều Reading List có tên, public/private; không có workflow ba trạng thái đọc riêng.
- COD là luồng demo chính; trạng thái đơn và thanh toán tách biệt. Hoàn tất COD phải xác nhận đã giao và đã thu tiền. Review chỉ sau đơn Hoàn tất có chứa sách.
- Giữ các guard chống tạo đơn lặp, điều kiện hoàn tất, thu trùng/hoàn tiền, tồn kho và điểm. Đọc service hiện hành trước khi kết luận thiếu hoặc sửa lại.
- VNPAY Sandbox thật chưa được xác minh; đang chờ merchant/secret/endpoint IPN HTTPS. Không giả lập thành công rồi ghi vào báo cáo là giao dịch Sandbox thật đã chạy.
- Tự hết hạn đơn ngoài scope. Startup bình thường không tự migrate/seed; máy mới dùng lệnh khởi tạo demo trong DEMO.md, không cần xây cơ chế nâng cấp catalog cũ cho đồ án này.
- Bìa giữ theo dữ liệu/mapping BOOK_COVER_MAPPING.csv và BOOK_COVERS.md của team; CSV không tự được import. Cần phân biệt ảnh có sẵn với việc đã xác minh nguồn/đúng ấn bản.
- Giữ font Segoe UI/Arial, phong cách nâu/kem và UI vừa hoàn thiện. Không tự gỡ Impeccable hoặc redesign toàn bộ.

Cách làm:
1. Kiểm tra môi trường và chạy theo DEMO.md. appsettings.Local.json, Accounts.txt, DB/backup và ảnh chụp kiểm tra không được đẩy kèm Git; máy mới tự cấu hình và initialize. Đơn số 12 trong ghi chú chỉ tồn tại ở máy đã demo, không phải seed bắt buộc.
2. Lập bảng ngắn: yêu cầu/chức năng → trang hoặc service → hiện trạng → minh chứng cần chụp. Rà khung báo cáo, ERD/schema và ma trận quyền với source. Mốc kiểm tra local trước bàn giao là 37 bảng ứng dụng vật lý, 27 bảng theo quy ước loại 10 bảng; phải nêu rõ cách đếm và xác minh nếu dùng trong báo cáo.
3. Hoàn thiện báo cáo trong một bản Word BookUs riêng tại ProjectContext/BaoCao, giữ file mẫu và bản đăng ký gốc. Viết các phần theo khung thực tế; ảnh minh họa lấy từ ứng dụng đang chạy, không bịa kết quả hoặc tự nhận chức năng chưa chạy. Nếu cần sửa đặc tả/ERD/ma trận vì lệch source, ghi rõ sai lệch và phần đề xuất cập nhật.
4. Nếu có lỗi cản demo, nêu bước tái hiện, sửa tại nguyên nhân, giữ kiến trúc, validation, phân quyền và dữ liệu. Không làm lại phần đã được sửa chỉ vì đọc ghi chú cũ. Không xóa DB hoặc reset dữ liệu để che lỗi.
5. Build và thao tác nhanh các màn/role chịu ảnh hưởng. Kiểm thử tự động vẫn đang hoãn; chưa có kết quả bộ test tự động cho bản UI mới. Ghi ca còn thiếu vào TEST_BACKLOG.md, không gọi smoke UI là nghiệm thu đầy đủ. Chỉ bắt đầu lượt chạy test tự động khi được giao.
6. Bàn giao lại file báo cáo, danh sách thay đổi code (nếu có), bằng chứng đã chạy và các vấn đề còn mở. Cập nhật handoff để team sau không nhầm hiện trạng. Không đưa mật khẩu riêng vào báo cáo/commit; không force-push hoặc tự deploy.

Bằng chứng đã có: Release build 0 lỗi/0 cảnh báo; đã thao tác nhanh bằng Edge trên SQL Server, mở các vai trò/màn quản trị, kiểm tra responsive đại diện và đặt COD qua UI. Đây không phải xác nhận mọi chức năng/thiết bị/đồng thời SQL Server hoặc VNPAY đều đã được kiểm thử.
```
