using System.ComponentModel.DataAnnotations;

namespace JewelryStore.Web.Models.ViewModels;

public sealed class StoreSettingsVm
{
    [Required(ErrorMessage = "Tên cửa hàng là bắt buộc.")]
    [Display(Name = "Tên cửa hàng")]
    public string StoreName { get; set; } = "SevenTeen Jewellers";

    [Required(ErrorMessage = "Địa chỉ cửa hàng là bắt buộc.")]
    [Display(Name = "Địa chỉ")]
    public string Address { get; set; } = "17 Lê Lợi, Phường Bến Nghé, Quận 1, TP. Hồ Chí Minh";

    [Required(ErrorMessage = "Số điện thoại hotline là bắt buộc.")]
    [Display(Name = "Hotline")]
    public string Phone { get; set; } = "028 3822 1717";

    [Display(Name = "Mã số thuế")]
    public string TaxCode { get; set; } = "0317171717";

    [Range(0, 100, ErrorMessage = "Tỷ lệ trả trước tối thiểu phải nằm trong khoảng 0% đến 100%.")]
    [Display(Name = "Tỷ lệ trả trước dịch vụ tối thiểu (%)")]
    public decimal ServiceMinPrepayPercent { get; set; } = 50m;

    [Range(0, 1000, ErrorMessage = "Ngưỡng cảnh báo tồn kho tối thiểu phải từ 0 đến 1000.")]
    [Display(Name = "Ngưỡng cảnh báo tồn kho thấp")]
    public decimal LowStockThreshold { get; set; } = 2m;
}

public sealed class RoleUserVm
{
    public string EmployeeId { get; set; } = "";
    public string Username { get; set; } = "";
    public string FullName { get; set; } = "";
    public string Role { get; set; } = "";
    public string RoleDisplay { get; set; } = "";
    public string Phone { get; set; } = "";
    public string Status { get; set; } = "Đang làm việc";
    public HashSet<string> Permissions { get; set; } = new(StringComparer.OrdinalIgnoreCase);
}

public sealed class ApprovalItemVm
{
    public string VoucherType { get; set; } = ""; // purchase, sale, service, stocktake
    public string VoucherTypeLabel { get; set; } = "";
    public string VoucherId { get; set; } = "";
    public string VoucherDate { get; set; } = "";
    public string PartnerName { get; set; } = "";
    public string CreatorName { get; set; } = "";
    public string CreatorId { get; set; } = "";
    public decimal TotalAmount { get; set; }
    public string DetailSummary { get; set; } = "";
    public string DetailUrl { get; set; } = "";
    public bool CanCurrentUserApprove { get; set; }
}

public sealed class ApprovalQueueViewModel
{
    public string FilterType { get; set; } = "all";
    public List<ApprovalItemVm> Items { get; set; } = new();
    public int PurchasePendingCount { get; set; }
    public int SalePendingCount { get; set; }
    public int ServicePendingCount { get; set; }
    public int StocktakePendingCount { get; set; }
    public int TotalPendingCount => PurchasePendingCount + SalePendingCount + ServicePendingCount + StocktakePendingCount;
}

public sealed class PermissionDefinitionVm
{
    public string Key { get; set; } = "";
    public string Label { get; set; } = "";
    public string Group { get; set; } = "";
}

public sealed class UserPermissionCardVm
{
    public string EmployeeId { get; set; } = "";
    public string Username { get; set; } = "";
    public string FullName { get; set; } = "";
    public string Role { get; set; } = "";
    public string RoleDisplay { get; set; } = "";
    public string Status { get; set; } = "";
    public HashSet<string> EffectivePermissions { get; set; } = new(StringComparer.OrdinalIgnoreCase);
}

public sealed class PermissionMatrixViewModel
{
    public List<PermissionDefinitionVm> AllPermissions { get; set; } = new();
    public HashSet<string> ManagerLockedOutKeys { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    public List<UserPermissionCardVm> Users { get; set; } = new();
}

public sealed class MonthlyRevenuePointVm
{
    public string Label { get; set; } = "";
    public decimal SaleRevenue { get; set; }
    public decimal ServiceRevenue { get; set; }
    public decimal TotalRevenue => SaleRevenue + ServiceRevenue;
    public bool IsCurrent { get; set; }
}

public sealed class BullionQuoteVm
{
    public string Name { get; set; } = "";
    public string Unit { get; set; } = "";
    public decimal BuyPrice { get; set; }
    public decimal SellPrice { get; set; }
}

public sealed class RecentVoucherVm
{
    public string TypeLabel { get; set; } = "";
    public string VoucherId { get; set; } = "";
    public string VoucherDate { get; set; } = "";
    public string Partner { get; set; } = "";
    public decimal Amount { get; set; }
    public string Status { get; set; } = "";
    public string DetailUrl { get; set; } = "";
}

public sealed class DashboardViewModel
{
    public string CurrentUserFullName { get; set; } = "";
    public string CurrentRole { get; set; } = "";
    public string CurrentRoleDisplay { get; set; } = "";
    public string CurrentMonthLabel { get; set; } = "";
    public decimal ApprovedMonthRevenue { get; set; }
    public decimal ApprovedSaleRevenue { get; set; }
    public decimal ApprovedServiceRevenue { get; set; }
    public int ApprovedSalesCount { get; set; }
    public int ApprovedServicesCount { get; set; }
    public int PendingTotalCount { get; set; }
    public int PendingPurchaseCount { get; set; }
    public int PendingSaleCount { get; set; }
    public int PendingServiceCount { get; set; }
    public int PendingStocktakeCount { get; set; }
    public int TotalActiveProducts { get; set; }
    public int LowStockCount { get; set; }
    public int OpenServicesCount { get; set; }
    public decimal InventoryAssetValue { get; set; }

    public bool CanCreateSale { get; set; }
    public bool CanCreatePurchase { get; set; }
    public bool CanCreateService { get; set; }
    public bool CanCreateStocktake { get; set; }
    public bool CanApprove { get; set; }
    public bool CanManagePermissions { get; set; }
    public bool CanViewReports { get; set; }

    public List<BullionQuoteVm> BullionQuotes { get; set; } = new();
    public List<MonthlyRevenuePointVm> RevenueSeries { get; set; } = new();
    public List<ApprovalItemVm> PendingPreview { get; set; } = new();
    public List<ProductItemVm> LowStockProducts { get; set; } = new();
    public List<RecentVoucherVm> RecentVouchers { get; set; } = new();
}
