using JewelryStore.Web.Models.ViewModels;

namespace JewelryStore.Web.FrontendPreview;

/// <summary>
/// Hằng số vai trò và 10 quyền phân rã dùng chung cho Razor Views &amp; FrontendPreview.
/// Khi Lê Văn Viễn (feature/auth-vien) hoàn thiện Identity/Cookie Auth thực, chỉ cần giữ nguyên
/// các tên Role / Permission key này hoặc map sang Authorization Policy tương ứng.
/// </summary>
public static class PreviewAuthConstants
{
    public const string AuthScheme = "SevenTeenCookie";
    public const string ClaimEmployeeId = "MaNV";
    public const string ClaimFullName = "HoTen";

    public const string RoleManager = "QuanLy";
    public const string RoleSales = "NhanVienBanHang";
    public const string RoleWarehouse = "NhanVienKho";

    public const string PermManageCatalog = "catalog_manage";
    public const string PermCreatePurchase = "purchase_create";
    public const string PermCreateSale = "sale_create";
    public const string PermCreateService = "service_create";
    public const string PermCreateStocktake = "stocktake_create";
    public const string PermApproveVouchers = "voucher_approve";
    public const string PermViewReports = "report_view";
    public const string PermClosePeriod = "period_close";
    public const string PermManageSettings = "settings_manage";
    public const string PermManagePermissions = "permission_manage";

    /// <summary>
    /// Nguyên tắc tách biệt trách nhiệm (Segregation of Duties theo yêu cầu giảng viên):
    /// Quản lý KHÔNG ĐƯỢC lập/sửa/hủy bất kỳ phiếu nghiệp vụ nào trong 4 loại chứng từ.
    /// </summary>
    public static readonly HashSet<string> ManagerLockedOutPermissions = new(StringComparer.OrdinalIgnoreCase)
    {
        PermCreatePurchase,
        PermCreateSale,
        PermCreateService,
        PermCreateStocktake
    };

    public static readonly IReadOnlyList<PermissionDefinitionVm> AllPermissions = new List<PermissionDefinitionVm>
    {
        new() { Key = PermManageCatalog, Label = "Quản lý danh mục (Sản phẩm, Loại SP, ĐVT, NCC, Loại DV)", Group = "Danh mục" },
        new() { Key = PermCreatePurchase, Label = "Lập / sửa / hủy phiếu mua hàng (nhập kho)", Group = "Lập chứng từ" },
        new() { Key = PermCreateSale, Label = "Lập / sửa / hủy phiếu bán hàng", Group = "Lập chứng từ" },
        new() { Key = PermCreateService, Label = "Lập / sửa / hủy phiếu dịch vụ & thu tiền/giao hàng", Group = "Lập chứng từ" },
        new() { Key = PermCreateStocktake, Label = "Lập phiếu kiểm kê kho định kỳ", Group = "Lập chứng từ" },
        new() { Key = PermApproveVouchers, Label = "Duyệt / Từ chối chứng từ (4 loại phiếu)", Group = "Kiểm soát & Duyệt" },
        new() { Key = PermViewReports, Label = "Xem báo cáo tồn kho & doanh thu", Group = "Báo cáo" },
        new() { Key = PermClosePeriod, Label = "Chốt / Khóa / Mở kỳ kế toán", Group = "Báo cáo" },
        new() { Key = PermManageSettings, Label = "Cấu hình quy định hệ thống (THAMSO)", Group = "Hệ thống" },
        new() { Key = PermManagePermissions, Label = "Cấp phát & điều chỉnh phân quyền nhân sự", Group = "Hệ thống" }
    };

    public static HashSet<string> DefaultPermissionsForRole(string role) => role switch
    {
        RoleManager => new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            PermManageCatalog,
            PermApproveVouchers,
            PermViewReports,
            PermClosePeriod,
            PermManageSettings,
            PermManagePermissions
        },
        RoleSales => new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            PermCreateSale,
            PermCreateService
        },
        RoleWarehouse => new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            PermCreatePurchase,
            PermCreateStocktake
        },
        _ => new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    };

    public static string RoleDisplayName(string role) => role switch
    {
        RoleManager => "Quản lý cửa hàng",
        RoleSales => "Nhân viên bán hàng",
        RoleWarehouse => "Nhân viên kho",
        _ => role
    };
}
