# Quy tắc vai trò theo Prototype 12/12/2026

Source JS `ROLE_LABELS`, `PERM_DEFS`, `defaultPermsForRole()` và `can()` cho thấy **3 vai trò**:

| Quyền | Quản lý | NV Bán hàng | NV Kho |
|---|:---:|:---:|:---:|
| Lập phiếu bán | Không | Có | Không |
| Lập phiếu dịch vụ, thu tiền | Không | Có | Không |
| Lập phiếu mua | Không | Không | Có |
| Lập phiếu kiểm kê, sửa phiếu của mình khi chờ xác nhận | Không | Không | Có |
| Duyệt/từ chối phiếu mua; xác nhận/từ chối kiểm kê | Có | Không | Không |
| Quản lý danh mục | Có | Không | Không |
| Lập (tổng hợp) báo cáo tồn kho theo tháng | Không | Không | Có |
| Xem báo cáo tồn kho theo tháng | Có | Không | Có |
| Báo cáo doanh thu, báo cáo mua / chốt, khóa kỳ | Có | Không | Không |
| Quy định hệ thống | Có | Không | Không |
| Xem, thêm, sửa, ngừng sử dụng/kích hoạt lại tài khoản nhân viên | Có | Không | Không |
| Xem giá mua, tỷ lệ lợi nhuận và tiền trên phiếu mua | Có | Không | Có |
| Đổi mật khẩu cá nhân | Có | Có | Có |

Đây là **bộ quyền mặc định** khi tạo tài khoản demo. Từ 30/12/2026 quản lý tích thêm hoặc bỏ bớt quyền cho từng nhân viên (xem mục Quyền theo từng nhân viên). Quy tắc cứng: `manager` không được lập/sửa phiếu; khi xây dựng Backend cần thiết kế policy rõ, đồng thời xác minh với BM/QĐ và thầy cô trước khi khóa thiết kế.

Backend phải kiểm tra trong Controller/Service; không dựa vào menu đã ẩn, `localStorage` hoặc role do client gửi.

Điều chỉnh báo cáo tồn kho ngày 22/12/2026: nhân viên kho phụ trách tổng hợp theo tháng; quản lý xem số liệu. Hai vai trò dùng cùng truy vấn báo cáo: kỳ mở tính từ giao dịch, kỳ đã chốt/khóa đọc số liệu đã lưu. Nhãn giao diện của kho là **Lập báo cáo**, của quản lý là **Xem báo cáo**; không tạo bản báo cáo riêng hoặc lưu người lập. Nhân viên bán hàng vẫn tra cứu tồn sản phẩm, nhưng không truy cập báo cáo tồn tháng. Xem [hướng dẫn và nội dung cập nhật báo cáo](../report/INVENTORY_REPORT_ACCESS.md).


## Tích hợp Backend mua/bán theo V6

Tên vai trò lưu trong Database/claim: `QuanLy`, `NhanVienBanHang`, `NhanVienKho`. API kiểm tra cả tình trạng tài khoản trong `NGUOIDUNG`; vai trò không nhận ra không được mặc định thành nhân viên bán hàng. Phiếu bán không cần duyệt theo V6; mọi phiếu mua đều cần quản lý duyệt hoặc từ chối, không áp dụng ngưỡng số lượng. Quyền tùy chỉnh theo nhân viên được kiểm tra ở Backend, xem mục dưới.

## Quyền theo từng nhân viên

Bảng trên là quyền mặc định của vai trò. Trong form Thêm / Sửa nhân viên, quản lý điều chỉnh 8 quyền (`Services/Auth/StoreRights.cs`):

| Mã quyền | Nội dung | Mặc định bán hàng | Mặc định kho |
|---|---|:---:|:---:|
| `LapPhieuBan` | Lập phiếu bán | Có | Không |
| `LapPhieuDichVu` | Lập phiếu dịch vụ, thu tiền, giao đồ | Có | Không |
| `LapPhieuMua` | Lập và sửa phiếu mua (cần `XemGiaMua`) | Không | Có |
| `LapPhieuKiemKe` | Lập và sửa phiếu kiểm kê | Không | Có |
| `XemGiaMua` | Xem giá mua, % lợi nhuận, tiền phiếu mua | Không | Có |
| `QuanLyDanhMuc` | Thêm, sửa, xóa danh mục (cần `XemGiaMua`) | Không | Không |
| `XemBaoCaoTon` | Báo cáo tồn kho | Không | Có |
| `XemBaoCaoDoanhThu` | Báo cáo doanh thu | Không | Không |

- Chỉ quản lý có, không cấp được: duyệt/từ chối phiếu mua, xác nhận/từ chối kiểm kê, chốt/khóa kỳ, thay đổi quy định, tài khoản và phân quyền, API báo cáo mua hàng.
- `QUYENNGUOIDUNG` chỉ lưu phần khác mặc định; không có dòng nào nghĩa là theo vai trò. Đổi vai trò thì về mặc định của vai trò mới.
- Quyền đọc lại từ Database ở mỗi yêu cầu nên có hiệu lực ngay, không cần đăng nhập lại. Mỗi lần đổi ghi vào `NHATKYTHAYDOIQUYDINH` với `LoaiQuyDinh = PHAN_QUYEN`.
- Quản lý không lập phiếu, giữ nguyên nguyên tắc tách người lập và người duyệt.

## Quản lý tài khoản nhân viên

Quản lý tạo và cập nhật hai vai trò nhân viên (bán hàng/kho); tài khoản quản lý không được thêm/sửa/vô hiệu hóa qua màn hình nhân viên. Tài khoản quản lý đầu tiên do người triển khai khởi tạo một lần. MaNV cố định; nghỉ việc giữ nguyên bản ghi và chứng từ. Quản lý cấp/thu hồi quyền chuyển ngược tình trạng dịch vụ (`CoQuyenChuyenNguoc`, QĐ11) cho từng nhân viên trong màn hình sửa tài khoản; mặc định tài khoản mới là không có quyền. Tài khoản quản lý cũng không mặc định có quyền này. Xem [quy trình quản lý tài khoản](../auth/ACCOUNT_ADMINISTRATION.md).
