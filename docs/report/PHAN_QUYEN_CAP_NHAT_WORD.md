# Nội dung cập nhật file Word cho phần phân quyền

Áp dụng cho `Nhom17_BaoCao_TongHop_Phan1-5_DaSua.docx`. File Word chưa được sửa tự động.

## 1. Mục 2.1.3, dòng YCHT05: thêm vào cuối ô mô tả

> Mỗi vai trò có một bộ quyền mặc định. Quản lý tích thêm hoặc bỏ bớt quyền cho từng nhân viên. Các quyền duyệt phiếu, chốt và khóa kỳ, thay đổi quy định, quản lý tài khoản và phân quyền chỉ Quản lý có, không cấp được cho nhân viên.

## 2. Mục 4.2.1 và 4.3: "21 bảng dữ liệu" đổi thành "22 bảng dữ liệu"

Thêm dòng cuối Bảng 4.1:

| STT | Tên bảng dữ liệu | Diễn giải |
|---|---|---|
| 22 | QUYENNGUOIDUNG | Quyền cấp thêm hoặc thu hồi của từng nhân viên so với mặc định của vai trò. |

Hình 4.1: thêm bảng QUYENNGUOIDUNG, nối với NGUOIDUNG qua MaNV (một nhân viên có nhiều dòng quyền).

## 3. Thêm mục 4.4.22. Bảng QUYENNGUOIDUNG (Bảng 4.23)

| STT | Thuộc tính | Kiểu dữ liệu | Ràng buộc | Diễn giải |
|---|---|---|---|---|
| 1 | MaNV | VARCHAR(20) | PK, FK → NGUOIDUNG, NOT NULL | Nhân viên được điều chỉnh quyền. |
| 2 | MaQuyen | VARCHAR(30) | PK, NOT NULL; CHECK IN (LapPhieuBan, LapPhieuDichVu, LapPhieuMua, LapPhieuKiemKe, XemGiaMua, QuanLyDanhMuc, XemBaoCaoTon, XemBaoCaoDoanhThu) | Mã quyền. |
| 3 | DuocCap | BIT | NOT NULL | 1: cấp thêm; 0: thu hồi so với mặc định của vai trò. |

> Ràng buộc/ghi chú bổ sung: Chỉ lưu quyền khác mặc định của vai trò; nhân viên không có dòng nào thì dùng đúng quyền mặc định. Mỗi lần thay đổi được ghi vào NHATKYTHAYDOIQUYDINH.

Mục 4.4.21, dòng 2 (LoaiQuyDinh), cột Diễn giải: "Loại cấu hình: đơn vị, loại SP, tỷ lệ, dịch vụ, phân quyền...".

## 4. Mục 5.2, dòng 28: đổi đoạn cuối

> ...; cấp/thu hồi quyền cho từng nhân viên, gồm quyền chuyển ngược tình trạng dịch vụ.

## 5. Mục 5.3.12

- Bảng 5.24, dòng 2: "Sửa / tình trạng" → "Sửa / phân quyền".
- Bảng 5.25, dòng 2: "CoQuyenChuyenNguoc = false" → "quyền theo các ô đã tích".
- Chụp lại Hình 5.13.

## 6. Mục 5.3.28

Bảng 5.56, dòng 11, sửa hai cột:

- Ràng buộc: "Có khi thêm và sửa; chỉ chọn được với nhân viên bán hàng đang làm việc có quyền lập phiếu dịch vụ".
- Chức năng: giữ nguyên.

Thêm ba dòng vào Bảng 5.56:

| STT | Tên | Kiểu | Ràng buộc | Chức năng |
|---|---|---|---|---|
| 13 | Khung “Quyền của nhân viên” | CheckBox (8 ô) | Mặc định theo vai trò; quyền lập phiếu mua và quyền sửa danh mục phải đi kèm quyền xem giá mua | Cấp thêm hoặc thu hồi: lập phiếu bán, phiếu dịch vụ, phiếu mua, phiếu kiểm kê; xem giá mua và % lợi nhuận; sửa danh mục; báo cáo tồn kho; báo cáo doanh thu. Ô khác mặc định được tô màu. |
| 14 | Nút “Về mặc định” | Button | Không có | Đưa các ô về quyền mặc định của vai trò đang chọn. |
| 15 | Danh sách “Chỉ quản lý có, không cấp được” | Label | Chỉ đọc | Duyệt phiếu mua, xác nhận kiểm kê; chốt và khóa kỳ; thay đổi quy định; tài khoản và phân quyền. |

Bảng 5.57:

- Dòng 2: "tài khoản mới chưa có quyền chuyển ngược tình trạng dịch vụ" → "quyền được lưu theo các ô đã tích".
- Dòng 3: "Sửa / tình trạng" → "Sửa / phân quyền".
- Thêm hai dòng:

| STT | Biến cố | Xử lý |
|---|---|---|
| 10 | Đổi vai trò trên biểu mẫu | Các ô quyền trở về mặc định của vai trò mới; Quản lý có thể tích thêm hoặc bỏ bớt trước khi lưu. |
| 11 | Đổi quyền và lưu | Kiểm tra mã quyền hợp lệ và quyền đi kèm; lưu phần khác mặc định, ghi nhật ký người đổi, quyền cũ, quyền mới. Quyền có hiệu lực ngay ở thao tác tiếp theo, nhân viên không cần đăng nhập lại. |

Chụp lại Hình 5.34 và Hình 5.35.

## 7. Các mục 5.3 khác

Những chỗ ghi "Nhân viên bán hàng lập..." hoặc "Nhân viên kho lập..." vẫn đúng theo quyền mặc định, không bắt buộc sửa.
