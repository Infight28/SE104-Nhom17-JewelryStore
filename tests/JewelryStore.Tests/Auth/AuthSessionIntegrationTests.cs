using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using JewelryStore.Tests.TestSupport;
using JewelryStore.Web.Models.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace JewelryStore.Tests.Auth;

public sealed class AuthSessionIntegrationTests
{
    [SqlServerFact]
    public async Task LogoutRequiresAntiforgeryAndRemovesAccess()
    {
        await using var factory = await AuthWebFactory.CreateAsync();
        using var client = factory.CreateBrowser();
        AuthHttp.AssertHomeRedirect(await AuthHttp.LoginAsync(client, "KHO_TEST"));
        var missingToken = await client.PostAsync("/Account/Logout", new FormUrlEncodedContent(new Dictionary<string, string>()));
        Assert.Equal(HttpStatusCode.BadRequest, missingToken.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/v1/purchases/new-code")).StatusCode);

        var loggedOut = await AuthHttp.PostFormAsync(client, "/Account/Logout", new Dictionary<string, string>(), "/Account/ChangePassword");
        AuthHttp.AssertRedirect(loggedOut);
        await AuthHttp.AssertUnauthenticatedAsync(client);
        AuthHttp.AssertRedirect(await client.GetAsync("/Account/Index"));
    }

    [SqlServerFact]
    public async Task InvalidPasswordChangeCannotMutateTheStoredCredential()
    {
        await using var factory = await AuthWebFactory.CreateAsync();
        using var client = factory.CreateBrowser();
        AuthHttp.AssertHomeRedirect(await AuthHttp.LoginAsync(client, "BAN_TEST"));
        var originalHash = await StoredHashAsync(factory, "BAN_TEST");
        var fields = PasswordChange(AuthWebFactory.TestPassword, "Changed-auth-57!", "Changed-auth-57!");
        var missingToken = await client.PostAsync("/Account/ChangePassword", new FormUrlEncodedContent(fields));
        Assert.Equal(HttpStatusCode.BadRequest, missingToken.StatusCode);
        Assert.Equal(originalHash, await StoredHashAsync(factory, "BAN_TEST"));

        var wrongCurrent = await AuthHttp.PostFormAsync(client, "/Account/ChangePassword",
            PasswordChange("Wrong-current-password!", "Changed-auth-57!", "Changed-auth-57!"), "/Account/ChangePassword");
        await AuthHttp.FormErrorAsync(wrongCurrent);
        await AuthHttp.AssertPasswordsNotEchoedAsync(wrongCurrent, "Wrong-current-password!", "Changed-auth-57!");
        Assert.Equal(originalHash, await StoredHashAsync(factory, "BAN_TEST"));

        var mismatch = await AuthHttp.PostFormAsync(client, "/Account/ChangePassword",
            PasswordChange(AuthWebFactory.TestPassword, "Changed-auth-57!", "Different-confirmation!"), "/Account/ChangePassword");
        await AuthHttp.FormErrorAsync(mismatch);
        await AuthHttp.AssertPasswordsNotEchoedAsync(mismatch, AuthWebFactory.TestPassword,
            "Changed-auth-57!", "Different-confirmation!");
        Assert.Equal(originalHash, await StoredHashAsync(factory, "BAN_TEST"));
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/Account/Index")).StatusCode);
    }

    [SqlServerFact]
    public async Task PasswordChangeStoresOnlyAHashAndRevokesOtherSessionsWhileKeepingTheCurrentOne()
    {
        const string changedPassword = "Changed-auth-57!";
        await using var factory = await AuthWebFactory.CreateAsync();
        using var current = factory.CreateBrowser();
        using var otherSession = factory.CreateBrowser();
        AuthHttp.AssertHomeRedirect(await AuthHttp.LoginAsync(current, "BAN_TEST"));
        AuthHttp.AssertHomeRedirect(await AuthHttp.LoginAsync(otherSession, "BAN_TEST"));
        var originalHash = await StoredHashAsync(factory, "BAN_TEST");

        var response = await AuthHttp.PostFormAsync(current, "/Account/ChangePassword",
            PasswordChange(AuthWebFactory.TestPassword, changedPassword, changedPassword), "/Account/ChangePassword");
        Assert.True(response.StatusCode is HttpStatusCode.OK or HttpStatusCode.Redirect);
        var user = await factory.Database.OpenContext().NguoiDungs.AsNoTracking().SingleAsync(user => user.MaNV == "BAN_TEST");
        Assert.NotEqual(originalHash, user.MatKhau);
        Assert.NotEqual(changedPassword, user.MatKhau);
        var hasher = new PasswordHasher<NguoiDung>();
        Assert.NotEqual(PasswordVerificationResult.Failed, hasher.VerifyHashedPassword(user, user.MatKhau, changedPassword));
        Assert.Equal(PasswordVerificationResult.Failed, hasher.VerifyHashedPassword(user, user.MatKhau, AuthWebFactory.TestPassword));
        Assert.Equal(HttpStatusCode.OK, (await current.GetAsync("/Account/Index")).StatusCode);
        await AuthHttp.AssertUnauthenticatedAsync(otherSession);

        using var fresh = factory.CreateBrowser();
        await AuthHttp.FormErrorAsync(await AuthHttp.LoginAsync(fresh, "BAN_TEST"));
        await AuthHttp.AssertUnauthenticatedAsync(fresh);
        AuthHttp.AssertHomeRedirect(await AuthHttp.LoginAsync(fresh, "BAN_TEST", changedPassword));
        Assert.Equal(HttpStatusCode.OK, (await fresh.GetAsync("/Account/Index")).StatusCode);
    }

    [SqlServerFact]
    public async Task ChangingTheStoredRoleRevokesTheOldCookieAndNewLoginUsesTheNewRole()
    {
        await using var factory = await AuthWebFactory.CreateAsync();
        using var client = factory.CreateBrowser();
        AuthHttp.AssertHomeRedirect(await AuthHttp.LoginAsync(client, "KHO_TEST"));
        await factory.Database.OpenContext().NguoiDungs.Where(user => user.MaNV == "KHO_TEST")
            .ExecuteUpdateAsync(update => update.SetProperty(user => user.VaiTro, "NhanVienBanHang"));
        await AuthHttp.AssertUnauthenticatedAsync(client);

        AuthHttp.AssertHomeRedirect(await AuthHttp.LoginAsync(client, "KHO_TEST"));
        var claimsResponse = await client.GetAsync("/__auth-test/claims");
        Assert.Equal(HttpStatusCode.OK, claimsResponse.StatusCode);
        var claims = await claimsResponse.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("NhanVienBanHang", claims.GetProperty("role").GetString());
        Assert.Equal(HttpStatusCode.Forbidden, (await client.GetAsync("/api/v1/purchases/new-code")).StatusCode);
    }

    [SqlServerFact]
    public async Task DeactivatingAnAccountRevokesItsCookieAndPreventsAnotherLogin()
    {
        await using var factory = await AuthWebFactory.CreateAsync();
        using var client = factory.CreateBrowser();
        AuthHttp.AssertHomeRedirect(await AuthHttp.LoginAsync(client, "QL_TEST"));
        await factory.Database.OpenContext().NguoiDungs.Where(user => user.MaNV == "QL_TEST")
            .ExecuteUpdateAsync(update => update.SetProperty(user => user.TinhTrang, "Đã nghỉ việc"));
        await AuthHttp.AssertUnauthenticatedAsync(client);
        AuthHttp.AssertRedirect(await client.GetAsync("/Account/Index"));
        await AuthHttp.FormErrorAsync(await AuthHttp.LoginAsync(client, "QL_TEST"));
        await AuthHttp.AssertUnauthenticatedAsync(client);
    }

    private static Dictionary<string, string> PasswordChange(string current, string next, string confirmation) => new()
    {
        ["CurrentPassword"] = current,
        ["NewPassword"] = next,
        ["ConfirmPassword"] = confirmation
    };

    private static Task<string> StoredHashAsync(AuthWebFactory factory, string id) => factory.Database.OpenContext()
        .NguoiDungs.AsNoTracking().Where(user => user.MaNV == id).Select(user => user.MatKhau).SingleAsync();
}
