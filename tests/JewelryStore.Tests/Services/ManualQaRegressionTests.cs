using System.Net;
using System.Text.RegularExpressions;
using JewelryStore.Tests.Auth;
using JewelryStore.Tests.TestSupport;
using JewelryStore.Web.Models.DTOs.Catalog;
using JewelryStore.Web.Models.DTOs.Common;
using JewelryStore.Web.Models.DTOs.Transactions;
using JewelryStore.Web.Models.Entities;
using JewelryStore.Web.Models.Enums;
using JewelryStore.Web.Services.Catalog;
using JewelryStore.Web.Services.Common;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace JewelryStore.Tests.Services;

/// <summary>Hồi quy cho các lỗi tìm thấy khi dùng thử app: quay lại trang sau khi hết phiên, tìm theo mã, ghi chú dịch vụ.</summary>
public sealed class ManualQaRegressionTests
{
    private const string Intake = "Giữ nguyên viên đá";

    [SqlServerFact]
    public async Task ExpiredSession_PostOnlyActionReturnsToHomeAfterLogin_ButGetPageIsKept()
    {
        await using var factory = await AuthWebFactory.CreateAsync();
        using var client = factory.CreateBrowser();

        foreach (var path in new[] { "/Account/Logout", "/transactions/purchases/PM_X/approve", "/service-vouchers/DV_X/collect" })
        {
            AuthHttp.AssertHomeRedirect(await AuthHttp.LoginAsync(client, "BAN_TEST"));
            var token = await TokenAsync(client, "/Account/Profile");

            await SetStatusAsync(factory, "Đã nghỉ việc");
            var expired = await client.PostAsync(path, new FormUrlEncodedContent(
                new Dictionary<string, string> { ["__RequestVerificationToken"] = token }));
            await SetStatusAsync(factory, "Đang làm việc");

            AuthHttp.AssertRedirect(expired);
            var location = expired.Headers.Location!.OriginalString;
            Assert.EndsWith("/Account/Login", location);
            Assert.Equal(HttpStatusCode.OK, (await client.GetAsync(location)).StatusCode);
        }

        // Trang mở bằng GET vẫn được quay lại đúng chỗ sau khi đăng nhập.
        using var anonymous = factory.CreateBrowser();
        var challenged = await anonymous.GetAsync("/service-vouchers?Query=abc");
        AuthHttp.AssertRedirect(challenged);
        Assert.Contains("ReturnUrl=%2Fservice-vouchers%3FQuery%3Dabc", challenged.Headers.Location!.OriginalString);
        var signedIn = await AuthHttp.LoginAsync(anonymous, "BAN_TEST", returnUrl: "/service-vouchers?Query=abc");
        AuthHttp.AssertRedirect(signedIn);
        Assert.Equal("/service-vouchers?Query=abc", signedIn.Headers.Location!.OriginalString);
        Assert.Equal(HttpStatusCode.OK, (await anonymous.GetAsync(signedIn.Headers.Location)).StatusCode);
    }

    [Theory]
    [InlineData("NCC01", "")]
    [InlineData("Quận 1", "")]
    [InlineData("Đ1", "")]
    [InlineData(null, "")]
    [InlineData("0912 010 203", "0912010203")]
    [InlineData("+84 912 010 203", "0912010203")]
    [InlineData("0102", "0102")]
    public void PhoneSearchDigits_IgnoresKeywordsContainingLetters(string? keyword, string expected) =>
        Assert.Equal(expected, ValidationHelpers.PhoneSearchDigits(keyword));

    [SqlServerFact]
    public async Task SupplierAndPurchaseSearch_ByCode_DoesNotMatchDigitsInsideOtherPhones()
    {
        await using var fixture = await TestDatabase.CreateAsync();
        var db = fixture.OpenContext();
        db.NhaCungCaps.AddRange(
            new NhaCungCap { MaNCC = "QA_NCC01", TenNCC = "Nhà cung cấp A", SoDienThoai = "0987654322" },
            new NhaCungCap { MaNCC = "QA_NCC02", TenNCC = "Nhà cung cấp B", SoDienThoai = "0912010203" });
        await db.SaveChangesAsync();
        foreach (var supplier in new[] { "QA_NCC01", "QA_NCC02" })
        {
            var created = await fixture.Purchases().CreateAsync(new CreatePurchaseReceiptRequest
            {
                VoucherCode = ValidationHelpers.CreateVoucherCode("PM"), SupplierId = supplier,
                Lines = [new() { ProductId = TestDatabase.ProductCode, Quantity = 1m, UnitPrice = 100m }]
            });
            Assert.True(created.Succeeded, created.Message);
        }

        // "01" nằm trong số điện thoại của QA_NCC02 nhưng từ khóa là mã nhà cung cấp.
        Assert.Equal(["QA_NCC01"], await SuppliersAsync("ncc01"));
        Assert.Equal(["QA_NCC01"], await PurchaseSuppliersAsync("NCC01"));

        // Vẫn tìm được theo số điện thoại, đủ số, có định dạng hoặc một phần.
        foreach (var phone in new[] { "0912010203", "+84 912 010 203", "0912.010.203", "010203" })
        {
            Assert.Equal(["QA_NCC02"], await SuppliersAsync(phone));
            Assert.Equal(["QA_NCC02"], await PurchaseSuppliersAsync(phone));
        }

        async Task<string[]> SuppliersAsync(string keyword) =>
            (await new SupplierService(fixture.OpenContext(), fixture.Actor(UserRole.Manager), fixture.Clock)
                .SearchAsync(new SupplierFilterRequest { Keyword = keyword })).Select(x => x.Id).ToArray();

        async Task<string[]> PurchaseSuppliersAsync(string keyword)
        {
            var found = await fixture.Purchases().SearchAsync(new PurchaseFilterRequest { Keyword = keyword });
            Assert.True(found.Succeeded, found.Message);
            return found.Data!.Select(x => x.SupplierId).ToArray();
        }
    }

    [SqlServerFact]
    public async Task DeliverAndRevertNotes_AreAppended_AndNeverReplaceTheIntakeNote()
    {
        await using var f = await TestDatabase.CreateAsync();
        var (code, lineId) = await CreateOrderAsync(f, Intake);

        Assert.True((await ServiceTestData.Orders(f).DeliverLineAsync(code, lineId, new() { Note = " Đã giao\r\ncho khách " })).Succeeded);
        Assert.Equal($"{Intake}\nĐã giao\ncho khách", await NoteAsync(f, lineId));

        var reverted = await ServiceTestData.Orders(f).RevertLineStatusAsync(code, lineId, new() { Reason = "Giao nhầm", Note = "Khách trả lại" });
        Assert.True(reverted.Succeeded, reverted.Message);
        Assert.Equal($"{Intake}\nĐã giao\ncho khách\nKhách trả lại", await NoteAsync(f, lineId));

        // Không nhập ghi chú thì giữ nguyên.
        Assert.True((await ServiceTestData.Orders(f).DeliverLineAsync(code, lineId, new() { Note = "  " })).Succeeded);
        Assert.Equal($"{Intake}\nĐã giao\ncho khách\nKhách trả lại", await NoteAsync(f, lineId));
    }

    [SqlServerFact]
    public async Task NoteWithoutIntakeNote_IsSavedAsIs_UpToTheFullLimit()
    {
        await using var f = await TestDatabase.CreateAsync();
        var (code, lineId) = await CreateOrderAsync(f, null);
        var full = new string('g', 500);
        Assert.True((await ServiceTestData.Orders(f).DeliverLineAsync(code, lineId, new() { Note = full })).Succeeded);
        Assert.Equal(full, await NoteAsync(f, lineId));

        // Đã đủ 500 ký tự: báo để trống ghi chú, và thao tác không kèm ghi chú vẫn thực hiện được.
        var rejected = await ServiceTestData.Orders(f).RevertLineStatusAsync(code, lineId, new() { Reason = "Giao nhầm", Note = "x" });
        Assert.Equal(ServiceErrorCode.ValidationError, rejected.ErrorCode);
        Assert.Contains("Hãy để trống ghi chú mới", rejected.Message);
        Assert.True((await ServiceTestData.Orders(f).RevertLineStatusAsync(code, lineId, new() { Reason = "Giao nhầm" })).Succeeded);
        Assert.Equal(full, await NoteAsync(f, lineId));
    }

    [SqlServerFact]
    public async Task CombinedNoteOverLimit_IsRejectedInVietnamese_WithoutChangingStatusNoteOrHistory()
    {
        await using var f = await TestDatabase.CreateAsync();
        var intake = new string('t', 400);
        var (code, lineId) = await CreateOrderAsync(f, intake);

        // 400 + 1 ký tự xuống dòng + 100 = 501.
        var rejected = await ServiceTestData.Orders(f).DeliverLineAsync(code, lineId, new() { Note = new string('m', 100) });
        Assert.Equal(ServiceErrorCode.ValidationError, rejected.ErrorCode);
        Assert.Contains("không quá 500 ký tự", rejected.Message);
        Assert.Contains("tối đa 99 ký tự", rejected.Message);
        var line = await f.OpenContext().CtPhieuDichVus.AsNoTracking().SingleAsync(x => x.MaChiTiet == lineId);
        Assert.Equal("Chưa giao", line.TinhTrang);
        Assert.Equal(intake, line.GhiChu);
        Assert.Equal(0, await f.OpenContext().LichSuTinhTrangs.CountAsync());

        // Đúng giới hạn: 400 + 1 + 99 = 500.
        Assert.True((await ServiceTestData.Orders(f).DeliverLineAsync(code, lineId, new() { Note = new string('m', 99) })).Succeeded);
        Assert.Equal(500, (await NoteAsync(f, lineId))!.Length);
    }

    [SqlServerFact]
    public async Task ServicePage_ShowsBothNotes_AndTheCombinedLengthError()
    {
        await using var factory = await AuthWebFactory.CreateAsync();
        var (code, lineId) = await CreateOrderAsync(factory.Database, Intake);
        using var sales = factory.CreateBrowser();
        AuthHttp.AssertHomeRedirect(await AuthHttp.LoginAsync(sales, "BAN_TEST"));
        var details = $"/service-vouchers/{code}/details";

        // 500 ký tự hợp lệ với riêng ô nhập, chỉ vượt khi nối.
        AuthHttp.AssertRedirect(await AuthHttp.PostFormAsync(sales, $"/service-vouchers/{code}/lines/{lineId}/deliver",
            new Dictionary<string, string> { ["note"] = new string('m', 500) }, details));
        var html = WebUtility.HtmlDecode(await sales.GetStringAsync(details));
        Assert.Contains("tổng cộng không quá 500 ký tự", html);
        Assert.Contains("Xác nhận Đã giao</button>", html);

        AuthHttp.AssertRedirect(await AuthHttp.PostFormAsync(sales, $"/service-vouchers/{code}/lines/{lineId}/deliver",
            new Dictionary<string, string> { ["note"] = "Đã giao cho khách" }, details));
        html = WebUtility.HtmlDecode(await sales.GetStringAsync(details));
        Assert.Contains($"{Intake}\nĐã giao cho khách", html);
    }

    [SqlServerFact]
    public async Task StaleLoginForm_ReturnsToLoginWithMessage_AndNeverSignsIn()
    {
        await using var factory = await AuthWebFactory.CreateAsync();
        using var client = factory.CreateBrowser();
        var staleToken = await TokenAsync(client, "/Account/Login");
        AuthHttp.AssertHomeRedirect(await AuthHttp.LoginAsync(client, "BAN_TEST"));

        // Tab cũ: đang đăng nhập BAN_TEST, gửi form lấy từ trước khi đăng nhập.
        var response = await PostLoginAsync(client, staleToken);
        AuthHttp.AssertRedirect(response);
        Assert.Equal("/Account/Login", response.Headers.Location!.OriginalString);
        AuthHttp.AssertHomeRedirect(await client.GetAsync("/Account/Login"));
        var home = WebUtility.HtmlDecode(await client.GetStringAsync("/Account"));
        Assert.Contains("Trang đã cũ, vui lòng thử lại. Bạn đang đăng nhập bằng tài khoản HTTP BAN_TEST.", home);
        Assert.DoesNotContain("Trang đã cũ", WebUtility.HtmlDecode(await client.GetStringAsync("/Account")));

        // Chưa đăng nhập: về form đăng nhập có thông báo, giữ địa chỉ cần quay lại, và đăng nhập lại được.
        using var anonymous = factory.CreateBrowser();
        await anonymous.GetAsync("/Account/Login");
        response = await PostLoginAsync(anonymous, "khong-hop-le", "/stocktakes");
        AuthHttp.AssertRedirect(response);
        Assert.Equal("/Account/Login?returnUrl=%2Fstocktakes", response.Headers.Location!.OriginalString);
        var login = WebUtility.HtmlDecode(await anonymous.GetStringAsync(response.Headers.Location));
        Assert.Contains("Trang đã cũ, vui lòng thử lại.", login);
        Assert.Contains("value=\"/stocktakes\"", login);
        await AuthHttp.AssertUnauthenticatedAsync(anonymous);
        AuthHttp.AssertHomeRedirect(await AuthHttp.LoginAsync(anonymous, "KHO_TEST"));
    }

    [SqlServerFact]
    public async Task EmptyErrorResponses_ShowAPageWithWayBack_KeepStatus_AndLeaveApiUntouched()
    {
        await using var factory = await AuthWebFactory.CreateAsync();
        using var client = factory.CreateBrowser();
        AuthHttp.AssertHomeRedirect(await AuthHttp.LoginAsync(client, "QL_TEST"));
        foreach (var path in new[] { "/khong-co", "/transactions/purchases/PMxx/details", "/service-vouchers/xx/details",
                     "/stocktakes/xx/details", "/catalog/products/xx/edit", "/AccountAdmin/Edit/xx", "/Home/StatusPage" })
        {
            var response = await client.GetAsync(path);
            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
            var html = WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync());
            Assert.Contains("Không tìm thấy nội dung", html);
            Assert.Contains("Quay về Tổng quan", html);
        }

        // POST có mã chống giả mạo sai: vẫn 400, có hướng dẫn.
        var rejected = await client.PostAsync("/settings", new FormUrlEncodedContent(new Dictionary<string, string> { ["percent"] = "10" }));
        Assert.Equal(HttpStatusCode.BadRequest, rejected.StatusCode);
        Assert.Contains("Trang đã cũ, vui lòng thử lại", WebUtility.HtmlDecode(await rejected.Content.ReadAsStringAsync()));

        var api = await client.GetAsync("/api/v1/khong-co");
        Assert.Equal(HttpStatusCode.NotFound, api.StatusCode);
        Assert.Empty(await api.Content.ReadAsStringAsync());

        // Endpoint lấy mã cho JavaScript cũng là API: chưa đăng nhập thì 401 rỗng, không kèm HTML.
        using var anonymous = factory.CreateBrowser();
        foreach (var path in new[] { "/Account/Antiforgery", "/account/antiforgery", "/api/v1/purchases" })
        {
            var unauthorized = await anonymous.GetAsync(path);
            Assert.Equal(HttpStatusCode.Unauthorized, unauthorized.StatusCode);
            Assert.Empty(await unauthorized.Content.ReadAsStringAsync());
        }
    }

    private static async Task<string> TokenAsync(HttpClient client, string path)
    {
        var token = Regex.Match(await client.GetStringAsync(path),
            @"name=""__RequestVerificationToken""[^>]*value=""([^""]+)""").Groups[1].Value;
        Assert.NotEmpty(token);
        return token;
    }

    private static Task<HttpResponseMessage> PostLoginAsync(HttpClient client, string token, string returnUrl = "") =>
        client.PostAsync("/Account/Login", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Username"] = "KHO_TEST", ["Password"] = AuthWebFactory.TestPassword,
            ["ReturnUrl"] = returnUrl, ["__RequestVerificationToken"] = token
        }));

    private static async Task<(string Code, long LineId)> CreateOrderAsync(TestDatabase f, string? note)
    {
        await ServiceTestData.SeedAsync(f);
        await f.OpenContext().NguoiDungs.Where(x => x.MaNV == "BAN_TEST")
            .ExecuteUpdateAsync(set => set.SetProperty(x => x.CoQuyenChuyenNguoc, true));
        var request = ServiceTestData.OrderRequest(f);
        request.Lines[0].Note = note;
        var created = await ServiceTestData.Orders(f).CreateAsync(request);
        Assert.True(created.Succeeded, created.Message);
        return (request.VoucherCode, Assert.Single(created.Data!.Lines).LineId);
    }

    private static Task<string?> NoteAsync(TestDatabase f, long lineId) => f.OpenContext().CtPhieuDichVus.AsNoTracking()
        .Where(x => x.MaChiTiet == lineId).Select(x => x.GhiChu).SingleAsync();

    private static Task SetStatusAsync(AuthWebFactory factory, string status) => factory.Database.OpenContext().NguoiDungs
        .Where(x => x.MaNV == "BAN_TEST").ExecuteUpdateAsync(set => set.SetProperty(x => x.TinhTrang, status));
}
