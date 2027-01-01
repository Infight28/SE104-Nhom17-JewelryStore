using System.Net;
using JewelryStore.Tests.TestSupport;
using JewelryStore.Web.Models.Entities;
using JewelryStore.Web.Services.Common;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace JewelryStore.Tests.Auth;

public sealed class SalesStaffCostVisibilityTests
{
    // Giá mua 7.777, lợi nhuận 10% -> giá bán 8.554,70; phiếu mua 3 x 6.543 = 19.629.
    private static readonly string[] CostMarks = ["7.777", "7777", "6.543", "6543", "19.629", "19629"];

    [SqlServerFact]
    public async Task SalesStaffNeverSeesPurchasePriceOrMargin_OtherRolesStillDo()
    {
        await using var factory = await AuthWebFactory.CreateAsync();
        await SeedAsync(factory);
        string[] pages =
        [
            "/catalog/products", "/catalog/types", "/stock-lookup", "/transactions/purchases",
            "/transactions/purchases/PM_COST/details", "/transactions/sales/create"
        ];
        string[] apis =
        [
            "/api/v1/products", "/api/v1/products/SP_TEST", "/api/v1/product-types", "/api/v1/product-types/LSP_TEST",
            "/api/v1/inventory/stock", "/api/v1/purchases", "/api/v1/purchases/PM_COST"
        ];

        using var sales = await Browser(factory, "BAN_TEST");
        foreach (var path in pages.Concat(apis))
        {
            var text = await TextAsync(sales, path);
            foreach (var mark in CostMarks) Assert.DoesNotContain(mark, text);
            foreach (var label in new[] { "Đơn giá mua", "Giá mua", "ợi nhuận", "purchasePrice", "profitRate", "profitPercent", "totalAmount" })
                Assert.DoesNotContain(label, text);
        }
        Assert.Contains("8.554,70", await TextAsync(sales, "/stock-lookup"));
        Assert.Contains("8.554,70", await TextAsync(sales, "/catalog/products"));
        Assert.Contains("\"sellingPrice\":8554.7", await TextAsync(sales, "/api/v1/inventory/stock"));
        Assert.Contains("\"quantity\":3", await TextAsync(sales, "/api/v1/purchases/PM_COST"));

        foreach (var user in new[] { "QL_TEST", "KHO_TEST" })
        {
            using var client = await Browser(factory, user);
            var stock = await TextAsync(client, "/stock-lookup");
            Assert.Contains("7.777,00", stock);
            Assert.Contains("Lợi nhuận (%)", stock);
            Assert.Contains("7.777,00", await TextAsync(client, "/catalog/products"));
            Assert.Contains("Tỷ lệ lợi nhuận", await TextAsync(client, "/catalog/types"));
            Assert.Contains("19.629,00", await TextAsync(client, "/transactions/purchases"));
            Assert.Contains("6.543,00", await TextAsync(client, "/transactions/purchases/PM_COST/details"));
            Assert.Contains("\"purchasePrice\":7777", await TextAsync(client, "/api/v1/products/SP_TEST"));
            Assert.Contains("\"totalAmount\":19629", await TextAsync(client, "/api/v1/purchases"));
        }
    }

    [SqlServerFact]
    public async Task SalesStaffCannotProbeCostThroughFilters()
    {
        await using var factory = await AuthWebFactory.CreateAsync();
        await SeedAsync(factory);
        const string productCell = "<td class=\"code-mono\">SP_TEST</td>";
        const string voucherCell = "<td class=\"code-mono\">PM_COST</td>";
        using var sales = await Browser(factory, "BAN_TEST");
        using var warehouse = await Browser(factory, "KHO_TEST");
        foreach (var query in new[] { "purchasePrice=1", "profitPercent=99" })
        {
            Assert.Contains(productCell, await TextAsync(sales, "/stock-lookup?" + query));
            Assert.DoesNotContain(productCell, await TextAsync(warehouse, "/stock-lookup?" + query));
        }
        Assert.Contains(voucherCell, await TextAsync(sales, "/transactions/purchases?minimumTotal=99999999"));
        Assert.DoesNotContain(voucherCell, await TextAsync(warehouse, "/transactions/purchases?minimumTotal=99999999"));
        Assert.Contains("PM_COST", await TextAsync(sales, "/api/v1/purchases?minTotal=99999999"));
        Assert.DoesNotContain("PM_COST", await TextAsync(warehouse, "/api/v1/purchases?minTotal=99999999"));
    }

    private static async Task SeedAsync(AuthWebFactory factory)
    {
        var db = factory.Database.OpenContext();
        await db.SanPhams.Where(x => x.MaSP == "SP_TEST")
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.DonGiaMua, 7777m).SetProperty(x => x.SoLuongTon, 5m));
        db.PhieuMuaHangs.Add(new PhieuMuaHang
        {
            SoPhieuMua = "PM_COST", NgayLap = BackendRules.VietnamNow(factory.Database.Clock), MaNCC = TestDatabase.SupplierCode,
            MaNV_Lap = "KHO_TEST", TrangThaiXuLy = "Chờ duyệt",
            ChiTiets = [new CtPhieuMuaHang { SoDong = 1, MaSP = "SP_TEST", SoLuong = 3m, DonGiaMua = 6543m }]
        });
        await db.SaveChangesAsync();
    }

    private static async Task<HttpClient> Browser(AuthWebFactory factory, string user)
    {
        var client = factory.CreateBrowser();
        AuthHttp.AssertHomeRedirect(await AuthHttp.LoginAsync(client, user));
        return client;
    }

    private static async Task<string> TextAsync(HttpClient client, string path)
    {
        var response = await client.GetAsync(path);
        Assert.True(response.StatusCode == HttpStatusCode.OK, $"{path}: {(int)response.StatusCode}");
        return WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync());
    }
}
