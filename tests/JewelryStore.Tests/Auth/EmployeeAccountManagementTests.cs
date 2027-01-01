using System.Net;
using System.Text.RegularExpressions;
using JewelryStore.Tests.TestSupport;
using JewelryStore.Web.Models.Entities;
using JewelryStore.Web.Models.DTOs.Transactions;
using JewelryStore.Web.Services.Auth;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace JewelryStore.Tests.Auth;

public sealed class EmployeeAccountManagementTests
{
    private const string CreatePath = "/AccountAdmin/Create";
    private const string Password = "Staff-initial-2026!";
    private const string NewPassword = "Staff-new-2026!";

    [SqlServerFact]
    public async Task ManagerCreatesEmployeeWithHashedPasswordAndCorrectRole()
    {
        await using var factory = await AuthWebFactory.CreateAsync();
        using var manager = factory.CreateBrowser();
        AuthHttp.AssertHomeRedirect(await AuthHttp.LoginAsync(manager, "QL_TEST"));
        var listing = await manager.GetStringAsync("/Account/Users");
        Assert.Contains("/AccountAdmin/Create", listing);
        AuthHttp.AssertRedirect(await AuthHttp.PostFormAsync(manager, CreatePath, NewEmployee(), CreatePath));
        var user = await factory.Database.OpenContext().NguoiDungs.AsNoTracking().SingleAsync(x => x.MaNV == "NV_NEW");
        Assert.Equal("new_staff", user.TenDangNhap);
        Assert.Equal(AuthConstants.Sales, user.VaiTro);
        Assert.Equal(AuthConstants.ActiveStatus, user.TinhTrang);
        Assert.False(user.CoQuyenChuyenNguoc);
        Assert.NotEqual(Password, user.MatKhau);
        Assert.NotEqual(PasswordVerificationResult.Failed,
            new PasswordHasher<NguoiDung>().VerifyHashedPassword(user, user.MatKhau, Password));
        using var staff = factory.CreateBrowser();
        AuthHttp.AssertHomeRedirect(await AuthHttp.LoginAsync(staff, "new_staff", Password));
        Assert.Equal(HttpStatusCode.Forbidden, (await staff.GetAsync("/api/v1/purchases/new-code")).StatusCode);
    }

    [SqlServerFact]
    public async Task DuplicateEmployeeCodeOrUsernameIsRejectedWithoutOverwriting()
    {
        await using var factory = await AuthWebFactory.CreateAsync();
        using var manager = factory.CreateBrowser();
        AuthHttp.AssertHomeRedirect(await AuthHttp.LoginAsync(manager, "QL_TEST"));
        foreach (var fields in new[] { NewEmployee("KHO_TEST", "new_staff"), NewEmployee("NV_NEW", "BAN_TEST") })
        {
            var response = await AuthHttp.PostFormAsync(manager, CreatePath, fields, CreatePath);
            Assert.Contains("tồn tại", await AuthHttp.FormErrorAsync(response));
            await AuthHttp.AssertPasswordsNotEchoedAsync(response, Password);
        }
        Assert.Equal(4, await factory.Database.OpenContext().NguoiDungs.CountAsync());
    }

    [SqlServerFact]
    public async Task InvalidRoleAndPasswordConfirmationAreRejectedOnServer()
    {
        await using var factory = await AuthWebFactory.CreateAsync();
        using var manager = factory.CreateBrowser();
        AuthHttp.AssertHomeRedirect(await AuthHttp.LoginAsync(manager, "QL_TEST"));
        var fields = NewEmployee(role: AuthConstants.Manager);
        fields["ConfirmPassword"] = "Different-confirmation!";
        var response = await AuthHttp.PostFormAsync(manager, CreatePath, fields, CreatePath);
        var errors = await AuthHttp.FormErrorAsync(response);
        Assert.Contains("vai trò", errors);
        Assert.Contains("không khớp", errors);
        await AuthHttp.AssertPasswordsNotEchoedAsync(response, Password, fields["ConfirmPassword"]);
        Assert.Equal(4, await factory.Database.OpenContext().NguoiDungs.CountAsync());
    }

    [SqlServerFact]
    public async Task StaffCannotCreateOrEditAccountsEvenWithValidAntiforgeryToken()
    {
        await using var factory = await AuthWebFactory.CreateAsync();
        foreach (var username in new[] { "BAN_TEST", "KHO_TEST" })
        {
            using var staff = factory.CreateBrowser();
            AuthHttp.AssertHomeRedirect(await AuthHttp.LoginAsync(staff, username));
            AssertDenied(await staff.GetAsync(CreatePath));
            AssertDenied(await staff.GetAsync("/AccountAdmin/Edit/BAN_TEST"));
            AssertDenied(await AuthHttp.PostFormAsync(staff, CreatePath, NewEmployee(), "/Account/ChangePassword"));
            AssertDenied(await AuthHttp.PostFormAsync(staff, "/AccountAdmin/Edit/BAN_TEST",
                new Dictionary<string, string> { ["Role"] = AuthConstants.Manager, ["CanRevertService"] = "true" }, "/Account/ChangePassword"));
        }
        Assert.False(await factory.Database.OpenContext().NguoiDungs.AnyAsync(x => x.CoQuyenChuyenNguoc));
        Assert.Equal(4, await factory.Database.OpenContext().NguoiDungs.CountAsync());
    }

    [SqlServerFact]
    public async Task ManagerWritesRequireAntiforgeryAndCannotEditManagerAccounts()
    {
        await using var factory = await AuthWebFactory.CreateAsync();
        using var manager = factory.CreateBrowser();
        AuthHttp.AssertHomeRedirect(await AuthHttp.LoginAsync(manager, "QL_TEST"));
        var response = await manager.PostAsync(CreatePath, new FormUrlEncodedContent(NewEmployee()));
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var editWithoutToken = await manager.PostAsync("/AccountAdmin/Edit/BAN_TEST", new FormUrlEncodedContent(NewEmployee()));
        Assert.Equal(HttpStatusCode.BadRequest, editWithoutToken.StatusCode);
        AssertDenied(await manager.GetAsync("/AccountAdmin/Edit/QL_TEST"));
        AssertDenied(await AuthHttp.PostFormAsync(manager, "/AccountAdmin/Edit/QL_TEST",
            new Dictionary<string, string> { ["Role"] = AuthConstants.Sales, ["Status"] = EmployeeAccountRules.InactiveStatus }, CreatePath));
        var user = await factory.Database.OpenContext().NguoiDungs.AsNoTracking().SingleAsync(x => x.MaNV == "QL_TEST");
        Assert.Equal(AuthConstants.Manager, user.VaiTro);
        Assert.Equal(AuthConstants.ActiveStatus, user.TinhTrang);
        Assert.Equal(4, await factory.Database.OpenContext().NguoiDungs.CountAsync());
    }

    [SqlServerFact]
    public async Task ManagerCanRenameEmployeeAndLoginWithoutChangingPassword()
    {
        await using var factory = await AuthWebFactory.CreateAsync();
        using var manager = factory.CreateBrowser();
        AuthHttp.AssertHomeRedirect(await AuthHttp.LoginAsync(manager, "QL_TEST"));
        var before = await factory.Database.OpenContext().NguoiDungs.AsNoTracking().SingleAsync(x => x.MaNV == "BAN_TEST");
        var fields = await EditFields(manager, "BAN_TEST", "renamed_sales", AuthConstants.Sales);
        AuthHttp.AssertRedirect(await AuthHttp.PostFormAsync(manager, "/AccountAdmin/Edit/BAN_TEST", fields, "/AccountAdmin/Edit/BAN_TEST"));
        var user = await factory.Database.OpenContext().NguoiDungs.AsNoTracking().SingleAsync(x => x.MaNV == "BAN_TEST");
        Assert.Equal("Nhân viên đã cập nhật", user.TenNV);
        Assert.Equal("renamed_sales", user.TenDangNhap);
        Assert.Equal(before.MatKhau, user.MatKhau);
        using var staff = factory.CreateBrowser();
        AuthHttp.AssertHomeRedirect(await AuthHttp.LoginAsync(staff, "renamed_sales"));
    }

    [SqlServerFact]
    public async Task RoleChangeNeedsNewPasswordAndRevokesExistingSession()
    {
        await using var factory = await AuthWebFactory.CreateAsync();
        using var manager = factory.CreateBrowser();
        using var oldSession = factory.CreateBrowser();
        AuthHttp.AssertHomeRedirect(await AuthHttp.LoginAsync(manager, "QL_TEST"));
        AuthHttp.AssertHomeRedirect(await AuthHttp.LoginAsync(oldSession, "BAN_TEST"));
        var url = "/AccountAdmin/Edit/BAN_TEST";
        var fields = await EditFields(manager, "BAN_TEST", "BAN_TEST", AuthConstants.Warehouse);
        var rejected = await AuthHttp.PostFormAsync(manager, url, fields, url);
        Assert.Contains("mật khẩu mới", await AuthHttp.FormErrorAsync(rejected));
        fields["NewPassword"] = NewPassword;
        fields["ConfirmPassword"] = NewPassword;
        AuthHttp.AssertRedirect(await AuthHttp.PostFormAsync(manager, url, fields, url));
        await AuthHttp.AssertUnauthenticatedAsync(oldSession);
        using var staff = factory.CreateBrowser();
        var wrong = await AuthHttp.LoginAsync(staff, "BAN_TEST");
        Assert.Equal(HttpStatusCode.OK, wrong.StatusCode);
        AuthHttp.AssertHomeRedirect(await AuthHttp.LoginAsync(staff, "BAN_TEST", NewPassword));
        Assert.Equal(HttpStatusCode.OK, (await staff.GetAsync("/api/v1/purchases/new-code")).StatusCode);
    }

    [SqlServerFact]
    public async Task DeactivationRetainsPurchaseAndReactivationCannotReviveOldCookies()
    {
        await using var factory = await AuthWebFactory.CreateAsync();
        using var manager = factory.CreateBrowser();
        using var warehouse = factory.CreateBrowser();
        using var unusedOldSession = factory.CreateBrowser();
        AuthHttp.AssertHomeRedirect(await AuthHttp.LoginAsync(manager, "QL_TEST"));
        AuthHttp.AssertHomeRedirect(await AuthHttp.LoginAsync(warehouse, "KHO_TEST"));
        AuthHttp.AssertHomeRedirect(await AuthHttp.LoginAsync(unusedOldSession, "KHO_TEST"));
        var created = await factory.Database.Purchases().CreateAsync(new CreatePurchaseReceiptRequest
        {
            VoucherCode = "PM_STAFF_HISTORY", SupplierId = TestDatabase.SupplierCode,
            Lines = [new() { ProductId = TestDatabase.ProductCode, Quantity = 1m, UnitPrice = 100m }]
        });
        Assert.True(created.Succeeded, created.Message);
        var url = "/AccountAdmin/Edit/KHO_TEST";
        var deactivate = await EditFields(manager, "KHO_TEST", "KHO_TEST", AuthConstants.Warehouse, EmployeeAccountRules.InactiveStatus);
        AuthHttp.AssertRedirect(await AuthHttp.PostFormAsync(manager, url, deactivate, url));
        var receipt = await factory.Database.OpenContext().PhieuMuaHangs.AsNoTracking().SingleAsync(x => x.SoPhieuMua == "PM_STAFF_HISTORY");
        Assert.Equal("KHO_TEST", receipt.MaNV_Lap);
        var inactive = await factory.Database.OpenContext().NguoiDungs.AsNoTracking().SingleAsync(x => x.MaNV == "KHO_TEST");
        Assert.Equal(EmployeeAccountRules.InactiveStatus, inactive.TinhTrang);
        await AuthHttp.AssertUnauthenticatedAsync(warehouse);
        using var blocked = factory.CreateBrowser();
        Assert.Equal(HttpStatusCode.OK, (await AuthHttp.LoginAsync(blocked, "KHO_TEST")).StatusCode);
        await AuthHttp.AssertUnauthenticatedAsync(blocked);
        var reactivate = await EditFields(manager, "KHO_TEST", "KHO_TEST", AuthConstants.Warehouse);
        Assert.Contains("mật khẩu mới", await AuthHttp.FormErrorAsync(await AuthHttp.PostFormAsync(manager, url, reactivate, url)));
        reactivate["NewPassword"] = NewPassword;
        reactivate["ConfirmPassword"] = NewPassword;
        AuthHttp.AssertRedirect(await AuthHttp.PostFormAsync(manager, url, reactivate, url));
        await AuthHttp.AssertUnauthenticatedAsync(unusedOldSession);
        AuthHttp.AssertHomeRedirect(await AuthHttp.LoginAsync(blocked, "KHO_TEST", NewPassword));
        Assert.Equal(4, await factory.Database.OpenContext().NguoiDungs.CountAsync());
    }

    [SqlServerFact]
    public async Task ManagerCanResetAnActiveEmployeePasswordWithoutChangingRole()
    {
        await using var factory = await AuthWebFactory.CreateAsync();
        using var manager = factory.CreateBrowser();
        using var oldSession = factory.CreateBrowser();
        AuthHttp.AssertHomeRedirect(await AuthHttp.LoginAsync(manager, "QL_TEST"));
        AuthHttp.AssertHomeRedirect(await AuthHttp.LoginAsync(oldSession, "BAN_TEST"));
        var url = "/AccountAdmin/Edit/BAN_TEST";
        var fields = await EditFields(manager, "BAN_TEST", "BAN_TEST", AuthConstants.Sales);
        fields["NewPassword"] = NewPassword;
        fields["ConfirmPassword"] = NewPassword;
        AuthHttp.AssertRedirect(await AuthHttp.PostFormAsync(manager, url, fields, url));
        await AuthHttp.AssertUnauthenticatedAsync(oldSession);
        using var staff = factory.CreateBrowser();
        Assert.Equal(HttpStatusCode.OK, (await AuthHttp.LoginAsync(staff, "BAN_TEST")).StatusCode);
        AuthHttp.AssertHomeRedirect(await AuthHttp.LoginAsync(staff, "BAN_TEST", NewPassword));
        Assert.Equal(HttpStatusCode.Forbidden, (await staff.GetAsync("/api/v1/purchases/new-code")).StatusCode);
    }

    [SqlServerFact]
    public async Task ManagerGrantsAndWithdrawsRevertRightWithoutEndingTheEmployeeSession()
    {
        await using var factory = await AuthWebFactory.CreateAsync();
        using var manager = factory.CreateBrowser();
        using var staff = factory.CreateBrowser();
        AuthHttp.AssertHomeRedirect(await AuthHttp.LoginAsync(manager, "QL_TEST"));
        AuthHttp.AssertHomeRedirect(await AuthHttp.LoginAsync(staff, "BAN_TEST"));
        const string url = "/AccountAdmin/Edit/BAN_TEST";
        const string revert = "/service-vouchers/DV_KHONG_CO/lines/1/revert";
        var reason = new Dictionary<string, string> { ["reason"] = "Khách yêu cầu kiểm tra lại" };
        foreach (var granted in new[] { true, false })
        {
            var fields = await EditFields(manager, "BAN_TEST", "BAN_TEST", AuthConstants.Sales);
            fields["CanRevertService"] = granted ? "true" : "false";
            AuthHttp.AssertRedirect(await AuthHttp.PostFormAsync(manager, url, fields, url));
            var user = await factory.Database.OpenContext().NguoiDungs.AsNoTracking().SingleAsync(x => x.MaNV == "BAN_TEST");
            Assert.Equal(granted, user.CoQuyenChuyenNguoc);
            var checkbox = Regex.Match(await manager.GetStringAsync(url), @"<input\b[^>]*type=""checkbox""[^>]*name=""CanRevertService""[^>]*>").Value;
            Assert.Contains("name=\"CanRevertService\"", checkbox);
            Assert.Equal(granted, checkbox.Contains("checked=\"checked\""));
            // Same cookie: with the right the request passes the permission check, without it access is denied.
            var response = await AuthHttp.PostFormAsync(staff, revert, reason, "/Account/ChangePassword");
            Assert.Equal(!granted, response.Headers.Location?.OriginalString.Contains("/Account/AccessDenied") ?? false);
        }
        Assert.False(await factory.Database.OpenContext().NguoiDungs.AnyAsync(x => x.MaNV != "BAN_TEST" && x.CoQuyenChuyenNguoc));
    }

    [SqlServerFact]
    public async Task StaleEditCannotOverwriteAnAlreadySavedAccount()
    {
        await using var factory = await AuthWebFactory.CreateAsync();
        using var manager = factory.CreateBrowser();
        AuthHttp.AssertHomeRedirect(await AuthHttp.LoginAsync(manager, "QL_TEST"));
        var url = "/AccountAdmin/Edit/BAN_TEST";
        var fields = await EditFields(manager, "BAN_TEST", "BAN_TEST", AuthConstants.Sales);
        AuthHttp.AssertRedirect(await AuthHttp.PostFormAsync(manager, url, fields, url));
        fields["FullName"] = "Không được ghi đè";
        Assert.Contains("vừa thay đổi", await AuthHttp.FormErrorAsync(await AuthHttp.PostFormAsync(manager, url, fields, url)));
        var user = await factory.Database.OpenContext().NguoiDungs.AsNoTracking().SingleAsync(x => x.MaNV == "BAN_TEST");
        Assert.Equal("Nhân viên đã cập nhật", user.TenNV);
    }

    [SqlServerFact]
    public async Task RoleSwitchAndDeactivationClearRevertRightAndWarehouseOrInactiveCannotBeGranted()
    {
        await using var factory = await AuthWebFactory.CreateAsync();
        using var manager = factory.CreateBrowser();
        AuthHttp.AssertHomeRedirect(await AuthHttp.LoginAsync(manager, "QL_TEST"));

        // Warehouse edit page renders disabled unchecked checkbox and rejects crafted CanRevertService=true POST.
        const string khoUrl = "/AccountAdmin/Edit/KHO_TEST";
        var khoCheckbox = Regex.Match(await manager.GetStringAsync(khoUrl), @"<input\b[^>]*type=""checkbox""[^>]*name=""CanRevertService""[^>]*>").Value;
        Assert.Contains("name=\"CanRevertService\"", khoCheckbox);
        Assert.Contains("disabled=\"disabled\"", khoCheckbox);
        Assert.DoesNotContain("checked=\"checked\"", khoCheckbox);

        var khoFields = await EditFields(manager, "KHO_TEST", "KHO_TEST", AuthConstants.Warehouse);
        khoFields["CanRevertService"] = "true";
        var khoRejected = await AuthHttp.PostFormAsync(manager, khoUrl, khoFields, khoUrl);
        Assert.Contains("nhân viên bán hàng đang làm việc", await AuthHttp.FormErrorAsync(khoRejected));
        Assert.False(await factory.Database.OpenContext().NguoiDungs.AsNoTracking()
            .Where(x => x.MaNV == "KHO_TEST").Select(x => x.CoQuyenChuyenNguoc).SingleAsync());

        // Grant revert right to active sales, then deactivate leaving CanRevertService=true -> auto-clears to false.
        const string banUrl = "/AccountAdmin/Edit/BAN_TEST";
        var grantFields = await EditFields(manager, "BAN_TEST", "BAN_TEST", AuthConstants.Sales);
        grantFields["CanRevertService"] = "true";
        AuthHttp.AssertRedirect(await AuthHttp.PostFormAsync(manager, banUrl, grantFields, banUrl));
        Assert.True(await factory.Database.OpenContext().NguoiDungs.AsNoTracking()
            .Where(x => x.MaNV == "BAN_TEST").Select(x => x.CoQuyenChuyenNguoc).SingleAsync());

        var deactivateFields = await EditFields(manager, "BAN_TEST", "BAN_TEST", AuthConstants.Sales, EmployeeAccountRules.InactiveStatus);
        deactivateFields["CanRevertService"] = "true";
        AuthHttp.AssertRedirect(await AuthHttp.PostFormAsync(manager, banUrl, deactivateFields, banUrl));
        var deactivatedUser = await factory.Database.OpenContext().NguoiDungs.AsNoTracking().SingleAsync(x => x.MaNV == "BAN_TEST");
        Assert.Equal(EmployeeAccountRules.InactiveStatus, deactivatedUser.TinhTrang);
        Assert.False(deactivatedUser.CoQuyenChuyenNguoc);

        var usersHtml = WebUtility.HtmlDecode(await manager.GetStringAsync("/Account/Users"));
        var banRow = Regex.Match(usersHtml, @"<tr\b[^>]*>(?:(?!</tr>).)*BAN_TEST.*?</tr>", RegexOptions.Singleline).Value;
        Assert.Contains(EmployeeAccountRules.InactiveStatus, banRow);
        Assert.Contains("<td>Không</td>", banRow);
        Assert.DoesNotContain("<td>Có</td>", banRow);

        // Already-resigned account cannot be granted CanRevertService via crafted POST.
        var resignedGrant = await EditFields(manager, "BAN_TEST", "BAN_TEST", AuthConstants.Sales, EmployeeAccountRules.InactiveStatus);
        resignedGrant["CanRevertService"] = "true";
        Assert.Contains("nhân viên bán hàng đang làm việc",
            await AuthHttp.FormErrorAsync(await AuthHttp.PostFormAsync(manager, banUrl, resignedGrant, banUrl)));
        Assert.False(await factory.Database.OpenContext().NguoiDungs.AsNoTracking()
            .Where(x => x.MaNV == "BAN_TEST").Select(x => x.CoQuyenChuyenNguoc).SingleAsync());

        // Reactivate sales, re-grant revert right, then switch role to warehouse leaving CanRevertService=true -> auto-clears.
        var reactivateFields = await EditFields(manager, "BAN_TEST", "BAN_TEST", AuthConstants.Sales);
        reactivateFields["NewPassword"] = NewPassword;
        reactivateFields["ConfirmPassword"] = NewPassword;
        reactivateFields["CanRevertService"] = "true";
        AuthHttp.AssertRedirect(await AuthHttp.PostFormAsync(manager, banUrl, reactivateFields, banUrl));
        Assert.True(await factory.Database.OpenContext().NguoiDungs.AsNoTracking()
            .Where(x => x.MaNV == "BAN_TEST").Select(x => x.CoQuyenChuyenNguoc).SingleAsync());

        var switchFields = await EditFields(manager, "BAN_TEST", "BAN_TEST", AuthConstants.Warehouse);
        switchFields["NewPassword"] = "Staff-warehouse-2026!";
        switchFields["ConfirmPassword"] = "Staff-warehouse-2026!";
        switchFields["CanRevertService"] = "true";
        AuthHttp.AssertRedirect(await AuthHttp.PostFormAsync(manager, banUrl, switchFields, banUrl));
        var switchedUser = await factory.Database.OpenContext().NguoiDungs.AsNoTracking().SingleAsync(x => x.MaNV == "BAN_TEST");
        Assert.Equal(AuthConstants.Warehouse, switchedUser.VaiTro);
        Assert.False(switchedUser.CoQuyenChuyenNguoc);
    }

    [SqlServerFact]
    public async Task InvalidEditVersionAndCanRevertValuesReturnVietnameseValidationErrors()
    {
        await using var factory = await AuthWebFactory.CreateAsync();
        using var manager = factory.CreateBrowser();
        AuthHttp.AssertHomeRedirect(await AuthHttp.LoginAsync(manager, "QL_TEST"));
        const string url = "/AccountAdmin/Edit/BAN_TEST";

        var badVersion = await EditFields(manager, "BAN_TEST", "BAN_TEST", AuthConstants.Sales);
        badVersion["Version"] = "abc";
        var badVersionError = await AuthHttp.FormErrorAsync(await AuthHttp.PostFormAsync(manager, url, badVersion, url));
        Assert.Contains("Phiên bản dữ liệu không hợp lệ. Vui lòng tải lại trang.", badVersionError);
        Assert.DoesNotContain("The field", badVersionError, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("minimum length", badVersionError, StringComparison.OrdinalIgnoreCase);

        var emptyVersion = await EditFields(manager, "BAN_TEST", "BAN_TEST", AuthConstants.Sales);
        emptyVersion["Version"] = "";
        var emptyVersionError = await AuthHttp.FormErrorAsync(await AuthHttp.PostFormAsync(manager, url, emptyVersion, url));
        Assert.Contains("Vui lòng mở lại trang sửa tài khoản.", emptyVersionError);
        Assert.DoesNotContain("The ", emptyVersionError, StringComparison.OrdinalIgnoreCase);

        var invalidBool = await EditFields(manager, "BAN_TEST", "BAN_TEST", AuthConstants.Sales);
        invalidBool["CanRevertService"] = "notabool";
        var invalidBoolError = await AuthHttp.FormErrorAsync(await AuthHttp.PostFormAsync(manager, url, invalidBool, url));
        Assert.Contains("Giá trị quyền chuyển ngược không hợp lệ.", invalidBoolError);
        Assert.DoesNotContain("not valid", invalidBoolError, StringComparison.OrdinalIgnoreCase);
    }

    private static Dictionary<string, string> NewEmployee(string id = "NV_NEW", string username = "new_staff", string role = AuthConstants.Sales) => new()
    {
        ["EmployeeId"] = id, ["FullName"] = "Nhân viên mới", ["Username"] = username, ["Role"] = role,
        ["Password"] = Password, ["ConfirmPassword"] = Password
    };

    private static async Task<Dictionary<string, string>> EditFields(HttpClient manager, string id, string username, string role,
        string status = AuthConstants.ActiveStatus)
    {
        var html = await manager.GetStringAsync("/AccountAdmin/Edit/" + id);
        var element = Regex.Matches(html, @"<input\b[^>]*>", RegexOptions.IgnoreCase).Cast<Match>()
            .Select(m => m.Value).Single(x => Regex.IsMatch(x, @"\bname=""Version""", RegexOptions.IgnoreCase));
        var version = WebUtility.HtmlDecode(Regex.Match(element, @"\bvalue=""([^""]+)""").Groups[1].Value);
        Assert.Equal(64, version.Length);
        return new Dictionary<string, string> { ["FullName"] = "Nhân viên đã cập nhật", ["Username"] = username,
            ["Role"] = role, ["Status"] = status, ["Version"] = version };
    }

    private static void AssertDenied(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Contains("/Account/AccessDenied", response.Headers.Location!.OriginalString);
    }
}
