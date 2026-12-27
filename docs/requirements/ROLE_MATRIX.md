# Quy tắc vai trò theo Prototype 12/12/2026

Source JS `ROLE_LABELS`, `PERM_DEFS`, `defaultPermsForRole()` và `can()` cho thấy **3 vai trò**:

| Quyền | Quản lý | NV Bán hàng | NV Kho |
|---|:---:|:---:|:---:|
| Lập phiếu bán | Không | Có | Không |
| Lập phiếu dịch vụ, thu tiền | Không | Có | Không |
| Lập phiếu mua | Không | Không | Có |
| Lập phiếu kiểm kê | Không | Không | Có |
| Duyệt/từ chối phiếu mua; xác nhận kiểm kê | Có | Không | Không |
| Quản lý danh mục | Có | Không | Không |
| Lập (tổng hợp) báo cáo tồn kho theo tháng | Không | Không | Có |
| Xem báo cáo tồn kho theo tháng | Có | Không | Có |
| Báo cáo doanh thu, báo cáo mua / chốt, khóa kỳ | Có | Không | Không |
| Quy định hệ thống | Có | Không | Không |
| Xem, thêm, sửa, ngừng sử dụng/kích hoạt lại tài khoản nhân viên | Có | Không | Không |
| Đổi mật khẩu cá nhân | Có | Có | Có |

Đây là **bộ quyền mặc định** khi tạo tài khoản demo. Prototype có chức năng cấp/thu hồi một số quyền. Quy tắc cứng: `manager` không được lập/sửa phiếu; khi xây dựng Backend cần thiết kế policy rõ, đồng thời xác minh với BM/QĐ và thầy cô trước khi khóa thiết kế.

Backend phải kiểm tra trong Controller/Service; không dựa vào menu đã ẩn, `localStorage` hoặc role do client gửi.

Điều chỉnh báo cáo tồn kho ngày 22/12/2026: nhân viên kho phụ trách tổng hợp theo tháng; quản lý xem số liệu. Hai vai trò dùng cùng truy vấn báo cáo: kỳ mở tính từ giao dịch, kỳ đã chốt/khóa đọc số liệu đã lưu. Nhãn giao diện của kho là **Lập báo cáo**, của quản lý là **Xem báo cáo**; không tạo bản báo cáo riêng hoặc lưu người lập. Nhân viên bán hàng vẫn tra cứu tồn sản phẩm, nhưng không truy cập báo cáo tồn tháng. Xem [hướng dẫn và nội dung cập nhật báo cáo](../report/INVENTORY_REPORT_ACCESS.md).


## Tích hợp Backend mua/bán theo V6

Tên vai trò lưu trong Database/claim: `QuanLy`, `NhanVienBanHang`, `NhanVienKho`. API kiểm tra cả tình trạng tài khoản trong `NGUOIDUNG`; vai trò không nhận ra không được mặc định thành nhân viên bán hàng. Phiếu bán không cần duyệt theo V6; mọi phiếu mua đều cần quản lý duyệt hoặc từ chối, không áp dụng ngưỡng số lượng. Chức năng cấp quyền tùy chỉnh trong Prototype chưa được coi là policy Backend đã hoàn thành.

## Quản lý tài khoản nhân viên

Quản lý tạo và cập nhật hai vai trò nhân viên (bán hàng/kho); tài khoản quản lý không được thêm/sửa/vô hiệu hóa qua màn hình nhân viên. Tài khoản quản lý đầu tiên do người triển khai khởi tạo một lần. MaNV cố định; nghỉ việc giữ nguyên bản ghi và chứng từ. Quản lý cấp/thu hồi quyền chuyển ngược tình trạng dịch vụ (`CoQuyenChuyenNguoc`, QĐ11) cho từng nhân viên trong màn hình sửa tài khoản; mặc định tài khoản mới là không có quyền. Tài khoản quản lý cũng không mặc định có quyền này. Xem [quy trình quản lý tài khoản](../auth/ACCOUNT_ADMINISTRATION.md).
