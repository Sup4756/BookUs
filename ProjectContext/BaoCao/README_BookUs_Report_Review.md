# Bản báo cáo BookUs đã đối chiếu

Hai file `Báo cáo đồ án .NET – Hệ thống quản lý bán sách – Nhóm 7.docx` và `.md` đã được chỉnh theo source `5fd582b` và SQL Server `BookUs_Demo` sau migration mã giảm giá.

Giữ nguyên bìa, biên bản đánh giá, ô giảng viên/chữ ký/điểm, nội dung mục 1.1, 1.2, bảng phân công mục 1.6, các chương lớn và thiết lập định dạng gốc. Mục 2.4.4 đổi nội dung chatbot không thuộc project thành thiết kế thanh toán/kiểm duyệt, giữ vị trí và số mục.

Phần được sửa gồm công nghệ SQL Server/Identity-cookie, vai trò và quyền riêng tư, luồng sách/đơn/điểm/coupon/review/moderation/Reading List, URL thật, RDM/Data Dictionary của 38 bảng, cấu trúc source/API, hướng dẫn chạy và mức xác minh từng test case. Không sửa bản đăng ký chức năng đã nộp hoặc hai file khung/mẫu cũ.

Hình của dự án mẫu được thay bằng ảnh BookUs chạy thật. `BookUs_Report_Assets` chứa ảnh, sitemap, kiến trúc, ERD tổng quan/chi tiết, schema JSON và SQL idempotent. Word nhúng ảnh; khi chia sẻ bản Markdown phải gửi kèm thư mục assets. SQL chỉ có schema, không có dữ liệu hoặc mật khẩu local.

Ảnh và thao tác minh chứng phân biệt rõ `VNPAYDEMO` mô phỏng với `VNPAY` Sandbox. Chưa nghiệm thu giao dịch Sandbox thật, kiểm thử tự động hoặc mọi tình huống concurrency/UI. Các ô thông tin học phần, thành viên, phân công được giữ theo bản nhóm cung cấp; nhóm tự xác nhận trước khi nộp.

Bản gốc hai file và bằng chứng backup/schema/render giữ tại `artifacts/db-report-20261215-081359`, Git bỏ qua. Bản Google Docs online chưa được cập nhật; đây là hai bản tải về đã chỉnh trên máy. Không tự commit/push tài liệu trong lượt sửa này.

Đã mở/lưu bằng Microsoft Word, cập nhật mục lục và xuất PDF kiểm tra: bản sửa 77 trang; không phát hiện trang trắng hoặc khối chữ tràn trang. Ba trang đầu giữ nguyên hình ảnh từng pixel so với bản gốc khi render; nội dung mục 1.1, 1.2, phân công và khổ giấy/lề được đối chiếu giữ nguyên. Việc Word chuẩn hóa thuộc tính XML mặc định không làm thay đổi khung.

**Bản dàn ảnh mới:** dùng file kết thúc bằng `- Bo cuc anh gon.docx` hoặc PDF cùng tên. Đã ghép 26 ảnh giao diện thành 13 trang, hai ảnh mỗi trang; giữ đầy đủ ảnh, chú thích, URL và mô tả. Bản này có 65 trang, mục lục đã cập nhật bằng Word; PDF không có trang trắng hoặc khối chữ tràn, ba trang đầu giống bản trước từng pixel. Bản 77 trang đang mở trong Word được giữ nguyên để tránh ghi đè tài liệu đang sử dụng. Đây là thay đổi bố cục Word/PDF; nội dung bản Markdown không đổi và Google Docs online chưa cập nhật.

**Bổ sung tiến độ và slide:** vẫn dùng bản `- Bo cuc anh gon.docx` và PDF cùng tên; bản mới nhất có **79 trang**. Phụ lục H trình bày riêng 5 thành viên với 45 dòng công việc trong 9 tuần, lấy từ sheet `Tiến độ chung` của `Tiến độ nhóm 7.xlsx`; tỷ lệ là số liệu nhóm tự cập nhật, không thay thế kết quả nghiệm thu kiểm thử. Chỉ lấy thông tin cần cho tiến độ, bỏ các liên kết bản nháp, Drive, Figma/Lucid và link trong ô phần trăm; không chép các sheet cá nhân còn thiếu dữ liệu hoặc nội dung cũ. Bảng dùng chữ Times New Roman 12, tiêu đề rõ, nền xen kẽ và hàng không bị cắt giữa trang. Phụ lục I nhúng đủ 20 slide PowerPoint, hai slide mỗi trang (10 trang). Đã cập nhật mục lục và kiểm tra PDF: đủ 45 dòng/20 slide, phần ảnh giao diện vẫn hai ảnh mỗi trang, không có trang trắng hoặc chữ tràn; bìa/biên bản và nội dung chính được giữ nguyên. File Excel và PowerPoint gốc không bị sửa. Markdown được đồng bộ, ảnh slide ở `BookUs_Report_Assets/Slides`. Google Docs online vẫn chưa cập nhật.
