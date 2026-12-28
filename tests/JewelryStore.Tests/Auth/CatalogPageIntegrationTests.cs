using System.Net;
using JewelryStore.Tests.TestSupport;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace JewelryStore.Tests.Auth;

public sealed class CatalogPageIntegrationTests
{
    private const string Products = "/catalog/products";

    [SqlServerFact]
    public async Task AllThreeRolesSeeRealCatalogAndStockButOnlyManagerSeesWriteActions()
    {
        await using var factory = await AuthWebFactory.CreateAsync();
        foreach (var user in new[] { "QL_TEST", "BAN_TEST", "KHO_TEST" })
        {
            using var client = factory.CreateBrowser();
            AuthHttp.AssertHomeRedirect(await AuthHttp.LoginAsync(client, user));
            foreach (var kind in new[] { "products", "types", "units", "suppliers", "services" })
            {
                var page = await client.GetAsync("/catalog/" + kind);
                Assert.Equal(HttpStatusCode.OK, page.StatusCode);
                var html = WebUtility.HtmlDecode(await page.Content.ReadAsStringAsync());
                if (kind == "products") Assert.Contains(TestDatabase.ProductCode, html);
                if (user == "QL_TEST") Assert.Contains("+ Thêm mới", html);
                else Assert.DoesNotContain("+ Thêm mới", html);
            }
            var stock = WebUtility.HtmlDecode(await client.GetStringAsync("/stock-lookup?q=SP_TEST"));
            // Inspect the product-code cell, not the whole page: LSP_LE is a valid filter option.
            Assert.Contains($"<td class=\"code-mono\">{TestDatabase.ProductCode}</td>", stock);
            Assert.DoesNotContain($"<td class=\"code-mono\">{TestDatabase.DecimalProductCode}</td>", stock);
        }
    }

    [SqlServerFact]
    public async Task AnonymousUsersAreRedirectedAndManagerWriteNeedsAntiforgery()
    {
        await using var factory = await AuthWebFactory.CreateAsync();
        using var client = factory.CreateBrowser();
        foreach (var path in new[] { Products, "/stock-lookup", Products + "/create" })
        {
            var page = await client.GetAsync(path);
            AuthHttp.AssertRedirect(page);
            Assert.Contains("/Account/Login", page.Headers.Location!.OriginalString);
        }
        AuthHttp.AssertHomeRedirect(await AuthHttp.LoginAsync(client, "QL_TEST"));
        var response = await client.PostAsync(Products + "/create", new FormUrlEncodedContent(ProductFields("No token")));
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.False(await factory.Database.OpenContext().SanPhams.AnyAsync(p => p.TenSP == "No token"));
    }

    [SqlServerFact]
    public async Task StaffCannotWriteCatalogEvenWithValidToken()
    {
        await using var factory = await AuthWebFactory.CreateAsync();
        foreach (var user in new[] { "BAN_TEST", "KHO_TEST" })
        {
            using var client = factory.CreateBrowser();
            AuthHttp.AssertHomeRedirect(await AuthHttp.LoginAsync(client, user));
            foreach (var kind in new[] { "products", "types", "units", "suppliers", "services" })
            {
                var path = "/catalog/" + kind;
                AssertDenied(await client.GetAsync(path + "/create"));
                AssertDenied(await AuthHttp.PostFormAsync(client, path + "/create", ProductFields("Forged"), "/Account/ChangePassword"));
                AssertDenied(await AuthHttp.PostFormAsync(client, path + "/SP_TEST/edit", ProductFields("Forged"), "/Account/ChangePassword"));
                AssertDenied(await AuthHttp.PostFormAsync(client, path + "/SP_TEST/delete", new Dictionary<string, string>(), "/Account/ChangePassword"));
            }
        }
        Assert.False(await factory.Database.OpenContext().SanPhams.AnyAsync(p => p.TenSP == "Forged"));
    }

    [SqlServerFact]
    public async Task CreateProductUsesBackendGeneratedIdZeroStockAndZeroAllowedPrice()
    {
        await using var factory = await AuthWebFactory.CreateAsync();
        using var manager = factory.CreateBrowser();
        AuthHttp.AssertHomeRedirect(await AuthHttp.LoginAsync(manager, "QL_TEST"));
        var fields = ProductFields("Sản phẩm UI mới");
        fields["Input.Code"] = "FORGED_ID";
        fields["SoLuongTon"] = "999";
        fields["Input.IsActive"] = "false";
        AuthHttp.AssertRedirect(await AuthHttp.PostFormAsync(manager, Products + "/create", fields, Products + "/create"));
        var p = await factory.Database.OpenContext().SanPhams.AsNoTracking().SingleAsync(p => p.TenSP == "Sản phẩm UI mới");
        Assert.NotEqual("FORGED_ID", p.MaSP);
        Assert.Equal(0m, p.SoLuongTon);
        Assert.Equal(0m, p.DonGiaMua);
        Assert.Equal("Đang kinh doanh", p.TinhTrang);
        Assert.Contains(p.MaSP, WebUtility.HtmlDecode(await manager.GetStringAsync(Products + "?q=" + Uri.EscapeDataString(p.MaSP))));
    }

    [SqlServerFact]
    public async Task UnusedProductCanBeEditedDeactivatedAndDeleted()
    {
        await using var factory = await AuthWebFactory.CreateAsync();
        using var manager = factory.CreateBrowser();
        AuthHttp.AssertHomeRedirect(await AuthHttp.LoginAsync(manager, "QL_TEST"));
        var edit = Products + "/SP_TEST/edit";
        var fields = ProductFields("Tên cập nhật", "123.45");
        fields["Input.IsActive"] = "false";
        AuthHttp.AssertRedirect(await AuthHttp.PostFormAsync(manager, edit, fields, edit));
        var p = await factory.Database.OpenContext().SanPhams.AsNoTracking().SingleAsync(p => p.MaSP == "SP_TEST");
        Assert.Equal("Tên cập nhật", p.TenSP);
        Assert.Equal(123.45m, p.DonGiaMua);
        Assert.Equal("Ngừng kinh doanh", p.TinhTrang);
        AuthHttp.AssertRedirect(await AuthHttp.PostFormAsync(manager, Products + "/SP_TEST/delete", new Dictionary<string, string>(), Products));
        Assert.False(await factory.Database.OpenContext().SanPhams.AnyAsync(p => p.MaSP == "SP_TEST"));
    }

    [SqlServerFact]
    public async Task ProductWithPurchaseCannotBeDeletedOrHavePurchasePriceOrUnitChanged()
    {
        await using var factory = await AuthWebFactory.CreateAsync();
        await factory.Database.ReceiveAsync(3m, 100m);
        using var manager = factory.CreateBrowser();
        AuthHttp.AssertHomeRedirect(await AuthHttp.LoginAsync(manager, "QL_TEST"));
        var list = WebUtility.HtmlDecode(await manager.GetStringAsync(Products + "?q=SP_TEST"));
        Assert.DoesNotContain("/catalog/products/SP_TEST/delete", list);
        var edit = Products + "/SP_TEST/edit";
        var changedPrice = await AuthHttp.PostFormAsync(manager, edit, ProductFields("Nhẫn test", "101"), edit);
        Assert.Contains("Giá mua", await AuthHttp.FormErrorAsync(changedPrice));
        var changedType = ProductFields("Nhẫn test", "100");
        changedType["Input.ReferenceId"] = "LSP_LE";
        var response = await AuthHttp.PostFormAsync(manager, edit, changedType, edit);
        Assert.Contains("đơn vị", await AuthHttp.FormErrorAsync(response));
        AuthHttp.AssertRedirect(await AuthHttp.PostFormAsync(manager, Products + "/SP_TEST/delete", new Dictionary<string, string>(), Products));
        var product = await factory.Database.OpenContext().SanPhams.AsNoTracking().SingleAsync(p => p.MaSP == "SP_TEST");
        Assert.Equal(3m, product.SoLuongTon);
        Assert.Equal(100m, product.DonGiaMua);
        Assert.Equal("LSP_TEST", product.MaLoaiSP);
        var deactivate = ProductFields("Nhẫn test", "100");
        deactivate["Input.IsActive"] = "false";
        AuthHttp.AssertRedirect(await AuthHttp.PostFormAsync(manager, edit, deactivate, edit));
        Assert.Equal("Ngừng kinh doanh", await factory.Database.OpenContext().SanPhams.Where(p => p.MaSP == "SP_TEST").Select(p => p.TinhTrang).SingleAsync());
    }

    [SqlServerFact]
    public async Task ManagerCanCreateOtherCatalogsAndPercentIsStoredAsRatio()
    {
        await using var factory = await AuthWebFactory.CreateAsync();
        using var manager = factory.CreateBrowser();
        AuthHttp.AssertHomeRedirect(await AuthHttp.LoginAsync(manager, "QL_TEST"));
        async Task Create(string kind, Dictionary<string, string> fields)
        {
            var path = "/catalog/" + kind + "/create";
            AuthHttp.AssertRedirect(await AuthHttp.PostFormAsync(manager, path, fields, path));
        }
        await Create("units", new() { ["Input.Name"] = "Gram UI test", ["Input.AllowDecimal"] = "true" });
        var unit = await factory.Database.OpenContext().DonViTinhs.AsNoTracking().SingleAsync(x => x.TenDVT == "Gram UI test");
        Assert.True(unit.ChoPhepSoLe);
        await Create("types", new() { ["Input.Name"] = "Loại UI test", ["Input.ReferenceId"] = unit.MaDVT, ["Input.Amount"] = "10,25" });
        var type = await factory.Database.OpenContext().LoaiSanPhams.AsNoTracking().SingleAsync(x => x.TenLoaiSP == "Loại UI test");
        Assert.Equal(.1025m, type.PhanTramLoiNhuan);
        Assert.Equal(unit.MaDVT, type.MaDVT);
        await Create("suppliers", new() { ["Input.Name"] = "NCC UI test", ["Input.Address"] = "Địa chỉ kiểm thử", ["Input.Phone"] = "0901234567" });
        var supplier = await factory.Database.OpenContext().NhaCungCaps.AsNoTracking().SingleAsync(x => x.TenNCC == "NCC UI test");
        Assert.Equal("0901234567", supplier.SoDienThoai);
        await Create("services", new() { ["Input.Code"] = "DV_UI_TEST", ["Input.Name"] = "Dịch vụ UI test", ["Input.Amount"] = "1000.25" });
        Assert.Equal(1000.25m, await factory.Database.OpenContext().DichVus.Where(x => x.MaDichVu == "DV_UI_TEST").Select(x => x.DonGiaCoBan).SingleAsync());
    }

    [SqlServerFact]
    public async Task InvalidMoneyPhoneAndDuplicateUnitAreRejectedWithoutWriting()
    {
        await using var factory = await AuthWebFactory.CreateAsync();
        using var manager = factory.CreateBrowser();
        AuthHttp.AssertHomeRedirect(await AuthHttp.LoginAsync(manager, "QL_TEST"));
        var invalid = await AuthHttp.PostFormAsync(manager, Products + "/create", ProductFields("Invalid UI", "0.001"), Products + "/create");
        Assert.Contains("số tiền", await AuthHttp.FormErrorAsync(invalid));
        const string supplierPath = "/catalog/suppliers/create";
        var phone = await AuthHttp.PostFormAsync(manager, supplierPath, new Dictionary<string, string> { ["Input.Name"] = "NCC invalid UI", ["Input.Phone"] = "abc123" }, supplierPath);
        Assert.Contains("điện thoại", await AuthHttp.FormErrorAsync(phone));
        const string unitPath = "/catalog/units/create";
        var duplicate = await AuthHttp.PostFormAsync(manager, unitPath, new Dictionary<string, string> { ["Input.Name"] = "Chiếc", ["Input.AllowDecimal"] = "false" }, unitPath);
        Assert.Contains("tồn tại", await AuthHttp.FormErrorAsync(duplicate));
        var db = factory.Database.OpenContext();
        Assert.False(await db.SanPhams.AnyAsync(x => x.TenSP == "Invalid UI"));
        Assert.False(await db.NhaCungCaps.AnyAsync(x => x.TenNCC == "NCC invalid UI"));
        Assert.Equal(1, await db.DonViTinhs.CountAsync(x => x.TenDVT == "Chiếc"));
    }

    private static Dictionary<string, string> ProductFields(string name, string amount = "0") => new()
    {
        ["Input.Name"] = name, ["Input.ReferenceId"] = "LSP_TEST", ["Input.Amount"] = amount,
        ["Input.IsActive"] = "true"
    };
    private static void AssertDenied(HttpResponseMessage response)
    {
        Assert.True(response.StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.Redirect);
        if (response.StatusCode == HttpStatusCode.Redirect)
            Assert.Contains("AccessDenied", response.Headers.Location!.OriginalString);
    }
}
