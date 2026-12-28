# Báo cáo tồn kho: kho tổng hợp, quản lý xem

## Quy tắc đã chọn

| Thao tác | Nhân viên kho | Quản lý | Nhân viên bán hàng |
|---|---|---|---|
| Tổng hợp báo cáo tồn theo tháng | Lập báo cáo | Xem cùng số liệu | Không |
| Xem báo cáo tồn tháng | Có | Có | Không |
| Báo cáo doanh thu, báo cáo mua | Không | Có | Không |
| Chốt/khóa kỳ | Không | Có | Không |
| Tra cứu tồn của sản phẩm | Có | Có | Có |

**Lập** ở đây là chọn tháng để hệ thống tổng hợp và hiển thị. Kho và quản lý dùng cùng dữ liệu: kỳ mở tính trực tiếp từ giao dịch; kỳ đã chốt/khóa đọc số liệu đã lưu. Không có bản báo cáo riêng mang người/ngày lập. GET báo cáo không tạo kỳ, không ghi bảng báo cáo và không thay đổi tồn kho.

Giữ nguyên 21 bảng, migrations, công thức tồn và nghiệp vụ chốt/khóa kỳ. Chốt kỳ vẫn lưu số liệu tồn và doanh thu theo thiết kế V6; thao tác này không được cấp cho nhân viên kho.

## Màn hình và API

- Đăng nhập rồi chọn **Báo cáo tồn kho**, hoặc mở `/reports/inventory`.
- Kho thấy tiêu đề **Lập báo cáo tồn kho**, nút **Lập báo cáo**. Quản lý thấy **Xem báo cáo tồn kho**, nút **Xem báo cáo**.
- Mặc định tháng hiện tại, cho phép chọn tháng khác. Bảng có sản phẩm, tồn đầu, mua vào, bán ra, tồn cuối và đơn vị tính theo BM13.
- Nhân viên bán hàng không thấy menu, không được mở URL hoặc gọi API báo cáo tồn. Quyền tra cứu tồn sản phẩm để bán hàng vẫn giữ nguyên.
- `GET /api/v1/reports/inventory?yearMonth=yyyy-MM` cho tài khoản kho/quản lý đang làm việc. Tháng sai trả `400`; API chưa đăng nhập trả `401`, sai quyền trả `403`.
- Quyền tồn kho được kiểm tra riêng; không mở rộng `EffectiveCanViewReports` đang dùng cho doanh thu, báo cáo mua và kỳ kế toán.

## Kiểm tra trên máy

1. Chạy ứng dụng và đăng nhập `kho_demo`. Mở báo cáo tồn, chọn tháng có giao dịch rồi đổi sang tháng khác; đối chiếu với phiếu mua đã duyệt và phiếu bán.
2. Đăng xuất, đăng nhập `ql_demo`. Cùng tháng phải cho cùng số liệu, tiêu đề/nút là **Xem báo cáo**.
3. Đăng nhập `ban_demo`: menu không xuất hiện; mở thẳng `/reports/inventory` phải bị từ chối.
4. Kỳ mở hiển thị số liệu đang cập nhật; kỳ đã chốt/khóa giữ số liệu đã lưu. Không cần chạy migration hoặc tạo lại tài khoản.

## Nội dung sửa tối thiểu trong báo cáo V6

Đây là hướng dẫn cập nhật tài liệu Word của nhóm; bản vá source không tự sửa file Word.

- **Phần phân công vai trò:** “Nhân viên kho tổng hợp báo cáo tồn kho theo tháng; quản lý xem báo cáo tồn kho, lập/xem báo cáo doanh thu và thực hiện chốt/khóa kỳ.”
- **BM13–QĐ13 và mục 2.2.14:** ghi nhân viên kho là người phụ trách tổng hợp, quản lý là người tra cứu. Dữ liệu đầu vào vẫn là tháng/năm; giữ nguyên công thức và các bước lấy số liệu. Nếu sơ đồ ghi chung “Người dùng”, chú thích rõ hai vai trò này.
- **Mục 4.1.13:** giữ thiết kế kỳ mở chỉ truy vấn, kỳ đã chốt lưu số liệu. Không thêm bảng, người lập báo cáo, trạng thái duyệt báo cáo hoặc bước gửi báo cáo cho quản lý.

## Kiểm thử tự động

`tests/JewelryStore.Tests/Reports/InventoryReportAuthorizationTests.cs` kiểm tra quyền qua cookie thật và SQL Server, các truy cập bị từ chối, việc truy vấn không ghi dữ liệu, số liệu kỳ đã chốt và nhãn/menu của màn hình.
