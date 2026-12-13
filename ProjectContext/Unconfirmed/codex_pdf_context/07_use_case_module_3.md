# S07 - Use Case Module 3: Mua hàng và tích điểm

- Mã nguồn: S07.
- PDF gốc: `Usecase Module 3.pdf`.
- Số trang PDF: 1.
- Đây là bản chuyển đổi nội dung nguồn, không phải quyết định thiết kế mới hoặc xác nhận code đang hoạt động.

## Trang PDF 1 - Đọc từ ảnh

Trang này chỉ có ảnh nhúng, không có lớp text. Một vùng nhỏ góc trên trái ranh giới hệ thống bị che trắng; không khôi phục chữ không nhìn thấy. Tiêu đề đọc được: “Module 3”.

### Actor và use case nối trực tiếp

| Actor | Use case có đường liên kết trực tiếp |
|---|---|
| Khách hàng | Mua hàng trực tiếp; Mua hàng trực tuyến; Theo dõi đơn hàng; Yêu cầu hủy đơn |
| Nhân viên thu ngân | Thanh toán tại quầy; Tích điểm; Tạo thẻ thành viên |
| Admin | Duyệt yêu cầu hủy |

### Các use case trong ranh giới

1. Mua hàng trực tiếp.
2. Thanh toán tại quầy.
3. Tích điểm.
4. Tạo thẻ thành viên.
5. Mua hàng trực tuyến.
6. Đăng nhập / Đăng ký.
7. Quản lý giỏ hàng.
8. Đặt hàng.
9. Áp mã khuyến mãi.
10. Thanh toán đơn hàng.
11. Cộng điểm tích lũy.
12. Theo dõi đơn hàng.
13. Yêu cầu hủy đơn.
14. Duyệt yêu cầu hủy.

### Quan hệ nét đứt theo chiều mũi tên trên ảnh

| Điểm đầu | Điểm cuối | Kiểu nhãn |
|---|---|---|
| Mua hàng trực tiếp | Thanh toán tại quầy | Không ghi include/extend |
| Mua hàng trực tiếp | Tích điểm | Không ghi include/extend |
| Tạo thẻ thành viên | Tích điểm | Không ghi include/extend |
| Mua hàng trực tuyến | Đăng nhập / Đăng ký | Không ghi include/extend |
| Mua hàng trực tuyến | Quản lý giỏ hàng | Không ghi include/extend |
| Mua hàng trực tuyến | Đặt hàng | Không ghi include/extend |
| Áp mã khuyến mãi | Đặt hàng | Mũi tên nét chấm hướng về Đặt hàng; không ghi include/extend |
| Đặt hàng | Thanh toán đơn hàng | Không ghi include/extend |
| Thanh toán đơn hàng | Cộng điểm tích lũy | Không ghi include/extend |
| Yêu cầu hủy đơn | Theo dõi đơn hàng | Không ghi include/extend |
| Yêu cầu hủy đơn | Duyệt yêu cầu hủy | Không ghi include/extend |

Không tự gán stereotype UML cho các đường không có nhãn và không đổi chiều mũi tên theo suy luận nghiệp vụ.

### Những gì chưa được quy định

- Công thức tích điểm, hạng thành viên, thời điểm cộng/hoàn điểm.
- Trạng thái cho phép yêu cầu hủy; cách duyệt và hoàn tiền/hoàn tồn.
- Nhà cung cấp thanh toán; cách đối soát và xác nhận giao dịch.
- Quy tắc áp mã khuyến mãi.
- Có bắt buộc đăng nhập trước khi đặt hàng hay cho phép khách vãng lai.
- Sơ đồ này có mua tại quầy và nhân viên thu ngân, trong khi S06 chủ yếu là thương mại điện tử.

Ảnh nguồn: `images/S07_page_001_embedded.png`.
