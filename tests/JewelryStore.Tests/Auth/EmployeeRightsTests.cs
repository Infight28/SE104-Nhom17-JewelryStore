using System.Net;
using System.Text.RegularExpressions;
using JewelryStore.Tests.TestSupport;
using JewelryStore.Web.Models.DTOs.Common;
using JewelryStore.Web.Models.DTOs.Services;
using JewelryStore.Web.Models.Enums;
using JewelryStore.Web.Services.Auth;
using JewelryStore.Web.Services.Implementations;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace JewelryStore.Tests.Auth;

public sealed class EmployeeRightsTests
{
    private const string SalesEdit = "/AccountAdmin/Edit/BAN_TEST";
    private static readonly string[] AllRights = StoreRights.All.Select(x => x.Code).ToArray();

    [Fact]
    public void EveryGrantableRightTogetherStillDoesNotMakeAnEmployeeAManager()
    {
        var employee = ActorContext.ForRole("NV", "NV", UserRole.WarehouseStaff, AllRights);
        Assert.True(employee.EffectiveCanCreatePurchase && employee.EffectiveCanCreateStocktake && employee.EffectiveCanCreateSale
            && employee.EffectiveCanCreateService && employee.EffectiveCanManageCatalog
            && employee.EffectiveCanViewInventoryReport && employee.EffectiveCanViewRevenueReport);
        Assert.False(employee.EffectiveCanApproveVouchers || employee.EffectiveCanManagePeriods || employee.EffectiveCanManageSettings);

        var none = ActorContext.ForRole("NV", "NV", UserRole.SalesStaff, []);
        Assert.False(none.EffectiveCanCreateSale || none.EffectiveCanCreateService);
        // Quản lý không lập phiếu, kể cả khi có claim lạ.
        Assert.False(ActorContext.ForRole("QL", "QL", UserRole.Manager, AllRights).EffectiveCanCreatePurchase);
    }

    [SqlServerFact]
    public async Task FormShowsRoleDefaultsAndNeverOffersManagerOnlyRights()
    {
        await using var factory = await AuthWebFactory.CreateAsync();
        using var manager = await Browser(factory, "QL_TEST");
        foreach (var (path, role) in new[] { ("/AccountAdmin/Create", AuthConstants.Sales), (SalesEdit, AuthConstants.Sales),
                     ("/AccountAdmin/Edit/KHO_TEST", AuthConstants.Warehouse) })
        {
            var boxes = Regex.Matches(await manager.GetStringAsync(path), @"<input type=""checkbox"" name=""Rights""[^>]*>").Select(x => x.Value).ToList();
            Assert.Equal(AllRights, boxes.Select(x => Regex.Match(x, @"value=""([^""]+)""").Groups[1].Value));
            Assert.Equal(StoreRights.DefaultsFor(role).Order(), boxes.Where(x => x.Contains("checked=\"checked\""))
                .Select(x => Regex.Match(x, @"value=""([^""]+)""").Groups[1].Value).Order());
        }
    }

    [SqlServerFact]
    public async Task GrantAndRevokeApplyToTheOpenSessionAndOnlyDifferencesAreStored()
    {
        await using var factory = await AuthWebFactory.CreateAsync();
        using var manager = await Browser(factory, "QL_TEST");
        using var staff = await Browser(factory, "BAN_TEST");
        await AssertDeniedAsync(staff, "/stocktakes/create");
        await AssertDeniedAsync(staff, "/reports/revenue");
        Assert.Equal(HttpStatusCode.OK, (await staff.GetAsync("/transactions/sales/create")).StatusCode);

        await SaveAsync(manager, StoreRights.Service, StoreRights.Stocktake, StoreRights.RevenueReport);

        // Không đăng nhập lại: quyền mới và quyền bị thu hồi có hiệu lực ngay.
        foreach (var path in new[] { "/stocktakes/create", "/reports/revenue", "/service-vouchers/create" })
            Assert.Equal(HttpStatusCode.OK, (await staff.GetAsync(path)).StatusCode);
        foreach (var path in new[] { "/transactions/sales/create", "/transactions/purchases/create", "/reports/inventory",
                     "/reports/period", "/settings", "/Account/Users", SalesEdit, "/catalog/products/create" })
            await AssertDeniedAsync(staff, path);
        var home = WebUtility.HtmlDecode(await staff.GetStringAsync("/Account"));
        Assert.Contains("Lập phiếu kiểm kê", home);
        Assert.Contains("Báo cáo doanh thu", home);
        Assert.DoesNotContain("Lập phiếu bán", home);
        Assert.DoesNotContain("Chốt và khóa kỳ", home);
        Assert.DoesNotContain("Chốt và khóa kỳ", WebUtility.HtmlDecode(await staff.GetStringAsync("/reports/revenue")));

        var db = factory.Database.OpenContext();
        var stored = await db.QuyenNguoiDungs.AsNoTracking().OrderBy(x => x.MaQuyen).ToListAsync();
        Assert.Equal([(StoreRights.Sale, false), (StoreRights.Stocktake, true), (StoreRights.RevenueReport, true)],
            stored.Select(x => (x.MaQuyen, x.DuocCap)));
        var log = await db.NhatKyThayDoiQuyDinhs.AsNoTracking().SingleAsync(x => x.LoaiQuyDinh == "PHAN_QUYEN");
        Assert.Equal(("BAN_TEST", "QL_TEST", "LapPhieuBan, LapPhieuDichVu", "LapPhieuDichVu, LapPhieuKiemKe, XemBaoCaoDoanhThu"),
            (log.MaDoiTuong, log.MaNV_CapNhat, log.GiaTriCu, log.GiaTriMoi));

        await SaveAsync(manager, StoreRights.Sale, StoreRights.Service);
        await AssertDeniedAsync(staff, "/stocktakes/create");
        Assert.Equal(HttpStatusCode.OK, (await staff.GetAsync("/transactions/sales/create")).StatusCode);
        Assert.False(await db.QuyenNguoiDungs.AnyAsync());
    }

    [SqlServerFact]
    public async Task CraftedOrInconsistentRightsAreRejectedWithoutSaving()
    {
        await using var factory = await AuthWebFactory.CreateAsync();
        using var manager = await Browser(factory, "QL_TEST");
        var forged = await AuthHttp.PostFormAsync(manager, SalesEdit, await FieldsAsync(manager, "DuyetPhieu"), SalesEdit);
        Assert.Contains("không được cấp cho nhân viên", WebUtility.HtmlDecode(await forged.Content.ReadAsStringAsync()));
        var noCost = await AuthHttp.PostFormAsync(manager, SalesEdit, await FieldsAsync(manager, StoreRights.Purchase), SalesEdit);
        Assert.Contains("phải đi kèm quyền xem giá mua", WebUtility.HtmlDecode(await noCost.Content.ReadAsStringAsync()));
        Assert.False(await factory.Database.OpenContext().QuyenNguoiDungs.AnyAsync());
    }

    [SqlServerFact]
    public async Task EmployeeWithEveryGrantableRightCannotApproveCloseOrChangeRules()
    {
        await using var factory = await AuthWebFactory.CreateAsync();
        using var manager = await Browser(factory, "QL_TEST");
        using var staff = await Browser(factory, "BAN_TEST");
        await SaveAsync(manager, AllRights);
        foreach (var path in new[] { "/transactions/purchases/create", "/stocktakes/create", "/catalog/products/create",
                     "/catalog/types/create", "/reports/inventory", "/reports/revenue" })
            Assert.Equal(HttpStatusCode.OK, (await staff.GetAsync(path)).StatusCode);
        Assert.Contains("Đơn giá mua", WebUtility.HtmlDecode(await staff.GetStringAsync("/stock-lookup")));

        var form = new Dictionary<string, string> { ["reason"] = "x", ["yearMonth"] = "2026-11", ["targetStatus"] = "Đã chốt",
            ["confirm"] = "true", ["percent"] = "10" };
        foreach (var path in new[] { "/transactions/purchases/PM_X/approve", "/transactions/purchases/PM_X/reject",
                     "/stocktakes/KK_X/confirm", "/stocktakes/KK_X/reject", "/reports/period", "/settings", SalesEdit, "/AccountAdmin/Create" })
        {
            var response = await AuthHttp.PostFormAsync(staff, path, form, "/Account/ChangePassword");
            Assert.True(response.Headers.Location?.OriginalString.Contains("/Account/AccessDenied") == true, path);
        }

        // Dịch vụ cũng chặn, không chỉ dựa vào thuộc tính trên trang.
        var database = factory.Database;
        var actor = new FakeCurrentUserAccessor(ActorContext.ForRole("BAN_TEST", "Test", UserRole.SalesStaff, AllRights));
        var settings = await new ServiceCatalogService(database.OpenContext(), actor, database.Clock)
            .UpdateSettingsAsync(new UpdateServiceSettingsRequest { MinimumPrepaymentRatio = 0.1m });
        Assert.Equal(ServiceErrorCode.Forbidden, settings.ErrorCode);
    }

    [SqlServerFact]
    public async Task ChangingRoleResetsRightsAndRemovingServiceRightClearsRevert()
    {
        await using var factory = await AuthWebFactory.CreateAsync();
        using var manager = await Browser(factory, "QL_TEST");
        var fields = await FieldsAsync(manager, StoreRights.Sale, StoreRights.Service, StoreRights.Stocktake);
        fields["CanRevertService"] = "true";
        AuthHttp.AssertRedirect(await AuthHttp.PostFormAsync(manager, SalesEdit, fields, SalesEdit));
        var db = factory.Database.OpenContext();
        Assert.True(await db.NguoiDungs.Where(x => x.MaNV == "BAN_TEST").Select(x => x.CoQuyenChuyenNguoc).SingleAsync());

        fields = await FieldsAsync(manager, StoreRights.Sale, StoreRights.Stocktake);
        fields["CanRevertService"] = "true";
        AuthHttp.AssertRedirect(await AuthHttp.PostFormAsync(manager, SalesEdit, fields, SalesEdit));
        Assert.False(await db.NguoiDungs.Where(x => x.MaNV == "BAN_TEST").Select(x => x.CoQuyenChuyenNguoc).SingleAsync());

        // Form không gửi khung quyền: giữ quyền riêng khi vai trò không đổi, về mặc định khi đổi vai trò.
        fields = await FieldsAsync(manager);
        fields.Remove("RightsSubmitted");
        AuthHttp.AssertRedirect(await AuthHttp.PostFormAsync(manager, SalesEdit, fields, SalesEdit));
        Assert.Equal(2, await db.QuyenNguoiDungs.CountAsync());
        fields = await FieldsAsync(manager);
        fields.Remove("RightsSubmitted");
        fields["Role"] = AuthConstants.Warehouse;
        fields["NewPassword"] = fields["ConfirmPassword"] = "Rights-change-2026!";
        AuthHttp.AssertRedirect(await AuthHttp.PostFormAsync(manager, SalesEdit, fields, SalesEdit));
        Assert.False(await db.QuyenNguoiDungs.AnyAsync());
    }

    [SqlServerFact]
    public async Task NewEmployeeCanBeCreatedWithCustomRights()
    {
        await using var factory = await AuthWebFactory.CreateAsync();
        using var manager = await Browser(factory, "QL_TEST");
        const string password = "Thu-ngan-2026!";
        AuthHttp.AssertRedirect(await AuthHttp.PostFormAsync(manager, "/AccountAdmin/Create", new Dictionary<string, string>
        {
            ["EmployeeId"] = "TN001", ["FullName"] = "Thu ngân", ["Username"] = "thu.ngan", ["Role"] = AuthConstants.Sales,
            ["Password"] = password, ["ConfirmPassword"] = password, ["RightsSubmitted"] = "true",
            ["Rights[0]"] = StoreRights.Service, ["CanRevertService"] = "true"
        }, "/AccountAdmin/Create"));
        var user = await factory.Database.OpenContext().NguoiDungs.AsNoTracking().Include(x => x.Quyens).SingleAsync(x => x.MaNV == "TN001");
        Assert.True(user.CoQuyenChuyenNguoc);
        Assert.Equal([StoreRights.Service], StoreRights.EffectiveFor(user));
    }

    private static async Task SaveAsync(HttpClient manager, params string[] rights) =>
        AuthHttp.AssertRedirect(await AuthHttp.PostFormAsync(manager, SalesEdit, await FieldsAsync(manager, rights), SalesEdit));

    private static async Task<Dictionary<string, string>> FieldsAsync(HttpClient manager, params string[] rights)
    {
        var html = await manager.GetStringAsync(SalesEdit);
        var element = Regex.Matches(html, @"<input\b[^>]*>").Select(x => x.Value).Single(x => x.Contains("name=\"Version\""));
        var fields = new Dictionary<string, string>
        {
            ["FullName"] = "Nhân viên bán", ["Username"] = "BAN_TEST", ["Role"] = AuthConstants.Sales,
            ["Status"] = AuthConstants.ActiveStatus, ["RightsSubmitted"] = "true",
            ["Version"] = Regex.Match(element, @"value=""([^""]+)""").Groups[1].Value
        };
        for (var i = 0; i < rights.Length; i++) fields[$"Rights[{i}]"] = rights[i];
        return fields;
    }

    private static async Task AssertDeniedAsync(HttpClient client, string path)
    {
        var response = await client.GetAsync(path);
        Assert.True(response.StatusCode == HttpStatusCode.Redirect
            && response.Headers.Location!.OriginalString.Contains("/Account/AccessDenied"), $"{path}: {(int)response.StatusCode}");
    }

    private static async Task<HttpClient> Browser(AuthWebFactory factory, string user)
    {
        var client = factory.CreateBrowser();
        AuthHttp.AssertHomeRedirect(await AuthHttp.LoginAsync(client, user));
        return client;
    }
}
