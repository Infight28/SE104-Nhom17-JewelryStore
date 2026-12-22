# Danh sách chức năng theo source Prototype mới (mức độ dự kiến)

Nguồn tham chiếu: `prototype/SevenTeenJewellers_Nhom17.html` (bản người dùng cung cấp 12/12/2026). Các mô tả sau là **những màn hình/luồng có trong JS**, không khẳng định đã chạy qua Backend.

| Nhóm chức năng / màn hình tham khảo | Trạng thái UI trong Prototype | Backend .NET / SQL Server |
|---|---|---|
| Đăng nhập quản lý, nhân viên bán, nhân viên kho | Có mô phỏng phía JS | **Chưa có** |
| Phân quyền/cấp quyền & duyệt/từ chối chứng từ | Có mã giao diện và logic JS | **Chưa có** |
| Danh mục sản phẩm, loại SP, ĐVT, nhà cung cấp, dịch vụ | Có mã giao diện/CRUD demo | **Chưa có** |
| Phiếu mua, phiếu bán, phiếu dịch vụ; lưu/sửa/hủy theo luồng JS | Có luồng Prototype | **Chưa có** |
| Theo dõi trạng thái dịch vụ và thu tiền | Có luồng Prototype | **Chưa có** |
| Tồn kho, kiểm kê theo ngày, chốt/khóa kỳ | Có luồng Prototype | **Chưa có** |
| Tra cứu khách hàng và lịch sử giao dịch | Có luồng Prototype | **Chưa có** |
| Báo cáo tồn kho và doanh thu theo tháng | Có giao diện | **Chưa có** |
| Quy định cửa hàng và sao lưu JSON | Có mô phỏng trình duyệt | **Chưa có** |
| Kiểm thử C# tự động và Database | Không | **Chưa có** |

## Các yêu cầu giảng viên bắt buộc kiểm thử lại khi lên Backend
- Thêm/sửa/xóa hợp lệ; mã chứng từ/PK không sửa; không xóa vật lý bản ghi đã tham chiếu.
- Ràng buộc khóa ngoại; kiểm tra SĐT, số tiền, ngày, đơn giá và số lượng theo ĐVT; dấu sao bắt buộc trên UI.
- Sửa phiếu mua/bán không làm âm tồn; dữ liệu kỳ khóa không thay đổi; duyệt/hủy theo quyền.
- Tra cứu nhiều tiêu chí (SĐT, tên, mã phiếu...), xem lịch sử giao dịch khách.
- Báo cáo có chọn tháng, mặc định tháng hiện tại, số liệu demo sẵn.
- Vai trò tách người lập phiếu và người duyệt phiếu, không chỉ ẩn button bằng JS.


## Bản tích hợp Backend mua/bán

Nhánh sửa đã bổ sung API danh mục sản phẩm/loại/đơn vị/nhà cung cấp, phiếu mua, phiếu bán, tra cứu tồn và dữ liệu báo cáo mua/bán theo schema chung. Đây là phần API; các mức mô phỏng UI ở bảng trên không phải kết quả nghiệm thu tích hợp. Cách chạy, phạm vi chưa ghép và quy tắc hiện hành nằm trong [hướng dẫn Backend](../backend/BACKEND_SALES_INVENTORY_CUONG.md). Duyệt/sửa/hủy phải theo V6/DB contract, không sao chép toàn bộ luồng của Prototype.
