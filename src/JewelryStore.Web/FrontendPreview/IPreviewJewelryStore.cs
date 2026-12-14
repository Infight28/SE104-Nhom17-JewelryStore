using JewelryStore.Web.Models.ViewModels;

namespace JewelryStore.Web.FrontendPreview;

public readonly record struct OperationResult(bool Ok, string Message, string? CreatedId = null)
{
    public static OperationResult Success(string message, string? createdId = null) => new(true, message, createdId);
    public static OperationResult Fail(string message) => new(false, message);
}

/// <summary>
/// Giao diện trừu tượng cho dữ liệu &amp; nghiệp vụ của tầng Frontend Razor MVC.
/// Khi Backend SQL Server + EF Core (Trâm, Cường, Đức Bảo, Viễn) hoàn thiện,
/// chỉ cần đăng ký implementation dùng DbContext/Services thật thay thế InMemoryPreviewStore trong Program.cs.
/// </summary>
public interface IPreviewJewelryStore
{
    // Auth & Permissions
    RoleUserVm? Authenticate(string username, string password);
    RoleUserVm? GetUserById(string employeeId);
    bool UserHasPermission(string employeeId, string permissionKey);
    HashSet<string> GetEffectivePermissions(string employeeId);
    OperationResult ChangePassword(string employeeId, string currentPassword, string newPassword);
    PermissionMatrixViewModel GetPermissionMatrix();
    OperationResult UpdateUserPermissions(string actorEmployeeId, string targetEmployeeId, IEnumerable<string> requestedPermissions);
    OperationResult ResetRoleDefaultPermissions(string actorEmployeeId, string targetEmployeeId);

    // Settings
    StoreSettingsVm GetSettings();
    OperationResult UpdateSettings(StoreSettingsVm vm);

    // Dashboard & Approvals
    DashboardViewModel GetDashboard(string employeeId);
    ApprovalQueueViewModel GetApprovalQueue(string employeeId, string filterType);
    int GetPendingApprovalCount();
    OperationResult ApproveVoucher(string actorEmployeeId, string voucherType, string voucherId);
    OperationResult RejectVoucher(string actorEmployeeId, string voucherType, string voucherId, string reason);

    // Catalogs: Units, Categories, Products, Suppliers, ServiceTypes
    CategoriesIndexViewModel GetCategoriesAndUnits(bool canManageCatalog);
    OperationResult CreateUnit(UnitFormVm vm);
    OperationResult ToggleUnitStatus(string unitId);
    OperationResult CreateCategory(CategoryFormVm vm);
    OperationResult UpdateCategoryMargin(string categoryId, decimal profitMarginPercent);
    OperationResult ToggleCategoryStatus(string categoryId);

    ProductsIndexViewModel GetProductsIndex(string query, string categoryFilter, string statusFilter, bool canManageCatalog);
    ProductUpsertViewModel GetProductUpsertModel(string? productId);
    OperationResult SaveProduct(ProductUpsertViewModel vm);
    OperationResult ToggleProductStatus(string productId);
    OperationResult DeleteProduct(string productId);

    SuppliersIndexViewModel GetSuppliersIndex(string query, bool canManageCatalog);
    OperationResult CreateSupplier(SupplierFormVm vm);
    OperationResult ToggleSupplierStatus(string supplierId);
    OperationResult DeleteSupplier(string supplierId);

    ServiceTypesIndexViewModel GetServiceTypesIndex(bool canManageCatalog);
    OperationResult CreateServiceType(ServiceTypeFormVm vm);
    OperationResult UpdateServiceTypePrice(string serviceTypeId, decimal unitPrice);
    OperationResult ToggleServiceTypeStatus(string serviceTypeId);
    OperationResult DeleteServiceType(string serviceTypeId);

    // Purchases
    PurchaseIndexViewModel GetPurchasesIndex(string query, string supplierFilter, string statusFilter, string fromDate, string toDate, bool canCreate);
    PurchaseUpsertViewModel GetPurchaseUpsertModel(string? voucherId);
    OperationResult SavePurchase(string actorEmployeeId, PurchaseUpsertViewModel vm);
    PurchaseDetailViewModel? GetPurchaseDetail(string voucherId, string actorEmployeeId);
    OperationResult CancelPurchase(string actorEmployeeId, string voucherId, string reason);

    // Sales
    SaleIndexViewModel GetSalesIndex(string query, string statusFilter, string fromDate, string toDate, bool canCreate);
    SaleUpsertViewModel GetSaleUpsertModel(string? voucherId);
    OperationResult SaveSale(string actorEmployeeId, SaleUpsertViewModel vm);
    SaleDetailViewModel? GetSaleDetail(string voucherId, string actorEmployeeId);
    OperationResult CancelSale(string actorEmployeeId, string voucherId, string reason);

    // Services
    ServiceIndexViewModel GetServicesIndex(string query, string approvalFilter, string progressFilter, string fromDate, string toDate, bool canCreate);
    ServiceUpsertViewModel GetServiceUpsertModel(string? voucherId);
    OperationResult SaveService(string actorEmployeeId, ServiceUpsertViewModel vm);
    ServiceDetailViewModel? GetServiceDetail(string voucherId, string actorEmployeeId);
    OperationResult CancelService(string actorEmployeeId, string voucherId, string reason);
    OperationResult CollectServicePayment(string actorEmployeeId, string voucherId, int lineId, decimal additionalAmount);
    OperationResult DeliverServiceLine(string actorEmployeeId, string voucherId, int lineId);
    ServiceStatusBoardViewModel GetServiceStatusBoard(string query, string lineStatusFilter, bool canProcessService);

    // Stocktakes
    StocktakeIndexViewModel GetStocktakesIndex(string query, string statusFilter, bool canCreate);
    StocktakeCreateViewModel GetStocktakeCreateModel(string? isoDate);
    (bool Ok, bool Locked, string NormalizedDate, string? Error, List<StockAsOfItemDto> Items) GetStockAsOfDate(string isoDate);
    OperationResult CreateStocktake(string actorEmployeeId, string stocktakeDate, string note, List<StocktakeLineInputVm> lines);
    StocktakeDetailViewModel? GetStocktakeDetail(string voucherId, string actorEmployeeId);

    // Lookups & Reports
    InventoryLookupViewModel GetInventoryLookup(string query, string categoryFilter, string stockFilter);
    CustomersIndexViewModel GetCustomersIndex(string query);
    CustomerHistoryViewModel? GetCustomerHistory(string normalizedPhone);
    InventoryReportViewModel GetInventoryReport(int month, int year, bool canManagePeriod);
    OperationResult ChangePeriodStatus(string actorEmployeeId, int month, int year, string targetAction);
    RevenueReportViewModel GetRevenueReport(string fromDate, string toDate);
}
