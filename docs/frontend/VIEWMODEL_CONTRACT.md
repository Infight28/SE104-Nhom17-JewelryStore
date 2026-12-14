# Hợp Đồng Tích Hợp Frontend Razor Views & Backend (`VIEWMODEL_CONTRACT.md`)

**Người phụ trách Frontend:** Lê Hoàng Gia Bảo (`feature/frontend-giabao`)  
**Mục tiêu:** Tài liệu hóa toàn bộ Route, Controller, Razor Views, Strongly-Typed ViewModels và cơ chế phân quyền để các thành viên Database / Backend / Auth (**Dương Thùy Trâm**, **Bùi Quốc Cường**, **Hoàng Đức Bảo**, **Lê Văn Viễn**) thay thế tầng `FrontendPreview` (`InMemoryPreviewStore`) bằng SQL Server + EF Core Services thật mà **không cần viết lại Razor Views**.

---

## 1. Kiến trúc tách lớp hiện tại trên `feature/frontend-giabao`

1. **Tài nguyên tĩnh mới (không đụng Prototype cũ / CI):**
   - `wwwroot/css/app.css` — Hệ giao diện Classic Obsidian (`#11151f`) & Champagne Gold (`#b28222` / `#d8b56a`), số liệu dùng `Montserrat` (`lining-nums tabular-nums`), hỗ trợ in phiếu A4 (`@media print`) và mô hình 3D.
   - `wwwroot/js/app.js` — **Không sử dụng `localStorage`**. Chỉ xử lý tương tác UI: thêm/xóa dòng động & re-index `Items[i].*`, kiểm tra nhập liệu client (số nguyên/thập phân theo ĐVT, đơn giá dương, SĐT VN), gọi `GET /Stocktakes/StockAsOf?date=YYYY-MM-DD`, và mở modal 3D sản phẩm.
   - `Views/Prototype/Index.cshtml`, `wwwroot/css/prototype.css`, `wwwroot/js/prototype-app.js`, `wwwroot/js/images-map.js`, `wwwroot/images/*.jpg` được **giữ nguyên 100%** (vẫn truy cập tại `/Home/Prototype`) để `scripts/check_static.py` pass hoàn toàn.

2. **Tầng ViewModels (`src/JewelryStore.Web/Models/ViewModels/`):**
   - `CommonViewModels.cs` — `StoreSettingsVm`, `RoleUserVm`, `ApprovalQueueViewModel`, `PermissionMatrixViewModel`, `DashboardViewModel`
   - `AccountViewModels.cs` — `LoginViewModel`, `ChangePasswordViewModel`
   - `CatalogViewModels.cs` — `CategoriesIndexViewModel`, `ProductsIndexViewModel`, `ProductUpsertViewModel`, `SuppliersIndexViewModel`, `ServiceTypesIndexViewModel`
   - `VoucherViewModels.cs` — `Purchase*`, `Sale*`, `Service*`, `ServiceStatusBoard*`, `Stocktake*`, `StockAsOfItemDto`
   - `ReportViewModels.cs` — `InventoryLookupViewModel`, `CustomersIndexViewModel`, `CustomerHistoryViewModel`, `InventoryReportViewModel`, `RevenueReportViewModel`

3. **Tầng cô lập tạm thời (`src/JewelryStore.Web/FrontendPreview/`):**
   - `IPreviewJewelryStore` + `InMemoryPreviewStore` — cung cấp dữ liệu mẫu + đầy đủ 20 kiểm tra nghiệp vụ ở phía server để toàn bộ Razor Views chạy sống trên `http://localhost:5037`.
   - `PreviewAuthConstants` + `RequirePermAttribute` — xác thực Cookie (`SevenTeenCookie`) & kiểm tra phân quyền server-side (trả HTTP 403 / `AccessDenied`).
   - **Không đụng thư mục `Data/` hay `Services/README.md`** để tránh xung đột git merge với nhánh Database/Backend.

---

## 2. Cách thay bằng Backend + SQL Server thật (cho Trâm, Cường, Đức Bảo, Viễn)

Chỉ cần thực hiện 2 bước sạch sẽ khi tích hợp vào `develop`:

1. **Cách nhanh nhất (Drop-in Adapter):** Tạo class `SqlServerJewelryStore : IPreviewJewelryStore` trong `Services/` (Scoped lifetime), inject `AppDbContext` + các Service của Cường (`IPurchaseService`, `ISaleService`, `ICatalogService`), Đức Bảo (`IServiceOrderService`, `IStocktakeService`, `IPeriodService`) và Viễn (`IAuthService`). Sau đó đổi 1 dòng trong `Program.cs`:
   ```csharp
   // Thay thế:
   // builder.Services.AddSingleton<IPreviewJewelryStore, InMemoryPreviewStore>();
   // Bằng:
   builder.Services.AddScoped<IPreviewJewelryStore, SqlServerJewelryStore>();
   ```
2. **Cách tách trực tiếp theo từng Controller:** Mỗi Controller trong `Controllers/` là Controller mỏng, có thể inject trực tiếp Service chuyên biệt của từng thành viên và trả về cùng ViewModel trong `Models/ViewModels/` mà không cần sửa `.cshtml`.

---

## 3. Bảng Route, Quyền Server-Side & ViewModel

| Route | Controller / Action | Quyền yêu cầu (`RequirePerm`) | ViewModel | Razor View |
|---|---|---|---|---|
| `/Account/Login` | `AccountController.Login` | `AllowAnonymous` | `LoginViewModel` | `Views/Account/Login.cshtml` |
| `/Account/ChangePassword` | `AccountController.ChangePassword` | Đã đăng nhập | `ChangePasswordViewModel` | `Views/Account/ChangePassword.cshtml` |
| `/Account/AccessDenied` | `AccountController.AccessDenied` | `AllowAnonymous` (403) | — | `Views/Shared/AccessDenied.cshtml` |
| `/Dashboard` | `DashboardController.Index` | Đã đăng nhập | `DashboardViewModel` | `Views/Dashboard/Index.cshtml` |
| `/Approvals` | `ApprovalsController.Index/Approve/Reject` | `voucher_approve` | `ApprovalQueueViewModel` | `Views/Approvals/Index.cshtml` |
| `/Products` | `ProductsController.Index` | Đã đăng nhập (Tra cứu) | `ProductsIndexViewModel` | `Views/Products/Index.cshtml` |
| `/Products/Create`, `Edit`, `Save`, `ToggleStatus`, `Delete` | `ProductsController` | `catalog_manage` | `ProductUpsertViewModel` | `Views/Products/Upsert.cshtml` |
| `/Categories` | `CategoriesController.Index` / CRUD | Đọc: All • Sửa: `catalog_manage` | `CategoriesIndexViewModel` | `Views/Categories/Index.cshtml` |
| `/Suppliers` | `SuppliersController.Index` / CRUD | Đọc: All • Sửa: `catalog_manage` | `SuppliersIndexViewModel` | `Views/Suppliers/Index.cshtml` |
| `/ServiceTypes` | `ServiceTypesController.Index` / CRUD | Đọc: All • Sửa: `catalog_manage` | `ServiceTypesIndexViewModel` | `Views/ServiceTypes/Index.cshtml` |
| `/Purchases`, `/Purchases/Details/{id}` | `PurchasesController` | Đã đăng nhập (Tra cứu) | `PurchaseIndexViewModel` / `PurchaseDetailViewModel` | `Views/Purchases/Index.cshtml`, `Details.cshtml` |
| `/Purchases/Create`, `Edit`, `Save`, `Cancel` | `PurchasesController` | `purchase_create` *(Khóa cứng OFF ở Quản lý)* | `PurchaseUpsertViewModel` | `Views/Purchases/Upsert.cshtml` |
| `/Sales`, `/Sales/Details/{id}` | `SalesController` | Đã đăng nhập (Tra cứu) | `SaleIndexViewModel` / `SaleDetailViewModel` | `Views/Sales/Index.cshtml`, `Details.cshtml` |
| `/Sales/Create`, `Edit`, `Save`, `Cancel` | `SalesController` | `sale_create` *(Khóa cứng OFF ở Quản lý)* | `SaleUpsertViewModel` | `Views/Sales/Upsert.cshtml` |
| `/Services`, `/Services/Details/{id}`, `/Services/StatusBoard` | `ServicesController` | Đã đăng nhập (Tra cứu) | `ServiceIndexViewModel` / `ServiceDetailViewModel` / `ServiceStatusBoardViewModel` | `Views/Services/Index.cshtml`, `Details.cshtml`, `StatusBoard.cshtml` |
| `/Services/Create`, `Edit`, `Save`, `Cancel`, `CollectPayment`, `DeliverLine` | `ServicesController` | `service_create` *(Khóa cứng OFF ở Quản lý)* | `ServiceUpsertViewModel` | `Views/Services/Upsert.cshtml` |
| `/Stocktakes`, `/Stocktakes/Details/{id}` | `StocktakesController` | Đã đăng nhập (Tra cứu) | `StocktakeIndexViewModel` / `StocktakeDetailViewModel` | `Views/Stocktakes/Index.cshtml`, `Details.cshtml` |
| `/Stocktakes/Create`, `/Stocktakes/StockAsOf?date=YYYY-MM-DD` | `StocktakesController` | `stocktake_create` *(Khóa cứng OFF ở Quản lý)* | `StocktakeCreateViewModel` / JSON `StockAsOfItemDto[]` | `Views/Stocktakes/Create.cshtml` |
| `/Inventory/Lookup` | `InventoryController.Lookup` | Đã đăng nhập (Tra cứu) | `InventoryLookupViewModel` | `Views/Inventory/Lookup.cshtml` |
| `/Customers`, `/Customers/History?phone=...` | `CustomersController` | Đã đăng nhập (Tra cứu) | `CustomersIndexViewModel` / `CustomerHistoryViewModel` | `Views/Customers/Index.cshtml`, `History.cshtml` |
| `/Reports/Inventory`, `/Reports/ChangePeriod` | `ReportsController` | Xem: `report_view` • Chốt/Khóa kỳ: `period_close` | `InventoryReportViewModel` | `Views/Reports/Inventory.cshtml` |
| `/Reports/Revenue` | `ReportsController.Revenue` | `report_view` | `RevenueReportViewModel` | `Views/Reports/Revenue.cshtml` |
| `/Users/Permissions` | `UsersController` | `permission_manage` | `PermissionMatrixViewModel` | `Views/Users/Permissions.cshtml` |
| `/Settings` | `SettingsController.Index` | `settings_manage` | `StoreSettingsVm` | `Views/Settings/Index.cshtml` |
| `/Home/Prototype` | `HomeController.Prototype` | `AllowAnonymous` | — | `Views/Prototype/Index.cshtml` (giữ nguyên) |

---

## 4. Quy tắc phân quyền & 20 yêu cầu nghiệp vụ đã nối sẵn trên UI

- **3 vai trò mặc định & tài khoản demo:**
  - `admin / admin123` (`QuanLy` — Nguyễn Minh Quản): Chỉ xem, duyệt phiếu, cấp phát quyền, quản trị danh mục, báo cáo & chốt/khóa kỳ. **Khóa cứng OFF** 4 quyền lập/sửa/hủy phiếu ở cả giao diện lẫn server (`403 AccessDenied`).
  - `nhanvien / nhanvien123` (`NhanVienBanHang` — Trần Thị Hương): Lập/sửa/hủy phiếu bán & phiếu dịch vụ, thu bổ sung & bàn giao dịch vụ, tra cứu toàn hệ thống. Chặn `403` trên `/Purchases/Create`, `/Stocktakes/Create`, `/Approvals`, `/Reports/*`, `/Users/*`, `/Settings`.
  - `kho / kho123` (`NhanVienKho` — Lê Quốc Khánh): Lập/sửa/hủy phiếu mua hàng & lập phiếu kiểm kê kho, tra cứu toàn hệ thống. Chặn `403` trên `/Sales/Create`, `/Services/Create`, `/Approvals`, `/Reports/*`, `/Users/*`, `/Settings`.
- **Kiểm soát nhập liệu & nghiệp vụ trên Razor Views + Server:**
  - Dấu `*` (`<span class="req">*</span>`), `asp-validation-for`, nút `Lưu` / `Hủy`, `@Html.AntiForgeryToken()`.
  - Đơn giá mua `> 0`; số lượng nguyên (`Chiếc`, `Cặp`, `Viên`) vs thập phân (`Chỉ`, `Lượng`); SĐT VN chuẩn hóa (`0901 111 222`, `+84901111222`); `SP003` thống nhất đơn vị `Lượng`.
  - Kiểm kê kho tải tồn kho theo ngày quá khứ qua `GET /Stocktakes/StockAsOf?date=...` và chặn lưu khi kỳ kế toán đã khóa.
  - Báo cáo doanh thu tách rõ 4 trạng thái `Đã duyệt` / `Chờ duyệt` / `Từ chối` / `Đã hủy`, chỉ cộng `Đã duyệt`.
