# Database contract — CHƯA DUYỆT (SQL Server + EF Core)

## Bước 1: Đối chiếu tài liệu nghiệp vụ chính thức
**Không tạo schema chỉ dựa vào tên field trong JavaScript.** Người phụ trách DB cần đọc biểu mẫu, quy định, đặc tả được nhóm duyệt và thống nhất lại.

Các thực thể cần xem xét từ source mới: `Account/Role/Permission`, `ProductType`, `Unit`, `Product`, `Supplier`, `ServiceCatalog`, `Customer`, `PurchaseReceipt + Lines`, `SaleReceipt + Lines`, `ServiceReceipt + Lines`, `Collection`, `InventoryAudit + Lines`, `AccountingPeriod`, `SystemSetting`, `AuditLog`. Đây là **gợi ý thiết kế**, không phải bảng đã được tạo.

## Bước 2: Chốt những quyết định quan trọng trên PR tài liệu
- ĐVT: `Chỉ`, `Lượng`, `Gram`, `Carat` cho phép số thập phân theo quy định; `Chiếc`, `Cặp`, `Viên` chỉ số nguyên. Thống nhất precision `decimal`, không dùng `float` cho tiền, lượng vàng.
- Xác định đơn giá/SL là theo **đơn vị giao dịch**; không quy đổi ngầm `1 lượng = 10 chỉ` nếu không có yêu cầu rõ.
- Trạng thái chứng từ: nháp / chờ duyệt / đã duyệt / từ chối / đã hủy (tên chính thức chờ chốt). Chỉ giao dịch hợp lệ mới ảnh hưởng kho và doanh thu; cần thống nhất thời điểm ảnh hưởng.
- Duyệt phiếu cần người lập khác người duyệt; trường `CreatedBy`, `ApprovedBy`, thời điểm duyệt và lý do từ chối/hủy.
- Khóa kỳ: bảng kỳ kế toán và rule chặn thay đổi trong kỳ khóa.
- Tồn kho theo ngày: dùng sổ phát sinh nhập/xuất hoặc các chứng từ đã duyệt có thời điểm, để tính số lịch sử đúng; lưu transaction phải nguyên tử.
- Khi sửa/hủy phiếu phải đảo bút toán/điều chỉnh hợp lệ, không phá dữ liệu hoặc làm âm tồn.
- Khách hàng: tra cứu mã/tên/SĐT (cân nhắc chuẩn hóa SĐT), xem lịch sử giao dịch.
- Không dùng tên người dùng hay SĐT làm khóa chính.

## Bước 3: Bàn giao Database (Definition of Done)
1. ERD PDF/PNG + tài liệu bảng/kiểu/khóa/ràng buộc (trong `docs/database/`).
2. EF Core `DbContext`, entity configurations, migrations trong `src/JewelryStore.Web/Data/` (hoặc project Data riêng nếu được owner duyệt).
3. Kịch bản khởi tạo SQL Server DEV qua `dotnet ef database update`; không commit mật khẩu/DB thật.
4. Seed dữ liệu mẫu phục vụ demo tháng 12/2026 và ít nhất một tháng trước đó.
5. Truy vấn/kiểm thử PK/FK và các ràng buộc trong transaction, mô tả rollback.
6. Cập nhật README với bước thiết lập kết nối SQL Server thực tế.

Không copy connection string có mật khẩu vào `appsettings.json`, GitHub Issue, ảnh screenshot hoặc PR. Dùng `dotnet user-secrets`/env vars riêng cho từng máy.
