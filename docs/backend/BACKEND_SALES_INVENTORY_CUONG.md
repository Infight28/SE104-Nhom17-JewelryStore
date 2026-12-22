# Backend mua, bán và tồn kho

Bản tích hợp dựa trên báo cáo V6 và [DB_CONTRACT](../database/DB_CONTRACT.md), dùng `ApplicationDbContext`, 21 bảng và migrations hiện có. Không tạo `SalesInventoryDbContext` hoặc migration `InitialSalesInventory`.

## Quy tắc đang áp dụng

- Ba vai trò: `QuanLy`, `NhanVienBanHang`, `NhanVienKho`. API kiểm tra tài khoản đang làm việc và vai trò trong `NGUOIDUNG`; vai trò không hợp lệ không được cấp quyền.
- Sản phẩm mới tồn 0, giá mua hiện hành được phép 0. Không nhập tồn trực tiếp qua danh mục.
- Tỷ lệ lợi nhuận là tỷ lệ lưu trong DB: `0.10` = 10%. Đơn giá và thành tiền làm tròn 2 chữ số, midpoint ra xa 0; tổng tiền bằng tổng dòng.
- Nhân viên kho lập phiếu mua Chờ duyệt; chỉ người lập được sửa khi còn chờ. Quản lý khác người lập duyệt/từ chối đúng một lần. Chỉ duyệt thành công mới tăng tồn và cập nhật giá mua. Từ chối không đổi tồn/giá.
- Phiếu bán có hiệu lực khi lưu và thanh toán đủ, giảm tồn cùng transaction; không có duyệt/sửa/hủy phiếu bán đã hoàn tất trong phạm vi hiện tại.
- Kỳ Đã chốt hoặc Đã khóa không cho thay đổi chứng từ. Không cho lập hồi tố; thời điểm nghiệp vụ lấy theo giờ Việt Nam từ hệ thống.
- Mã phiếu lấy một lần khi mở biểu mẫu. Khi gửi lại request phải giữ nguyên mã; trùng mã trả HTTP 409, không ghi nhận lần hai.
- Báo cáo nhập theo `NgayXuLy` của phiếu mua Đã duyệt; xuất/doanh thu bán theo `NgayLap`. Kỳ đã chốt đọc số liệu đã lưu, không tính lại từ giá hiện hành.
- Báo cáo tồn tháng cho nhân viên kho tổng hợp và quản lý xem. Đây là truy vấn không ghi dữ liệu; báo cáo doanh thu, báo cáo mua và chốt/khóa kỳ vẫn chỉ dành cho quản lý.

**Đã chốt:** mọi phiếu mua đều cần Quản lý duyệt hoặc từ chối theo V6; không áp dụng ngưỡng số lượng lớn.

## API và dữ liệu gửi lên

Mọi mã danh mục/phiếu là **chuỗi**, dùng mã có sẵn trong Database. JSON dùng camelCase. Thuộc tính ngoài DTO bị từ chối để tránh âm thầm nhận dữ liệu của schema cũ.

| API | Chức năng |
|---|---|
| `/api/v1/units`, `/product-types`, `/products`, `/suppliers` | Đọc danh mục; quản lý được thêm/sửa/xóa theo ràng buộc |
| `GET /api/v1/purchases/new-code`, `GET /api/v1/sales/new-code` | Lấy mã phiếu; mã nằm ở `data` trong JSON |
| `/api/v1/purchases` | Tra cứu/lập; `PUT /{code}` sửa phiếu chờ của người lập; `POST /{code}/approve` hoặc `/reject` |
| `/api/v1/sales` | Tra cứu/lập phiếu bán đã thanh toán |
| `GET /api/v1/inventory/stock`, `GET /api/v1/inventory/as-of?date=yyyy-MM-dd` | Tồn hiện tại/theo ngày |
| `GET /api/v1/reports/inventory?yearMonth=yyyy-MM` | Báo cáo tồn tháng: kho và quản lý |
| `GET /api/v1/reports/sales-revenue?yearMonth=yyyy-MM` | Phần doanh thu bán hàng |
| `GET /api/v1/reports/purchases?yearMonth=yyyy-MM` | Tổng hợp mua hàng |

Tạo phiếu mua (thay mã bằng dữ liệu thật từ API/Database):

```json
{
  "voucherCode": "PM0001",
  "supplierId": "DEMO_NCC001",
  "lines": [{ "productId": "DEMO_SP001", "quantity": 2, "unitPrice": 100.01 }]
}
```

Tạo phiếu bán:

```json
{
  "voucherCode": "PB0001",
  "customerName": null,
  "paymentMethod": "Cash",
  "receivedAmount": 500,
  "lines": [{ "productId": "DEMO_SP001", "quantity": 1 }]
}
```

`paymentMethod` chỉ nhận `Cash` hoặc `BankTransfer`. Phiếu mua/sản phẩm cho số lượng theo đơn vị; phiếu bán cộng tổng số lượng các dòng cùng sản phẩm để kiểm tra tồn. `receiptDate` trên request tạo phiếu là tùy chọn, nếu có phải là ngày hiện tại. Update phiếu mua không đổi mã hoặc ngày lập.

## Chạy và kiểm thử

Giữ connection string `JewelryStore_Dev` trong User Secrets đã cấu hình. Không cần xóa/tạo lại Database khi lấy nhánh này; schema không đổi.

```powershell
dotnet restore .\src\JewelryStore.Web\JewelryStore.Web.csproj
dotnet build .\src\JewelryStore.Web\JewelryStore.Web.csproj
dotnet run --project .\src\JewelryStore.Web\JewelryStore.Web.csproj
```

Test không cần SQL Server (các test SQL sẽ báo skipped nếu chưa cấu hình):

```powershell
dotnet test .\tests\JewelryStore.Tests\JewelryStore.Tests.csproj
```

Chạy đầy đủ trên SQL Server test riêng hoặc instance local phục vụ phát triển:

```powershell
$env:TEST_SQLSERVER_CONNECTION = "Server=localhost;Database=master;Trusted_Connection=True;TrustServerCertificate=True"
try {
    dotnet test .\tests\JewelryStore.Tests\JewelryStore.Tests.csproj
} finally {
    Remove-Item Env:TEST_SQLSERVER_CONNECTION -ErrorAction SilentlyContinue
}
```

Harness chỉ nhận đầu vào `Database=master`, tự tạo database `JewelryStore_Test_<GUID>` riêng cho từng ca bằng migrations chính thức, rồi chỉ xóa đúng database đó. Không xóa master hoặc `JewelryStore_Dev`. Tài khoản test cần quyền tạo database. CI `Backend SQL Server tests` dùng SQL Server 2022 tạm thời và kiểm tra không có ca bị skipped.

## Phần chờ tích hợp

- Đăng nhập dùng tài khoản/claims thật từ `NGUOIDUNG`. Các `X-Dev-*` header đã được bỏ; thử API bằng cookie và antiforgery token theo [hướng dẫn Auth](../auth/AUTH_INTEGRATION.md#kết-nối-giao-diện-với-api).
- Màn hình `/reports/inventory` đã nối Service thật, xem [hướng dẫn báo cáo tồn](../report/INVENTORY_REPORT_ACCESS.md). Các màn hình mua/bán còn chờ tích hợp; khi ghép Razor, giữ mã phiếu khi người dùng gửi lại và dùng DTO mới.
- Dịch vụ, kiểm kê, chốt/khóa kỳ và tổng doanh thu bán + dịch vụ thuộc phần tích hợp tiếp theo.
- Schema hiện tại không có bảng khách hàng/sổ kho riêng: không tạo API CRUD khách hàng hoặc thêm bảng để giữ mô hình cũ. Tra cứu bán hàng dùng mã phiếu/tên khách; mua hàng có thông tin nhà cung cấp.
