using JewelryStore.Web.Models.Enums;

namespace JewelryStore.Web.Models.DTOs.Reports;

public record MonthlyInventoryRowDto(string ProductCode, string ProductName, string UnitName,
    decimal OpeningQuantity, decimal PurchasedQuantity, decimal SoldQuantity, decimal ClosingQuantity);

public record MonthlyInventoryReportDto(string YearMonth, AccountingPeriodStatus PeriodStatus,
    bool IsSnapshot, IReadOnlyList<MonthlyInventoryRowDto> Rows);

public record DailySalesRevenueRowDto(DateOnly Date, int SalesReceiptCount, decimal Revenue, decimal SharePercent);

public record MonthlySalesRevenueReportDto(string YearMonth, AccountingPeriodStatus PeriodStatus,
    bool IsSnapshot, int SalesReceiptCount, decimal TotalSalesRevenue,
    IReadOnlyList<DailySalesRevenueRowDto> DailyRows);

public record MonthlyPurchaseSupplierSummaryDto(string SupplierCode, string SupplierName,
    int ApprovedReceiptCount, decimal ApprovedTotalAmount, int PendingReceiptCount, decimal PendingTotalAmount);

public record MonthlyPurchaseReportDto(string YearMonth, AccountingPeriodStatus PeriodStatus,
    int ApprovedReceiptCount, decimal ApprovedTotalAmount, int PendingReceiptCount,
    decimal PendingTotalAmount, IReadOnlyList<MonthlyPurchaseSupplierSummaryDto> BySupplier);
