using JewelryStore.Web.Models.Enums;

namespace JewelryStore.Web.Models.DTOs.Reports;

public record MonthlyInventoryRowDto(
    int ProductId,
    string ProductCode,
    string ProductName,
    string ProductTypeName,
    string UnitName,
    decimal OpeningQuantity,
    decimal PurchasedQuantity,
    decimal SoldQuantity,
    decimal ClosingQuantity,
    decimal ClosingValue);

public record MonthlyInventoryReportDto(
    string YearMonth,
    DateOnly PeriodStart,
    DateOnly PeriodEnd,
    AccountingPeriodStatus PeriodStatus,
    string PeriodStatusLabel,
    decimal TotalClosingValue,
    IReadOnlyList<MonthlyInventoryRowDto> Rows);

public record DailySalesRevenueRowDto(
    DateOnly Date,
    int ApprovedReceiptCount,
    decimal Revenue,
    decimal SharePercent);

public record SalesStatusBreakdownDto(
    VoucherStatus Status,
    string StatusLabel,
    int ReceiptCount,
    decimal TotalAmount,
    bool IncludedInRevenue);

public record MonthlySalesRevenueReportDto(
    string YearMonth,
    AccountingPeriodStatus PeriodStatus,
    string PeriodStatusLabel,
    int ApprovedReceiptCount,
    decimal TotalApprovedRevenue,
    IReadOnlyList<DailySalesRevenueRowDto> DailyRows,
    IReadOnlyList<SalesStatusBreakdownDto> StatusBreakdown);

public record MonthlyPurchaseSupplierSummaryDto(
    int SupplierId,
    string SupplierCode,
    string SupplierName,
    int ApprovedReceiptCount,
    decimal ApprovedTotalAmount,
    int PendingReceiptCount,
    decimal PendingTotalAmount);

public record MonthlyPurchaseReportDto(
    string YearMonth,
    AccountingPeriodStatus PeriodStatus,
    string PeriodStatusLabel,
    int ApprovedReceiptCount,
    decimal ApprovedTotalAmount,
    int PendingReceiptCount,
    decimal PendingTotalAmount,
    IReadOnlyList<MonthlyPurchaseSupplierSummaryDto> BySupplier);
