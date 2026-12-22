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
| Quy định và tài khoản | Có | Không | Không |

Đây là **bộ quyền mặc định** khi tạo tài khoản demo. Prototype có chức năng cấp/thu hồi một số quyền. Quy tắc cứng: `manager` không được lập/sửa phiếu; khi xây dựng Backend cần thiết kế policy rõ, đồng thời xác minh với BM/QĐ và thầy cô trước khi khóa thiết kế.

Backend phải kiểm tra trong Controller/Service; không dựa vào menu đã ẩn, `localStorage` hoặc role do client gửi.

Điều chỉnh báo cáo tồn kho ngày 22/12/2026: nhân viên kho phụ trách tổng hợp theo tháng; quản lý xem số liệu. Hai vai trò dùng cùng truy vấn báo cáo: kỳ mở tính từ giao dịch, kỳ đã chốt/khóa đọc số liệu đã lưu. Nhãn giao diện của kho là **Lập báo cáo**, của quản lý là **Xem báo cáo**; không tạo bản báo cáo riêng hoặc lưu người lập. Nhân viên bán hàng vẫn tra cứu tồn sản phẩm, nhưng không truy cập báo cáo tồn tháng. Xem [hướng dẫn và nội dung cập nhật báo cáo](../report/INVENTORY_REPORT_ACCESS.md).


## Tích hợp Backend mua/bán theo V6

Tên vai trò lưu trong Database/claim: `QuanLy`, `NhanVienBanHang`, `NhanVienKho`. API kiểm tra cả tình trạng tài khoản trong `NGUOIDUNG`; vai trò không nhận ra không được mặc định thành nhân viên bán hàng. Phiếu bán không cần duyệt theo V6; mọi phiếu mua đều cần quản lý duyệt hoặc từ chối, không áp dụng ngưỡng số lượng. Chức năng cấp quyền tùy chỉnh trong Prototype chưa được coi là policy Backend đã hoàn thành.
