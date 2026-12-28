using System.Globalization;
using System.Net;
using System.Text.RegularExpressions;
using JewelryStore.Tests.TestSupport;
using JewelryStore.Web.Models.DTOs.Transactions;
using JewelryStore.Web.Models.Entities;
using JewelryStore.Web.Models.Enums;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace JewelryStore.Tests.Auth;

public sealed class FinalUiReviewIntegrationTests
{
    [SqlServerFact]
    public async Task StockLookupShowsBm7FieldsAndFiltersExactValues()
    {
        await using var f = await AuthWebFactory.CreateAsync();
        await f.Database.ReceiveAsync(10m, 100m);
        using var client = await Browser(f, "KHO_TEST");
        var html = Decode(await client.GetStringAsync("/stock-lookup?unitId=DVT_TEST&purchasePrice=100&profitPercent=10&quantity=10&status=active"));
        Assert.Contains("Đơn giá mua (đ)", html);
        Assert.Contains("Lợi nhuận (%)", html);
        Assert.Contains("<td class=\"code-mono\">SP_TEST</td>", html);
        Assert.DoesNotContain("<td class=\"code-mono\">SP_LE</td>", html);
        var excluded = Decode(await client.GetStringAsync("/stock-lookup?purchasePrice=101"));
        Assert.DoesNotContain("<td class=\"code-mono\">SP_TEST</td>", excluded);
        var invalid = Decode(await client.GetStringAsync("/stock-lookup?quantity=abc"));
        Assert.Contains("Số lượng tồn không hợp lệ", invalid);
        Assert.DoesNotContain("<td class=\"code-mono\">SP_TEST</td>", invalid);
    }

    [SqlServerFact]
    public async Task PurchaseAndSaleListsSupportBm8AndBm9Criteria()
    {
        await using var f = await AuthWebFactory.CreateAsync();
        await f.Database.ReceiveAsync(10m, 100m);
        var db = f.Database.OpenContext();
        var purchaseCode = await db.PhieuMuaHangs.AsNoTracking().Select(x => x.SoPhieuMua).SingleAsync();
        foreach (var (code, method) in new[] { ("PB_REVIEW_CASH", PaymentMethod.Cash), ("PB_REVIEW_BANK", PaymentMethod.BankTransfer) })
        {
            var result = await f.Database.Sales().CreateAsync(new CreateSaleReceiptRequest
            {
                VoucherCode = code, CustomerName = "Khach kiem thu", PaymentMethod = method,
                ReceivedAmount = 110m, Lines = [new() { ProductId = TestDatabase.ProductCode, Quantity = 1m }]
            });
            Assert.True(result.Succeeded, result.Message);
        }
        using var client = await Browser(f, "QL_TEST");
        var purchase = Decode(await client.GetStringAsync("/transactions/purchases?supplierId=NCC_TEST"));
        Assert.Contains("<th>STT</th>", purchase);
        Assert.Contains($"<td class=\"code-mono\">{purchaseCode}</td>", purchase);
        Assert.DoesNotContain($"<td class=\"code-mono\">{purchaseCode}</td>", Decode(await client.GetStringAsync("/transactions/purchases?supplierId=NCC_MISSING")));
        var bank = Decode(await client.GetStringAsync("/transactions/sales?paymentMethod=BankTransfer"));
        Assert.Contains("<th>STT</th>", bank);
        Assert.Contains("<td class=\"code-mono\">PB_REVIEW_BANK</td>", bank);
        Assert.DoesNotContain("<td class=\"code-mono\">PB_REVIEW_CASH</td>", bank);
    }

    [SqlServerFact]
    public async Task ServicePrintUsesStoredIntakeAndBalancesWithoutInteractiveForms()
    {
        await using var f = await AuthWebFactory.CreateAsync();
        var db = f.Database.OpenContext();
        db.DichVus.Add(new DichVu { MaDichVu = "DV_PRINT_TEST", TenDichVu = "Danh bong test", DonGiaCoBan = 100m });
        await db.SaveChangesAsync();
        await db.ThamSos.Where(x => x.MaThamSo == 1).ExecuteUpdateAsync(s => s.SetProperty(x => x.TiLeTraTruoc, .50m));
        using var staff = await Browser(f, "BAN_TEST");
        var day = f.Database.Clock.Today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        var fields = new Dictionary<string,string>
        {
            ["Input.VoucherCode"] = "DV_REVIEW_PRINT", ["Input.InitialPaymentCode"] = "TD_REVIEW_PRINT",
            ["Input.VoucherDate"] = day, ["Input.CustomerName"] = "Khach in phieu", ["Input.CustomerPhone"] = "0901234567",
            ["Input.PaymentMethod"] = "Tiền mặt", ["Input.Lines[0].ServiceTypeId"] = "DV_PRINT_TEST",
            ["Input.Lines[0].ExtraCost"] = "20", ["Input.Lines[0].Quantity"] = "1", ["Input.Lines[0].PrepaidAmount"] = "60",
            ["Input.Lines[0].DeliveryDate"] = day, ["Input.Lines[0].ItemDescription"] = "Nhan vang test",
            ["Input.Lines[0].IntakeCondition"] = "Vet xuoc nhe", ["Input.Lines[0].Note"] = ""
        };
        AuthHttp.AssertRedirect(await AuthHttp.PostFormAsync(staff, "/service-vouchers/create", fields, "/service-vouchers/create"));
        var html = Decode(await staff.GetStringAsync("/service-vouchers/DV_REVIEW_PRINT/details"));
        var printed = Regex.Match(html, "<section class=\"print-document print-only\"[^>]*>(.*?)</section>", RegexOptions.Singleline);
        Assert.True(printed.Success);
        Assert.Contains("DV_REVIEW_PRINT", printed.Value);
        Assert.Contains("Nhan vang test", printed.Value);
        Assert.Contains("Vet xuoc nhe", printed.Value);
        Assert.Contains("Còn phải thu", printed.Value);
        Assert.DoesNotContain("<form", printed.Value);
        Assert.Equal(1, await db.ThuTienDichVus.CountAsync());
    }

    [SqlServerFact]
    public async Task InventoryPrintIsAvailableToWarehouseAndManagerAndDoesNotWrite()
    {
        await using var f = await AuthWebFactory.CreateAsync();
        await f.Database.ReceiveAsync(4m, 100m);
        foreach (var role in new[] { "QL_TEST", "KHO_TEST" })
        {
            using var client = await Browser(f, role);
            var html = Decode(await client.GetStringAsync("/reports/inventory?yearMonth=" + f.Database.Clock.Today.ToString("yyyy-MM", CultureInfo.InvariantCulture)));
            Assert.Contains("In báo cáo</button>", html);
            Assert.Contains("class=\"print-only print-heading\"", html);
            Assert.Contains("class=\"card no-print\" aria-labelledby=\"report-filter-heading\"", html);
        }
        var db = f.Database.OpenContext();
        Assert.Equal(0, await db.KyKeToans.CountAsync());
        Assert.Equal(0, await db.BaoCaoTonKhoThangs.CountAsync());
        Assert.Equal(4m, await db.SanPhams.Where(p => p.MaSP == TestDatabase.ProductCode).Select(p => p.SoLuongTon).SingleAsync());
    }

    private static string Decode(string html) => WebUtility.HtmlDecode(html);
    private static async Task<HttpClient> Browser(AuthWebFactory f, string username)
    {
        var client = f.CreateBrowser();
        AuthHttp.AssertHomeRedirect(await AuthHttp.LoginAsync(client, username));
        return client;
    }
}
