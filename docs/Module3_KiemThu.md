# Module 3 – Kế hoạch & bảng ca kiểm thử

## 1. Cách chạy

```bash
cd BookUs-master
dotnet test                                              # toàn bộ (76 phương thức kiểm thử, xUnit)
dotnet test --filter "FullyQualifiedName~OrderServiceTests"   # chỉ một lớp
dotnet test --filter "FullyQualifiedName~WebCartFlowTests"
```

Yêu cầu: .NET SDK 10 (khớp `net10.0` trong `BookUs.csproj`). Cần tải được gói NuGet ở lần chạy đầu.

| Lớp test | Kiểm tra cái gì | Chạy trên |
|---|---|---|
| `PricingTests` | Công thức tiền: tạm tính, ship, voucher, làm tròn | Hàm thuần, không CSDL |
| `ValidatorAndRulesTests` | Chuẩn hóa/kiểm tra SĐT, địa chỉ, email, COD; quy tắc trạng thái đơn | Hàm thuần |
| `CartServiceTests` | Thêm/sửa/xóa giỏ, tồn kho, voucher | SQLite in-memory đã seed |
| `OrderServiceTests` | Đặt COD, lịch sử, hủy đơn, quản trị đổi trạng thái, tranh chấp tồn kho | SQLite in-memory đã seed |
| `EndToEndFlowTests` | Luồng xem sách → giỏ → COD → lịch sử → hủy ở tầng nghiệp vụ | SQLite in-memory |
| `WebFlowTests`, `WebCartFlowTests` | **Chạy web thật** (Razor Pages + cookie + antiforgery + thông báo) qua `HttpClient` | `WebApplicationFactory` + SQLite file tạm |
| `SeedVoucherTests` | 5 voucher mẫu đúng tính chất; chạy seed lại không nhân đôi dữ liệu | SQLite in-memory |

## 2. Bảng ca kiểm thử theo yêu cầu

Cột **TĐ** = test tự động (tên phương thức). Cột **Tay** = kiểm tra bằng giao diện (xem kịch bản trong `Module3_KichBanDemo.md`, mục 2).

### 2.1 Giỏ hàng: thêm / sửa / xóa / tính tiền

| Mã | Ca | Kết quả mong đợi | TĐ |
|---|---|---|---|
| G01 | Thêm 2 cuốn 76.000đ | Tạm tính 152.000đ, ship 25.000đ, tổng 177.000đ | `CartServiceTests.ThemSach_TinhTamTinh_PhiShip_VaTong`, `WebFlowTests.XemSach_ThemGio_DatCOD_XemLichSuDon` |
| G02 | Thêm cùng sách nhiều lần | Cộng dồn số lượng, một dòng | `ThemCungSachNhieuLan_CongDonSoLuong` |
| G03 | Số lượng chọn ở trang sách được ghi nhận; header có badge | 3 × 88.000 = 264.000 + ship = 289.000 | `WebCartFlowTests.ThemGio_SoLuongChonOTrangSach_DuocGhiNhan_VaHeaderCoBadgeGio` |
| G04 | Sửa số lượng | Tổng tiền cập nhật | `SuaSoLuong_CapNhatTongTien` |
| G05 | Xóa một sản phẩm; xóa lần nữa | Lần 1 OK; lần 2 báo "Sản phẩm không có trong giỏ hàng." | `XoaMotSanPham_RoiXoaLanNuaBaoLoi` |
| G06 | Xóa toàn bộ giỏ; xóa khi đã trống | OK; báo "Giỏ hàng đang trống." | `XoaToanBoGio_GioTrongThiBaoLoi` |
| G07 | Tạm tính vượt ngưỡng (2 × 272.000 = 544.000đ) và tạm tính **đúng bằng** 300.000đ | Cả hai miễn phí giao hàng | `CartServiceTests.DonHangDatNguongMienPhiShip` (544.000đ), `PricingTests.TamTinhDungBangNguong_MienPhiGiaoHang` (đúng 300.000đ) |
| G08 | Hai khách → hai giỏ riêng | Không lẫn dữ liệu | `HaiKhachCoHaiGioRiengBiet` |
| G09 | "Mua ngay" | Thêm giỏ rồi sang `/Checkout` | `WebCartFlowTests.MuaNgay_ThemGioRoiChuyenThangSangDatHang` |
| G10 | Công thức tiền: voucher %, trần giảm, làm tròn, ngưỡng ship xét trước voucher | Đúng số | `PricingTests.*` (10 test) |

### 2.2 Voucher (bật/tắt bằng `Shop:EnableVoucher`)

| Mã | Ca | Kết quả mong đợi | TĐ |
|---|---|---|---|
| V01 | Áp `GIAM20K` (chữ thường vẫn nhận) | −20.000đ; bỏ mã được | `ApVoucherHopLe_GiamGia_VaBoMa` |
| V02 | Mã sai / hết hạn / hết lượt / chưa đủ tối thiểu | Từ chối, giỏ không đổi | `VoucherKhongHopLe_BiTuChoi_GioKhongDoi`, `WebCartFlowTests.Voucher_ApMaHopLe_GiamGia_VaMaHetHanBiTuChoi` (WELCOME10: 176.000 − 17.600 + 25.000 = 183.400đ) |
| V03 | Áp mã khi giỏ trống | Từ chối | `ApVoucherKhiGioTrong_BiTuChoi` |
| V04 | Giảm số lượng làm mã hết điều kiện | Giỏ cảnh báo "mã không còn áp dụng" | `GiamSoLuongLamVoucherHetDieuKien_GioBaoMaKhongConApDung` |
| V05 | Tắt tính năng voucher | Mã không được áp | `TinhNangVoucherTat_KhongApMa`, `PricingTests.TinhNangVoucherTat_KhongApDungDuCoMa` |
| V06 | Đặt đơn có voucher; hủy đơn | Tăng lượt dùng; hủy thì hoàn lượt | `OrderServiceTests.DonCoVoucher_TinhLuotDung_VaHuyDonThiHoanLuot` |
| V07 | Dữ liệu seed | Đủ 5 mã, đúng tính chất | `SeedVoucherTests.*` |

### 2.3 Nối giỏ hàng → đặt đơn COD (tổng tiền, người nhận, trạng thái COD)

| Mã | Ca | Kết quả mong đợi | TĐ |
|---|---|---|---|
| D01 | Đặt COD hợp lệ | Đơn **Chờ xác nhận / Chưa thanh toán / COD**; tổng bằng giỏ; kho bị trừ; giỏ trống | `OrderServiceTests.DatCOD_ThanhCong_TrangThaiTongTienTonKhoVaGio` |
| D02 | Tổng tiền khách thấy ≠ server tính lại | Từ chối "Tổng tiền đã thay đổi…", hiển thị lại tổng đúng, **không** tạo đơn | `TongTienKhachThayLechVoiServer_BiTuChoi`, `WebCartFlowTests.DatHang_TongTienLech_BiTuChoi_VaHienLaiTrangDatHang` |
| D03 | Phương thức khác COD | Bị chặn | `PhuongThucKhacCOD_BiChan`, `ValidatorAndRulesTests.ChiHoTroCOD` |
| D04 | Đơn lưu "ảnh chụp" tên/giá | Sách đổi giá sau đó, đơn cũ không đổi | `DonLuuAnhChupGia_KhongDoiKhiSachDoiGia` |
| D05 | Thông tin người nhận lưu đúng, SĐT được chuẩn hóa | `+84 912 345 678` → `0912345678` | `ValidatorAndRulesTests.NormalizePhone_ChapNhanCacDangPhoBien`, `ThongTinDayDu_HopLe_VaDuocChuanHoa` |
| D06 | Đặt lần sau được điền sẵn người nhận lần trước | Có | `DatLanSau_DuocDienSanThongTinNhanHangLanTruoc` |
| D07 | Lịch sử đơn: mới nhất trước, phân trang, lọc trạng thái, chỉ thấy đơn của mình | Đúng | `LichSuDon_MoiNhatTruoc_PhanTrang_LocTrangThai_VaChiThayDonCuaMinh`, `KhachChuaCoDon_LichSuRong_VaKhongCoThongTinNhanHangCu` |
| D08 | Khách khác mở đơn của người khác | 404 | `WebFlowTests.XemSach_ThemGio_DatCOD_XemLichSuDon` (bước 9) |

### 2.4 Các ca lỗi bắt buộc

| Mã | Ca | Kết quả mong đợi | TĐ | Tay |
|---|---|---|---|---|
| E01 | **Giỏ trống** – vào `/Checkout` | Chuyển về `/Cart`, báo "Giỏ hàng đang trống…" | `WebFlowTests.GioTrong_VaoTrangDatHang_BiChuyenVeGio` | ✔ |
| E02 | **Giỏ trống** – gửi form đặt hàng | Không tạo đơn, báo lỗi, chuyển về giỏ | `OrderServiceTests.GioTrong_KhongDatDuocDon`, `WebCartFlowTests.GioTrong_BamDatHang_BiChuyenVeGioVaBaoLoi_KhongTaoDon` | ✔ |
| E03 | **Sách hết hàng** | Không thêm được | `CartServiceTests.SachHetHang_KhongThemDuoc`, `WebCartFlowTests.SachHetHang_KhongThemDuocVaoGio` | ✔ |
| E04 | **Số lượng < 1 / quá lớn** | Từ chối | `CartServiceTests.SoLuongKhongHopLe_BiChan` | |
| E05 | **Vượt tồn khi thêm** (kể cả cộng dồn) | Báo còn bao nhiêu, giỏ không đổi | `SoLuongVuotTon_BiChan_KeCaCongDon`, `WebCartFlowTests.ThemVuotTon_BaoLoi_GioKhongDoi` | ✔ |
| E06 | **Vượt tồn khi sửa số lượng** | Từ chối, giỏ không đổi | `SuaSoLuong_VuotTonHoacNhoHon1_BiChan_VaGioKhongDoi` | ✔ |
| E07 | **Tồn giảm sau khi đã thêm** | Dòng cảnh báo, **chặn đặt hàng** | `TonKhoGiamSauKhiThem_GioBaoVuotTon_VaChanDatHang` | ✔ |
| E08 | **Vượt tồn đúng lúc đặt** | Không trừ kho, giữ nguyên giỏ | `OrderServiceTests.SoLuongVuotTonLucDat_BiChan_KhongTruKho_GiuNguyenGio` | |
| E09 | Sách bị xóa mềm sau khi thêm | Dòng "ngừng kinh doanh", không tính tiền, chặn đặt | `SachBiXoaMemSauKhiThem_DongBaoNgungKinhDoanh_KhongTinhTien`, `SachKhongTonTai_HoacDaXoaMem_KhongThemDuoc` | |
| E10 | **Thiếu thông tin nhận hàng** | Báo lỗi từng ô, không tạo đơn, không trừ kho | `OrderServiceTests.ThieuThongTinNhanHang_BaoLoiTungO_KhongTaoDon_KhongTruKho`, `ValidatorAndRulesTests.ThieuThongTinNhanHang_BaoLoiTungO`, `WebFlowTests.XemSach_ThemGio_DatCOD_XemLichSuDon` (bước 5) | ✔ |
| E11 | SĐT / email sai định dạng; ghi chú quá dài | Báo lỗi ở ô tương ứng | `SoDienThoaiSai_BiChan`, `NormalizePhone_TuChoiSaiDinhDang`, `EmailSai_BaoLoi_EmailTrongThiBoQua`, `GhiChuQuaDai_BaoLoi` | ✔ |
| E12 | **Bấm đặt 2 lần / 2 tab** | Chỉ 1 đơn | `OrderServiceTests.BamDatHaiLan_ChiTaoMotDon` | ✔ |
| E13 | **2 khách cùng mua cuốn cuối** | Chỉ 1 người đặt được, không âm kho | `OrderServiceTests.HaiKhachCungMuaCuonCuoiCung_ChiMotNguoiDatDuoc` | |

### 2.5 Hủy đơn theo đúng trạng thái

Quy tắc: **khách** chỉ hủy khi *Chờ xác nhận*; **quản trị** hủy khi *Chờ xác nhận* hoặc *Đã xác nhận*; *Đang giao / Đã giao / Đã hủy* không hủy được. Hủy thì hoàn kho + hoàn lượt voucher.

| Mã | Ca | Kết quả mong đợi | TĐ | Tay |
|---|---|---|---|---|
| H01 | Khách hủy đơn **Chờ xác nhận** | Thành công; kho hoàn lại; lọc "Đã hủy" thấy đơn | `OrderServiceTests.KhachHuyDonChoXacNhan_ThanhCong_HoanKho`, `WebCartFlowTests.HuyDon_KhiChoXacNhan_ThanhCong_HoanKho_VaLichSuLocTheoDaHuy` | ✔ |
| H02 | Khách hủy đơn **Đã xác nhận / Đang giao / Đã giao** | Từ chối; UI không có nút hủy; gửi thẳng vẫn bị chặn | `KhachKhongHuyDuocDonDaXacNhan_DangGiao_DaGiao`, `WebCartFlowTests.DonDaXacNhan_KhachKhongTuHuyDuoc_CaTrenGiaoDienLanKhiGuiThang` | ✔ |
| H03 | Hủy đơn đã hủy | Báo "đã được hủy trước đó", **không hoàn kho lần nữa** | `HuyDonHaiLan_LanHaiBaoDaHuy_KhongHoanKhoLanNua` | |
| H04 | Khách A hủy đơn của khách B | Không tìm thấy đơn | `KhachKhacKhongHuyDuocDonCuaNguoiKhac` | |
| H05 | Quản trị: xác nhận → giao → đã giao & thu COD | Thanh toán thành **Đã thanh toán** ở bước cuối | `QuanTri_LuongXacNhan_Giao_ThuTienCOD` | ✔ |
| H06 | Quản trị hủy đơn Đã xác nhận (hoàn kho) nhưng không hủy đơn Đã giao | Đúng | `QuanTriHuyDonDaXacNhan_HoanKho_NhungKhongHuyDonDaGiao` | |
| H07 | Bảng quy tắc trạng thái | Đúng từng cặp | `ValidatorAndRulesTests.KhachChiHuyKhiChoXacNhan`, `QuanTriHuyDuocKhiChuaGiaoVanChuyen`, `ChiChuyenTrangThaiTheoDungLuong` | |
| H08 | Admin tìm đơn / đếm theo trạng thái | Đúng | `QuanTri_TimKiemVaDemTheoTrangThai` | |

### 2.6 Luồng đầu–cuối: xem sách → thêm giỏ → đặt COD → xem lịch sử đơn

| Mã | Ca | TĐ |
|---|---|---|
| F01 | Tầng nghiệp vụ: xem sách (8/9 cuốn hiển thị) → thêm giỏ (sách hết hàng bị từ chối) → sửa số lượng → ngưỡng freeship → voucher `GIAM20K` → đặt COD (308.000đ) → giỏ trống → lịch sử có đơn → chi tiết → hủy → kho và voucher hoàn lại | `EndToEndFlowTests.XemSach_ThemGio_DatCOD_XemLichSu_HuyDon` |
| F02 | Tầng web (cookie + antiforgery thật): xem chi tiết sách → thêm 2 cuốn → giỏ hiển thị 177.000đ → trang đặt hàng có COD → gửi thiếu thông tin bị chặn → gửi đủ thì sang trang thành công → lịch sử đơn có mã đơn, "Chờ xác nhận" → giỏ trống → khách khác không xem được đơn | `WebFlowTests.XemSach_ThemGio_DatCOD_XemLichSuDon` |
| F03 | Mọi trang chính render được (HTTP 200): `/`, `/Books`, `/Books/Details/1`, `/Cart`, `/Orders`, `/Admin/Orders`, `/Admin/Books` | `WebFlowTests.CacTrang_RenderDuoc` |

## 3. Checklist kiểm thử tay trước buổi trình bày (≈ 10 phút)

Làm theo `Module3_KichBanDemo.md` mục 1 và 2, đánh dấu từng dòng:

- [ ] F: luồng chính chạy hết, tổng khớp từng bước (240.000 → 328.000 → 308.000đ)
- [ ] E01 giỏ trống · E03 hết hàng · E05/E06 vượt tồn · E07 tồn giảm · E10/E11 thiếu & sai thông tin · E12 đặt 2 lần
- [ ] V02 các mã voucher lỗi hiển thị đúng thông báo
- [ ] H01 hủy khi Chờ xác nhận · H02 không hủy được sau khi xác nhận · H05 admin giao & thu COD
- [ ] Xem trên màn hình điện thoại (thu nhỏ cửa sổ trình duyệt): giỏ, đặt hàng, lịch sử đơn không vỡ bố cục

## 4. Nhật ký chạy kiểm thử (điền khi chạy)

| Ngày | Người chạy | Lệnh | Kết quả (pass/fail/bỏ qua) | Ghi chú lỗi & cách xử lý |
|---|---|---|---|---|
|  |  | `dotnet test` |  |  |
|  |  | Kiểm thử tay (mục 3) |  |  |

## 5. Giới hạn đã biết (không nằm trong phạm vi Module 3)

- Chưa có đăng nhập: giỏ/đơn gắn với cookie trình duyệt (Module 1). Khi có tài khoản cần gộp giỏ/đơn theo `UserId`.
- Trang quản trị (`/Admin/*`) chưa phân quyền – cũng chờ Module 1.
- Chỉ hỗ trợ COD; chưa có thanh toán online, email thông báo, hoàn tiền.
- `EnsureCreated` tạo CSDL lần đầu; chưa dùng EF Migrations. Nâng cấp từ bản cũ phải xóa `bookus.db`.
- Mã voucher mẫu `HETHAN` dùng ngày hết hạn cố định 31/01/2026 (đã qua), nên luôn ở trạng thái "hết hạn".
