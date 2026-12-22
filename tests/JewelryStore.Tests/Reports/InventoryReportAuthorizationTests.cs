using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using JewelryStore.Tests.Auth;
using JewelryStore.Tests.TestSupport;
using JewelryStore.Web.Models.DTOs.Catalog;
using JewelryStore.Web.Models.DTOs.Services;
using JewelryStore.Web.Models.DTOs.Transactions;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace JewelryStore.Tests.Reports;

public sealed class InventoryReportAuthorizationTests
{
    private const string InventoryApi = "/api/v1/reports/inventory?yearMonth=2026-12";
    private const string InventoryPage = "/reports/inventory?yearMonth=2026-12";

    [SqlServerFact]
    public async Task InventoryApiAllowsOnlyActiveWarehouseAndManagerAccounts()
    {
        await using var factory = await AuthWebFactory.CreateAsync();
        using var anonymous = factory.CreateBrowser();
        var unauthenticated = await anonymous.GetAsync(InventoryApi);
        Assert.Equal(HttpStatusCode.Unauthorized, unauthenticated.StatusCode);
        Assert.Null(unauthenticated.Headers.Location);

        foreach (var account in new[]
        {
            (Id: "QL_TEST", Expected: HttpStatusCode.OK),
            (Id: "KHO_TEST", Expected: HttpStatusCode.OK),
            (Id: "BAN_TEST", Expected: HttpStatusCode.Forbidden)
        })
        {
            using var client = factory.CreateBrowser();
            AuthHttp.AssertHomeRedirect(await AuthHttp.LoginAsync(client, account.Id));
            var response = await client.GetAsync(InventoryApi);
            Assert.Equal(account.Expected, response.StatusCode);
            Assert.Null(response.Headers.Location);
            if (account.Expected == HttpStatusCode.OK)
            {
                var report = await ReportDataAsync(response);
                Assert.Equal("2026-12", report.GetProperty("yearMonth").GetString());
                Assert.False(report.GetProperty("isSnapshot").GetBoolean());
            }
            if (account.Id == "KHO_TEST")
            {
                await factory.Database.OpenContext().NguoiDungs.Where(user => user.MaNV == account.Id)
                    .ExecuteUpdateAsync(update => update.SetProperty(user => user.TinhTrang, "Đã nghỉ việc"));
                var revoked = await client.GetAsync(InventoryApi);
                Assert.Equal(HttpStatusCode.Unauthorized, revoked.StatusCode);
            }
        }
    }

    [SqlServerFact]
    public async Task InventoryAccessDoesNotGrantWarehouseRevenueReportsOrPeriodAuthority()
    {
        await using var factory = await AuthWebFactory.CreateAsync();
        using var warehouse = factory.CreateBrowser();
        AuthHttp.AssertHomeRedirect(await AuthHttp.LoginAsync(warehouse, "KHO_TEST"));
        foreach (var path in new[]
        {
            "/api/v1/reports/sales-revenue?yearMonth=2026-12",
            "/api/v1/reports/purchases?yearMonth=2026-12",
            "/api/v1/reports/service-revenue?yearMonth=2026-12",
            "/api/v1/accounting-periods/2026/12"
        })
        {
            var response = await warehouse.GetAsync(path);
            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
            Assert.Null(response.Headers.Location);
        }

        // A valid token ensures that this denial comes from period authorization, not CSRF.
        var token = await AuthHttp.ApiTokenAsync(warehouse);
        var close = await AuthHttp.PostJsonAsync(warehouse, "/api/v1/accounting-periods/2026/12/status",
            new ChangePeriodStatusRequest { Year = 2026, Month = 12, TargetStatus = "Đã chốt" }, token);
        Assert.Equal(HttpStatusCode.Forbidden, close.StatusCode);
        var db = factory.Database.OpenContext();
        Assert.Equal(0, await db.KyKeToans.CountAsync());
        Assert.Equal(0, await db.BaoCaoTonKhoThangs.CountAsync());
        Assert.Equal(0, await db.BaoCaoDoanhThuNgays.CountAsync());
    }

    [SqlServerFact]
    public async Task LiveInventoryQueryDoesNotCreatePeriodsSnapshotsOrChangeStock()
    {
        await using var factory = await AuthWebFactory.CreateAsync();
        await AddDecemberMovementsAsync(factory, soldQuantity: 3m);
        var pending = await factory.Database.Purchases().CreateAsync(new CreatePurchaseReceiptRequest
        {
            VoucherCode = "PM_REPORT_PENDING", SupplierId = TestDatabase.SupplierCode,
            Lines = [new() { ProductId = TestDatabase.ProductCode, Quantity = 99m, UnitPrice = 500m }]
        });
        Assert.True(pending.Succeeded, pending.Message);
        var before = await ReadDatabaseStateAsync(factory);
        Assert.Equal(0, before.Periods);
        Assert.Equal(0, before.InventorySnapshots);

        using var warehouse = factory.CreateBrowser();
        AuthHttp.AssertHomeRedirect(await AuthHttp.LoginAsync(warehouse, "KHO_TEST"));
        for (var query = 0; query < 2; query++)
        {
            var report = await ReportDataAsync(await warehouse.GetAsync(InventoryApi));
            Assert.False(report.GetProperty("isSnapshot").GetBoolean());
            AssertQuantities(ReportRow(report, TestDatabase.ProductCode), opening: 0m, purchased: 10m, sold: 3m, closing: 7m);
            AssertSameDatabaseState(before, await ReadDatabaseStateAsync(factory));
        }
        var page = await warehouse.GetAsync(InventoryPage);
        Assert.Equal(HttpStatusCode.OK, page.StatusCode);
        Assert.Contains(TestDatabase.ProductCode, await page.Content.ReadAsStringAsync());
        AssertSameDatabaseState(before, await ReadDatabaseStateAsync(factory));
    }

    [SqlServerFact]
    public async Task ClosedInventoryUsesSavedRowsAfterLaterStockAndCatalogChanges()
    {
        await using var factory = await AuthWebFactory.CreateAsync();
        await AddDecemberMovementsAsync(factory, soldQuantity: 2m);
        using var manager = factory.CreateBrowser();
        AuthHttp.AssertHomeRedirect(await AuthHttp.LoginAsync(manager, "QL_TEST"));
        var token = await AuthHttp.ApiTokenAsync(manager);
        var close = await AuthHttp.PostJsonAsync(manager, "/api/v1/accounting-periods/2026/12/status",
            new ChangePeriodStatusRequest { Year = 2026, Month = 12, TargetStatus = "Đã chốt" }, token);
        Assert.Equal(HttpStatusCode.OK, close.StatusCode);

        factory.Database.Clock.Today = new DateOnly(2027, 1, 21);
        factory.Database.Clock.UtcNow = new DateTime(2027, 1, 21, 8, 0, 0, DateTimeKind.Utc);
        await factory.Database.ReceiveAsync(7m, 150m);
        var added = await factory.Database.Products().CreateAsync(new CreateProductRequest
        {
            Name = "Sản phẩm mới sau chốt kỳ", ProductTypeId = "LSP_TEST", PurchasePrice = 0m, IsActive = true
        });
        Assert.True(added.Succeeded, added.Message);
        var newProductCode = added.Data!.Code;
        var before = await ReadDatabaseStateAsync(factory);
        Assert.Equal(1, before.Periods);
        Assert.Equal(2, before.InventorySnapshots);
        Assert.Equal(15m, before.Stocks.Single(stock => stock.Code == TestDatabase.ProductCode).Quantity);

        using var warehouse = factory.CreateBrowser();
        AuthHttp.AssertHomeRedirect(await AuthHttp.LoginAsync(warehouse, "KHO_TEST"));
        var report = await ReportDataAsync(await warehouse.GetAsync(InventoryApi));
        Assert.True(report.GetProperty("isSnapshot").GetBoolean());
        AssertQuantities(ReportRow(report, TestDatabase.ProductCode), opening: 0m, purchased: 10m, sold: 2m, closing: 8m);
        // A newly added catalog item would appear if the closed month were incorrectly recalculated live.
        Assert.DoesNotContain(report.GetProperty("rows").EnumerateArray(),
            row => row.GetProperty("productCode").GetString() == newProductCode);
        AssertSameDatabaseState(before, await ReadDatabaseStateAsync(factory));
    }

    [SqlServerFact]
    public async Task InvalidMonthsReturnBadRequestWithoutCreatingReportData()
    {
        await using var factory = await AuthWebFactory.CreateAsync();
        using var warehouse = factory.CreateBrowser();
        AuthHttp.AssertHomeRedirect(await AuthHttp.LoginAsync(warehouse, "KHO_TEST"));
        var before = await ReadDatabaseStateAsync(factory);
        foreach (var month in new[] { "2026-13", "not-a-month" })
        {
            foreach (var route in new[] { "/api/v1/reports/inventory", "/reports/inventory" })
            {
                var response = await warehouse.GetAsync(route + "?yearMonth=" + Uri.EscapeDataString(month));
                Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            }
        }
        Assert.Equal(HttpStatusCode.BadRequest, (await warehouse.GetAsync("/reports/inventory?yearMonth=")).StatusCode);
        AssertSameDatabaseState(before, await ReadDatabaseStateAsync(factory));
    }

    [SqlServerFact]
    public async Task InventoryPageAndMenuUseTheAuthorizedRoleLabelsAndAReadOnlyForm()
    {
        await using var factory = await AuthWebFactory.CreateAsync();
        await factory.Database.ReceiveAsync(4m, 100m);
        var before = await ReadDatabaseStateAsync(factory);
        foreach (var account in new[]
        {
            (Id: "KHO_TEST", Title: "Lập báo cáo tồn kho", Button: "Lập báo cáo"),
            (Id: "QL_TEST", Title: "Xem báo cáo tồn kho", Button: "Xem báo cáo")
        })
        {
            using var client = factory.CreateBrowser();
            AuthHttp.AssertHomeRedirect(await AuthHttp.LoginAsync(client, account.Id));
            var home = await client.GetAsync("/Account/Index");
            Assert.Equal(HttpStatusCode.OK, home.StatusCode);
            Assert.Equal("Báo cáo tồn kho", Assert.Single(InventoryMenuLabels(await home.Content.ReadAsStringAsync())));

            // Without a query parameter, the report must use the application's current month.
            var response = await client.GetAsync("/reports/inventory");
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            var html = await response.Content.ReadAsStringAsync();
            var heading = Regex.Match(html, @"<h1\b[^>]*>(?<text>.*?)</h1>", HtmlOptions);
            Assert.True(heading.Success);
            Assert.Equal(account.Title, PlainText(heading.Groups["text"].Value));
            Assert.Contains(TestDatabase.ProductCode, html);

            var form = Assert.Single(Regex.Matches(html, @"<form\b(?<attributes>[^>]*)>(?<body>.*?)</form>", HtmlOptions)
                .Cast<Match>(), candidate => Regex.Matches(candidate.Groups["body"].Value, @"<input\b[^>]*>", HtmlOptions)
                    .Cast<Match>().Any(input => string.Equals(Attribute(input.Value, "name"), "yearMonth", StringComparison.OrdinalIgnoreCase)));
            Assert.Equal("get", (Attribute(form.Groups["attributes"].Value, "method") ?? "get").ToLowerInvariant());
            var monthInput = Assert.Single(Regex.Matches(form.Groups["body"].Value, @"<input\b[^>]*>", HtmlOptions)
                .Cast<Match>(), input => string.Equals(Attribute(input.Value, "name"), "yearMonth", StringComparison.OrdinalIgnoreCase));
            Assert.Equal("2026-12", Attribute(monthInput.Value, "value"));
            var buttons = Regex.Matches(form.Groups["body"].Value, @"<button\b(?<attributes>[^>]*)>(?<text>.*?)</button>", HtmlOptions)
                .Cast<Match>().Where(button => string.Equals(Attribute(button.Groups["attributes"].Value, "type") ?? "submit", "submit", StringComparison.OrdinalIgnoreCase))
                .Select(button => PlainText(button.Groups["text"].Value));
            Assert.Contains(account.Button, buttons);
            AssertSameDatabaseState(before, await ReadDatabaseStateAsync(factory));
        }
    }

    [SqlServerFact]
    public async Task SalesHasNoInventoryReportMenuAndCannotOpenThePageDirectly()
    {
        await using var factory = await AuthWebFactory.CreateAsync();
        using var sales = factory.CreateBrowser();
        AuthHttp.AssertHomeRedirect(await AuthHttp.LoginAsync(sales, "BAN_TEST"));
        var home = await sales.GetAsync("/Account/Index");
        Assert.Equal(HttpStatusCode.OK, home.StatusCode);
        Assert.Empty(InventoryMenuLabels(await home.Content.ReadAsStringAsync()));
        var denied = await sales.GetAsync(InventoryPage);
        if (denied.StatusCode == HttpStatusCode.Redirect)
        {
            Assert.NotNull(denied.Headers.Location);
            denied = await sales.GetAsync(denied.Headers.Location);
        }
        Assert.Equal(HttpStatusCode.Forbidden, denied.StatusCode);

        using var anonymous = factory.CreateBrowser();
        var loginRequired = await anonymous.GetAsync(InventoryPage);
        AuthHttp.AssertRedirect(loginRequired);
        Assert.Contains("/Account/Login", loginRequired.Headers.Location!.OriginalString);
    }

    private static async Task AddDecemberMovementsAsync(AuthWebFactory factory, decimal soldQuantity)
    {
        await factory.Database.ReceiveAsync(10m, 100m);
        var sale = await factory.Database.Sales().CreateAsync(new CreateSaleReceiptRequest
        {
            VoucherCode = "PB_REPORT_TEST", CustomerName = "Khách báo cáo", ReceivedAmount = 1_000m,
            Lines = [new() { ProductId = TestDatabase.ProductCode, Quantity = soldQuantity }]
        });
        Assert.True(sale.Succeeded, sale.Message);
    }

    private static JsonElement ReportRow(JsonElement report, string code) => Assert.Single(
        report.GetProperty("rows").EnumerateArray(), row => row.GetProperty("productCode").GetString() == code);

    private static void AssertQuantities(JsonElement row, decimal opening, decimal purchased, decimal sold, decimal closing)
    {
        Assert.Equal(opening, row.GetProperty("openingQuantity").GetDecimal());
        Assert.Equal(purchased, row.GetProperty("purchasedQuantity").GetDecimal());
        Assert.Equal(sold, row.GetProperty("soldQuantity").GetDecimal());
        Assert.Equal(closing, row.GetProperty("closingQuantity").GetDecimal());
    }

    private static async Task<DatabaseState> ReadDatabaseStateAsync(AuthWebFactory factory)
    {
        var db = factory.Database.OpenContext();
        var stocks = await db.SanPhams.AsNoTracking().OrderBy(product => product.MaSP)
            .Select(product => new StockState(product.MaSP, product.SoLuongTon, product.DonGiaMua)).ToArrayAsync();
        return new DatabaseState(await db.KyKeToans.CountAsync(), await db.BaoCaoTonKhoThangs.CountAsync(),
            await db.BaoCaoDoanhThuNgays.CountAsync(), stocks);
    }

    private static void AssertSameDatabaseState(DatabaseState before, DatabaseState after)
    {
        Assert.Equal(before.Periods, after.Periods);
        Assert.Equal(before.InventorySnapshots, after.InventorySnapshots);
        Assert.Equal(before.RevenueSnapshots, after.RevenueSnapshots);
        Assert.Equal(before.Stocks, after.Stocks);
    }

    private const RegexOptions HtmlOptions = RegexOptions.IgnoreCase | RegexOptions.Singleline;

    private static IEnumerable<string> InventoryMenuLabels(string html) =>
        Regex.Matches(html, @"<nav\b[^>]*>(?<body>.*?)</nav>", HtmlOptions).Cast<Match>()
            .SelectMany(nav => Regex.Matches(nav.Groups["body"].Value, @"<a\b(?<attributes>[^>]*)>(?<text>.*?)</a>", HtmlOptions).Cast<Match>())
            .Where(link => string.Equals(Attribute(link.Groups["attributes"].Value, "href")?.Split('?')[0].TrimEnd('/'),
                "/reports/inventory", StringComparison.OrdinalIgnoreCase))
            .Select(link => PlainText(link.Groups["text"].Value));

    private static string? Attribute(string html, string name)
    {
        var match = Regex.Match(html, $@"\b{name}\s*=\s*[""'](?<value>[^""']*)[""']", RegexOptions.IgnoreCase);
        return match.Success ? WebUtility.HtmlDecode(match.Groups["value"].Value) : null;
    }

    private static string PlainText(string html) => Regex.Replace(WebUtility.HtmlDecode(Regex.Replace(html, "<[^>]+>", "")), @"\s+", " ").Trim();

    private sealed record StockState(string Code, decimal Quantity, decimal PurchasePrice);
    private sealed record DatabaseState(int Periods, int InventorySnapshots, int RevenueSnapshots, StockState[] Stocks);

    private static async Task<JsonElement> ReportDataAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var payload = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(payload.GetProperty("succeeded").GetBoolean());
        return payload.GetProperty("data");
    }
}
