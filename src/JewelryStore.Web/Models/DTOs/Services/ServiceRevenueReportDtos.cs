namespace JewelryStore.Web.Models.DTOs.Services;

public sealed class ServiceRevenueReportRequest
{
    public DateOnly FromDate { get; set; }
    public DateOnly ToDate { get; set; }

    public static ServiceRevenueReportRequest ForMonth(int year, int month)
    {
        var start = new DateOnly(year, month, 1);
        var end = start.AddMonths(1).AddDays(-1);
        return new ServiceRevenueReportRequest { FromDate = start, ToDate = end };
    }
}

public sealed class DailyServiceRevenueDto
{
    public DateOnly Date { get; set; }
    public int TransactionCount { get; set; }
    public decimal Revenue { get; set; }
    public decimal Percentage { get; set; }
}

public sealed class TopServiceRevenueDto
{
    public string ServiceTypeId { get; set; } = string.Empty;
    public string ServiceTypeName { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public decimal Revenue { get; set; }
}

public sealed class ServiceRevenueStatusSummaryDto
{
    public string Status { get; set; } = string.Empty;
    public int VoucherCount { get; set; }
    public decimal TotalOrderAmount { get; set; }
    public decimal TotalCollectedAmount { get; set; }
}

public sealed class ServiceRevenueReportDto
{
    public DateOnly FromDate { get; set; }
    public DateOnly ToDate { get; set; }

    /// <summary>
    /// Doanh thu dịch vụ thực thu trong kỳ (từ các phiếu thu hợp lệ của phiếu dịch vụ Đã duyệt - theo DFD 2.2.12).
    /// </summary>
    public decimal TotalCollectedRevenue { get; set; }

    /// <summary>
    /// Tổng giá trị hợp đồng các phiếu dịch vụ Đã duyệt có ngày lập trong kỳ.
    /// </summary>
    public decimal ApprovedOrderValue { get; set; }

    public decimal PendingOrderValue { get; set; }
    public decimal RejectedOrCancelledOrderValue { get; set; }
    public List<DailyServiceRevenueDto> DailyBreakdown { get; set; } = [];
    public List<TopServiceRevenueDto> TopServices { get; set; } = [];
    public List<ServiceRevenueStatusSummaryDto> StatusBreakdown { get; set; } = [];
}
