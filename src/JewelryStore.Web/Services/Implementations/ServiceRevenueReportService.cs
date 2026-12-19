using JewelryStore.Web.Models.DTOs.Services;
using JewelryStore.Web.Services.Contracts;

namespace JewelryStore.Web.Services.Implementations;

public sealed class ServiceRevenueReportService(
    IServiceOrderRepository orderRepository,
    IServicePaymentRepository paymentRepository) : IServiceRevenueReportService
{
    private static readonly string[] OrderedStatuses =
    [
        VoucherApprovalStatuses.Approved,
        VoucherApprovalStatuses.Pending,
        VoucherApprovalStatuses.Rejected,
        VoucherApprovalStatuses.Cancelled
    ];

    public async Task<ServiceOperationResult<ServiceRevenueReportDto>> GetReportAsync(
        ActorContext actor,
        ServiceRevenueReportRequest request,
        CancellationToken ct = default)
    {
        if (!actor.HasPermission(BackendPermissionKeys.ReportView))
        {
            return ServiceOperationResult<ServiceRevenueReportDto>.Fail(
                "Bạn không có quyền xem báo cáo doanh thu dịch vụ.");
        }

        if (request.FromDate > request.ToDate)
        {
            return ServiceOperationResult<ServiceRevenueReportDto>.Fail(
                "Ngày bắt đầu không được lớn hơn ngày kết thúc.");
        }

        var allOrders = await orderRepository.GetAllAsync(ct);
        var allPayments = await paymentRepository.GetAllAsync(ct);

        var approvedOrderIds = allOrders
            .Where(o => o.ApprovalStatus == VoucherApprovalStatuses.Approved)
            .Select(o => o.VoucherId)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var ordersInRange = allOrders
            .Where(o => o.VoucherDate >= request.FromDate && o.VoucherDate <= request.ToDate)
            .ToList();

        var validPaymentsInRange = allPayments
            .Where(p => !p.IsCancelled &&
                        p.PaymentDate >= request.FromDate &&
                        p.PaymentDate <= request.ToDate &&
                        approvedOrderIds.Contains(p.ServiceVoucherId))
            .ToList();

        var totalCollectedRevenue = validPaymentsInRange.Sum(p => p.Amount);

        var dailyBreakdown = validPaymentsInRange
            .GroupBy(p => p.PaymentDate)
            .OrderBy(g => g.Key)
            .Select(g =>
            {
                var dayRevenue = g.Sum(x => x.Amount);
                var pct = totalCollectedRevenue > 0m
                    ? Math.Round(dayRevenue * 100m / totalCollectedRevenue, 2, MidpointRounding.AwayFromZero)
                    : 0m;

                return new DailyServiceRevenueDto
                {
                    Date = g.Key,
                    TransactionCount = g.Count(),
                    Revenue = dayRevenue,
                    Percentage = pct
                };
            })
            .ToList();

        var approvedOrdersInRange = ordersInRange
            .Where(o => o.ApprovalStatus == VoucherApprovalStatuses.Approved)
            .ToList();

        var topServices = approvedOrdersInRange
            .SelectMany(o => o.Lines)
            .GroupBy(l => new { l.ServiceTypeId, l.ServiceTypeName })
            .Select(g => new TopServiceRevenueDto
            {
                ServiceTypeId = g.Key.ServiceTypeId,
                ServiceTypeName = g.Key.ServiceTypeName,
                Quantity = g.Sum(x => x.Quantity),
                Revenue = g.Sum(x => x.LineTotal)
            })
            .OrderByDescending(x => x.Revenue)
            .ThenBy(x => x.ServiceTypeId, StringComparer.Ordinal)
            .ToList();

        var statusBreakdown = OrderedStatuses
            .Select(status =>
            {
                var bucket = ordersInRange.Where(o => o.ApprovalStatus == status).ToList();
                return new ServiceRevenueStatusSummaryDto
                {
                    Status = status,
                    VoucherCount = bucket.Count,
                    TotalOrderAmount = bucket.Sum(o => o.TotalAmount),
                    TotalCollectedAmount = bucket.Sum(o => o.TotalCollected)
                };
            })
            .ToList();

        var report = new ServiceRevenueReportDto
        {
            FromDate = request.FromDate,
            ToDate = request.ToDate,
            TotalCollectedRevenue = totalCollectedRevenue,
            ApprovedOrderValue = approvedOrdersInRange.Sum(o => o.TotalAmount),
            PendingOrderValue = ordersInRange
                .Where(o => o.ApprovalStatus == VoucherApprovalStatuses.Pending)
                .Sum(o => o.TotalAmount),
            RejectedOrCancelledOrderValue = ordersInRange
                .Where(o => o.ApprovalStatus is VoucherApprovalStatuses.Rejected or VoucherApprovalStatuses.Cancelled)
                .Sum(o => o.TotalAmount),
            DailyBreakdown = dailyBreakdown,
            TopServices = topServices,
            StatusBreakdown = statusBreakdown
        };

        return ServiceOperationResult<ServiceRevenueReportDto>.Success(report);
    }
}
