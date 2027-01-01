using System.Globalization;
using System.Net;
using System.Text.RegularExpressions;
using JewelryStore.Tests.Auth;
using JewelryStore.Tests.TestSupport;
using JewelryStore.Web.Models.DTOs.Common;
using JewelryStore.Web.Models.DTOs.Services;
using JewelryStore.Web.Models.Entities;
using JewelryStore.Web.Models.Enums;
using JewelryStore.Web.Services.Common;
using JewelryStore.Web.Services.Implementations;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace JewelryStore.Tests.Services;

/// <summary>Kiểm kê toàn kho: đủ sản phẩm còn tồn, sửa phiếu chờ, từ chối kèm lý do, nhắc lại chênh lệch lần trước.</summary>
public sealed class StocktakeFullCountTests
{
    private const string Pending = "Chờ xác nhận";

    private static StocktakeService Service(TestDatabase f, UserRole role = UserRole.WarehouseStaff, string? user = null)
    {
        var db = f.OpenContext();
        return new(db, new PeriodLockChecker(db), f.Actor(role, user), f.Clock);
    }

    private static StocktakeLineRequest Line(string product, decimal actual, string? reason = null) =>
        new() { ProductId = product, ActualQuantity = actual, Reason = reason };

    private static async Task<StocktakeDto> CreateAsync(TestDatabase f, params StocktakeLineRequest[] lines)
    {
        var result = await Service(f).CreateAsync(new() { VoucherCode = ValidationHelpers.CreateVoucherCode("KK"), Lines = [.. lines] });
        Assert.True(result.Succeeded, result.Message);
        return result.Data!;
    }

    private static void NextDay(TestDatabase f)
    { f.Clock.Today = f.Clock.Today.AddDays(1); f.Clock.UtcNow = f.Clock.UtcNow.AddDays(1); }

    private static Task<decimal> StockAsync(TestDatabase f, string product) =>
        f.OpenContext().SanPhams.Where(x => x.MaSP == product).Select(x => x.SoLuongTon).SingleAsync();

    [SqlServerFact]
    public async Task Create_RequiresEveryProductInStock_IncludingDiscontinued()
    {
        await using var f = await TestDatabase.CreateAsync();
        await f.ReceiveAsync(10m);
        await f.ReceiveAsync(2.5m, 100m, TestDatabase.DecimalProductCode);
        await f.OpenContext().SanPhams.Where(x => x.MaSP == TestDatabase.DecimalProductCode)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.TinhTrang, "Ngừng kinh doanh"));

        var partial = await Service(f).CreateAsync(new()
        { VoucherCode = "KK_THIEU", Lines = [Line(TestDatabase.ProductCode, 10m)] });
        Assert.Equal(ServiceErrorCode.ValidationError, partial.ErrorCode);
        Assert.Contains(TestDatabase.DecimalProductCode, partial.Message);
        Assert.Equal(0, await f.OpenContext().PhieuKiemKes.CountAsync());

        var full = await CreateAsync(f, Line(TestDatabase.ProductCode, 10m), Line(TestDatabase.DecimalProductCode, 2.5m));
        Assert.Equal(2, full.Lines.Count);
    }

    [SqlServerFact]
    public async Task Update_KeepsRecordedStockAndDate_AndOnlyCreatorMayEditPending()
    {
        await using var f = await TestDatabase.CreateAsync();
        await f.ReceiveAsync(10m);
        var created = await CreateAsync(f, Line(TestDatabase.ProductCode, 8m, "Gõ nhầm"));
        await f.ReceiveAsync(5m);
        await f.ReceiveAsync(3m, 100m, TestDatabase.DecimalProductCode);
        NextDay(f);

        UpdateStocktakeRequest Edit(params StocktakeLineRequest[] lines) => new() { Note = " Đã sửa ", Lines = [.. lines] };
        var valid = Edit(Line(TestDatabase.ProductCode, 9m, "Thiếu một chiếc"));
        Assert.Equal(ServiceErrorCode.Forbidden, (await Service(f, UserRole.WarehouseStaff, "KHO2_TEST").UpdateAsync(created.VoucherCode, valid)).ErrorCode);
        Assert.Equal(ServiceErrorCode.Forbidden, (await Service(f, UserRole.Manager).UpdateAsync(created.VoucherCode, valid)).ErrorCode);
        Assert.Equal(ServiceErrorCode.NotFound, (await Service(f).UpdateAsync("KK_KHONG_CO", valid)).ErrorCode);
        Assert.Equal(ServiceErrorCode.ValidationError, (await Service(f).UpdateAsync(created.VoucherCode, Edit())).ErrorCode);
        // Không bỏ được sản phẩm còn tồn lúc lập; lệch so với tồn lúc lập vẫn phải có lý do.
        Assert.Equal(ServiceErrorCode.ValidationError, (await Service(f).UpdateAsync(created.VoucherCode, Edit(Line(TestDatabase.DecimalProductCode, 3m)))).ErrorCode);
        Assert.Equal(ServiceErrorCode.ValidationError, (await Service(f).UpdateAsync(created.VoucherCode, Edit(Line(TestDatabase.ProductCode, 9m)))).ErrorCode);
        Assert.Equal(8m, Assert.Single((await Service(f).GetByIdAsync(created.VoucherCode)).Data!.Lines).ActualQuantity);

        var saved = await Service(f).UpdateAsync(created.VoucherCode, valid);
        Assert.True(saved.Succeeded, saved.Message);
        var line = Assert.Single(saved.Data!.Lines);
        Assert.Equal((10m, 9m, -1m), (line.SystemQuantity, line.ActualQuantity, line.Difference));
        Assert.Equal(created.StocktakeAt, saved.Data.StocktakeAt);
        Assert.Equal("Đã sửa", saved.Data.Note);
        Assert.Equal(Pending, saved.Data.ConfirmationStatus);
        Assert.Equal(15m, await StockAsync(f, TestDatabase.ProductCode));

        Assert.True((await Service(f, UserRole.Manager).ConfirmAsync(created.VoucherCode)).Succeeded);
        Assert.Equal(ServiceErrorCode.Conflict, (await Service(f).UpdateAsync(created.VoucherCode, valid)).ErrorCode);
    }

    [SqlServerFact]
    public async Task Update_IsBlockedWhenPeriodIsClosed()
    {
        await using var f = await TestDatabase.CreateAsync();
        var created = await CreateAsync(f, Line(TestDatabase.ProductCode, 0m));
        var db = f.OpenContext();
        db.KyKeToans.Add(new KyKeToan { Nam = 2026, Thang = 12, TrangThai = "Đã chốt", MaNV_Chot = "QL_TEST", NgayChot = BackendRules.VietnamNow(f.Clock) });
        await db.SaveChangesAsync();
        Assert.Equal(ServiceErrorCode.Conflict, (await Service(f).UpdateAsync(created.VoucherCode,
            new() { Lines = [Line(TestDatabase.ProductCode, 1m, "Thừa")] })).ErrorCode);
        Assert.Equal(ServiceErrorCode.Conflict, (await Service(f, UserRole.Manager).RejectAsync(created.VoucherCode, new() { Reason = "Sai" })).ErrorCode);
    }

    [SqlServerFact]
    public async Task Reject_NeedsReason_LeavesStock_AndIsFinal()
    {
        await using var f = await TestDatabase.CreateAsync();
        await f.ReceiveAsync(10m);
        var code = (await CreateAsync(f, Line(TestDatabase.ProductCode, 4m, "Đếm vội"))).VoucherCode;
        foreach (var reason in new[] { null, " \r\n\t", new string('a', 256) })
            Assert.Equal(ServiceErrorCode.ValidationError, (await Service(f, UserRole.Manager).RejectAsync(code, new() { Reason = reason })).ErrorCode);
        Assert.Equal(ServiceErrorCode.Forbidden, (await Service(f).RejectAsync(code, new() { Reason = "Sai" })).ErrorCode);

        var rejected = await Service(f, UserRole.Manager).RejectAsync(code, new() { Reason = "  Đếm lại tủ số 2 " });
        Assert.True(rejected.Succeeded, rejected.Message);
        Assert.Equal(("Từ chối", "Đếm lại tủ số 2", "QL_TEST"),
            (rejected.Data!.ConfirmationStatus, rejected.Data.RejectionReason, rejected.Data.ConfirmedBy));
        Assert.Equal(10m, await StockAsync(f, TestDatabase.ProductCode));

        Assert.Equal(ServiceErrorCode.Conflict, (await Service(f, UserRole.Manager).ConfirmAsync(code)).ErrorCode);
        Assert.Equal(ServiceErrorCode.Conflict, (await Service(f, UserRole.Manager).RejectAsync(code, new() { Reason = "Lại" })).ErrorCode);
        Assert.Equal(ServiceErrorCode.Conflict, (await Service(f).UpdateAsync(code, new() { Lines = [Line(TestDatabase.ProductCode, 10m)] })).ErrorCode);
        Assert.Equal(code, Assert.Single((await Service(f).SearchAsync(new() { ConfirmationStatus = "Từ chối" })).Data!).VoucherCode);

        // Phiếu bị từ chối không còn giữ chân việc chốt kỳ.
        NextMonth(f);
        var closed = await AccountingPeriodIntegrationTests.Periods(f).ChangeStatusAsync(new() { Year = 2026, Month = 12, TargetStatus = "Đã chốt" });
        Assert.True(closed.Succeeded, closed.Message);
    }

    private static void NextMonth(TestDatabase f)
    { f.Clock.Today = new(2027, 1, 2); f.Clock.UtcNow = new(2027, 1, 2, 8, 0, 0, DateTimeKind.Utc); }

    [SqlServerFact]
    public async Task PreviousDifference_UsesLatestConfirmedCountOnly()
    {
        await using var f = await TestDatabase.CreateAsync();
        await f.ReceiveAsync(10m);
        async Task<IReadOnlyDictionary<string, PreviousDifferenceDto>> Previous(DateTime? before = null) =>
            (await Service(f).GetPreviousDifferencesAsync(before)).Data!;

        var first = await CreateAsync(f, Line(TestDatabase.ProductCode, 9m, "Đang gửi bảo hành"));
        Assert.Empty(await Previous());
        Assert.True((await Service(f, UserRole.Manager).ConfirmAsync(first.VoucherCode)).Succeeded);
        NextDay(f);
        var refused = await CreateAsync(f, Line(TestDatabase.ProductCode, 1m, "Sai"));
        Assert.True((await Service(f, UserRole.Manager).RejectAsync(refused.VoucherCode, new() { Reason = "Đếm sai" })).Succeeded);
        var difference = Assert.Single(await Previous()).Value;
        Assert.Equal((first.VoucherCode, -1m, "Đang gửi bảo hành"), (difference.VoucherCode, difference.Difference, difference.Reason));
        Assert.Empty(await Previous(first.StocktakeAt));

        NextDay(f);
        var matched = await CreateAsync(f, Line(TestDatabase.ProductCode, 10m));
        Assert.True((await Service(f, UserRole.Manager).ConfirmAsync(matched.VoucherCode)).Succeeded);
        Assert.Empty(await Previous());
        Assert.Single(await Previous(matched.StocktakeAt));
    }

    [SqlServerFact]
    public async Task Pages_PrefillEditRejectAndShowPreviousDifference()
    {
        await using var factory = await AuthWebFactory.CreateAsync();
        var f = factory.Database;
        await f.ReceiveAsync(10m);
        using var kho = await BrowserAsync(factory, "KHO_TEST");
        using var manager = await BrowserAsync(factory, "QL_TEST");
        using var sales = await BrowserAsync(factory, "BAN_TEST");

        var form = await HtmlAsync(kho, "/stocktakes/create");
        Assert.Matches("type=\"hidden\" name=\"Input.Lines\\[0\\].ProductId\"[^>]*value=\"SP_TEST\"", form);
        Assert.DoesNotMatch("name=\"Input.Lines\\[0\\].ActualQuantity\"[^>]*value=\"[^\"]", form);
        Assert.DoesNotContain("Input.Lines[1]", form);
        Assert.Matches("<option value=\"SP_LE\"", form);
        Assert.DoesNotMatch("<option value=\"SP_TEST\"", form);

        // Gửi thiếu sản phẩm còn tồn: báo rõ mã và tự thêm lại dòng.
        var missing = await AuthHttp.PostFormAsync(kho, "/stocktakes/create", Fields(f, "KK_WEB", TestDatabase.DecimalProductCode, "0"), "/stocktakes/create");
        Assert.Contains("còn thiếu: SP_TEST", await AuthHttp.FormErrorAsync(missing));
        Assert.Matches("type=\"hidden\" name=\"Input.Lines\\[1\\].ProductId\"[^>]*value=\"SP_TEST\"", await missing.Content.ReadAsStringAsync());

        AuthHttp.AssertRedirect(await AuthHttp.PostFormAsync(kho, "/stocktakes/create", Fields(f, "KK_WEB", TestDatabase.ProductCode, "8", "Go nham"), "/stocktakes/create"));
        Assert.Contains("/stocktakes/KK_WEB/edit", await HtmlAsync(kho, "/stocktakes/KK_WEB/details"));
        Assert.DoesNotContain("/stocktakes/KK_WEB/edit", await HtmlAsync(manager, "/stocktakes/KK_WEB/details"));
        foreach (var other in new[] { manager, sales })
        {
            var denied = await other.GetAsync("/stocktakes/KK_WEB/edit");
            Assert.True(denied.StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.Redirect);
        }

        // Tồn thay đổi sau khi lập không làm đổi tồn hệ thống trên phiếu đang sửa.
        await f.ReceiveAsync(5m);
        var edit = await HtmlAsync(kho, "/stocktakes/KK_WEB/edit");
        Assert.Contains("Sửa phiếu kiểm kê kho", edit);
        Assert.Matches("value=\"SP_TEST\"[^>]*data-stock=\"10(\\.0+)?\"", edit);
        AuthHttp.AssertRedirect(await AuthHttp.PostFormAsync(kho, "/stocktakes/KK_WEB/edit", Fields(f, "KK_KHAC", TestDatabase.ProductCode, "9", "Dang gui bao hanh"), "/stocktakes/KK_WEB/edit"));
        var line = await f.OpenContext().CtPhieuKiemKes.SingleAsync();
        Assert.Equal(("KK_WEB", 10m, 9m), (line.SoPhieuKK, line.TonHeThong, line.TonThucTe));

        AuthHttp.AssertRedirect(await AuthHttp.PostFormAsync(manager, "/stocktakes/KK_WEB/confirm", new Dictionary<string, string>(), "/stocktakes/KK_WEB/details"));
        AuthHttp.AssertRedirect(await kho.GetAsync("/stocktakes/KK_WEB/edit"));
        f.Clock.UtcNow = f.Clock.UtcNow.AddMinutes(5);
        Assert.Contains("lệch -1, Dang gui bao hanh", await HtmlAsync(kho, "/stocktakes/create"));

        AuthHttp.AssertRedirect(await AuthHttp.PostFormAsync(kho, "/stocktakes/create", Fields(f, "KK_TUCHOI", TestDatabase.ProductCode, "12", "Mat, chua xu ly"), "/stocktakes/create"));
        var review = await HtmlAsync(manager, "/stocktakes/KK_TUCHOI/details");
        Assert.Contains("lệch -1, Dang gui bao hanh", review);
        Assert.Contains("Từ chối phiếu kiểm kê</button>", review);
        AuthHttp.AssertRedirect(await AuthHttp.PostFormAsync(manager, "/stocktakes/KK_TUCHOI/reject", new Dictionary<string, string> { ["reason"] = " " }, "/stocktakes/KK_TUCHOI/details"));
        Assert.Contains("Lý do từ chối là bắt buộc", await HtmlAsync(manager, "/stocktakes/KK_TUCHOI/details"));
        AuthHttp.AssertRedirect(await AuthHttp.PostFormAsync(manager, "/stocktakes/KK_TUCHOI/reject", new Dictionary<string, string> { ["reason"] = "Dem lai" }, "/stocktakes/KK_TUCHOI/details"));
        var rejected = await HtmlAsync(kho, "/stocktakes/KK_TUCHOI/details");
        Assert.Contains("Lý do từ chối:</strong> Dem lai", rejected);
        Assert.Contains("Người từ chối:", rejected);
        Assert.DoesNotContain("/stocktakes/KK_TUCHOI/edit", rejected);
        Assert.Contains("KK_TUCHOI", await HtmlAsync(kho, "/stocktakes?confirmationStatus=" + Uri.EscapeDataString("Từ chối")));
        Assert.Equal(15m, await StockAsync(f, TestDatabase.ProductCode));
    }

    [SqlServerFact]
    public async Task Create_AcceptsMoreRowsThanTheDefaultFormLimit()
    {
        await using var factory = await AuthWebFactory.CreateAsync();
        const int count = 400;
        var db = factory.Database.OpenContext();
        db.SanPhams.AddRange(Enumerable.Range(1, count).Select(i => new SanPham
        { MaSP = $"SPN{i:D4}", TenSP = $"Sản phẩm {i}", MaLoaiSP = "LSP_TEST", DonGiaMua = 1, SoLuongTon = 1 }));
        await db.SaveChangesAsync();
        using var kho = await BrowserAsync(factory, "KHO_TEST");
        var form = await kho.GetStringAsync("/stocktakes/create");
        Assert.Equal(count, Regex.Matches(form, "data-field=\"ActualQuantity\"").Count - 1);
        var fields = Fields(factory.Database, "KK_NHIEU", "SPN0001", "1");
        for (var i = 1; i < count; i++)
        {
            fields[$"Input.Lines[{i}].ProductId"] = $"SPN{i + 1:D4}";
            fields[$"Input.Lines[{i}].ActualQuantity"] = "1";
            fields[$"Input.Lines[{i}].Reason"] = "";
        }
        AuthHttp.AssertRedirect(await AuthHttp.PostFormAsync(kho, "/stocktakes/create", fields, "/stocktakes/create"));
        Assert.Equal(count, await factory.Database.OpenContext().CtPhieuKiemKes.CountAsync());
    }

    private static async Task<HttpClient> BrowserAsync(AuthWebFactory factory, string id)
    { var client = factory.CreateBrowser(); AuthHttp.AssertHomeRedirect(await AuthHttp.LoginAsync(client, id)); return client; }

    private static async Task<string> HtmlAsync(HttpClient client, string path) => WebUtility.HtmlDecode(await client.GetStringAsync(path));

    private static Dictionary<string, string> Fields(TestDatabase f, string code, string product, string quantity, string reason = "") => new()
    {
        ["Input.VoucherCode"] = code,
        ["Input.StocktakeDate"] = f.Clock.Today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
        ["Input.Lines[0].ProductId"] = product,
        ["Input.Lines[0].ActualQuantity"] = quantity,
        ["Input.Lines[0].Reason"] = reason
    };
}
