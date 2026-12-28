using System.Globalization;
using System.Net;
using System.Text.RegularExpressions;
using JewelryStore.Tests.TestSupport;
using JewelryStore.Web.Models.DTOs.Services;
using JewelryStore.Web.Models.DTOs.Transactions;
using JewelryStore.Web.Models.Entities;
using JewelryStore.Web.Models.Enums;
using JewelryStore.Web.Services.Common;
using JewelryStore.Web.Services.Implementations;
using JewelryStore.Web.Services.Reports;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace JewelryStore.Tests.Auth;

public sealed class ClosingPagesIntegrationTests
{
    private const string Stocktake = "/stocktakes";
    private const string Period = "/reports/period";
    private const string Revenue = "/reports/revenue";
    private const string Settings = "/settings";
    private const string Month = "2026-12";
    private static string PeriodMonth => Period + "?yearMonth=" + Month;
    private static string Details(string code) => Stocktake + "/" + code + "/details";
    private static string Confirm(string code) => Stocktake + "/" + code + "/confirm";
    private static readonly CultureInfo Vn = CultureInfo.GetCultureInfo("vi-VN");

    [SqlServerFact]
    public async Task MenusAndDirectRoutesRespectTheThreeRoles()
    {
        await using var factory = await AuthWebFactory.CreateAsync();
        using var anonymous = factory.CreateBrowser();
        AuthHttp.AssertRedirect(await anonymous.GetAsync(Stocktake));
        foreach (var id in new[] { "QL_TEST", "KHO_TEST", "BAN_TEST" })
        {
            using var client = await Browser(factory, id);
            var html = Decode(await client.GetStringAsync(Stocktake));
            Assert.Contains("Danh sách phiếu kiểm kê", html);
            if (id == "KHO_TEST") Assert.Contains("+ Lập phiếu kiểm kê", html);
            else
            {
                Assert.DoesNotContain("+ Lập phiếu kiểm kê", html);
                Denied(await client.GetAsync(Stocktake + "/create"));
                Denied(await AuthHttp.PostFormAsync(client, Stocktake + "/create", Fields(factory, "KK_DENIED", "0"), "/Account/ChangePassword"));
            }
            if (id == "QL_TEST")
            {
                Assert.Equal(HttpStatusCode.OK, (await client.GetAsync(Revenue)).StatusCode);
                Assert.Equal(HttpStatusCode.OK, (await client.GetAsync(Period)).StatusCode);
                Assert.Equal(HttpStatusCode.OK, (await client.GetAsync(Settings)).StatusCode);
            }
            else
            {
                Denied(await client.GetAsync(Revenue));
                Denied(await client.GetAsync(Period));
                Denied(await client.GetAsync(Settings));
                Denied(await AuthHttp.PostFormAsync(client, Confirm("KK_DENIED"), new Dictionary<string,string>(), "/Account/ChangePassword"));
                Denied(await AuthHttp.PostFormAsync(client, Period, Transition("Đã chốt"), "/Account/ChangePassword"));
                Denied(await AuthHttp.PostFormAsync(client, Settings, new Dictionary<string,string> { ["percent"] = "75" }, "/Account/ChangePassword"));
            }
        }
        var db = factory.Database.OpenContext();
        Assert.Equal(0, await db.PhieuKiemKes.CountAsync());
        Assert.Equal(0, await db.KyKeToans.CountAsync());
    }

    [SqlServerFact]
    public async Task StocktakeUsesCurrentDatabaseStockAndConfirmationNeverChangesStock()
    {
        await using var factory = await AuthWebFactory.CreateAsync();
        await factory.Database.ReceiveAsync(10m, 100m);
        using var kho = await Browser(factory, "KHO_TEST");
        using var manager = await Browser(factory, "QL_TEST");
        var form = await kho.GetStringAsync(Stocktake + "/create");
        var code = Regex.Match(form, "name=\"Input.VoucherCode\" value=\"([^\"]+)\"").Groups[1].Value;
        Assert.Matches("^KK[A-Za-z0-9_-]{1,18}$", code);
        var fields = Fields(factory, code, "9", "Thieu mot chiec");
        fields["Input.Lines[0].SystemQuantity"] = "999";
        fields["Input.Lines[0].Difference"] = "0";
        AuthHttp.AssertRedirect(await AuthHttp.PostFormAsync(kho, Stocktake + "/create", fields, Stocktake + "/create"));
        var db = factory.Database.OpenContext();
        var line = await db.CtPhieuKiemKes.AsNoTracking().SingleAsync(x => x.SoPhieuKK == code);
        Assert.Equal(10m, line.TonHeThong);
        Assert.Equal(9m, line.TonThucTe);
        Assert.Equal(-1m, line.ChenhLech);
        Assert.Equal("Chờ xác nhận", await db.PhieuKiemKes.AsNoTracking().Where(x => x.SoPhieuKK == code).Select(x => x.TrangThaiXacNhan).SingleAsync());
        Assert.Equal(10m, await Stock(factory));
        Assert.DoesNotContain("Xác nhận kiểm kê</button>", Decode(await kho.GetStringAsync(Details(code))));
        Assert.Contains("Xác nhận kiểm kê</button>", Decode(await manager.GetStringAsync(Details(code))));
        // Another valid receipt changes current stock but not the historical count.
        await factory.Database.ReceiveAsync(2m, 100m);
        AuthHttp.AssertRedirect(await AuthHttp.PostFormAsync(manager, Confirm(code), new Dictionary<string,string>(), Details(code)));
        var saved = await db.PhieuKiemKes.AsNoTracking().SingleAsync(x => x.SoPhieuKK == code);
        Assert.Equal("Đã xác nhận", saved.TrangThaiXacNhan);
        Assert.Equal("QL_TEST", saved.MaNV_XacNhan);
        Assert.Equal(12m, await Stock(factory));
        Assert.Equal(10m, await db.CtPhieuKiemKes.AsNoTracking().Where(x => x.SoPhieuKK == code).Select(x => x.TonHeThong).SingleAsync());
        AuthHttp.AssertRedirect(await AuthHttp.PostFormAsync(manager, Confirm(code), new Dictionary<string,string>(), "/Account/ChangePassword"));
        Assert.Equal(12m, await Stock(factory));
        Assert.DoesNotContain("Xác nhận kiểm kê</button>", Decode(await manager.GetStringAsync(Details(code))));
    }

    [SqlServerFact]
    public async Task InvalidStocktakeFormsDoNotWriteAndKeepTheOriginalCode()
    {
        await using var factory = await AuthWebFactory.CreateAsync();
        using var kho = await Browser(factory, "KHO_TEST");
        const string code = "KK_INVALID_UI";
        var duplicate = Fields(factory, code, "0");
        duplicate["Input.Lines[1].ProductId"] = TestDatabase.ProductCode;
        duplicate["Input.Lines[1].ActualQuantity"] = "0";
        var old = Fields(factory, code, "0");
        old["Input.StocktakeDate"] = factory.Database.Clock.Today.AddDays(-1).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        var cases = new[] { (Fields(factory, code, "-1"), "không âm"), (Fields(factory, code, "0.5", "Le chiec"), "đơn vị"),
            (Fields(factory, code, "1"), "lý do"), (Fields(factory, code, "0.0001"), "3 chữ số"), (Fields(factory, code, "1.500", "Kiem lai"), "không viết 1.500"), (duplicate, "lặp"), (old, "hồi tố") };
        foreach (var (fields, message) in cases)
        {
            var response = await AuthHttp.PostFormAsync(kho, Stocktake + "/create", fields, Stocktake + "/create");
            Assert.Contains(message, await AuthHttp.FormErrorAsync(response));
            Assert.Contains("name=\"Input.VoucherCode\" value=\"KK_INVALID_UI\"", await response.Content.ReadAsStringAsync());
        }
        var db = factory.Database.OpenContext();
        Assert.Equal(0, await db.PhieuKiemKes.CountAsync());
        Assert.Equal(0, await db.CtPhieuKiemKes.CountAsync());
        AuthHttp.AssertRedirect(await AuthHttp.PostFormAsync(kho, Stocktake + "/create", Fields(factory, code, "0"), Stocktake + "/create"));
        Assert.Equal(1, await db.PhieuKiemKes.CountAsync());
        var replay = await AuthHttp.PostFormAsync(kho, Stocktake + "/create", Fields(factory, code, "0"), Stocktake + "/create");
        Assert.Contains("đã được ghi nhận", await AuthHttp.FormErrorAsync(replay));
        Assert.Equal(1, await db.PhieuKiemKes.CountAsync());
    }

    [SqlServerFact]
    public async Task ClosedPeriodDisablesNewStocktakeAndConfirmationButAllowsReading()
    {
        await using var factory = await AuthWebFactory.CreateAsync();
        using var kho = await Browser(factory, "KHO_TEST");
        using var manager = await Browser(factory, "QL_TEST");
        const string code = "KK_PENDING_UI";
        AuthHttp.AssertRedirect(await AuthHttp.PostFormAsync(kho, Stocktake + "/create", Fields(factory, code, "0"), Stocktake + "/create"));
        AuthHttp.AssertRedirect(await AuthHttp.PostFormAsync(manager, Period, Transition("Đã chốt"), PeriodMonth));
        Assert.Contains(code, Decode(await manager.GetStringAsync(PeriodMonth)));
        var db = factory.Database.OpenContext();
        Assert.Equal(0, await db.KyKeToans.CountAsync());
        // Kỳ có phiếu chờ không chốt được nữa; ghi thẳng để giả lập dữ liệu đã chốt từ trước.
        db.KyKeToans.Add(new() { Nam = 2026, Thang = 12, TrangThai = "Đã chốt", MaNV_Chot = "QL_TEST", NgayChot = new(2026, 12, 21, 16, 0, 0) });
        await db.SaveChangesAsync();
        Assert.Contains("Kỳ hiện tại đã chốt hoặc khóa", Decode(await kho.GetStringAsync(Stocktake + "/create")));
        var rejected = await AuthHttp.PostFormAsync(kho, Stocktake + "/create", Fields(factory, "KK_AFTER_CLOSE", "0"), Stocktake + "/create");
        Assert.Contains("chốt hoặc khóa", await AuthHttp.FormErrorAsync(rejected));
        Assert.DoesNotContain("Xác nhận kiểm kê</button>", Decode(await manager.GetStringAsync(Details(code))));
        AuthHttp.AssertRedirect(await AuthHttp.PostFormAsync(manager, Confirm(code), new Dictionary<string,string>(), "/Account/ChangePassword"));
        Assert.Equal("Chờ xác nhận", await db.PhieuKiemKes.AsNoTracking().Where(x => x.SoPhieuKK == code).Select(x => x.TrangThaiXacNhan).SingleAsync());
        Assert.Equal(1, await db.PhieuKiemKes.CountAsync());
    }

    [SqlServerFact]
    public async Task RevenueShowsRealSalesAndReceiptsByDayAndUsesSeparateDenominators()
    {
        await using var factory = await AuthWebFactory.CreateAsync();
        await SeedRevenue(factory.Database);
        using var manager = await Browser(factory, "QL_TEST");
        var report = await CombinedRevenueReportQuery.LoadAsync(factory.Database.OpenContext(), factory.Database.Actor(UserRole.Manager), Month, default);
        Assert.True(report.Succeeded, report.Message);
        var data = report.Data!;
        Assert.False(data.IsSnapshot);
        Assert.Equal(220m, data.SalesTotal);
        Assert.Equal(80m, data.ServiceTotal);
        Assert.Equal(300m, data.Total);
        var sale = Assert.Single(data.Sales);
        Assert.Equal(new DateOnly(2026, 12, 21), sale.Date);
        Assert.Equal(1, sale.Count);
        Assert.Equal(100m, sale.SharePercent);
        Assert.Equal(2, data.Services.Count);
        Assert.Equal(new DateOnly(2026, 12, 20), data.Services[0].Date);
        Assert.Equal(50m, data.Services[0].Revenue);
        Assert.Equal(62.5m, data.Services[0].SharePercent);
        Assert.Equal(30m, data.Services[1].Revenue);
        Assert.Equal(37.5m, data.Services[1].SharePercent);
        Assert.Equal(2, data.Services[1].Count);
        var html = Decode(await manager.GetStringAsync(Revenue + "?yearMonth=" + Month));
        Assert.Contains("1. Doanh thu bán hàng", html);
        Assert.Contains("2. Doanh thu dịch vụ", html);
        Assert.Contains("id=\"combined-revenue-total\">" + Money(300m), html);
        Assert.Contains("62,50%", html);
        var empty = Decode(await manager.GetStringAsync(Revenue + "?yearMonth=2026-10"));
        Assert.Contains("Không có giao dịch phát sinh trong tháng", empty);
        var bad = await manager.GetAsync(Revenue + "?yearMonth=2026-13");
        Assert.Contains("tháng hợp lệ", await AuthHttp.FormErrorAsync(bad));
    }

    [SqlServerFact]
    public async Task CloseAndLockPersistBothSnapshotsAndReportReadsTheStoredRevenue()
    {
        await using var factory = await AuthWebFactory.CreateAsync();
        await SeedRevenue(factory.Database);
        using var manager = await Browser(factory, "QL_TEST");
        var page = Decode(await manager.GetStringAsync(PeriodMonth));
        Assert.Contains("Chốt kỳ</button>", page);
        Assert.DoesNotContain("Khóa kỳ</button>", page);
        AuthHttp.AssertRedirect(await AuthHttp.PostFormAsync(manager, Period, Transition("Đã chốt"), PeriodMonth));
        var db = factory.Database.OpenContext();
        var closed = await db.KyKeToans.AsNoTracking().SingleAsync();
        Assert.Equal("Đã chốt", closed.TrangThai);
        Assert.Equal("QL_TEST", closed.MaNV_Chot);
        Assert.Null(closed.NgayKhoa);
        var snapshot = await db.BaoCaoTonKhoThangs.AsNoTracking().SingleAsync(x => x.MaSP == TestDatabase.ProductCode);
        Assert.Equal(8m, snapshot.TonCuoi);
        Assert.Equal(300m, await db.BaoCaoDoanhThuNgays.SumAsync(x => x.TongDoanhThuNgay));
        var revenue = await CombinedRevenueReportQuery.LoadAsync(factory.Database.OpenContext(), factory.Database.Actor(UserRole.Manager), Month, default);
        Assert.True(revenue.Data!.IsSnapshot);
        Assert.Equal(300m, revenue.Data.Total);
        var closedPage = Decode(await manager.GetStringAsync(PeriodMonth));
        Assert.Contains("Khóa kỳ</button>", closedPage);
        Assert.DoesNotContain("Chốt kỳ</button>", closedPage);
        factory.Database.Clock.UtcNow = factory.Database.Clock.UtcNow.AddMinutes(1);
        AuthHttp.AssertRedirect(await AuthHttp.PostFormAsync(manager, Period, Transition("Đã khóa"), PeriodMonth));
        var locked = await db.KyKeToans.AsNoTracking().SingleAsync();
        Assert.Equal("Đã khóa", locked.TrangThai);
        Assert.Equal(closed.NgayChot, locked.NgayChot);
        Assert.NotNull(locked.NgayKhoa);
        Assert.Equal(300m, await db.BaoCaoDoanhThuNgays.SumAsync(x => x.TongDoanhThuNgay));
        Assert.Equal(2, await db.BaoCaoDoanhThuNgays.CountAsync());
        var lockedPage = Decode(await manager.GetStringAsync(PeriodMonth));
        Assert.DoesNotContain("Chốt kỳ</button>", lockedPage);
        Assert.DoesNotContain("Khóa kỳ</button>", lockedPage);
        var report = Decode(await manager.GetStringAsync(Revenue + "?yearMonth=" + Month));
        Assert.Contains("Đã khóa", report);
        Assert.Contains("id=\"combined-revenue-total\">" + Money(300m), report);
    }

    [SqlServerFact]
    public async Task ClosingBeforeTheMonthEndsShowsAWarningButIsStillAllowed()
    {
        await using var factory = await AuthWebFactory.CreateAsync();
        using var manager = await Browser(factory, "QL_TEST");
        var clock = factory.Database.Clock;
        clock.Today = new(2026, 12, 31);
        clock.UtcNow = new(2026, 12, 31, 8, 0, 0, DateTimeKind.Utc);
        var page = Decode(await manager.GetStringAsync(PeriodMonth));
        Assert.Contains("Tháng 12/2026 chưa kết thúc.", page);
        Assert.Contains("cho đến ngày 01/01/2027", page);
        Assert.Contains("Chốt kỳ</button>", page);
        Assert.DoesNotContain("chưa kết thúc", Decode(await manager.GetStringAsync(Period + "?yearMonth=2026-11")));
        AuthHttp.AssertRedirect(await AuthHttp.PostFormAsync(manager, Period, Transition("Đã chốt"), PeriodMonth));
        Assert.Equal("Đã chốt", (await factory.Database.OpenContext().KyKeToans.AsNoTracking().SingleAsync()).TrangThai);
        Assert.DoesNotContain("chưa kết thúc", Decode(await manager.GetStringAsync(PeriodMonth)));
    }

    [SqlServerFact]
    public async Task PeriodActionsRequireConfirmationAndAntiforgeryAndRejectInvalidTransitions()
    {
        await using var factory = await AuthWebFactory.CreateAsync();
        using var manager = await Browser(factory, "QL_TEST");
        var db = factory.Database.OpenContext();
        var withoutToken = await manager.PostAsync(Period, new FormUrlEncodedContent(Transition("Đã chốt")));
        Assert.Equal(HttpStatusCode.BadRequest, withoutToken.StatusCode);
        var noConfirm = Transition("Đã chốt"); noConfirm.Remove("confirm");
        AuthHttp.AssertRedirect(await AuthHttp.PostFormAsync(manager, Period, noConfirm, PeriodMonth));
        AuthHttp.AssertRedirect(await AuthHttp.PostFormAsync(manager, Period, Transition("Đã khóa"), PeriodMonth));
        AuthHttp.AssertRedirect(await AuthHttp.PostFormAsync(manager, Period, Transition("Mở"), PeriodMonth));
        var future = Transition("Đã chốt"); future["yearMonth"] = "2027-01";
        AuthHttp.AssertRedirect(await AuthHttp.PostFormAsync(manager, Period, future, PeriodMonth));
        Assert.Equal(0, await db.KyKeToans.CountAsync());
        var futurePage = Decode(await manager.GetStringAsync(Period + "?yearMonth=2027-01"));
        Assert.DoesNotContain("Chốt kỳ</button>", futurePage);
    }

    [SqlServerFact]
    public async Task ManagerUpdatesPercentageWithAuditButOldOrderRetainsItsAppliedRatio()
    {
        await using var factory = await AuthWebFactory.CreateAsync();
        var f = factory.Database;
        await SeedService(f);
        var before = await CreateOrder(f, "DV_BEFORE_RULE", "TD_BEFORE_RULE", 50m);
        Assert.True(before.Succeeded, before.Message);
        using var manager = await Browser(factory, "QL_TEST");
        var form = Decode(await manager.GetStringAsync(Settings));
        Assert.Contains("name=\"percent\"", form);
        AuthHttp.AssertRedirect(await AuthHttp.PostFormAsync(manager, Settings,
            new Dictionary<string,string> { ["percent"] = "70,25", ["note"] = "Cap nhat ty le test" }, Settings));
        var db = f.OpenContext();
        Assert.Equal(.7025m, await db.ThamSos.AsNoTracking().Where(x => x.MaThamSo == 1).Select(x => x.TiLeTraTruoc).SingleAsync());
        var log = await db.NhatKyThayDoiQuyDinhs.AsNoTracking().SingleAsync(x => x.LoaiQuyDinh == "TiLeTraTruoc");
        Assert.Equal("QL_TEST", log.MaNV_CapNhat);
        Assert.Equal(.50m, await db.PhieuDichVus.AsNoTracking().Where(x => x.SoPhieuDV == "DV_BEFORE_RULE").Select(x => x.TiLeTraTruocApDung).SingleAsync());
        var after = await CreateOrder(f, "DV_AFTER_RULE", "TD_AFTER_RULE", 70.25m);
        Assert.True(after.Succeeded, after.Message);
        Assert.Equal(.7025m, after.Data!.AppliedPrepayRatio);
        Assert.Equal(50m, await db.ThuTienDichVus.AsNoTracking().Where(x => x.SoPhieuDV == "DV_BEFORE_RULE").Select(x => x.SoTienThu).SingleAsync());
    }

    [SqlServerFact]
    public async Task InvalidSettingsDoNotUpdateDatabaseAndZeroIsValid()
    {
        await using var factory = await AuthWebFactory.CreateAsync();
        using var manager = await Browser(factory, "QL_TEST");
        var db = factory.Database.OpenContext();
        var initial = await db.ThamSos.AsNoTracking().Where(x => x.MaThamSo == 1).Select(x => x.TiLeTraTruoc).SingleAsync();
        foreach (var value in new[] { "", "-1", "100.01", "70.123", "abc" })
        {
            var result = await AuthHttp.PostFormAsync(manager, Settings, new Dictionary<string,string> { ["percent"] = value }, Settings);
            Assert.Contains("0 đến 100%", await AuthHttp.FormErrorAsync(result));
        }
        var withoutToken = await manager.PostAsync(Settings, new FormUrlEncodedContent(new Dictionary<string,string> { ["percent"] = "0" }));
        Assert.Equal(HttpStatusCode.BadRequest, withoutToken.StatusCode);
        Assert.Equal(initial, await db.ThamSos.AsNoTracking().Where(x => x.MaThamSo == 1).Select(x => x.TiLeTraTruoc).SingleAsync());
        Assert.Equal(0, await db.NhatKyThayDoiQuyDinhs.CountAsync(x => x.LoaiQuyDinh == "TiLeTraTruoc"));
        AuthHttp.AssertRedirect(await AuthHttp.PostFormAsync(manager, Settings, new Dictionary<string,string> { ["percent"] = "0" }, Settings));
        Assert.Equal(0m, await db.ThamSos.AsNoTracking().Where(x => x.MaThamSo == 1).Select(x => x.TiLeTraTruoc).SingleAsync());
    }

    private static Dictionary<string,string> Fields(AuthWebFactory factory, string code, string qty, string reason = "") => new()
    {
        ["Input.VoucherCode"] = code,
        ["Input.StocktakeDate"] = factory.Database.Clock.Today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
        ["Input.Lines[0].ProductId"] = TestDatabase.ProductCode,
        ["Input.Lines[0].ActualQuantity"] = qty, ["Input.Lines[0].Reason"] = reason
    };
    private static Dictionary<string,string> Transition(string target) => new()
    { ["yearMonth"] = Month, ["targetStatus"] = target, ["confirm"] = "true" };
    private static async Task<HttpClient> Browser(AuthWebFactory f, string id)
    { var c = f.CreateBrowser(); AuthHttp.AssertHomeRedirect(await AuthHttp.LoginAsync(c, id)); return c; }
    private static void Denied(HttpResponseMessage r)
    { Assert.True(r.StatusCode == HttpStatusCode.Forbidden || (r.StatusCode == HttpStatusCode.Redirect && (r.Headers.Location?.OriginalString.Contains("/Account/AccessDenied") ?? false))); }
    private static string Decode(string html) => WebUtility.HtmlDecode(html);
    private static string Money(decimal x) => x.ToString("N2", Vn) + " đ";
    private static Task<decimal> Stock(AuthWebFactory f) => f.Database.OpenContext().SanPhams.AsNoTracking()
        .Where(x => x.MaSP == TestDatabase.ProductCode).Select(x => x.SoLuongTon).SingleAsync();

    private static async Task SeedService(TestDatabase f)
    {
        var db = f.OpenContext();
        db.DichVus.Add(new DichVu { MaDichVu = "DV_CLOSE_TEST", TenDichVu = "Gia cong kiem thu", DonGiaCoBan = 100m, TinhTrang = "Đang hoạt động" });
        await db.ThamSos.Where(x => x.MaThamSo == 1).ExecuteUpdateAsync(s => s.SetProperty(x => x.TiLeTraTruoc, .50m));
        await db.SaveChangesAsync();
    }
    private static Task<JewelryStore.Web.Models.DTOs.Common.ServiceResult<ServiceOrderDto>> CreateOrder(TestDatabase f, string code, string payment, decimal prepaid)
    {
        var db = f.OpenContext();
        return new ServiceOrderService(db, new PeriodLockChecker(db), f.Actor(UserRole.SalesStaff), f.Clock).CreateAsync(new CreateServiceOrderRequest
        {
            VoucherCode = code, InitialPaymentCode = payment, CustomerName = "Khach kiem thu", CustomerPhone = "0901234567",
            Lines = [new() { ServiceTypeId = "DV_CLOSE_TEST", Quantity = 1, PrepaidAmount = prepaid, DeliveryDate = f.Clock.Today.AddDays(5) }]
        });
    }
    private static async Task SeedRevenue(TestDatabase f)
    {
        await SeedService(f);
        f.Clock.Today = new(2026, 12, 20);
        f.Clock.UtcNow = new(2026, 12, 20, 8, 0, 0, DateTimeKind.Utc);
        var created = await CreateOrder(f, "DV_REVENUE_UI", "TD_REVENUE_FIRST", 50m);
        Assert.True(created.Succeeded, created.Message);
        f.Clock.Today = new(2026, 12, 21);
        f.Clock.UtcNow = new(2026, 12, 21, 8, 0, 0, DateTimeKind.Utc);
        await f.ReceiveAsync(10m, 100m);
        var sale = await f.Sales().CreateAsync(new CreateSaleReceiptRequest
        {
            VoucherCode = "PB_REVENUE_UI", CustomerName = "Khach kiem thu", PaymentMethod = PaymentMethod.Cash,
            ReceivedAmount = 220m, Lines = [new() { ProductId = TestDatabase.ProductCode, Quantity = 2m }]
        });
        Assert.True(sale.Succeeded, sale.Message);
        foreach (var (code, amount) in new[] { ("TD_REVENUE_TWO", 10m), ("TD_REVENUE_THREE", 20m) })
        {
            var db = f.OpenContext();
            var payment = await new ServicePaymentService(db, new PeriodLockChecker(db), f.Actor(UserRole.SalesStaff), f.Clock)
                .CollectPaymentAsync(new CollectServicePaymentRequest { PaymentCode = code, ServiceVoucherId = "DV_REVENUE_UI", Amount = amount });
            Assert.True(payment.Succeeded, payment.Message);
        }
    }
}
