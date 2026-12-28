using System.Globalization;
using System.Net;
using System.Text.RegularExpressions;
using JewelryStore.Tests.TestSupport;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace JewelryStore.Tests.Auth;

public sealed class VoucherPageIntegrationTests
{
    private const string Purchase = "/transactions/purchases";
    private const string Sale = "/transactions/sales";

    [SqlServerFact]
    public async Task ThreeRolesCanReadButOnlyAssignedRoleCanCreateOrApprove()
    {
        await using var factory = await AuthWebFactory.CreateAsync();
        using var anonymous = factory.CreateBrowser();
        var loginRedirect = await anonymous.GetAsync(Purchase);
        AuthHttp.AssertRedirect(loginRedirect);
        Assert.Contains("/Account/Login", loginRedirect.Headers.Location!.OriginalString);
        foreach (var role in new[] { "QL_TEST", "BAN_TEST", "KHO_TEST" })
        {
            using var client = await Browser(factory, role);
            var purchases = WebUtility.HtmlDecode(await client.GetStringAsync(Purchase));
            var sales = WebUtility.HtmlDecode(await client.GetStringAsync(Sale));
            Assert.Contains("Danh sách phiếu mua hàng", purchases);
            Assert.Contains("Danh sách phiếu bán hàng", sales);
            if (role == "KHO_TEST") Assert.Contains("+ Lập phiếu mua", purchases);
            else
            {
                Assert.DoesNotContain("+ Lập phiếu mua", purchases);
                Denied(await client.GetAsync(Purchase + "/create"));
                Denied(await AuthHttp.PostFormAsync(client, Purchase + "/create", PurchaseFields(factory, "PM_FORBIDDEN", "1", "100"), "/Account/ChangePassword"));
            }
            if (role == "BAN_TEST") Assert.Contains("+ Lập phiếu bán", sales);
            else
            {
                Assert.DoesNotContain("+ Lập phiếu bán", sales);
                Denied(await client.GetAsync(Sale + "/create"));
                Denied(await AuthHttp.PostFormAsync(client, Sale + "/create", SaleFields(factory, "PB_FORBIDDEN", "1", "110"), "/Account/ChangePassword"));
            }
            if (role != "QL_TEST") Denied(await AuthHttp.PostFormAsync(client, Purchase + "/PM_FORBIDDEN/approve", new Dictionary<string, string>(), "/Account/ChangePassword"));
        }
        var db = factory.Database.OpenContext();
        Assert.Equal(0, await db.PhieuMuaHangs.CountAsync());
        Assert.Equal(0, await db.PhieuBanHangs.CountAsync());
    }

    [SqlServerFact]
    public async Task PurchaseFormGeneratesCodeAndApprovalUpdatesStockExactlyOnce()
    {
        await using var factory = await AuthWebFactory.CreateAsync();
        using var warehouse = await Browser(factory, "KHO_TEST");
        using var manager = await Browser(factory, "QL_TEST");
        var html = await warehouse.GetStringAsync(Purchase + "/create");
        var code = Regex.Match(html, "name=\"Input.VoucherCode\" value=\"([^\"]+)\"").Groups[1].Value;
        Assert.Matches("^PM[A-Za-z0-9_-]{1,18}$", code);
        AuthHttp.AssertRedirect(await AuthHttp.PostFormAsync(warehouse, Purchase + "/create", PurchaseFields(factory, code, "10", "100.01"), Purchase + "/create"));
        var db = factory.Database.OpenContext();
        var pending = await db.PhieuMuaHangs.AsNoTracking().SingleAsync(x => x.SoPhieuMua == code);
        Assert.Equal("Chờ duyệt", pending.TrangThaiXuLy);
        Assert.Equal(0m, await Stock(factory));
        var url = Purchase + "/" + code;
        var detail = WebUtility.HtmlDecode(await manager.GetStringAsync(url + "/details"));
        Assert.Contains("Duyệt phiếu mua</button>", detail);
        AuthHttp.AssertRedirect(await AuthHttp.PostFormAsync(manager, url + "/approve", new Dictionary<string, string>(), url + "/details"));
        Assert.Equal(10m, await Stock(factory));
        Assert.Equal(100.01m, await db.SanPhams.AsNoTracking().Where(x => x.MaSP == TestDatabase.ProductCode).Select(x => x.DonGiaMua).SingleAsync());
        // Replay the POST with an otherwise valid CSRF token; the service must not add stock again.
        AuthHttp.AssertRedirect(await AuthHttp.PostFormAsync(manager, url + "/approve", new Dictionary<string, string>(), "/Account/ChangePassword"));
        Assert.Equal(10m, await Stock(factory));
        var approved = await db.PhieuMuaHangs.AsNoTracking().SingleAsync(x => x.SoPhieuMua == code);
        Assert.Equal("Đã duyệt", approved.TrangThaiXuLy);
    }

    [SqlServerFact]
    public async Task OnlyCreatorCanEditPendingPurchaseAndNeverAfterApproval()
    {
        await using var factory = await AuthWebFactory.CreateAsync();
        using var owner = await Browser(factory, "KHO_TEST");
        using var other = await Browser(factory, "KHO2_TEST");
        using var manager = await Browser(factory, "QL_TEST");
        const string code = "PM_UI_EDIT";
        var fields = PurchaseFields(factory, code, "3", "10.00");
        AuthHttp.AssertRedirect(await AuthHttp.PostFormAsync(owner, Purchase + "/create", fields, Purchase + "/create"));
        var url = Purchase + "/" + code;
        Denied(await other.GetAsync(url + "/edit"));
        Denied(await AuthHttp.PostFormAsync(other, url + "/edit", fields, "/Account/ChangePassword"));
        Denied(await manager.GetAsync(url + "/edit"));
        Assert.Equal(HttpStatusCode.OK, (await owner.GetAsync(url + "/edit")).StatusCode);
        fields["Input.Lines[0].Quantity"] = "4";
        fields["Input.VoucherCode"] = "PM_OTHER_ID";
        AuthHttp.AssertRedirect(await AuthHttp.PostFormAsync(owner, url + "/edit", fields, url + "/edit"));
        var db = factory.Database.OpenContext();
        Assert.Equal(4m, await db.CtPhieuMuaHangs.AsNoTracking().Where(x => x.SoPhieuMua == code).Select(x => x.SoLuong).SingleAsync());
        Assert.False(await db.PhieuMuaHangs.AnyAsync(x => x.SoPhieuMua == "PM_OTHER_ID"));
        AuthHttp.AssertRedirect(await AuthHttp.PostFormAsync(manager, url + "/approve", new Dictionary<string, string>(), url + "/details"));
        AuthHttp.AssertRedirect(await owner.GetAsync(url + "/edit"));
        AuthHttp.AssertRedirect(await AuthHttp.PostFormAsync(owner, url + "/edit", fields, "/Account/ChangePassword"));
        Assert.Equal(4m, await Stock(factory));
    }

    [SqlServerFact]
    public async Task RejectRequiresReasonAndNeverChangesStock()
    {
        await using var factory = await AuthWebFactory.CreateAsync();
        using var warehouse = await Browser(factory, "KHO_TEST");
        using var manager = await Browser(factory, "QL_TEST");
        const string code = "PM_UI_REJECT";
        AuthHttp.AssertRedirect(await AuthHttp.PostFormAsync(warehouse, Purchase + "/create", PurchaseFields(factory, code, "3", "50"), Purchase + "/create"));
        var url = Purchase + "/" + code;
        AuthHttp.AssertRedirect(await AuthHttp.PostFormAsync(manager, url + "/reject", new Dictionary<string, string> { ["reason"] = "   " }, url + "/details"));
        var db = factory.Database.OpenContext();
        Assert.Equal("Chờ duyệt", await db.PhieuMuaHangs.AsNoTracking().Where(x => x.SoPhieuMua == code).Select(x => x.TrangThaiXuLy).SingleAsync());
        AuthHttp.AssertRedirect(await AuthHttp.PostFormAsync(manager, url + "/reject", new Dictionary<string, string> { ["reason"] = "Sai giá nhập" }, url + "/details"));
        var rejected = await db.PhieuMuaHangs.AsNoTracking().SingleAsync(x => x.SoPhieuMua == code);
        Assert.Equal("Từ chối", rejected.TrangThaiXuLy);
        Assert.Equal("Sai giá nhập", rejected.LyDoXuLy);
        Assert.Equal(0m, await Stock(factory));
    }

    [SqlServerFact]
    public async Task SaleRecordsImmediatelyAndSearchUsesCustomerName()
    {
        await using var factory = await AuthWebFactory.CreateAsync();
        await factory.Database.ReceiveAsync(10m, 100m);
        using var staff = await Browser(factory, "BAN_TEST");
        using var manager = await Browser(factory, "QL_TEST");
        const string code = "PB_UI_SALE";
        var fields = SaleFields(factory, code, "2", "300");
        fields["Input.CustomerName"] = "Khach_UI_Rieng";
        AuthHttp.AssertRedirect(await AuthHttp.PostFormAsync(staff, Sale + "/create", fields, Sale + "/create"));
        var db = factory.Database.OpenContext();
        var receipt = await db.PhieuBanHangs.AsNoTracking().SingleAsync(x => x.SoPhieuBan == code);
        Assert.Equal(220m, receipt.TongTien);
        Assert.Equal(300m, receipt.SoTienNhan);
        Assert.Equal(8m, await Stock(factory));
        var result = await staff.GetStringAsync(Sale + "?q=Khach_UI_Rieng");
        Assert.Contains(code, result);
        Assert.DoesNotContain(code, await staff.GetStringAsync(Sale + "?q=Another_Customer"));
        var detail = WebUtility.HtmlDecode(await manager.GetStringAsync(Sale + "/" + code + "/details"));
        Assert.Contains("Đã ghi nhận", detail);
        Assert.DoesNotContain("Duyệt phiếu mua</button>", detail);
        Assert.DoesNotContain("Sửa phiếu mua</a>", detail);
        Assert.Equal(HttpStatusCode.NotFound, (await AuthHttp.PostFormAsync(manager, Sale + "/" + code + "/approve", new Dictionary<string, string>(), "/Account/ChangePassword")).StatusCode);
        Assert.Equal(8m, await Stock(factory));
    }

    [SqlServerFact]
    public async Task InvalidSaleLeavesNoReceiptAndDuplicateSubmissionCannotDeductAgain()
    {
        await using var factory = await AuthWebFactory.CreateAsync();
        await factory.Database.ReceiveAsync(5m, 100m);
        using var staff = await Browser(factory, "BAN_TEST");
        const string code = "PB_UI_RETRY";
        foreach (var fields in new[] { SaleFields(factory, code, "6", "1000"), SaleFields(factory, code, "1", "100"), SaleFields(factory, code, "0.5", "100"), SaleFields(factory, code, "1", "111", "BankTransfer") })
        {
            var response = await AuthHttp.PostFormAsync(staff, Sale + "/create", fields, Sale + "/create");
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            Assert.NotEmpty(await AuthHttp.FormErrorAsync(response));
            Assert.Equal(5m, await Stock(factory));
            Assert.False(await factory.Database.OpenContext().PhieuBanHangs.AnyAsync(x => x.SoPhieuBan == code));
        }
        var valid = SaleFields(factory, code, "1", "110");
        AuthHttp.AssertRedirect(await AuthHttp.PostFormAsync(staff, Sale + "/create", valid, Sale + "/create"));
        var duplicate = await AuthHttp.PostFormAsync(staff, Sale + "/create", valid, Sale + "/create");
        Assert.Equal(HttpStatusCode.OK, duplicate.StatusCode);
        Assert.NotEmpty(await AuthHttp.FormErrorAsync(duplicate));
        Assert.Equal(4m, await Stock(factory));
        Assert.Equal(1, await factory.Database.OpenContext().PhieuBanHangs.CountAsync(x => x.SoPhieuBan == code));
    }

    [SqlServerFact]
    public async Task DecimalUnitAndMoneyArePreservedWithoutRoundingQuantityToInteger()
    {
        await using var factory = await AuthWebFactory.CreateAsync();
        await factory.Database.ReceiveAsync(2.5m, 10.01m, TestDatabase.DecimalProductCode);
        using var staff = await Browser(factory, "BAN_TEST");
        var fields = SaleFields(factory, "PB_UI_DECIMAL", "1,25", "20");
        fields["Input.Lines[0].ProductId"] = TestDatabase.DecimalProductCode;
        AuthHttp.AssertRedirect(await AuthHttp.PostFormAsync(staff, Sale + "/create", fields, Sale + "/create"));
        Assert.Equal(1.25m, await Stock(factory, TestDatabase.DecimalProductCode));
        Assert.Equal(13.76m, await factory.Database.OpenContext().PhieuBanHangs.AsNoTracking().Where(x => x.SoPhieuBan == "PB_UI_DECIMAL").Select(x => x.TongTien).SingleAsync());
    }

    [SqlServerFact]
    public async Task WriteFormsRejectMissingAntiforgeryToken()
    {
        await using var factory = await AuthWebFactory.CreateAsync();
        using var warehouse = await Browser(factory, "KHO_TEST");
        using var staff = await Browser(factory, "BAN_TEST");
        using var manager = await Browser(factory, "QL_TEST");
        Assert.Equal(HttpStatusCode.BadRequest, (await warehouse.PostAsync(Purchase + "/create", new FormUrlEncodedContent(PurchaseFields(factory, "PM_CSRF", "1", "100")))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await staff.PostAsync(Sale + "/create", new FormUrlEncodedContent(SaleFields(factory, "PB_CSRF", "1", "110")))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await manager.PostAsync(Purchase + "/PM_CSRF/approve", new FormUrlEncodedContent(new Dictionary<string, string>()))).StatusCode);
        Assert.False(await factory.Database.OpenContext().PhieuMuaHangs.AnyAsync());
        Assert.False(await factory.Database.OpenContext().PhieuBanHangs.AnyAsync());
    }

    private static async Task<HttpClient> Browser(AuthWebFactory factory, string user)
    {
        var client = factory.CreateBrowser();
        AuthHttp.AssertHomeRedirect(await AuthHttp.LoginAsync(client, user));
        return client;
    }
    private static void Denied(HttpResponseMessage response) => Assert.True(response.StatusCode == HttpStatusCode.Forbidden ||
        (response.StatusCode == HttpStatusCode.Redirect && response.Headers.Location!.OriginalString.Contains("AccessDenied", StringComparison.Ordinal)),
        $"Expected access denial, got {response.StatusCode} {response.Headers.Location}.");
    private static Dictionary<string, string> PurchaseFields(AuthWebFactory f, string code, string qty, string price) => new()
    {
        ["Input.VoucherCode"] = code, ["Input.ReceiptDate"] = f.Database.Clock.Today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
        ["Input.SupplierId"] = TestDatabase.SupplierCode, ["Input.Lines[0].ProductId"] = TestDatabase.ProductCode,
        ["Input.Lines[0].Quantity"] = qty, ["Input.Lines[0].UnitPrice"] = price
    };
    private static Dictionary<string, string> SaleFields(AuthWebFactory f, string code, string qty, string received, string payment = "Cash") => new()
    {
        ["Input.VoucherCode"] = code, ["Input.ReceiptDate"] = f.Database.Clock.Today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
        ["Input.PaymentMethod"] = payment, ["Input.ReceivedAmount"] = received,
        ["Input.Lines[0].ProductId"] = TestDatabase.ProductCode, ["Input.Lines[0].Quantity"] = qty
    };
    private static Task<decimal> Stock(AuthWebFactory factory, string code = TestDatabase.ProductCode) => factory.Database.OpenContext().SanPhams.AsNoTracking().Where(x => x.MaSP == code).Select(x => x.SoLuongTon).SingleAsync();
}
