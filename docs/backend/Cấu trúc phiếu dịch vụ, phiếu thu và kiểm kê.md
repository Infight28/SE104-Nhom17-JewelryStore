# HỢP ĐỒNG DỮ LIỆU & NGHIỆP VỤ: DỊCH VỤ, THU TIỀN, KIỂM KÊ & KHÓA KỲ

- **Module:** Backend Dịch vụ & Kiểm kê (SevenTeen Jewellers — SE104 Nhóm 17)
- **Phụ trách:** Hoàng Đức Bảo (`feature/backend-services-ducbao`)
- **Tài liệu đối chiếu:** Đặc tả yêu cầu Nhóm 17 (`BM6/QĐ6`, `BM10/QĐ10`, `BM11/QĐ11`, `BM12/QĐ12`, `BM14/QĐ14`, `QĐ15`), `docs/database/DB_CONTRACT.md`, `docs/requirements/ROLE_MATRIX.md`, `docs/frontend/VIEWMODEL_CONTRACT.md`
- **Mục đích:** Chốt cấu trúc dữ liệu, trạng thái, công thức và chữ ký Service trước khi nối SQL Server thật.

---

## 1. Quy tắc chung & Phân quyền Server-Side

| Hành động | Quyền (`PermissionKey`) | Vai trò mặc định | Ràng buộc cứng |
|---|---|---|---|
| Tra cứu phiếu dịch vụ, phiếu thu, kiểm kê | Đã đăng nhập | Quản lý, NV Bán, NV Kho | Chỉ xem, không thay đổi dữ liệu |
| Lập / Sửa / Hủy phiếu dịch vụ, Thu tiền, Bàn giao | `service_create` | NV Bán hàng | **Khóa cứng OFF với Quản lý** |
| Chuyển ngược dòng dịch vụ `Đã giao` → `Chưa giao` | `voucher_approve` (hoặc quyền đặc biệt Quản lý) | Quản lý | Bắt buộc nhập lý do + lưu nhật ký |
| Lập phiếu kiểm kê kho | `stocktake_create` | NV Kho | **Khóa cứng OFF với Quản lý** |
| Duyệt / Từ chối phiếu dịch vụ & phiếu kiểm kê | `voucher_approve` | Quản lý | **Người duyệt ≠ Người lập phiếu** |
| Xem báo cáo doanh thu dịch vụ | `report_view` | Quản lý | Chỉ cộng chứng từ `Đã duyệt` |
| Chốt / Khóa / Mở lại kỳ kế toán | `period_close` | Quản lý | Mở lại kỳ `Đã khóa` bắt buộc có lý do |

> **Quy tắc chung cho mọi chứng từ:**
> - Dùng `decimal` cho mọi số tiền và số lượng (`decimal(18,0)` cho VNĐ, `decimal(18,3)` cho số lượng tồn/kiểm kê). Không dùng `float`/`double`.
> - Không dùng SĐT hay tên đăng nhập làm khóa chính (`PK`).
> - Mọi thao tác thay đổi dữ liệu có ngày chứng từ rơi vào kỳ **`Đã khóa`** đều bị chặn ở tầng Service.

---

## 2. Cấu trúc Phiếu dịch vụ (`BM6`, `BM10`, `BM11` — `QĐ6`, `QĐ10`, `QĐ11`)

### 2.1. Thông tin chung phiếu dịch vụ (`ServiceOrder` / `PhieuDichVu`)

| Trường (C# DTO / Entity) | Kiểu dữ liệu | Bắt buộc | Mô tả & Ràng buộc |
|---|---|:---:|---|
| `VoucherId` | `string` (`PDV0001`) | ✓ | Mã phiếu duy nhất, sinh tự động, không cho sửa |
| `VoucherDate` | `DateOnly` | ✓ | Ngày lập phiếu; không thuộc kỳ `Đã khóa` |
| `CustomerId` | `int?` / `string?` | — | FK tới bảng `Customer` (nếu có) |
| `CustomerName` | `string` | ✓ | Tên khách hàng (snapshot tại thời điểm lập) |
| `CustomerPhone` | `string` | ✓ | SĐT khách hàng (chuẩn hóa định dạng SĐT VN, VD `0901111222`) |
| `MinPrepayPercent` | `decimal` | ✓ | Snapshot tỷ lệ trả trước tối thiểu lúc lập phiếu (mặc định `50%`, theo QĐ15 không bị ảnh hưởng khi đổi quy định sau này) |
| `TotalAmount` | `decimal` | ✓ | `SUM(Lines.LineTotal)` |
| `TotalCollected` | `decimal` | ✓ | Tổng tiền đã thu từ các phiếu thu hợp lệ (gồm trả trước + thu bổ sung + thu còn lại) |
| `TotalRemaining` | `decimal` | ✓ | `MAX(0, TotalAmount - TotalCollected)` |
| `ApprovalStatus` | `string` | ✓ | `Chờ duyệt` \| `Đã duyệt` \| `Từ chối` \| `Đã hủy` |
| `ProgressStatus` | `string` | ✓ | `Chưa hoàn thành` \| `Hoàn thành` *(tự động `Hoàn thành` khi 100% dòng là `Đã giao` theo QĐ10/QĐ11)* |
| `CreatorId` / `CreatorName` | `string` | ✓ | Nhân viên lập phiếu |
| `ApproverId` / `ApproverName` | `string?` | — | Quản lý duyệt/từ chối (`ApproverId != CreatorId`) |
| `ApprovedAt` | `DateTime?` | — | Thời điểm duyệt/từ chối |
| `NoteReason` | `string?` | — | Lý do từ chối hoặc hủy phiếu (bắt buộc khi Từ chối/Hủy) |

### 2.2. Chi tiết dòng dịch vụ (`ServiceOrderLine` / `ChiTietPhieuDichVu`)

| Trường (C# DTO / Entity) | Kiểu dữ liệu | Bắt buộc | Mô tả & Ràng buộc |
|---|---|:---:|---|
| `LineId` | `int` | ✓ | Định danh dòng trong phiếu |
| `ServiceTypeId` | `string` | ✓ | FK tới `ServiceCatalog` (`DV001`, ...), phải đang hoạt động khi lập mới |
| `ServiceTypeName` | `string` | ✓ | Tên loại dịch vụ (snapshot theo QĐ3) |
| `BaseUnitPrice` | `decimal` | ✓ | Đơn giá cơ bản của loại dịch vụ (snapshot lúc lập, không đổi khi danh mục đổi giá theo QĐ3/QĐ15) |
| `ExtraCost` | `decimal` | ✓ | Chi phí riêng cho từng trường hợp (`>= 0`) |
| `CalculatedUnitPrice` | `decimal` | ✓ | `BaseUnitPrice + ExtraCost` *(QĐ6)* |
| `Quantity` | `int` | ✓ | Số lượng (`>= 1`, số nguyên) |
| `LineTotal` | `decimal` | ✓ | `CalculatedUnitPrice * Quantity` *(QĐ6)* |
| `PrepaidAmount` | `decimal` | ✓ | Tiền trả trước ban đầu của dòng; phải `>= Math.Ceiling(LineTotal * MinPrepayPercent / 100)` và `<= LineTotal` *(QĐ6)* |
| `CollectedAmount` | `decimal` | ✓ | Tổng đã thu của dòng (= `PrepaidAmount` + các đợt thu bổ sung/còn lại) |
| `RemainingAmount` | `decimal` | ✓ | `MAX(0, LineTotal - CollectedAmount)` |
| `DeliveryDate` | `DateOnly` | ✓ | Ngày giao dự kiến (`>= VoucherDate`) |
| `LineStatus` | `string` | ✓ | `Chưa giao` (mặc định) \| `Đã giao` *(QĐ6/QĐ11)* |
| `DeliveredAt` | `DateTime?` | — | Thời điểm bàn giao |
| `Note` | `string?` | — | Ghi chú kỹ thuật (ni tay, nội dung khắc, ...) |
| `StatusRevertReason` | `string?` | — | Lý do chuyển ngược `Đã giao` → `Chưa giao` (bắt buộc khi chuyển ngược theo QĐ11) |

### 2.3. Quy tắc chuyển trạng thái Phiếu dịch vụ

- **Lập mới:** `ApprovalStatus = Chờ duyệt`, `ProgressStatus = Chưa hoàn thành`, tất cả dòng `LineStatus = Chưa giao`. Đồng thời tự tạo 1 phiếu thu loại `Thu trả trước` ứng với tổng `PrepaidAmount`.
- **Sửa phiếu:** Chỉ cho sửa khi `ApprovalStatus == Chờ duyệt`, chưa có đợt thu bổ sung, chưa bàn giao dòng nào, và kỳ kế toán đang `Mở`.
- **Hủy phiếu:** Chỉ cho hủy khi `ApprovalStatus == Chờ duyệt` (hoặc chưa hoàn thành/chưa khóa kỳ), bắt buộc nhập lý do hủy; các phiếu thu gắn kèm chuyển trạng thái hủy/không tính doanh thu.
- **Duyệt / Từ chối:** Chỉ Quản lý (`voucher_approve`), `ApproverId != CreatorId`, chỉ áp dụng khi `ApprovalStatus == Chờ duyệt`. Từ chối bắt buộc có lý do.
- **Bàn giao dòng (`Chưa giao` → `Đã giao`):** Chỉ thực hiện khi phiếu `Đã duyệt` và kỳ không khóa. Khi toàn bộ dòng đều `Đã giao`, phiếu tự chuyển `ProgressStatus = Hoàn thành`.
- **Chuyển ngược (`Đã giao` → `Chưa giao`):** Chỉ người có quyền (`voucher_approve`), bắt buộc nhập lý do (`StatusRevertReason`), phiếu tự quay lại `ProgressStatus = Chưa hoàn thành`.

---

## 3. Cấu trúc Phiếu thu tiền dịch vụ (`ServicePayment` / `PhieuThuDichVu`)

Hỗ trợ thu tiền nhiều đợt: **Trả trước** (lúc lập phiếu), **Thu bổ sung** (trong quá trình xử lý), và **Thu phần còn lại** (khi khách nhận hàng).

| Trường (C# DTO / Entity) | Kiểu dữ liệu | Bắt buộc | Mô tả & Ràng buộc |
|---|---|:---:|---|
| `PaymentId` | `string` (`PT0001`) | ✓ | Mã phiếu thu duy nhất |
| `ServiceVoucherId` | `string` | ✓ | FK tới `ServiceOrder.VoucherId` |
| `ServiceLineId` | `int?` | — | FK tới dòng dịch vụ cụ thể (hỗ trợ thu theo dòng như `CollectServicePayment` của Frontend, hoặc `null` nếu thu theo tổng phiếu) |
| `PaymentDate` | `DateOnly` | ✓ | Ngày thu tiền (`>= VoucherDate`, không thuộc kỳ `Đã khóa`) |
| `Amount` | `decimal` | ✓ | Số tiền thu (`> 0` và `<= RemainingAmount` của dòng/phiếu) |
| `PaymentKind` | `string` | ✓ | `Thu trả trước` \| `Thu bổ sung` \| `Thu phần còn lại` |
| `PaymentMethod` | `string` | ✓ | `Tiền mặt` \| `Chuyển khoản` |
| `CollectorId` / `CollectorName` | `string` | ✓ | Nhân viên thu tiền (`service_create`) |
| `Note` | `string?` | — | Ghi chú đợt thu |
| `IsCancelled` | `bool` | ✓ | `true` nếu phiếu dịch vụ bị hủy/từ chối (không tính vào doanh thu) |

**Logic tự phân loại `PaymentKind`:**
- Lúc lập phiếu dịch vụ: `Thu trả trước`.
- Khi thu thêm (`CollectServicePayment`): nếu `Amount == RemainingAmount` → `Thu phần còn lại`; nếu `0 < Amount < RemainingAmount` → `Thu bổ sung`.
- **Chặn thu tiền** khi: phiếu dịch vụ đang `Từ chối` hoặc `Đã hủy`, `Amount <= 0`, `Amount > RemainingAmount`, hoặc ngày thu nằm trong kỳ `Đã khóa`.

---

## 4. Cấu trúc Phiếu kiểm kê kho (`BM12` — `QĐ12`)

### 4.1. Thông tin chung (`Stocktake` / `PhieuKiemKe`)

| Trường (C# DTO / Entity) | Kiểu dữ liệu | Bắt buộc | Mô tả & Ràng buộc |
|---|---|:---:|---|
| `VoucherId` | `string` (`KK0001`) | ✓ | Mã phiếu kiểm kê duy nhất |
| `StocktakeDate` | `DateOnly` | ✓ | Ngày chốt kiểm kê; không thuộc kỳ `Đã khóa` |
| `CreatorId` / `CreatorName` | `string` | ✓ | Nhân viên kho lập phiếu (`stocktake_create`) |
| `Note` | `string?` | — | Ghi chú đợt kiểm kê |
| `ApprovalStatus` | `string` | ✓ | `Chờ duyệt` \| `Đã duyệt` \| `Từ chối` |
| `ApproverId` / `ApproverName` | `string?` | — | Quản lý xác nhận (`ApproverId != CreatorId`) |
| `ApprovedAt` | `DateTime?` | — | Thời điểm xác nhận/từ chối |
| `RejectReason` | `string?` | — | Lý do từ chối (bắt buộc khi từ chối) |

### 4.2. Chi tiết kiểm kê (`StocktakeLine` / `ChiTietKiemKe`)

| Trường (C# DTO / Entity) | Kiểu dữ liệu | Bắt buộc | Mô tả & Ràng buộc |
|---|---|:---:|---|
| `ProductId` | `string` | ✓ | FK tới `Product` (`SP001`, ...), không trùng sản phẩm trong cùng phiếu |
| `ProductName` | `string` | ✓ | Snapshot tên sản phẩm |
| `UnitName` | `string` | ✓ | Snapshot ĐVT (`Chỉ`, `Lượng`, `Chiếc`, `Cặp`, `Viên`, ...) |
| `AllowDecimal` | `bool` | ✓ | Theo ĐVT (`true`: Chỉ/Lượng/Gram/Carat; `false`: Chiếc/Cặp/Viên) |
| `SystemQuantity` | `decimal` | ✓ | Tồn hệ thống tính đến cuối ngày `StocktakeDate` (từ sổ phát sinh nhập/xuất đã duyệt) |
| `ActualQuantity` | `decimal` | ✓ | Tồn thực tế (`>= 0`; nếu `AllowDecimal == false` bắt buộc là số nguyên) |
| `Difference` | `decimal` | ✓ | `Math.Round(ActualQuantity - SystemQuantity, 3)` *(QĐ12)* |
| `Reason` | `string` | Có điều kiện | **Bắt buộc không được rỗng khi `Difference != 0`** *(QĐ12)* |

> **Chốt quan trọng với Database & Frontend (QĐ12):**
> Theo `QĐ12` trang 6 đặc tả và commit `05362c7` của Frontend: *"Sau khi xác nhận, phiếu kiểm kê được lưu để phục vụ tra cứu và báo cáo. **Việc lập phiếu kiểm kê không làm thay đổi số lượng tồn kho trên hệ thống.**"* (Nếu cần điều chỉnh tồn kho thực tế, cửa hàng lập chứng từ nhập/xuất hợp lệ riêng, không tự ghi đè tồn kho từ phiếu kiểm kê).

---

## 5. Cấu trúc Kỳ kế toán (`AccountingPeriod` / `KyKeToan`)

| Trường | Kiểu dữ liệu | Bắt buộc | Mô tả & Ràng buộc |
|---|---|:---:|---|
| `Year` | `int` | ✓ | Năm kế toán (VD: `2026`) |
| `Month` | `int` | ✓ | Tháng kế toán (`1..12`), khóa duy nhất `(Year, Month)` |
| `Status` | `string` | ✓ | `Mở` \| `Đã chốt` \| `Đã khóa` |
| `UpdatedById` / `UpdatedByName` | `string` | ✓ | Quản lý thực hiện (`period_close`) |
| `UpdatedAt` | `DateTime` | ✓ | Thời điểm cập nhật |
| `Reason` | `string?` | Có điều kiện | Bắt buộc có lý do khi mở lại kỳ từ `Đã khóa` → `Mở` |

**Luồng chuyển trạng thái hợp lệ:**
- `Mở` → `Đã chốt` (chốt số liệu tạm cuối tháng)
- `Mở` hoặc `Đã chốt` → `Đã khóa` (khóa cứng toàn bộ chứng từ trong tháng)
- `Đã chốt` → `Mở` (mở lại bình thường)
- `Đã khóa` → `Mở` (chỉ Quản lý có `period_close`, **bắt buộc ghi lý do** và lưu nhật ký kiểm soát)

---

## 6. Cấu trúc Dữ liệu Báo cáo Doanh thu Dịch vụ (`BM14` — `QĐ14`)

- **Đầu vào:** Theo `Month` + `Year` (BM14 chuẩn) hoặc khoảng ngày `FromDate..ToDate` (tương thích `RevenueReportViewModel` của Frontend).
- **Quy tắc tính doanh thu dịch vụ:**
  - Chỉ tính các phiếu dịch vụ có `ApprovalStatus == Đã duyệt` (và các phiếu thu không bị hủy gắn với phiếu dịch vụ đã duyệt).
  - Tách riêng thống kê theo 4 trạng thái (`Đã duyệt`, `Chờ duyệt`, `Từ chối`, `Đã hủy`) để hiển thị đối chiếu.
  - Bảng chi tiết theo ngày (chỉ liệt kê ngày có phát sinh giao dịch): `Date`, `TransactionCount`, `Revenue`, `Percentage` (`%` trên tổng doanh thu dịch vụ trong kỳ).
  - Bảng Top loại dịch vụ theo doanh thu: `ServiceTypeId`, `ServiceTypeName`, `Quantity`, `Revenue`.

---

## 7. Danh sách Services & DTOs đã chuẩn bị trên nhánh `feature/backend-services-ducbao`

### DTOs (`src/JewelryStore.Web/Models/DTOs/Services/`)
- `CommonBackendDtos.cs` — `ServiceOperationResult`, `ServiceOperationResult<T>`, `ActorContext`, constants trạng thái & quyền (`VoucherApprovalStatuses`, `ServiceProgressStatuses`, `ServiceLineStatuses`, `PaymentKinds`, `PaymentMethods`, `AccountingPeriodStatuses`, `BackendPermissionKeys`)
- `ServiceOrderDtos.cs` — `CreateServiceOrderRequest`, `UpdateServiceOrderRequest`, `ServiceOrderLineRequest`, `ServiceOrderDto`, `ServiceOrderLineDto`, `ServiceOrderFilterRequest`, `DeliverServiceLineRequest`, `RevertServiceLineRequest`
- `ServicePaymentDtos.cs` — `CollectServicePaymentRequest`, `ServicePaymentDto`
- `StocktakeDtos.cs` — `CreateStocktakeRequest`, `StocktakeLineRequest`, `StocktakeDto`, `StocktakeLineDto`, `StocktakeFilterRequest`, `StockAsOfDto`
- `AccountingPeriodDtos.cs` — `ChangePeriodStatusRequest`, `AccountingPeriodDto`
- `ServiceRevenueReportDtos.cs` — `ServiceRevenueReportRequest`, `ServiceRevenueReportDto`, `DailyServiceRevenueDto`, `TopServiceRevenueDto`, `ServiceRevenueStatusSummaryDto`

### Services (`src/JewelryStore.Web/Services/`)
- `Contracts/IServiceOrderService.cs` — Lập, sửa, hủy, duyệt, từ chối, bàn giao, đảo trạng thái, tra cứu phiếu dịch vụ
- `Contracts/IServicePaymentService.cs` — Thu trả trước, thu bổ sung, thu phần còn lại, tra cứu lịch sử thu
- `Contracts/IStocktakeService.cs` — Lấy tồn theo ngày, lập, duyệt/từ chối, tra cứu phiếu kiểm kê
- `Contracts/IAccountingPeriodService.cs` — Kiểm tra khóa kỳ, chốt/khóa/mở lại kỳ kế toán
- `Contracts/IServiceRevenueReportService.cs` — Tổng hợp dữ liệu báo cáo doanh thu dịch vụ theo tháng/khoảng ngày
- `Contracts/IBackendModuleStores.cs` — Repository interfaces (`IServiceOrderRepository`, `IServicePaymentRepository`, `IStocktakeRepository`, `IAccountingPeriodRepository`, `IStockLookupProvider`, `IServiceCatalogProvider`) + `IUnitOfWork` (Service gọi `SaveChangesAsync` đúng 1 lần cuối mỗi thao tác → phiếu, dòng và phiếu thu lưu nguyên tử).

### Database thật (SQL Server, EF Core)
- `Models/Entities/ServiceModuleEntities.cs` + `Data/Configurations/ServiceModuleConfigurations.cs` — bảng `ServiceTypes` (seed DV001–DV007 theo Prototype), `ServiceOrders`, `ServiceOrderLines`, `ServicePayments`, `Stocktakes`, `StocktakeLines`, `AccountingPeriodLogs`; PK `int` tự tăng + mã phiếu (`PDV/PT/KK0001`) unique; tiền `decimal(18,0)`, số lượng kiểm kê `decimal(18,3)`; CHECK cho trạng thái, số tiền ≥ 0, thu không vượt thành tiền dòng, kiểm kê lệch phải có lý do.
- `Data/ServiceModuleDbContext.cs` — kế thừa `SalesInventoryDbContext` để **dùng chung một database** với module Mua/Bán: bảng `AccountingPeriods` (khóa kỳ chặn cả bán hàng lẫn dịch vụ), `Products` + sổ kho (tồn theo ngày cho kiểm kê).
- `Services/Implementations/EfServiceModuleStores.cs` — repository EF; tồn theo ngày lấy qua `IInventoryService.GetStockAsOfDateAsync` (không tự tính lại).
- `Services/ServiceModuleServiceCollectionExtensions.cs` — `AddServiceModuleBackend(...)` (gọi trong `Program.cs`).
- `Controllers/Api/ServiceModuleApiControllers.cs` — API `/api/v1/service-orders`, `/api/v1/stocktakes`, `/api/v1/accounting-periods`, `/api/v1/reports/service-revenue`.

**Bảng `AccountingPeriods` (mục 5):** lưu theo cấu trúc chung của module Mua/Bán (`YearMonth` dạng `yyyy-MM`, `Status` = 0 Mở / 1 Đã chốt / 2 Đã khóa, `UpdatedBy`, `UpdatedAt`). Người thực hiện + **lý do** của từng lần chốt/khóa/mở được ghi thêm vào `AccountingPeriodLogs` (nhật ký, không ghi đè), nên không phải đổi cấu trúc bảng dùng chung.

**File copy nguyên văn từ `feature/backend-sales-cuong`** (giống từng byte để khi cả hai PR vào `develop` git gộp không xung đột; **không sửa các file này trên nhánh này**): `JewelryStore.Web.csproj`, `Models/Enums/SalesEnums.cs`, `Models/Entities/CatalogEntities.cs`, `Models/Entities/TransactionEntities.cs`, `Data/Configurations/SalesInventoryConfigurations.cs`, `Data/ISalesInventoryDbContext.cs`, `Data/SalesInventoryDbContext.cs`, `Data/SalesInventoryDbSeeder.cs`, `Models/DTOs/Common/ActorContext.cs`, `Models/DTOs/Common/ServiceResult.cs`, `Models/DTOs/Inventory/InventoryDtos.cs`, `Services/Common/CurrentUserAccessor.cs`, `Services/Common/ValidationHelpers.cs`, `Services/Inventory/InventoryService.cs`, `tests/JewelryStore.Tests/JewelryStore.Tests.csproj`.

---

## 8. Điểm cần nhóm xác nhận nhanh (AI hỏi :V)

1. **Database:** Xác nhận tên bảng & kiểu cột cho `ServiceOrder`, `ServiceOrderLine`, `ServicePayment`, `Stocktake`, `StocktakeLine`, `AccountingPeriod` khớp mục 2–5 ở trên.
2. **Frontend:** Xác nhận thu tiền bổ sung gắn theo `ServiceLineId` (đang dùng trên `ServicesController.CollectPayment`) hay mở rộng thêm thu theo toàn phiếu — hợp đồng hiện hỗ trợ cả hai (`ServiceLineId` nullable).
3. **Cả nhóm:** Xác nhận thống nhất 100% việc **duyệt phiếu kiểm kê KHÔNG tự thay đổi tồn kho hệ thống**.
4. **Cả nhóm:** Xác nhận doanh thu dịch vụ tính theo **tổng số tiền đã thu thực tế trong kỳ (`ServicePayment` của phiếu `Đã duyệt`)** hay theo **tổng giá trị phiếu dịch vụ `Đã duyệt`** (hiện service hỗ trợ rõ cả hai trường `CollectedRevenue` và `ApprovedOrderValue`, mặc định báo cáo BM14 theo số tiền đã thu thực tế theo DFD 2.2.12 trang 19).
5. **Viễn (DB):** Gộp `ServiceModuleDbContext` + `SalesInventoryDbContext` vào `AppDbContext` chung và tạo migration chính thức (nhánh này **không commit migration** theo phân công). Xác nhận thêm bảng `AccountingPeriodLogs` và `ServiceTypes`.
6. **Cường:** Tồn hệ thống cho kiểm kê đang lấy theo `InventoryService` (tính cả phiếu nhập/bán `Chờ duyệt` + `Đã duyệt`), trong khi mục 4.2 ghi "nhập/xuất đã duyệt" — cần chốt một cách.
7. **Trâm (Auth):** Quyền `service_create`/`stocktake_create`/`period_close` đang suy từ cờ của `ICurrentUserAccessor` (lập phiếu bán / lập phiếu mua / xem báo cáo). Khi có Auth chính thức nên cấp claim riêng.
8. **Quy định (QĐ15):** Tỷ lệ trả trước tối thiểu đang đọc từ cấu hình `ServiceRules:MinPrepayPercent` (mặc định 50), chưa có bảng quy định lưu DB.

---

## 9. Chạy & kiểm thử với SQL Server

```powershell
dotnet build .\src\JewelryStore.Web\JewelryStore.Web.csproj
dotnet test .\tests\JewelryStore.Tests\JewelryStore.Tests.csproj
```
Mặc định 5 test SQL Server được bỏ qua (Skipped). Chạy thẳng trên SQL Server (mỗi lần chạy test tự tạo database tạm `JewelryStore_SE104_ServiceModuleTests_<mã>` rồi xóa khi xong, không đụng DB dev):
```powershell
$env:TEST_SQLSERVER_CONNECTION = "Server=(localdb)\MSSQLLocalDB;Integrated Security=true;TrustServerCertificate=True"
dotnet test .\tests\JewelryStore.Tests\JewelryStore.Tests.csproj
Remove-Item Env:TEST_SQLSERVER_CONNECTION
```
Chạy web: chuỗi kết nối đặt bằng `dotnet user-secrets ... set "ConnectionStrings:DefaultConnection" "..."` (mặc định LocalDB `JewelryStore_SE104_Dev`); tạo bảng bằng migration local (cần `dotnet tool install --global dotnet-ef`; `dotnet ef migrations add ... --context ServiceModuleDbContext` rồi `dotnet ef database update --context ServiceModuleDbContext`), **không commit thư mục Migrations** cho tới khi Viễn chốt. Gọi API ở môi trường Development với header giả lập đăng nhập: `X-Dev-User-Id`, `X-Dev-User-Name`, `X-Dev-Role` = `manager` | `staff` | `kho`.
