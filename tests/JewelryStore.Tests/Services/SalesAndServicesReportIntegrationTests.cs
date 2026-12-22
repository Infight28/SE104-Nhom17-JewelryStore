using JewelryStore.Tests.TestSupport;
using JewelryStore.Web.Models.DTOs.Services;
using JewelryStore.Web.Models.Enums;
using JewelryStore.Web.Services.Common;
using JewelryStore.Web.Services.Implementations;
using JewelryStore.Web.Services.Reports;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace JewelryStore.Tests.Services;

public sealed class SalesAndServicesReportIntegrationTests
{
    [SqlServerFact]
    public async Task ClosingCombinedSnapshot_KeepsEachRevenueGroupOnItsOwnTransactionDays()
    {
        await using var f = await TestDatabase.CreateAsync();
        f.Clock.Today = new(2026, 12, 20);
        f.Clock.UtcNow = new(2026, 12, 20, 8, 0, 0, DateTimeKind.Utc);
        var catalog = new ServiceCatalogService(f.OpenContext(), f.Actor(UserRole.Manager), f.Clock);
        Assert.True((await catalog.CreateAsync(new() { Code = "DV_COMBINED", Name = "Gia công test", BasicPrice = 100m })).Succeeded);
        var db = f.OpenContext();
        var orders = new ServiceOrderService(db, new PeriodLockChecker(db), f.Actor(UserRole.SalesStaff), f.Clock);
        var order = await orders.CreateAsync(new CreateServiceOrderRequest
        {
            VoucherCode = "DV_GROUP_TEST", InitialPaymentCode = "TD_GROUP_TEST",
            CustomerName = "Khách thử", CustomerPhone = "0901234567",
            Lines = [new() { ServiceTypeId = "DV_COMBINED", Quantity = 1, PrepaidAmount = 50m, DeliveryDate = new(2026, 12, 25) }]
        });
        Assert.True(order.Succeeded, order.Message);

        f.Clock.Today = new(2026, 12, 21);
        f.Clock.UtcNow = new(2026, 12, 21, 8, 0, 0, DateTimeKind.Utc);
        await f.ReceiveAsync(3m, 100m);
        Assert.True((await f.Sales().CreateAsync(AccountingPeriodIntegrationTests.Sale())).Succeeded);
        var reports = new SalesInventoryReportService(f.OpenContext(), f.Actor(UserRole.Manager), f.Clock);
        var before = await reports.GetMonthlySalesRevenueReportAsync("2026-12");
        Assert.True(before.Succeeded, before.Message);
        Assert.Single(before.Data!.DailyRows);

        var closed = await AccountingPeriodIntegrationTests.Periods(f)
            .ChangeStatusAsync(new() { Year = 2026, Month = 12, TargetStatus = "Đã chốt" });
        Assert.True(closed.Succeeded, closed.Message);
        Assert.Equal(2, await f.OpenContext().BaoCaoDoanhThuNgays.CountAsync());
        var after = await reports.GetMonthlySalesRevenueReportAsync("2026-12");
        Assert.True(after.Succeeded, after.Message);
        Assert.True(after.Data!.IsSnapshot);
        var saleDay = Assert.Single(after.Data.DailyRows);
        Assert.Equal(new DateOnly(2026, 12, 21), saleDay.Date);
        Assert.Equal(110m, saleDay.Revenue);
        Assert.Equal(before.Data.TotalSalesRevenue, after.Data.TotalSalesRevenue);
        var services = await new ServiceRevenueReportService(f.OpenContext(), f.Actor(UserRole.Manager), f.Clock)
            .GetMonthlyReportAsync("2026-12");
        var serviceDay = Assert.Single(services.Data!.DailyBreakdown);
        Assert.Equal(new DateOnly(2026, 12, 20), serviceDay.Date);
        Assert.Equal(50m, serviceDay.Revenue);
    }
}
