using JewelryStore.Web.Models.Enums;

namespace JewelryStore.Web.Models.DTOs.Services;

public record DailyServiceRevenueDto(DateOnly Date, int TransactionCount, decimal Revenue, decimal Percentage);

public record ServiceRevenueReportDto(string YearMonth, AccountingPeriodStatus PeriodStatus,
    bool IsSnapshot, int TransactionCount, decimal TotalCollectedRevenue,
    IReadOnlyList<DailyServiceRevenueDto> DailyBreakdown);
