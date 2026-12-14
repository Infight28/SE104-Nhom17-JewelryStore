namespace JewelryStore.Web.Models.ViewModels;

public sealed class InventoryLookupRowVm
{
    public ProductItemVm Product { get; set; } = new();
    public decimal OpeningStock { get; set; }
    public decimal PurchasedInMonth { get; set; }
    public decimal SoldInMonth { get; set; }
    public decimal ClosingStock { get; set; }
}

public sealed class InventoryLookupViewModel
{
    public string Query { get; set; } = "";
    public string CategoryFilter { get; set; } = "";
    public string StockFilter { get; set; } = "all"; // all, low, out
    public decimal LowStockThreshold { get; set; } = 2m;
    public int TotalMatching { get; set; }
    public decimal TotalInventoryValue { get; set; }
    public List<InventoryLookupRowVm> Items { get; set; } = new();
    public List<CategoryItemVm> Categories { get; set; } = new();
}

public sealed class CustomerSummaryVm
{
    public string NormalizedPhone { get; set; } = "";
    public string DisplayPhone { get; set; } = "";
    public string CustomerName { get; set; } = "";
    public int SaleCount { get; set; }
    public int ServiceCount { get; set; }
    public decimal ApprovedSaleTotal { get; set; }
    public decimal ApprovedServiceTotal { get; set; }
    public decimal PendingTotal { get; set; }
    public string LastActivityDate { get; set; } = "";
}

public sealed class CustomersIndexViewModel
{
    public string Query { get; set; } = "";
    public List<CustomerSummaryVm> Customers { get; set; } = new();
}

public sealed class CustomerHistoryViewModel
{
    public CustomerSummaryVm Customer { get; set; } = new();
    public List<SaleSummaryVm> Sales { get; set; } = new();
    public List<ServiceSummaryVm> Services { get; set; } = new();
}

public sealed class InventoryReportRowVm
{
    public string ProductId { get; set; } = "";
    public string ProductName { get; set; } = "";
    public string CategoryName { get; set; } = "";
    public string UnitName { get; set; } = "";
    public decimal OpeningStock { get; set; }
    public decimal PurchasedQuantity { get; set; }
    public decimal SoldQuantity { get; set; }
    public decimal ClosingStock { get; set; }
    public decimal UnitSalePrice { get; set; }
    public decimal ClosingValue => Math.Round(ClosingStock * UnitSalePrice, 0, MidpointRounding.AwayFromZero);
}

public sealed class InventoryReportViewModel
{
    public int Month { get; set; }
    public int Year { get; set; }
    public string PeriodStatus { get; set; } = "Mở"; // Mở, Đã chốt, Đã khóa
    public string? ClosedByName { get; set; }
    public string? ClosedAt { get; set; }
    public bool CanManagePeriod { get; set; }
    public StoreSettingsVm Store { get; set; } = new();
    public List<InventoryReportRowVm> Rows { get; set; } = new();
    public decimal TotalOpening { get; set; }
    public decimal TotalPurchased { get; set; }
    public decimal TotalSold { get; set; }
    public decimal TotalClosing { get; set; }
    public decimal TotalClosingValue { get; set; }
}

public sealed class RevenueStatusBreakdownVm
{
    public string Status { get; set; } = "";
    public int SaleCount { get; set; }
    public decimal SaleAmount { get; set; }
    public int ServiceCount { get; set; }
    public decimal ServiceAmount { get; set; }
    public decimal TotalAmount => SaleAmount + ServiceAmount;
}

public sealed class TopProductRevenueVm
{
    public string ProductId { get; set; } = "";
    public string ProductName { get; set; } = "";
    public string UnitName { get; set; } = "";
    public decimal QuantitySold { get; set; }
    public decimal Revenue { get; set; }
}

public sealed class TopServiceRevenueVm
{
    public string ServiceTypeId { get; set; } = "";
    public string ServiceTypeName { get; set; } = "";
    public int Quantity { get; set; }
    public decimal Revenue { get; set; }
}

public sealed class RevenueReportViewModel
{
    public string FromDate { get; set; } = "";
    public string ToDate { get; set; } = "";
    public StoreSettingsVm Store { get; set; } = new();
    public decimal ApprovedSaleRevenue { get; set; }
    public decimal ApprovedServiceRevenue { get; set; }
    public decimal ApprovedTotalRevenue => ApprovedSaleRevenue + ApprovedServiceRevenue;
    public decimal ApprovedPurchaseCost { get; set; }
    public decimal EstimatedGrossMargin => ApprovedTotalRevenue - ApprovedPurchaseCost;
    public decimal PendingRevenue { get; set; }
    public decimal RejectedOrCancelledRevenue { get; set; }
    public List<RevenueStatusBreakdownVm> StatusBreakdown { get; set; } = new();
    public List<TopProductRevenueVm> TopProducts { get; set; } = new();
    public List<TopServiceRevenueVm> TopServices { get; set; } = new();
    public List<MonthlyRevenuePointVm> SixMonthSeries { get; set; } = new();
}
