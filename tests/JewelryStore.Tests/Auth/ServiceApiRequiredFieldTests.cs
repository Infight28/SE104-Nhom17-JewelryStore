using System.Net;
using System.Text;
using System.Text.Json;
using JewelryStore.Tests.TestSupport;
using JewelryStore.Web.Models.Entities;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace JewelryStore.Tests.Auth;

public sealed class ServiceApiRequiredFieldTests
{
    [SqlServerFact]
    public async Task OmittedPriceStatusRatioOrCountedQuantity_IsRejectedInsteadOfSavedAsDefault()
    {
        await using var factory = await AuthWebFactory.CreateAsync();
        await factory.Database.ReceiveAsync(10m);
        var seed = factory.Database.OpenContext();
        seed.DichVus.Add(new DichVu { MaDichVu = "DV_API", TenDichVu = "Đánh bóng", DonGiaCoBan = 100m, TinhTrang = "Ngừng hoạt động" });
        await seed.SaveChangesAsync();
        using var manager = factory.CreateBrowser();
        using var warehouse = factory.CreateBrowser();
        AuthHttp.AssertHomeRedirect(await AuthHttp.LoginAsync(manager, "QL_TEST"));
        AuthHttp.AssertHomeRedirect(await AuthHttp.LoginAsync(warehouse, "KHO_TEST"));
        const string type = "/api/v1/service-types";
        const string settings = "/api/v1/service-settings";
        const string stocktakes = "/api/v1/stocktakes";

        foreach (var (client, method, path, body) in new[]
        {
            (manager, HttpMethod.Put, settings, "{}"),
            (manager, HttpMethod.Post, type, """{"code":"DV_NEW","name":"Mới"}"""),
            (manager, HttpMethod.Put, type + "/DV_API", """{"name":"Đổi tên","isActive":false}"""),
            (manager, HttpMethod.Put, type + "/DV_API", """{"name":"Đổi tên","basicPrice":100}"""),
            (warehouse, HttpMethod.Post, stocktakes, """{"voucherCode":"KK_API","lines":[{"productId":"SP_TEST","reason":"Thiếu số đếm"}]}""")
        })
            await AssertRejectedAsync(client, method, path, body);

        var db = factory.Database.OpenContext();
        Assert.Equal(.5m, await db.ThamSos.Where(x => x.MaThamSo == 1).Select(x => x.TiLeTraTruoc).SingleAsync());
        var service = await db.DichVus.AsNoTracking().SingleAsync();
        Assert.Equal(("Đánh bóng", 100m, "Ngừng hoạt động"), (service.TenDichVu, service.DonGiaCoBan, service.TinhTrang));
        Assert.Equal(0, await db.PhieuKiemKes.CountAsync());

        // Giá trị 0 / false được gửi rõ ràng vẫn hợp lệ.
        Assert.Equal(HttpStatusCode.OK, (await SendAsync(manager, HttpMethod.Put, settings, """{"minimumPrepaymentRatio":0}""")).Status);
        Assert.Equal(HttpStatusCode.OK, (await SendAsync(manager, HttpMethod.Put, type + "/DV_API", """{"name":"Đổi tên","basicPrice":0,"isActive":false}""")).Status);
        Assert.Equal(HttpStatusCode.Created, (await SendAsync(warehouse, HttpMethod.Post, stocktakes,
            """{"voucherCode":"KK_API","lines":[{"productId":"SP_TEST","actualQuantity":0,"reason":"Mất hết"}]}""")).Status);
    }

    [SqlServerFact]
    public async Task MalformedInput_ReturnsTheDocumentedErrorShapeInVietnamese()
    {
        await using var factory = await AuthWebFactory.CreateAsync();
        using var sales = factory.CreateBrowser();
        AuthHttp.AssertHomeRedirect(await AuthHttp.LoginAsync(sales, "BAN_TEST"));
        const string orders = "/api/v1/service-orders";
        foreach (var body in new[] { "null", "", "{ hỏng", """{"voucherCode":"DV_X","lines":[{"serviceTypeId":"DV","quantity":1.5}]}""", """{"khongCo":1}""" })
            await AssertRejectedAsync(sales, HttpMethod.Post, orders, body);
        await AssertRejectedAsync(sales, HttpMethod.Get, orders + "?fromDate=abc", null);
        Assert.Equal(0, await factory.Database.OpenContext().PhieuDichVus.CountAsync());
    }

    [SqlServerFact]
    public async Task MalformedInput_OnOtherModules_KeepsTheFrameworkErrorShape()
    {
        await using var factory = await AuthWebFactory.CreateAsync();
        using var manager = factory.CreateBrowser();
        AuthHttp.AssertHomeRedirect(await AuthHttp.LoginAsync(manager, "QL_TEST"));
        foreach (var (method, path, body) in new[]
        {
            (HttpMethod.Post, "units", "{ hỏng"),
            (HttpMethod.Post, "product-types", "{ hỏng"),
            (HttpMethod.Post, "products", "{ hỏng"),
            (HttpMethod.Post, "suppliers", "{ hỏng"),
            (HttpMethod.Post, "purchases", "{ hỏng"),
            (HttpMethod.Post, "sales", "{ hỏng"),
            (HttpMethod.Get, "inventory/as-of?date=abc", null)
        })
        {
            var (status, text) = await SendAsync(manager, method, "/api/v1/" + path, body);
            Assert.Equal(HttpStatusCode.BadRequest, status);
            var json = JsonDocument.Parse(text).RootElement;
            Assert.False(json.TryGetProperty("succeeded", out _), path);
            Assert.Equal("One or more validation errors occurred.", json.GetProperty("title").GetString());
            Assert.Equal(JsonValueKind.Object, json.GetProperty("errors").ValueKind);
        }
    }

    private static async Task AssertRejectedAsync(HttpClient client, HttpMethod method, string path, string? body)
    {
        var (status, text) = await SendAsync(client, method, path, body);
        Assert.Equal(HttpStatusCode.BadRequest, status);
        var json = JsonDocument.Parse(text).RootElement;
        Assert.False(json.GetProperty("succeeded").GetBoolean());
        Assert.StartsWith("Dữ liệu gửi lên", json.GetProperty("message").GetString());
        Assert.NotEqual(0, json.GetProperty("errors").GetArrayLength());
    }

    private static async Task<(HttpStatusCode Status, string Body)> SendAsync(HttpClient client, HttpMethod method, string path, string? json)
    {
        using var request = new HttpRequestMessage(method, path);
        if (json is not null) request.Content = new StringContent(json, Encoding.UTF8, "application/json");
        request.Headers.Add("X-CSRF-TOKEN", await AuthHttp.ApiTokenAsync(client));
        var response = await client.SendAsync(request);
        return (response.StatusCode, await response.Content.ReadAsStringAsync());
    }
}
