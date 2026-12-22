using System.Net;
using System.Net.Http.Json;
using JewelryStore.Tests.TestSupport;
using JewelryStore.Web.Models.DTOs.Transactions;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace JewelryStore.Tests.Auth;

public sealed class AuthPurchaseIntegrationTests
{
    [SqlServerFact]
    public async Task CookieAuthenticatedPurchaseRequiresCsrfAndManagerApprovalUpdatesStockOnce()
    {
        await using var factory = await AuthWebFactory.CreateAsync();
        using var warehouse = factory.CreateBrowser();
        using var manager = factory.CreateBrowser();
        AuthHttp.AssertHomeRedirect(await AuthHttp.LoginAsync(warehouse, "KHO_TEST"));
        AuthHttp.AssertHomeRedirect(await AuthHttp.LoginAsync(manager, "QL_TEST"));
        var purchase = new CreatePurchaseReceiptRequest
        {
            VoucherCode = "PM_HTTP_AUTH",
            ReceiptDate = factory.Database.Clock.Today,
            SupplierId = TestDatabase.SupplierCode,
            Lines = [new() { ProductId = TestDatabase.ProductCode, Quantity = 2m, UnitPrice = 100.015m }]
        };
        var missingToken = await warehouse.PostAsJsonAsync("/api/v1/purchases", purchase);
        Assert.Equal(HttpStatusCode.BadRequest, missingToken.StatusCode);
        Assert.False(await factory.Database.OpenContext().PhieuMuaHangs.AnyAsync());
        await AssertStockAsync(factory, 0m, 0m);

        var warehouseToken = await AuthHttp.ApiTokenAsync(warehouse);
        var created = await AuthHttp.PostJsonAsync(warehouse, "/api/v1/purchases", purchase, warehouseToken);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var pending = await factory.Database.OpenContext().PhieuMuaHangs.AsNoTracking().SingleAsync();
        Assert.Equal("Chờ duyệt", pending.TrangThaiXuLy);
        Assert.Equal("KHO_TEST", pending.MaNV_Lap);
        Assert.Null(pending.MaNV_XuLy);
        await AssertStockAsync(factory, 0m, 0m);

        var approvalPath = "/api/v1/purchases/PM_HTTP_AUTH/approve";
        var wrongRole = await AuthHttp.PostJsonAsync(warehouse, approvalPath, null, warehouseToken);
        Assert.Equal(HttpStatusCode.Forbidden, wrongRole.StatusCode);
        var missingApprovalToken = await manager.PostAsync(approvalPath, null);
        Assert.Equal(HttpStatusCode.BadRequest, missingApprovalToken.StatusCode);
        await AssertStockAsync(factory, 0m, 0m);

        var managerToken = await AuthHttp.ApiTokenAsync(manager);
        var approved = await AuthHttp.PostJsonAsync(manager, approvalPath, null, managerToken);
        Assert.Equal(HttpStatusCode.OK, approved.StatusCode);
        var repeated = await AuthHttp.PostJsonAsync(manager, approvalPath, null, managerToken);
        Assert.Equal(HttpStatusCode.Conflict, repeated.StatusCode);
        var receipt = await factory.Database.OpenContext().PhieuMuaHangs.AsNoTracking().SingleAsync();
        Assert.Equal("Đã duyệt", receipt.TrangThaiXuLy);
        Assert.Equal("QL_TEST", receipt.MaNV_XuLy);
        Assert.NotNull(receipt.NgayXuLy);
        await AssertStockAsync(factory, 2m, 100.02m);
    }

    private static async Task AssertStockAsync(AuthWebFactory factory, decimal quantity, decimal price)
    {
        var product = await factory.Database.OpenContext().SanPhams.AsNoTracking()
            .SingleAsync(product => product.MaSP == TestDatabase.ProductCode);
        Assert.Equal(quantity, product.SoLuongTon);
        Assert.Equal(price, product.DonGiaMua);
    }
}
