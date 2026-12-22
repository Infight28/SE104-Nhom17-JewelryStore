using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using JewelryStore.Tests.TestSupport;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace JewelryStore.Tests.Auth;

public sealed class AuthSignInIntegrationTests
{
    [SqlServerFact]
    public async Task ThreeRolesReceiveCanonicalClaimsAndTheirOwnApiPermissions()
    {
        await using var factory = await AuthWebFactory.CreateAsync();
        var accounts = new[]
        {
            (Id: "QL_TEST", Role: "QuanLy", NewPurchase: HttpStatusCode.Forbidden),
            (Id: "BAN_TEST", Role: "NhanVienBanHang", NewPurchase: HttpStatusCode.Forbidden),
            (Id: "KHO_TEST", Role: "NhanVienKho", NewPurchase: HttpStatusCode.OK)
        };
        foreach (var account in accounts)
        {
            using var client = factory.CreateBrowser();
            var login = await AuthHttp.LoginAsync(client, account.Id);
            AuthHttp.AssertHomeRedirect(login);
            Assert.Contains(login.Headers.GetValues("Set-Cookie"), value => value.StartsWith("SevenTeenJewellers.Auth=", StringComparison.Ordinal));
            var landing = await client.GetAsync("/Account/Index");
            Assert.Equal(HttpStatusCode.OK, landing.StatusCode);
            var principalResponse = await client.GetAsync("/__auth-test/claims");
            Assert.Equal(HttpStatusCode.OK, principalResponse.StatusCode);
            var principal = await principalResponse.Content.ReadFromJsonAsync<JsonElement>();
            Assert.Equal(account.Id, principal.GetProperty("userId").GetString());
            Assert.Equal("HTTP " + account.Id, principal.GetProperty("name").GetString());
            Assert.Equal(account.Role, principal.GetProperty("role").GetString());
            var newPurchase = await client.GetAsync("/api/v1/purchases/new-code");
            Assert.Equal(account.NewPurchase, newPurchase.StatusCode);
            Assert.Null(newPurchase.Headers.Location);
        }
    }

    [SqlServerFact]
    public async Task AnonymousRequestsAndLegacyDevelopmentHeadersCannotActAsAnEmployee()
    {
        await using var factory = await AuthWebFactory.CreateAsync();
        using var client = factory.CreateBrowser();
        var landing = await client.GetAsync("/Account/Index");
        AuthHttp.AssertRedirect(landing);
        Assert.Contains("/Account/Login", landing.Headers.Location!.OriginalString);
        await AuthHttp.AssertUnauthenticatedAsync(client);

        // Authentication must run before antiforgery for anonymous API requests.
        var anonymousWrite = await client.PostAsJsonAsync("/api/v1/purchases", new { });
        Assert.Equal(HttpStatusCode.Unauthorized, anonymousWrite.StatusCode);
        client.DefaultRequestHeaders.Add("X-Dev-User-Id", "KHO_TEST");
        client.DefaultRequestHeaders.Add("X-Dev-Role", "NhanVienKho");
        client.DefaultRequestHeaders.Add("X-Dev-User-Name", "Forged warehouse user");
        var forged = await client.GetAsync("/api/v1/purchases/new-code");
        Assert.Equal(HttpStatusCode.Unauthorized, forged.StatusCode);
        Assert.Null(forged.Headers.Location);
    }

    [SqlServerFact]
    public async Task LoginPostWithoutAntiforgeryDoesNotCreateASession()
    {
        await using var factory = await AuthWebFactory.CreateAsync();
        using var client = factory.CreateBrowser();
        var response = await client.PostAsync("/Account/Login", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Username"] = "QL_TEST", ["Password"] = AuthWebFactory.TestPassword
        }));
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        await AuthHttp.AssertUnauthenticatedAsync(client);
    }

    [SqlServerFact]
    public async Task WrongUnknownInactiveAndPlaceholderCredentialsShareAGenericFailure()
    {
        await using var factory = await AuthWebFactory.CreateAsync();
        using var client = factory.CreateBrowser();
        var wrong = await AuthHttp.LoginAsync(client, "KHO2_TEST", "Wrong-auth-password!");
        var genericError = await AuthHttp.FormErrorAsync(wrong);
        await AuthHttp.AssertPasswordsNotEchoedAsync(wrong, "Wrong-auth-password!");
        await AuthHttp.AssertUnauthenticatedAsync(client);

        var unknown = await AuthHttp.LoginAsync(client, "MISSING_HTTP_USER");
        Assert.Equal(genericError, await AuthHttp.FormErrorAsync(unknown));
        await AuthHttp.AssertPasswordsNotEchoedAsync(unknown, AuthWebFactory.TestPassword);
        await AuthHttp.AssertUnauthenticatedAsync(client);

        var db = factory.Database.OpenContext();
        await db.NguoiDungs.Where(user => user.MaNV == "KHO2_TEST")
            .ExecuteUpdateAsync(update => update.SetProperty(user => user.TinhTrang, "Đã nghỉ việc"));
        var inactive = await AuthHttp.LoginAsync(client, "KHO2_TEST");
        Assert.Equal(genericError, await AuthHttp.FormErrorAsync(inactive));
        await AuthHttp.AssertPasswordsNotEchoedAsync(inactive, AuthWebFactory.TestPassword);
        await AuthHttp.AssertUnauthenticatedAsync(client);

        await db.NguoiDungs.Where(user => user.MaNV == "KHO2_TEST")
            .ExecuteUpdateAsync(update => update
                .SetProperty(user => user.TinhTrang, "Đang làm việc")
                .SetProperty(user => user.MatKhau, "TEST_FIXTURE_NOT_A_LOGIN_CREDENTIAL"));
        var invalidHash = await AuthHttp.LoginAsync(client, "KHO2_TEST");
        Assert.Equal(genericError, await AuthHttp.FormErrorAsync(invalidHash));
        await AuthHttp.AssertPasswordsNotEchoedAsync(invalidHash, AuthWebFactory.TestPassword);
        await AuthHttp.AssertUnauthenticatedAsync(client);
    }

    [SqlServerFact]
    public async Task RepeatedLoginAttemptsAreRateLimitedWithoutCreatingASession()
    {
        await using var factory = await AuthWebFactory.CreateAsync();
        using var client = factory.CreateBrowser();
        for (var attempt = 0; attempt < 10; attempt++)
        {
            var failed = await AuthHttp.LoginAsync(client, "KHO_TEST", "Wrong-auth-password!");
            Assert.Equal(HttpStatusCode.OK, failed.StatusCode);
        }
        var limited = await AuthHttp.LoginAsync(client, "KHO_TEST", "Wrong-auth-password!");
        Assert.Equal(HttpStatusCode.TooManyRequests, limited.StatusCode);
        Assert.Null(limited.Headers.Location);
        await AuthHttp.AssertUnauthenticatedAsync(client);
    }

    [SqlServerFact]
    public async Task LoginReturnsToALocalPageButNeverToAnExternalOrProtocolRelativeAddress()
    {
        await using var factory = await AuthWebFactory.CreateAsync();
        using (var local = factory.CreateBrowser())
        {
            var response = await AuthHttp.LoginAsync(local, "QL_TEST", returnUrl: "/Account/Users?from=login");
            AuthHttp.AssertRedirect(response);
            Assert.Equal("/Account/Users?from=login", response.Headers.Location!.OriginalString);
        }
        foreach (var target in new[] { "https://example.invalid/steal", "//example.invalid/steal", "/\\example.invalid/steal" })
        {
            using var client = factory.CreateBrowser();
            var response = await AuthHttp.LoginAsync(client, "QL_TEST", returnUrl: target);
            AuthHttp.AssertHomeRedirect(response);
        }
    }

    [SqlServerFact]
    public async Task AccountListIsManagerOnlyAndNeverDisplaysPasswordMaterial()
    {
        await using var factory = await AuthWebFactory.CreateAsync();
        using var manager = factory.CreateBrowser();
        AuthHttp.AssertHomeRedirect(await AuthHttp.LoginAsync(manager, "QL_TEST"));
        var page = await manager.GetAsync("/Account/Users");
        Assert.Equal(HttpStatusCode.OK, page.StatusCode);
        var html = WebUtility.HtmlDecode(await page.Content.ReadAsStringAsync());
        Assert.Contains("QL_TEST", html);
        Assert.Contains("BAN_TEST", html);
        Assert.DoesNotContain(AuthWebFactory.TestPassword, html);
        var hashes = await factory.Database.OpenContext().NguoiDungs.AsNoTracking()
            .Select(user => user.MatKhau).ToListAsync();
        foreach (var hash in hashes) Assert.DoesNotContain(hash, html);

        foreach (var employee in new[] { "BAN_TEST", "KHO_TEST" })
        {
            using var client = factory.CreateBrowser();
            AuthHttp.AssertHomeRedirect(await AuthHttp.LoginAsync(client, employee));
            var denied = await client.GetAsync("/Account/Users");
            Assert.True(denied.StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.Redirect,
                $"Account list must deny {employee}; received {denied.StatusCode}.");
            if (denied.StatusCode == HttpStatusCode.Redirect) Assert.NotNull(denied.Headers.Location);
        }
    }
}
