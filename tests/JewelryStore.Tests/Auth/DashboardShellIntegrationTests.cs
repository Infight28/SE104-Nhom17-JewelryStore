using System.Globalization;
using System.Net;
using System.Text.RegularExpressions;
using JewelryStore.Tests.TestSupport;
using JewelryStore.Web.Models.DTOs.Services;
using JewelryStore.Web.Models.DTOs.Transactions;
using JewelryStore.Web.Models.Enums;
using JewelryStore.Web.Services.Common;
using JewelryStore.Web.Services.Implementations;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace JewelryStore.Tests.Auth;

public sealed class DashboardShellIntegrationTests
{
    private static async Task<HttpClient> Browser(AuthWebFactory f, string id)
    {
        var client = f.CreateBrowser();
        AuthHttp.AssertHomeRedirect(await AuthHttp.LoginAsync(client, id));
        return client;
    }
    private static string Nav(string html) => WebUtility.HtmlDecode(Regex.Match(html, @"<nav\b[^>]*>(.*?)</nav>", RegexOptions.Singleline).Groups[1].Value);
    private static string Metric(string html, string key) => WebUtility.HtmlDecode(Regex.Match(html, $"id=\"metric-{key}\"[^>]*>([^<]*)</p>").Groups[1].Value);
    private static string Money(decimal n) => n.ToString("N2", CultureInfo.GetCultureInfo("vi-VN")) + " đ";

    [SqlServerFact]
    public async Task GroupedNavigationShowsOnlyRoleAppropriateWriteLinksAndPreservesAllReadLinks()
    {
        await using var f = await AuthWebFactory.CreateAsync();
        foreach (var id in new[] { "QL_TEST", "KHO_TEST", "BAN_TEST" })
        {
            using var client = await Browser(f, id);
            var home = await client.GetStringAsync("/Account/Index");
            var nav = Nav(home);
            Assert.Contains("Tổng quan", nav);
            foreach (var route in new[] { "/stock-lookup", "/catalog/products", "/transactions/purchases", "/transactions/sales", "/service-vouchers", "/service-vouchers/status", "/stocktakes" })
                Assert.Contains(route, nav);
            Assert.Equal(id == "QL_TEST", nav.Contains("/reports/revenue"));
            Assert.Equal(id == "QL_TEST", nav.Contains("/reports/period"));
            Assert.Equal(id == "QL_TEST", nav.Contains("/settings"));
            Assert.Equal(id == "QL_TEST", nav.Contains("/Account/Users"));
            Assert.Equal(id != "BAN_TEST", nav.Contains("/reports/inventory"));
            Assert.Equal(id == "KHO_TEST", nav.Contains("/transactions/purchases/create"));
            Assert.Equal(id == "KHO_TEST", nav.Contains("/stocktakes/create"));
            Assert.Equal(id == "BAN_TEST", nav.Contains("/transactions/sales/create"));
            Assert.Equal(id == "BAN_TEST", nav.Contains("/service-vouchers/create"));
            Assert.DoesNotContain("Tài khoản của bạn", nav);
            Assert.Contains("Tài khoản của bạn", WebUtility.HtmlDecode(await client.GetStringAsync("/Account/Profile")));
            Assert.Equal(4, Regex.Matches(home, "data-dashboard-metric=").Count);
        }
    }

    [SqlServerFact]
    public async Task DashboardReadsActualSalesAndServiceReceiptsAndClosedSnapshot()
    {
        await using var f = await AuthWebFactory.CreateAsync();
        await f.Database.ReceiveAsync(4m, 100m);
        Assert.True((await f.Database.Sales().CreateAsync(new CreateSaleReceiptRequest
        { VoucherCode = "PB_DASH_REAL", ReceivedAmount = 110m, Lines = [new() { ProductId = TestDatabase.ProductCode, Quantity = 1m }] })).Succeeded);
        var db = f.Database.OpenContext();
        Assert.True((await new ServiceCatalogService(db, f.Database.Actor(UserRole.Manager), f.Database.Clock)
            .CreateAsync(new() { Code = "DV_DASH_TYPE", Name = "Dịch vụ tổng quan", BasicPrice = 100m })).Succeeded);
        Assert.True((await new ServiceCatalogService(db, f.Database.Actor(UserRole.Manager), f.Database.Clock)
            .UpdateSettingsAsync(new() { MinimumPrepaymentRatio = .5m })).Succeeded);
        var orders = new ServiceOrderService(db, new PeriodLockChecker(db), f.Database.Actor(UserRole.SalesStaff), f.Database.Clock);
        Assert.True((await orders.CreateAsync(new CreateServiceOrderRequest
        {
            VoucherCode = "DV_DASH_REAL", InitialPaymentCode = "TD_DASH_REAL", CustomerName = "Khách thử",
            CustomerPhone = "0901234567", Lines = [new() { ServiceTypeId = "DV_DASH_TYPE", Quantity = 1,
                PrepaidAmount = 50m, DeliveryDate = f.Database.Clock.Today }]
        })).Succeeded);
        using var manager = await Browser(f, "QL_TEST");
        var home = await manager.GetStringAsync("/Account/Index");
        Assert.Equal(Money(110m), Metric(home, "sales-revenue"));
        Assert.Equal(Money(50m), Metric(home, "service-revenue"));
        Assert.Equal(0, await db.KyKeToans.CountAsync());
        var period = new AccountingPeriodService(f.Database.OpenContext(), f.Database.Actor(UserRole.Manager), f.Database.Clock);
        Assert.True((await period.ChangeStatusAsync(new() { Year = 2026, Month = 12, TargetStatus = "Đã chốt" })).Succeeded);
        var closed = await manager.GetStringAsync("/Account/Index");
        Assert.Equal(Money(110m), Metric(closed, "sales-revenue"));
        Assert.Equal(Money(50m), Metric(closed, "service-revenue"));
        Assert.Contains("Kỳ báo cáo: Đã chốt", WebUtility.HtmlDecode(closed));
    }

    [SqlServerFact]
    public async Task WarehouseDashboardCountsItsPendingWorkAndSalesDoesNotReceiveRevenueTiles()
    {
        await using var f = await AuthWebFactory.CreateAsync();
        var request = new CreatePurchaseReceiptRequest { VoucherCode = "PM_DASH_PENDING", SupplierId = TestDatabase.SupplierCode,
            Lines = [new() { ProductId = TestDatabase.ProductCode, Quantity = 1m, UnitPrice = 100m }] };
        Assert.True((await f.Database.Purchases().CreateAsync(request)).Succeeded);
        using var warehouse = await Browser(f, "KHO_TEST");
        using var other = await Browser(f, "KHO2_TEST");
        using var sales = await Browser(f, "BAN_TEST");
        using var manager = await Browser(f, "QL_TEST");
        Assert.Equal("1", Metric(await warehouse.GetStringAsync("/Account/Index"), "my-pending-purchases"));
        Assert.Equal("0", Metric(await other.GetStringAsync("/Account/Index"), "my-pending-purchases"));
        var salesPage = await sales.GetStringAsync("/Account/Index");
        Assert.Equal("0", Metric(salesPage, "my-sales"));
        Assert.DoesNotContain("data-dashboard-metric=\"sales-revenue\"", salesPage);
        Assert.Equal("1", Metric(await manager.GetStringAsync("/Account/Index"), "purchase-pending"));
    }
}
