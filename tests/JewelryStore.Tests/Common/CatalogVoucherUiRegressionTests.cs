using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using JewelryStore.Tests.Auth;
using JewelryStore.Tests.TestSupport;
using JewelryStore.Web.Models.DTOs.Transactions;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace JewelryStore.Tests.Common;

public sealed class CatalogVoucherUiRegressionTests
{
    [SqlServerFact]
    public async Task New01_New02_CatalogAndVoucherForms_ParseGroupedMoneyConsistentlyAndRejectMalformedDecimals()
    {
        await using var factory = await AuthWebFactory.CreateAsync();
        var today = factory.Database.Clock.Today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        using var manager = factory.CreateBrowser();
        AuthHttp.AssertHomeRedirect(await AuthHttp.LoginAsync(manager, "QL_TEST"));

        // NEW-01: "100.000" on product create stores 100,000.00 (never 100.00).
        var groupedProduct = new Dictionary<string, string>
        {
            ["Input.Name"] = "Nhẫn giá 100k",
            ["Input.ReferenceId"] = "LSP_TEST",
            ["Input.Amount"] = "100.000",
            ["Input.IsActive"] = "true"
        };
        AuthHttp.AssertRedirect(await AuthHttp.PostFormAsync(manager, "/catalog/products/create", groupedProduct, "/catalog/products/create"));
        var createdProduct = await factory.Database.OpenContext().SanPhams.AsNoTracking()
            .SingleAsync(x => x.TenSP == "Nhẫn giá 100k");
        Assert.Equal(100000m, createdProduct.DonGiaMua);

        // NEW-02: leading/trailing dot or comma & invalid grouping rejected on product create.
        foreach (var badMoney in new[] { ".5", "5.", ",5", "5,", "1000.000", "5750000.123" })
        {
            var bad = await AuthHttp.PostFormAsync(manager, "/catalog/products/create", new Dictionary<string, string>
            {
                ["Input.Name"] = "SP lỗi " + badMoney,
                ["Input.ReferenceId"] = "LSP_TEST",
                ["Input.Amount"] = badMoney,
                ["Input.IsActive"] = "true"
            }, "/catalog/products/create");
            Assert.Contains("số tiền", await AuthHttp.FormErrorAsync(bad));
        }

        // NEW-01 & NEW-02 on Purchase form.
        using var warehouse = factory.CreateBrowser();
        AuthHttp.AssertHomeRedirect(await AuthHttp.LoginAsync(warehouse, "KHO_TEST"));
        const string purchaseCode = "PM_NEW01_TEST";
        var purchaseFields = new Dictionary<string, string>
        {
            ["Input.VoucherCode"] = purchaseCode,
            ["Input.ReceiptDate"] = today,
            ["Input.SupplierId"] = TestDatabase.SupplierCode,
            ["Input.Lines[0].ProductId"] = TestDatabase.ProductCode,
            ["Input.Lines[0].Quantity"] = "1",
            ["Input.Lines[0].UnitPrice"] = "100.500"
        };
        AuthHttp.AssertRedirect(await AuthHttp.PostFormAsync(warehouse, "/transactions/purchases/create", purchaseFields, "/transactions/purchases/create"));
        var purchaseLine = await factory.Database.OpenContext().CtPhieuMuaHangs.AsNoTracking()
            .SingleAsync(x => x.SoPhieuMua == purchaseCode);
        Assert.Equal(100500m, purchaseLine.DonGiaMua);

        // BUG-07 on MVC product edit: pending purchase must NOT render readonly on Input.Amount or block price edit.
        var editHtml = await manager.GetStringAsync("/catalog/products/SP_TEST/edit");
        var amountInput = Regex.Match(editHtml, @"<input\b[^>]*name=""Input\.Amount""[^>]*>", RegexOptions.IgnoreCase);
        Assert.True(amountInput.Success);
        Assert.DoesNotContain("readonly", amountInput.Value, StringComparison.OrdinalIgnoreCase);

        foreach (var badQty in new[] { ".5", "5.", ",5", "5,", "1.500", "01.500" })
        {
            var badPurchase = await AuthHttp.PostFormAsync(warehouse, "/transactions/purchases/create", new Dictionary<string, string>
            {
                ["Input.VoucherCode"] = "PM_BAD_QTY",
                ["Input.ReceiptDate"] = today,
                ["Input.SupplierId"] = TestDatabase.SupplierCode,
                ["Input.Lines[0].ProductId"] = TestDatabase.DecimalProductCode,
                ["Input.Lines[0].Quantity"] = badQty,
                ["Input.Lines[0].UnitPrice"] = "100.000"
            }, "/transactions/purchases/create");
            Assert.NotEmpty(await AuthHttp.FormErrorAsync(badPurchase));
        }

        // NEW-01 & NEW-02 on Sale form: receive 2 units at 100,000 -> selling price 110,000 -> ReceivedAmount="110.000" succeeds!
        await factory.Database.ReceiveAsync(2m, 100000m, TestDatabase.DecimalProductCode);
        using var sales = factory.CreateBrowser();
        AuthHttp.AssertHomeRedirect(await AuthHttp.LoginAsync(sales, "BAN_TEST"));
        foreach (var (qty, received) in new[] { (".5", "110.000"), ("5.", "110.000"), ("1", "5750000.123"), ("1", ".5") })
        {
            var badSale = await AuthHttp.PostFormAsync(sales, "/transactions/sales/create", new Dictionary<string, string>
            {
                ["Input.VoucherCode"] = "PB_BAD_NEW02",
                ["Input.ReceiptDate"] = today,
                ["Input.PaymentMethod"] = "Cash",
                ["Input.ReceivedAmount"] = received,
                ["Input.Lines[0].ProductId"] = TestDatabase.DecimalProductCode,
                ["Input.Lines[0].Quantity"] = qty
            }, "/transactions/sales/create");
            Assert.NotEmpty(await AuthHttp.FormErrorAsync(badSale));
        }

        const string saleCode = "PB_NEW01_TEST";
        AuthHttp.AssertRedirect(await AuthHttp.PostFormAsync(sales, "/transactions/sales/create", new Dictionary<string, string>
        {
            ["Input.VoucherCode"] = saleCode,
            ["Input.ReceiptDate"] = today,
            ["Input.PaymentMethod"] = "BankTransfer",
            ["Input.ReceivedAmount"] = "110.000",
            ["Input.Lines[0].ProductId"] = TestDatabase.DecimalProductCode,
            ["Input.Lines[0].Quantity"] = "1"
        }, "/transactions/sales/create"));
        var savedSale = await factory.Database.OpenContext().PhieuBanHangs.AsNoTracking()
            .SingleAsync(x => x.SoPhieuBan == saleCode);
        Assert.Equal(110000m, savedSale.SoTienNhan);
        Assert.Equal(110000m, savedSale.TongTien);
    }

    [SqlServerFact]
    public async Task New05c_CatalogEditor_RendersVisibleVietnameseErrorForInvalidBooleanFields()
    {
        await using var factory = await AuthWebFactory.CreateAsync();
        using var manager = factory.CreateBrowser();
        AuthHttp.AssertHomeRedirect(await AuthHttp.LoginAsync(manager, "QL_TEST"));

        var badUnit = await AuthHttp.PostFormAsync(manager, "/catalog/units/create", new Dictionary<string, string>
        {
            ["Input.Name"] = "ĐVT lỗi bool",
            ["Input.AllowDecimal"] = "notabool"
        }, "/catalog/units/create");
        var unitError = await AuthHttp.FormErrorAsync(badUnit);
        Assert.Contains("số lượng lẻ", unitError);
        Assert.False(await factory.Database.OpenContext().DonViTinhs.AnyAsync(x => x.TenDVT == "ĐVT lỗi bool"));

        var badProduct = await AuthHttp.PostFormAsync(manager, "/catalog/products/SP_TEST/edit", new Dictionary<string, string>
        {
            ["Input.Name"] = "Tên không lưu",
            ["Input.ReferenceId"] = "LSP_TEST",
            ["Input.Amount"] = "100",
            ["Input.IsActive"] = "notabool"
        }, "/catalog/products/SP_TEST/edit");
        var productError = await AuthHttp.FormErrorAsync(badProduct);
        Assert.Contains("tình trạng", productError);
        Assert.Equal("Nhẫn test", await factory.Database.OpenContext().SanPhams.AsNoTracking()
            .Where(x => x.MaSP == TestDatabase.ProductCode).Select(x => x.TenSP).SingleAsync());
    }

    [SqlServerFact]
    public async Task UiPolish_FaviconPresentAndInvalidInventoryMonthDoesNotEchoBadValueIntoMonthInput()
    {
        await using var factory = await AuthWebFactory.CreateAsync();
        using var browser = factory.CreateBrowser();

        var loginHtml = await browser.GetStringAsync("/Account/Login");
        Assert.Contains("rel=\"icon\" type=\"image/svg+xml\" href=\"data:image/svg+xml,", loginHtml);

        AuthHttp.AssertHomeRedirect(await AuthHttp.LoginAsync(browser, "QL_TEST"));
        var badMonthResponse = await browser.GetAsync("/reports/inventory?yearMonth=bad");
        Assert.Equal(HttpStatusCode.BadRequest, badMonthResponse.StatusCode);
        var badMonthHtml = WebUtility.HtmlDecode(await badMonthResponse.Content.ReadAsStringAsync());
        var monthInput = Regex.Match(badMonthHtml, @"<input\b[^>]*name=""yearMonth""[^>]*>", RegexOptions.IgnoreCase);
        Assert.True(monthInput.Success);
        Assert.Contains("value=\"\"", monthInput.Value);
        Assert.DoesNotContain("value=\"bad\"", monthInput.Value);
        Assert.Contains("yyyy-MM", badMonthHtml);

        var okMonthResponse = await browser.GetAsync("/reports/inventory?yearMonth=2026-12");
        Assert.Equal(HttpStatusCode.OK, okMonthResponse.StatusCode);
        var okMonthHtml = await okMonthResponse.Content.ReadAsStringAsync();
        var okMonthInput = Regex.Match(okMonthHtml, @"<input\b[^>]*name=""yearMonth""[^>]*>", RegexOptions.IgnoreCase);
        Assert.True(okMonthInput.Success);
        Assert.Contains("value=\"2026-12\"", okMonthInput.Value);
    }

    [SqlServerFact]
    public async Task Edge09_PurchaseRejectApi_Accepts255NormalizedCharsWithCrLfAndRejectsBlankWithVietnameseError()
    {
        await using var factory = await AuthWebFactory.CreateAsync();
        const string code = "PM_API_CRLF";
        var created = await factory.Database.Purchases().CreateAsync(new CreatePurchaseReceiptRequest
        {
            VoucherCode = code,
            SupplierId = TestDatabase.SupplierCode,
            Lines = [new() { ProductId = TestDatabase.ProductCode, Quantity = 1m, UnitPrice = 100m }]
        });
        Assert.True(created.Succeeded, created.Message);

        using var manager = factory.CreateBrowser();
        AuthHttp.AssertHomeRedirect(await AuthHttp.LoginAsync(manager, "QL_TEST"));
        var token = await AuthHttp.ApiTokenAsync(manager);

        var blank = await AuthHttp.PostJsonAsync(manager, $"/api/v1/purchases/{code}/reject",
            new RejectPurchaseRequest { Reason = "  \r\n  " }, token);
        Assert.Equal(HttpStatusCode.BadRequest, blank.StatusCode);
        var blankJson = await blank.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Contains("Lý do từ chối", blankJson.GetProperty("message").GetString() ?? string.Empty);

        var exact255 = new string('A', 241) + "\r\n\r\n\r\n\r\n" + new string('B', 10);
        Assert.Equal(259, exact255.Length);
        var ok = await AuthHttp.PostJsonAsync(manager, $"/api/v1/purchases/{code}/reject",
            new RejectPurchaseRequest { Reason = exact255 }, token);
        Assert.Equal(HttpStatusCode.OK, ok.StatusCode);
        var stored = await factory.Database.OpenContext().PhieuMuaHangs.AsNoTracking()
            .Where(x => x.SoPhieuMua == code).Select(x => x.LyDoXuLy).SingleAsync();
        Assert.Equal(255, stored!.Length);
        Assert.DoesNotContain("\r", stored);
    }
}
