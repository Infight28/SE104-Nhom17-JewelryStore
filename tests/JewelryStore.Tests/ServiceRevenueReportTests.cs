using Xunit;
using JewelryStore.Tests.Fakes;
using JewelryStore.Web.Models.DTOs.Services;
using JewelryStore.Web.Services.Implementations;

namespace JewelryStore.Tests;

public sealed class ServiceRevenueReportTests
{
    [Fact]
    public async Task GetReport_CountsOnlyApprovedOrdersCollectedPaymentsAndSeparatesStatuses()
    {
        var orderRepo = new InMemoryServiceOrderRepository();
        var paymentRepo = new InMemoryServicePaymentRepository();
        var catalog = new FakeServiceCatalogProvider();
        var periodRepo = new InMemoryAccountingPeriodRepository();
        var periodService = new AccountingPeriodService(periodRepo, NoopUnitOfWork.Instance);

        var orderService = new ServiceOrderService(orderRepo, paymentRepo, catalog, periodService, NoopUnitOfWork.Instance);
        var paymentService = new ServicePaymentService(orderRepo, paymentRepo, periodService, NoopUnitOfWork.Instance);
        var reportService = new ServiceRevenueReportService(orderRepo, paymentRepo);

        // Phiếu 1: Đã duyệt, tổng 200k (trả trước 100k ngày 10/12, thu còn lại 100k ngày 15/12)
        var order1 = await orderService.CreateAsync(TestActors.SalesStaff, new CreateServiceOrderRequest
        {
            VoucherDate = new DateOnly(2026, 12, 10),
            CustomerName = "Khách A",
            CustomerPhone = "0901111222",
            Lines =
            [
                new() { ServiceTypeId = "DV003", ExtraCost = 100_000m, Quantity = 1, PrepaidAmount = 100_000m, DeliveryDate = new DateOnly(2026, 12, 15) }
            ]
        });
        await orderService.ApproveAsync(TestActors.Manager, order1.Data!.VoucherId);
        await paymentService.CollectPaymentAsync(TestActors.SalesStaff, new CollectServicePaymentRequest
        {
            ServiceVoucherId = order1.Data.VoucherId,
            ServiceLineId = 1,
            PaymentDate = new DateOnly(2026, 12, 15),
            Amount = 100_000m,
            PaymentMethod = PaymentMethods.Cash
        });

        // Phiếu 2: Chờ duyệt, tổng 100k (trả trước 50k -> KHÔNG được cộng vào doanh thu chính thức)
        await orderService.CreateAsync(TestActors.SalesStaff, new CreateServiceOrderRequest
        {
            VoucherDate = new DateOnly(2026, 12, 12),
            CustomerName = "Khách B",
            CustomerPhone = "0902222333",
            Lines =
            [
                new() { ServiceTypeId = "DV001", Quantity = 2, PrepaidAmount = 50_000m, DeliveryDate = new DateOnly(2026, 12, 18) }
            ]
        });

        // Phiếu 3: Đã hủy -> KHÔNG được cộng vào doanh thu chính thức
        var order3 = await orderService.CreateAsync(TestActors.SalesStaff, new CreateServiceOrderRequest
        {
            VoucherDate = new DateOnly(2026, 12, 14),
            CustomerName = "Khách C",
            CustomerPhone = "0903333444",
            Lines =
            [
                new() { ServiceTypeId = "DV005", Quantity = 1, PrepaidAmount = 60_000m, DeliveryDate = new DateOnly(2026, 12, 19) }
            ]
        });
        await orderService.CancelAsync(TestActors.SalesStaff, order3.Data!.VoucherId, "Khách đổi ý");

        // Nhân viên bán hàng không có quyền report_view -> bị chặn
        var denied = await reportService.GetReportAsync(TestActors.SalesStaff, ServiceRevenueReportRequest.ForMonth(2026, 12));
        Assert.False(denied.Ok);

        // Quản lý xem báo cáo tháng 12/2026
        var result = await reportService.GetReportAsync(TestActors.Manager, ServiceRevenueReportRequest.ForMonth(2026, 12));
        Assert.True(result.Ok);
        var report = result.Data!;

        Assert.Equal(200_000m, report.TotalCollectedRevenue);
        Assert.Equal(200_000m, report.ApprovedOrderValue);
        Assert.Equal(100_000m, report.PendingOrderValue);
        Assert.Equal(120_000m, report.RejectedOrCancelledOrderValue);

        Assert.Equal(2, report.DailyBreakdown.Count);
        Assert.Equal(50m, report.DailyBreakdown[0].Percentage);
        Assert.Equal(50m, report.DailyBreakdown[1].Percentage);
        Assert.Single(report.TopServices);
        Assert.Equal("DV003", report.TopServices[0].ServiceTypeId);
    }
}
