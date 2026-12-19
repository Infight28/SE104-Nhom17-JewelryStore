# Backend Mua/Bán & Tồn kho — Bùi Quốc Cường (`feature/backend-sales-cuong`)

## 1. Phạm vi đã triển khai

### 1.1. Danh mục & Khách hàng
- **Đơn vị tính (`Units`)**: CRUD, cờ `AllowDecimal` (phân biệt `Chỉ/Lượng/Gram/Carat` cho phép thập phân vs `Chiếc/Cặp/Viên` chỉ số nguyên), chặn trùng tên, chặn tắt thập phân khi đang có tồn lẻ, chặn xóa vật lý nếu đang gắn với Loại SP.
- **Loại sản phẩm (`ProductTypes`)**: CRUD, tỷ lệ lợi nhuận `0..500%`, chặn đổi ĐVT hoặc xóa vật lý nếu đã có sản phẩm liên kết.
- **Sản phẩm (`Products`)**: CRUD, tự động tính giá bán (`PurchasePrice * (1 + ProfitMarginPercent / 100)`), kiểm tra giá mua > 0 và tồn đầu hợp lệ theo ĐVT, chặn xóa vật lý khi đã phát sinh giao dịch/sổ kho (chỉ chuyển sang `IsActive = false`).
- **Nhà cung cấp (`Suppliers`)**: CRUD, kiểm tra & chuẩn hóa SĐT Việt Nam (`0\d{9,10}` / `+84`), tìm kiếm theo mã/tên/SĐT, chặn xóa vật lý khi đã có phiếu mua hàng.
- **Khách hàng (`Customers`)**: CRUD, kiểm tra & chuẩn hóa SĐT VN, tra cứu đa tiêu chí, xem lịch sử phiếu bán hàng (`GET /api/v1/customers/{id}/history`), tự động liên kết/khởi tạo khách hàng khi lập phiếu bán có SĐT, chặn xóa vật lý khi đã có giao dịch.

### 1.2. Phiếu mua hàng, Phiếu bán hàng & Quy trình gửi duyệt
- **Phiếu mua hàng (`PurchaseReceipts`)**: Lập (Nháp hoặc gửi duyệt ngay), sửa, hủy (bắt buộc lý do ≥ 4 ký tự), gửi duyệt, duyệt, từ chối (bắt buộc lý do ≥ 4 ký tự).
- **Phiếu bán hàng (`SaleReceipts`)**: Lập (tự tính đơn giá bán & lưu snapshot lịch sử, kiểm tra tiền khách đưa và quy tắc chuyển khoản đúng tổng tiền), sửa, hủy, gửi duyệt, duyệt, từ chối.
- **Tách bạch trách nhiệm (Server-side)**:
  - Quản lý bị khóa cứng không được lập/sửa/hủy phiếu mua/bán (`403 Forbidden`).
  - NV Kho chỉ lập/sửa/hủy phiếu mua; NV Bán hàng chỉ lập/sửa/hủy phiếu bán.
  - Người duyệt/từ chối bắt buộc khác người lập phiếu (`ApprovedBy != CreatedBy`).
  - Chặn toàn bộ thao tác lập/sửa/hủy/duyệt/từ chối trong kỳ kế toán đã khóa (`AccountingPeriodStatus.Locked`).

### 1.3. Quy tắc tồn kho theo trạng thái chứng từ & Sổ kho
| Trạng thái chứng từ | Phiếu mua hàng | Phiếu bán hàng | Tính vào doanh thu |
|---|---|---|---|
| `Draft` (Nháp) | Chưa tăng tồn | Chưa trừ tồn | Không |
| `PendingApproval` (Chờ duyệt) | Đã tăng tồn (`PurchaseIn`) | Đã trừ/giữ tồn (`SaleOut`) | Không |
| `Approved` (Đã duyệt) | Chốt tăng tồn, khóa sửa/hủy | Chốt trừ tồn, khóa sửa/hủy | **Có** |
| `Rejected` (Từ chối) | Đảo tồn (`PurchaseReversal`), chặn nếu làm âm tồn | Hoàn tồn (`SaleReversal`) | Không |
| `Cancelled` (Đã hủy) | Đảo tồn nếu hủy từ Chờ duyệt, chặn nếu làm âm tồn | Hoàn tồn nếu hủy từ Chờ duyệt | Không |

- Mọi biến động tồn kho đều chạy trong **DB Transaction nguyên tử**, cập nhật `Product.CurrentStock`, tăng `ConcurrencyVersion` và ghi đầy đủ vào `StockLedgerEntries`.

### 1.4. Hỗ trợ dữ liệu Báo cáo Mua/Bán & Tồn kho
- `GET /api/v1/inventory/stock`: Tra cứu tồn kho hiện tại (mở cho tất cả vai trò), lọc sắp hết/hết hàng/còn hàng.
- `GET /api/v1/inventory/as-of?date=yyyy-MM-dd`: Tồn kho lịch sử tại mốc ngày bất kỳ.
- `GET /api/v1/inventory/ledger`: Sổ phát sinh nhập/xuất kho.
- `GET /api/v1/reports/inventory?yearMonth=2026-12`: Báo cáo tồn kho theo tháng (Tồn đầu, Nhập mua, Xuất bán, Tồn cuối, Giá trị tồn cuối).
- `GET /api/v1/reports/sales-revenue?yearMonth=2026-12`: Báo cáo doanh thu bán hàng theo ngày/tháng (chỉ cộng phiếu `Approved`, kèm bảng phân loại theo 5 trạng thái).
- `GET /api/v1/reports/purchases?yearMonth=2026-12`: Báo cáo tổng hợp mua hàng theo nhà cung cấp.

---

## 2. Thiết kế tích hợp với thành viên khác (tránh conflict)
- **Với Dương Thùy Trâm (`feature/db-schema-tram`)**: Toàn bộ Services phụ thuộc vào `ISalesInventoryDbContext` và các lớp `IEntityTypeConfiguration<T>` tách riêng tại `Data/Configurations/SalesInventoryConfigurations.cs`. Khi gộp vào `DbContext` chung của Trâm, chỉ cần cho `DbContext` chung implement `ISalesInventoryDbContext` và gọi `ApplyConfigurationsFromAssembly`.
- **Với Lê Văn Viễn (`feature/auth-vien`)**: `HttpContextCurrentUserAccessor` đọc chuẩn `ClaimsPrincipal` (`NameIdentifier`, `Name`, `Role`, `perm:*`). Khi gắn ASP.NET Core Identity/Cookie Auth là chạy trực tiếp không cần sửa Services.
- **Với Hoàng Đức Bảo (`feature/backend-services-ducbao`)**: `IPeriodLockChecker` đọc bảng `AccountingPeriods` dùng chung.
- **Với Lê Hoàng Gia Bảo (`feature/frontend-giabao`)**: Toàn bộ API nằm dưới `/api/v1/...`, không đụng vào `/` (Prototype) hay `/Progress`.

---

## 3. Hướng dẫn cài đặt, chạy với SQL Server và chạy Test (Local)

### Bước 1: Kiểm tra .NET 10 SDK
```powershell
dotnet --version
```
*(Nếu chưa có .NET 10 SDK, cài bằng `winget install Microsoft.DotNet.SDK.10` hoặc tải từ https://dotnet.microsoft.com/download/dotnet/10.0).*

### Bước 2: Cấu hình chuỗi kết nối SQL Server bằng User Secrets (KHÔNG ghi vào appsettings.json)
```powershell
dotnet user-secrets --project .\src\JewelryStore.Web\JewelryStore.Web.csproj set "ConnectionStrings:DefaultConnection" "Server=localhost;Database=JewelryStore_SE104_Dev;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True"
```
*(Nếu dùng SQL Express, đổi `Server=localhost` thành `Server=.\SQLEXPRESS`.)*

### Bước 3: Tạo Migration & Cập nhật SQL Server (sau khi thống nhất schema với Trâm)
```powershell
dotnet tool install --global dotnet-ef
dotnet ef migrations add InitialSalesInventory --project .\src\JewelryStore.Web\JewelryStore.Web.csproj --context SalesInventoryDbContext
dotnet ef database update --project .\src\JewelryStore.Web\JewelryStore.Web.csproj --context SalesInventoryDbContext
```

### Bước 4: Build & Chạy toàn bộ bộ test (đúng và sai)
```powershell
dotnet restore .\src\JewelryStore.Web\JewelryStore.Web.csproj
dotnet build .\src\JewelryStore.Web\JewelryStore.Web.csproj
dotnet test .\tests\JewelryStore.Tests\JewelryStore.Tests.csproj
```

Chạy Integration Test trực tiếp trên SQL Server test riêng (không dùng DB demo):
```powershell
$env:TEST_SQLSERVER_CONNECTION = "Server=localhost;Database=JewelryStore_SE104_Test;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True"
dotnet test .\tests\JewelryStore.Tests\JewelryStore.Tests.csproj
Remove-Item Env:TEST_SQLSERVER_CONNECTION
```

### Bước 5: Thử API nhanh ở chế độ Development (khi chưa ghép Auth cookie của Viễn)
Chạy web:
```powershell
dotnet watch run --project .\src\JewelryStore.Web\JewelryStore.Web.csproj
```
Truyền header test vai trò (chỉ hoạt động trong `ASPNETCORE_ENVIRONMENT=Development`):
- Quản lý: `X-Dev-User-Id: NV001`, `X-Dev-User-Name: Nguyễn Minh Quân`, `X-Dev-Role: manager`
- NV Bán hàng: `X-Dev-User-Id: NV002`, `X-Dev-User-Name: Trần Thảo Vy`, `X-Dev-Role: staff`
- NV Kho: `X-Dev-User-Id: NV003`, `X-Dev-User-Name: Lê Quốc Huy`, `X-Dev-Role: kho`

---

## 4. Mẫu mô tả Pull Request vào `develop`

```markdown
## Chức năng đã làm
- Hoàn thiện Models/Entities, DTOs, DbContext (`ISalesInventoryDbContext`), Fluent API + SQL constraints và Seeder dữ liệu mẫu tháng 11–12/2026.
- Triển khai CRUD Danh mục (Đơn vị tính, Loại sản phẩm, Sản phẩm, Nhà cung cấp, Khách hàng + lịch sử mua hàng).
- Triển khai lập/sửa/hủy/gửi duyệt/duyệt/từ chối Phiếu mua hàng và Phiếu bán hàng kèm sổ kho nguyên tử (`StockLedgerEntry`) và chặn tuyệt đối tồn kho âm.
- Triển khai hàng đợi duyệt chứng từ tập trung (`VoucherApprovalService`) đảm bảo người duyệt khác người lập và Quản lý không tự lập/sửa phiếu.
- Triển khai API tồn kho hiện tại, tồn kho theo mốc ngày và báo cáo Tồn kho / Doanh thu bán hàng / Mua hàng theo tháng.
- Bổ sung bộ xUnit tests (`tests/JewelryStore.Tests`) kiểm thử đầy đủ các trường hợp đúng và sai.

## Cách kiểm thử
1. Chạy `dotnet build .\src\JewelryStore.Web\JewelryStore.Web.csproj`.
2. Chạy `dotnet test .\tests\JewelryStore.Tests\JewelryStore.Tests.csproj` (mặc định SQLite relational in-memory hoặc đặt `TEST_SQLSERVER_CONNECTION` để test thẳng trên SQL Server).
3. Chạy `python .\scripts\check_static.py`.

## Kết quả
- [ ] `dotnet build` đạt (cần chạy trên máy có .NET 10 SDK).
- [ ] `dotnet test` đạt toàn bộ test case đúng/sai.
- [ ] Không sửa đổi `prototype/`, không commit mật khẩu/secrets.

## Phần chưa hoàn thành / Chờ tích hợp
- Gộp `SalesInventoryDbContext` vào `DbContext` chính thức sau khi PR `feature/db-schema-tram` được merge.
- Thay cơ chế header Development bằng Cookie/Identity Auth chính thức sau khi PR `feature/auth-vien` được merge.
- Kết nối giao diện Razor Views sau khi PR `feature/frontend-giabao` được merge.
```
