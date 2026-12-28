using System.Globalization;
using System.Net;
using System.Text.RegularExpressions;
using JewelryStore.Tests.TestSupport;
using JewelryStore.Web.Models.Entities;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace JewelryStore.Tests.Auth;

public sealed class ServicePageIntegrationTests
{
    private const string Page = "/service-vouchers";
    private const string ServiceCode = "DV_UI_TEST";
    private const string Customer = "Khach dich vu UI test";
    private const string Phone = "0901234567";

    [SqlServerFact]
    public async Task ThreeRolesCanReadButOnlySalesCanCreateAndCollect()
    {
        await using var factory = await AuthWebFactory.CreateAsync();
        await SeedAsync(factory);
        using var anonymous = factory.CreateBrowser();
        var login = await anonymous.GetAsync(Page);
        AuthHttp.AssertRedirect(login);
        Assert.Contains("/Account/Login", login.Headers.Location!.OriginalString);
        foreach (var role in new[] { "QL_TEST", "KHO_TEST", "BAN_TEST" })
        {
            using var client = await BrowserAsync(factory, role);
            var html = WebUtility.HtmlDecode(await client.GetStringAsync(Page));
            Assert.Contains("Danh sách phiếu dịch vụ", html);
            Assert.Equal(HttpStatusCode.OK, (await client.GetAsync(Page + "/status")).StatusCode);
            if (role == "BAN_TEST")
            {
                Assert.Contains("+ Lập phiếu dịch vụ", html);
                Assert.Equal(HttpStatusCode.OK, (await client.GetAsync(Page + "/create")).StatusCode);
            }
            else
            {
                Assert.DoesNotContain("+ Lập phiếu dịch vụ", html);
                Denied(await client.GetAsync(Page + "/create"));
                Denied(await AuthHttp.PostFormAsync(client, Page + "/create", OrderFields(factory, "DV_DENIED", "TD_DENIED"), "/Account/ChangePassword"));
                Denied(await AuthHttp.PostFormAsync(client, Page + "/DV_DENIED/collect", PaymentFields(factory, "TD_DENIED", "1"), "/Account/ChangePassword"));
                Denied(await AuthHttp.PostFormAsync(client, Page + "/DV_DENIED/lines/1/deliver", new Dictionary<string,string>(), "/Account/ChangePassword"));
            }
        }
        Assert.Equal(0, await factory.Database.OpenContext().PhieuDichVus.CountAsync());
    }

    [SqlServerFact]
    public async Task CreateUsesRealCatalogAndCreatesOneInitialReceiptWithIntakeDetails()
    {
        await using var factory = await AuthWebFactory.CreateAsync();
        await SeedAsync(factory);
        using var sales = await BrowserAsync(factory, "BAN_TEST");
        var html = await sales.GetStringAsync(Page + "/create");
        var voucher = ReadValue(html, "Input.VoucherCode");
        var payment = ReadValue(html, "Input.InitialPaymentCode");
        Assert.Matches("^DV[A-Za-z0-9_-]{1,18}$", voucher);
        Assert.Matches("^TD[A-Za-z0-9_-]{1,18}$", payment);
        var fields = OrderFields(factory, voucher, payment);
        AuthHttp.AssertRedirect(await AuthHttp.PostFormAsync(sales, Page + "/create", fields, Page + "/create"));
        var db = factory.Database.OpenContext();
        var saved = await db.PhieuDichVus.AsNoTracking().SingleAsync(x => x.SoPhieuDV == voucher);
        Assert.Equal("BAN_TEST", saved.MaNV_Lap);
        Assert.Equal(.70m, saved.TiLeTraTruocApDung);
        var line = await db.CtPhieuDichVus.AsNoTracking().SingleAsync(x => x.SoPhieuDV == voucher);
        Assert.Equal(100000m, line.DonGiaDichVu);
        Assert.Equal(20000m, line.ChiPhiRieng);
        Assert.Equal(84000m, line.TraTruoc);
        Assert.Equal("Chưa giao", line.TinhTrang);
        Assert.Equal("Nhan vang test", line.MoTaMonDo);
        Assert.Equal("Co vet xuoc nhe", line.TinhTrangTiepNhan);
        var receipt = await db.ThuTienDichVus.AsNoTracking().SingleAsync(x => x.SoPhieuDV == voucher);
        Assert.Equal(payment, receipt.MaPhieuThuDV);
        Assert.Equal("Thu trả trước", receipt.LoaiThu);
        Assert.Equal(84000m, receipt.SoTienThu);
        var detail = WebUtility.HtmlDecode(await sales.GetStringAsync(Details(voucher)));
        Assert.Contains("Nhan vang test", detail);
        Assert.Contains("Co vet xuoc nhe", detail);
        Assert.Contains(payment, detail);
        Assert.DoesNotContain("Duyệt phiếu dịch vụ</button>", detail);
        var duplicate = await AuthHttp.PostFormAsync(sales, Page + "/create", fields, Page + "/create");
        Assert.Equal(HttpStatusCode.OK, duplicate.StatusCode);
        Assert.Equal(voucher, ReadValue(await duplicate.Content.ReadAsStringAsync(), "Input.VoucherCode"));
        Assert.Equal(1, await db.PhieuDichVus.CountAsync());
        Assert.Equal(1, await db.ThuTienDichVus.CountAsync());
    }

    [SqlServerFact]
    public async Task PhoneIntakeAndMinimumPrepaymentErrorsKeepOriginalCodesAndWriteNothing()
    {
        await using var factory = await AuthWebFactory.CreateAsync();
        await SeedAsync(factory);
        using var sales = await BrowserAsync(factory, "BAN_TEST");
        var fields = OrderFields(factory, "DV_INVALID_UI", "TD_INVALID_UI");
        fields["Input.CustomerPhone"] = "abc123";
        fields["Input.Lines[0].IntakeCondition"] = "";
        var bad = await AuthHttp.PostFormAsync(sales, Page + "/create", fields, Page + "/create");
        var errors = await AuthHttp.FormErrorAsync(bad);
        Assert.Contains("Số điện thoại", errors);
        Assert.Contains("tình trạng tiếp nhận", errors);
        Assert.Equal("DV_INVALID_UI", ReadValue(await bad.Content.ReadAsStringAsync(), "Input.VoucherCode"));
        fields = OrderFields(factory, "DV_INVALID_UI", "TD_INVALID_UI");
        fields["Input.Lines[0].PrepaidAmount"] = "83999.99";
        var below = await AuthHttp.PostFormAsync(sales, Page + "/create", fields, Page + "/create");
        Assert.Contains("trả trước", await AuthHttp.FormErrorAsync(below));
        Assert.Equal("TD_INVALID_UI", ReadValue(await below.Content.ReadAsStringAsync(), "Input.InitialPaymentCode"));
        var db = factory.Database.OpenContext();
        Assert.Equal(0, await db.PhieuDichVus.CountAsync());
        Assert.Equal(0, await db.ThuTienDichVus.CountAsync());
    }

    [SqlServerFact]
    public async Task ZeroPrepaymentAllowedByCurrentSettingCreatesNoInitialReceipt()
    {
        await using var factory = await AuthWebFactory.CreateAsync();
        await SeedAsync(factory, 0m);
        using var sales = await BrowserAsync(factory, "BAN_TEST");
        var fields = OrderFields(factory, "DV_ZERO_UI", "TD_ZERO_UI");
        fields["Input.Lines[0].PrepaidAmount"] = "0";
        AuthHttp.AssertRedirect(await AuthHttp.PostFormAsync(sales, Page + "/create", fields, Page + "/create"));
        var db = factory.Database.OpenContext();
        var saved = await db.PhieuDichVus.AsNoTracking().SingleAsync(x => x.SoPhieuDV == "DV_ZERO_UI");
        Assert.Equal(0m, saved.TiLeTraTruocApDung);
        Assert.Equal(0, await db.ThuTienDichVus.CountAsync());
        var html = WebUtility.HtmlDecode(await sales.GetStringAsync(Details("DV_ZERO_UI")));
        Assert.Contains("Chưa có chứng từ thu tiền.", html);
        Assert.Contains("Ghi nhận thu tiền</button>", html);
    }

    [SqlServerFact]
    public async Task CollectPartialAndFinalReceiptsButRejectDuplicateAndOverpayment()
    {
        await using var factory = await AuthWebFactory.CreateAsync();
        await SeedAsync(factory);
        using var sales = await BrowserAsync(factory, "BAN_TEST");
        const string code = "DV_COLLECT_UI";
        await CreateAsync(factory, sales, code, "TD_INITIAL_UI");
        var detail = Details(code);
        var payment = ReadValue(await sales.GetStringAsync(detail), "Payment.PaymentCode");
        Assert.Matches("^TD[A-Za-z0-9_-]{1,18}$", payment);
        var fields = PaymentFields(factory, payment, "10000");
        AuthHttp.AssertRedirect(await AuthHttp.PostFormAsync(sales, Page + "/" + code + "/collect", fields, detail));
        var replay = await AuthHttp.PostFormAsync(sales, Page + "/" + code + "/collect", fields, detail);
        Assert.Contains("Mã phiếu thu", await AuthHttp.FormErrorAsync(replay));
        var excessive = await AuthHttp.PostFormAsync(sales, Page + "/" + code + "/collect", PaymentFields(factory, "TD_TOO_MUCH_UI", "26001"), detail);
        Assert.Contains("vượt số dư", await AuthHttp.FormErrorAsync(excessive));
        AuthHttp.AssertRedirect(await AuthHttp.PostFormAsync(sales, Page + "/" + code + "/collect", PaymentFields(factory, "TD_FINAL_UI", "26000"), detail));
        var db = factory.Database.OpenContext();
        var receipts = await db.ThuTienDichVus.AsNoTracking().Where(x => x.SoPhieuDV == code).ToListAsync();
        Assert.Equal(3, receipts.Count);
        Assert.Equal(120000m, receipts.Sum(x => x.SoTienThu));
        var html = WebUtility.HtmlDecode(await sales.GetStringAsync(detail));
        Assert.Contains("Đã thu đủ tiền dịch vụ.", html);
        Assert.DoesNotContain("Ghi nhận thu tiền</button>", html);
    }

    [SqlServerFact]
    public async Task MoneyTypedWithThousandsDotsIsStoredInFull()
    {
        await using var factory = await AuthWebFactory.CreateAsync();
        await SeedAsync(factory);
        using var sales = await BrowserAsync(factory, "BAN_TEST");
        const string code = "DV_DOTS_UI";
        var fields = OrderFields(factory, code, "TD_DOTS_FIRST");
        fields["Input.Lines[0].ExtraCost"] = "20.000";
        fields["Input.Lines[0].PrepaidAmount"] = "84.000,00";
        AuthHttp.AssertRedirect(await AuthHttp.PostFormAsync(sales, Page + "/create", fields, Page + "/create"));
        AuthHttp.AssertRedirect(await AuthHttp.PostFormAsync(sales, Page + "/" + code + "/collect",
            PaymentFields(factory, "TD_DOTS_REST", "36.000"), Details(code)));
        var db = factory.Database.OpenContext();
        Assert.Equal(20000m, (await db.CtPhieuDichVus.AsNoTracking().SingleAsync(x => x.SoPhieuDV == code)).ChiPhiRieng);
        Assert.Equal([36000m, 84000m], await db.ThuTienDichVus.AsNoTracking().Where(x => x.SoPhieuDV == code)
            .Select(x => x.SoTienThu).OrderBy(x => x).ToArrayAsync());

        using var manager = await BrowserAsync(factory, "QL_TEST");
        const string edit = "/catalog/services/" + ServiceCode + "/edit";
        AuthHttp.AssertRedirect(await AuthHttp.PostFormAsync(manager, edit, new Dictionary<string,string>
        { ["Input.Name"] = "Danh bong test", ["Input.Amount"] = "150.000", ["Input.IsActive"] = "true" }, edit));
        Assert.Equal(150000m, (await db.DichVus.AsNoTracking().SingleAsync(x => x.MaDichVu == ServiceCode)).DonGiaCoBan);
    }

    [SqlServerFact]
    public async Task DeliveryAndReversalRecordHistoryAndRespectIndependentPermission()
    {
        await using var factory = await AuthWebFactory.CreateAsync();
        await SeedAsync(factory);
        using var sales = await BrowserAsync(factory, "BAN_TEST");
        using var manager = await BrowserAsync(factory, "QL_TEST");
        const string code = "DV_DELIVER_UI";
        await CreateAsync(factory, sales, code, "TD_DELIVER_UI");
        var db = factory.Database.OpenContext();
        var lineId = await db.CtPhieuDichVus.AsNoTracking().Where(x => x.SoPhieuDV == code).Select(x => x.MaChiTiet).SingleAsync();
        var action = Page + "/" + code + "/lines/" + lineId;
        var detail = Details(code);
        AuthHttp.AssertRedirect(await AuthHttp.PostFormAsync(sales, action + "/deliver", new Dictionary<string,string> { ["note"] = "Da giao mon do" }, detail));
        var html = WebUtility.HtmlDecode(await sales.GetStringAsync(detail));
        Assert.Contains("Hoàn thành", html);
        Assert.DoesNotContain("Chuyển về Chưa giao</button>", html);
        Assert.Contains("Ghi nhận thu tiền</button>", html); // delivery does not settle the balance
        var reason = new Dictionary<string,string> { ["reason"] = "Khach yeu cau kiem tra lai" };
        Denied(await AuthHttp.PostFormAsync(manager, action + "/revert", reason, "/Account/ChangePassword"));
        Denied(await AuthHttp.PostFormAsync(sales, action + "/revert", reason, "/Account/ChangePassword"));
        await db.NguoiDungs.Where(x => x.MaNV == "BAN_TEST").ExecuteUpdateAsync(s => s.SetProperty(x => x.CoQuyenChuyenNguoc, true));
        var authorized = WebUtility.HtmlDecode(await sales.GetStringAsync(detail));
        Assert.Contains("Chuyển về Chưa giao</button>", authorized);
        AuthHttp.AssertRedirect(await AuthHttp.PostFormAsync(sales, action + "/revert", new Dictionary<string,string> { ["reason"] = " " }, detail));
        Assert.Equal("Đã giao", await db.CtPhieuDichVus.AsNoTracking().Where(x => x.MaChiTiet == lineId).Select(x => x.TinhTrang).SingleAsync());
        AuthHttp.AssertRedirect(await AuthHttp.PostFormAsync(sales, action + "/revert", reason, detail));
        var history = await db.LichSuTinhTrangs.AsNoTracking().Where(x => x.MaChiTiet == lineId).OrderBy(x => x.MaLichSu).ToListAsync();
        Assert.Equal(2, history.Count);
        Assert.Equal("Đã giao", history[0].TinhTrangMoi);
        Assert.Equal("Chưa giao", history[1].TinhTrangMoi);
        Assert.Equal(reason["reason"], history[1].LyDo);
        Assert.Equal(84000m, await db.ThuTienDichVus.Where(x => x.SoPhieuDV == code).SumAsync(x => x.SoTienThu));
    }

    [SqlServerFact]
    public async Task SearchByNameOrPhoneAndLineStatusDoesNotGroupDifferentCustomers()
    {
        await using var factory = await AuthWebFactory.CreateAsync();
        await SeedAsync(factory);
        using var sales = await BrowserAsync(factory, "BAN_TEST");
        await CreateAsync(factory, sales, "DV_SEARCH_ONE", "TD_SEARCH_ONE");
        var second = OrderFields(factory, "DV_SEARCH_TWO", "TD_SEARCH_TWO");
        second["Input.CustomerPhone"] = "0907654321";
        AuthHttp.AssertRedirect(await AuthHttp.PostFormAsync(sales, Page + "/create", second, Page + "/create"));
        var byPhone = WebUtility.HtmlDecode(await sales.GetStringAsync(Page + "?Query=" + Phone));
        Assert.Contains("<td class=\"code-mono\">DV_SEARCH_ONE</td>", byPhone);
        Assert.DoesNotContain("<td class=\"code-mono\">DV_SEARCH_TWO</td>", byPhone);
        var byName = WebUtility.HtmlDecode(await sales.GetStringAsync(Page + "?Query=" + Uri.EscapeDataString(Customer)));
        Assert.Contains("<td class=\"code-mono\">DV_SEARCH_ONE</td>", byName);
        Assert.Contains("<td class=\"code-mono\">DV_SEARCH_TWO</td>", byName);
        var board = WebUtility.HtmlDecode(await sales.GetStringAsync(Page + "/status?lineStatus=" + Uri.EscapeDataString("Chưa giao")));
        Assert.Contains("<td class=\"code-mono\">DV_SEARCH_ONE</td>", board);
        var done = WebUtility.HtmlDecode(await sales.GetStringAsync(Page + "/status?lineStatus=" + Uri.EscapeDataString("Đã giao")));
        Assert.DoesNotContain("<td class=\"code-mono\">DV_SEARCH_ONE</td>", done);
    }

    [SqlServerFact]
    public async Task ClosedCurrentPeriodHidesWritesAndRejectsDirectPost()
    {
        await using var factory = await AuthWebFactory.CreateAsync();
        await SeedAsync(factory);
        using var sales = await BrowserAsync(factory, "BAN_TEST");
        const string code = "DV_CLOSED_UI";
        await CreateAsync(factory, sales, code, "TD_CLOSED_UI");
        var db = factory.Database.OpenContext();
        var day = factory.Database.Clock.Today;
        db.KyKeToans.Add(new KyKeToan { Nam = day.Year, Thang = day.Month, TrangThai = "Đã chốt",
            MaNV_Chot = "QL_TEST", NgayChot = day.ToDateTime(new TimeOnly(16, 0)) });
        await db.SaveChangesAsync();
        var detail = WebUtility.HtmlDecode(await sales.GetStringAsync(Details(code)));
        Assert.DoesNotContain("Ghi nhận thu tiền</button>", detail);
        Assert.DoesNotContain("Xác nhận Đã giao</button>", detail);
        var invalid = await AuthHttp.PostFormAsync(sales, Page + "/" + code + "/collect", PaymentFields(factory, "TD_AFTER_CLOSE", "1"), "/Account/ChangePassword");
        Assert.Contains("chốt hoặc khóa", await AuthHttp.FormErrorAsync(invalid));
        var create = await AuthHttp.PostFormAsync(sales, Page + "/create", OrderFields(factory, "DV_AFTER_CLOSE", "TD_AFTER_ORDER"), "/Account/ChangePassword");
        Assert.Contains("chốt hoặc khóa", await AuthHttp.FormErrorAsync(create));
        Assert.Equal(1, await db.PhieuDichVus.CountAsync());
        Assert.Equal(1, await db.ThuTienDichVus.CountAsync());
    }

    private static async Task SeedAsync(AuthWebFactory factory, decimal ratio = .70m)
    {
        var db = factory.Database.OpenContext();
        db.DichVus.Add(new DichVu { MaDichVu = ServiceCode, TenDichVu = "Danh bong test", DonGiaCoBan = 100000m });
        await db.SaveChangesAsync();
        await db.ThamSos.Where(x => x.MaThamSo == 1).ExecuteUpdateAsync(s => s.SetProperty(x => x.TiLeTraTruoc, ratio));
    }

    private static string Date(AuthWebFactory factory) => factory.Database.Clock.Today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    private static string Details(string code) => Page + "/" + code + "/details";
    private static Dictionary<string,string> OrderFields(AuthWebFactory factory, string voucher, string payment) => new()
    {
        ["Input.VoucherCode"] = voucher, ["Input.InitialPaymentCode"] = payment,
        ["Input.VoucherDate"] = Date(factory), ["Input.CustomerName"] = Customer, ["Input.CustomerPhone"] = Phone,
        ["Input.PaymentMethod"] = "Tiền mặt", ["Input.Lines[0].ServiceTypeId"] = ServiceCode,
        ["Input.Lines[0].ExtraCost"] = "20000", ["Input.Lines[0].Quantity"] = "1", ["Input.Lines[0].PrepaidAmount"] = "84000",
        ["Input.Lines[0].DeliveryDate"] = Date(factory), ["Input.Lines[0].ItemDescription"] = "Nhan vang test",
        ["Input.Lines[0].IntakeCondition"] = "Co vet xuoc nhe", ["Input.Lines[0].Note"] = ""
    };
    private static Dictionary<string,string> PaymentFields(AuthWebFactory factory, string code, string amount) => new()
    {
        ["Payment.PaymentCode"] = code, ["Payment.PaymentDate"] = Date(factory), ["Payment.Amount"] = amount,
        ["Payment.PaymentMethod"] = "Tiền mặt", ["Payment.Note"] = ""
    };
    private static async Task CreateAsync(AuthWebFactory factory, HttpClient client, string code, string payment) =>
        AuthHttp.AssertRedirect(await AuthHttp.PostFormAsync(client, Page + "/create", OrderFields(factory, code, payment), Page + "/create"));
    private static async Task<HttpClient> BrowserAsync(AuthWebFactory factory, string username)
    {
        var client = factory.CreateBrowser();
        AuthHttp.AssertHomeRedirect(await AuthHttp.LoginAsync(client, username));
        return client;
    }
    private static string ReadValue(string html, string name)
    {
        var match = Regex.Matches(html, @"<input\b[^>]*>").Cast<Match>()
            .FirstOrDefault(m => Regex.IsMatch(m.Value, $@"\bname=""{Regex.Escape(name)}"""));
        Assert.NotNull(match);
        var value = Regex.Match(match!.Value, "\\bvalue=\"([^\"]*)\"").Groups[1].Value;
        Assert.False(string.IsNullOrEmpty(value), $"Missing value: {name}");
        return WebUtility.HtmlDecode(value);
    }
    private static void Denied(HttpResponseMessage response)
    {
        Assert.True(response.StatusCode == HttpStatusCode.Forbidden ||
            (response.StatusCode == HttpStatusCode.Redirect && response.Headers.Location?.OriginalString.Contains("AccessDenied") == true),
            $"Expected access denied, got {response.StatusCode}.");
    }
}
