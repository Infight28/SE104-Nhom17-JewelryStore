using JewelryStore.Tests.TestSupport;
using JewelryStore.Web.Models.DTOs.Common;
using JewelryStore.Web.Models.Enums;
using JewelryStore.Web.Services.Implementations;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace JewelryStore.Tests.Services;

public sealed class ServiceRevenueIntegrationTests
{
    private static ServiceRevenueReportService Report(TestDatabase f, UserRole role = UserRole.Manager) =>
        new(f.OpenContext(), f.Actor(role), f.Clock);

    [SqlServerFact]
    public async Task CashRevenue_UsesReceiptDateAndCount_NotOrderValueOrDelivery()
    {
        await using var f = await TestDatabase.CreateAsync();
        await ReportTestData.AddServiceOrderAsync(f, "DV_OLD_ORDER", new DateTime(2026, 11, 25),
            ("TT_OLD_1", new DateTime(2026, 12, 19, 9, 0, 0), 20m),
            ("TT_OLD_2", new DateTime(2026, 12, 20, 9, 0, 0), 25m),
            ("TT_OLD_3", new DateTime(2026, 12, 20, 10, 0, 0), 15m));
        await ReportTestData.AddServiceOrderAsync(f, "DV_UNPAID", new DateTime(2026, 12, 20));
        var report = await Report(f).GetMonthlyReportAsync("2026-12");
        Assert.True(report.Succeeded, report.Message);
        Assert.False(report.Data!.IsSnapshot);
        Assert.Equal(60m, report.Data.TotalCollectedRevenue);
        Assert.Equal(3, report.Data.TransactionCount);
        Assert.Equal(2, report.Data.DailyBreakdown.Count);
        Assert.Equal(1, report.Data.DailyBreakdown[0].TransactionCount);
        Assert.Equal(2, report.Data.DailyBreakdown[1].TransactionCount);
        Assert.Equal(33.33m, report.Data.DailyBreakdown[0].Percentage);
        Assert.Equal(66.67m, report.Data.DailyBreakdown[1].Percentage);
        var november = await Report(f).GetMonthlyReportAsync("2026-11");
        Assert.Empty(november.Data!.DailyBreakdown);
        Assert.Equal(0m, november.Data.TotalCollectedRevenue);
    }

    [SqlServerFact]
    public async Task ClosedReport_UsesFixedRows_AndExcludesDaysWithOnlySales()
    {
        await using var f = await TestDatabase.CreateAsync();
        await f.ReceiveAsync(3m, 100m);
        Assert.True((await f.Sales().CreateAsync(AccountingPeriodIntegrationTests.Sale())).Succeeded);
        await ReportTestData.AddServiceOrderAsync(f, "DV_RECEIPT_DAY", new DateTime(2026, 12, 18),
            ("TT_ONLY_DAY", new DateTime(2026, 12, 20, 9, 0, 0), 40m));
        var closed = await AccountingPeriodIntegrationTests.Periods(f)
            .ChangeStatusAsync(new() { Year = 2026, Month = 12, TargetStatus = "Đã chốt" });
        Assert.True(closed.Succeeded, closed.Message);
        Assert.Equal(2, await f.OpenContext().BaoCaoDoanhThuNgays.CountAsync());
        // Danh mục đổi giá sau chốt không được đổi số tiền trong báo cáo.
        await f.OpenContext().DichVus.ExecuteUpdateAsync(s => s.SetProperty(x => x.DonGiaCoBan, 500m));
        var report = await Report(f).GetMonthlyReportAsync("2026-12");
        Assert.True(report.Data!.IsSnapshot);
        Assert.Equal(AccountingPeriodStatus.Closed, report.Data.PeriodStatus);
        var day = Assert.Single(report.Data.DailyBreakdown);
        Assert.Equal(new DateOnly(2026, 12, 20), day.Date);
        Assert.Equal(40m, day.Revenue);
        Assert.Equal(100m, day.Percentage);
        Assert.Equal(1, report.Data.TransactionCount);
    }

    [SqlServerFact]
    public async Task Report_DefaultsToCurrentMonth_RejectsBadInputAndUnauthorizedRole()
    {
        await using var f = await TestDatabase.CreateAsync();
        var report = await Report(f).GetMonthlyReportAsync();
        Assert.Equal("2026-12", report.Data!.YearMonth);
        Assert.Empty(report.Data.DailyBreakdown);
        Assert.Equal(0m, report.Data.TotalCollectedRevenue);
        Assert.Equal(ServiceErrorCode.ValidationError, (await Report(f).GetMonthlyReportAsync("2026-13")).ErrorCode);
        Assert.Equal(ServiceErrorCode.Forbidden, (await Report(f, UserRole.SalesStaff).GetMonthlyReportAsync()).ErrorCode);
        await f.OpenContext().NguoiDungs.Where(x => x.MaNV == "QL_TEST").ExecuteUpdateAsync(s => s.SetProperty(x => x.TinhTrang, "Đã nghỉ việc"));
        Assert.Equal(ServiceErrorCode.Forbidden, (await Report(f).GetMonthlyReportAsync()).ErrorCode);
    }
}
