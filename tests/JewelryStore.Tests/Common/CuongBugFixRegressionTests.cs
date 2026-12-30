using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using JewelryStore.Tests.Auth;
using JewelryStore.Tests.TestSupport;
using JewelryStore.Web.Models.DTOs.Catalog;
using JewelryStore.Web.Models.DTOs.Common;
using JewelryStore.Web.Models.DTOs.Services;
using JewelryStore.Web.Models.DTOs.Transactions;
using JewelryStore.Web.Models.Enums;
using JewelryStore.Web.Services.Catalog;
using JewelryStore.Web.Services.Common;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace JewelryStore.Tests.Common;

public sealed class CuongBugFixRegressionTests
{
    [Theory]
    [InlineData("0901234567", "0901234567")]
    [InlineData("0901 234 567", "0901234567")]
    [InlineData("0901-234-567", "0901234567")]
    [InlineData("0901.234.567", "0901234567")]
    [InlineData("02838123456", "02838123456")]
    [InlineData("(028) 3812-3456", "02838123456")]
    [InlineData("(028)38123456", "02838123456")]
    [InlineData("+84 901 234 567", "0901234567")]
    [InlineData("+84901234567", "0901234567")]
    [InlineData("84901234567", "0901234567")]
    [InlineData("+84 28 3812 3456", "02838123456")]
    [InlineData("+84 (28) 3812-3456", "02838123456")]
    [InlineData("(+84) 901 234 567", "0901234567")]
    public void Edge01_ValidVietnamPhones_AreAcceptedAndNormalized(string raw, string expectedNormalized)
    {
        Assert.True(ValidationHelpers.IsValidVietnamPhone(raw, required: true));
        Assert.True(ValidationHelpers.IsValidVietnamPhone(raw, required: false));
        Assert.Equal(expectedNormalized, ValidationHelpers.NormalizePhone(raw));
    }

    [Theory]
    [InlineData("+84 0901 234 567")]
    [InlineData("+84 028 3812 3456")]
    [InlineData("840901234567")]
    [InlineData("00901234567")]
    [InlineData("0000000001")]
    [InlineData("+++(0901)-234-567)))")]
    [InlineData("0901--234-567")]
    [InlineData("0901..234.567")]
    [InlineData("(0901) 234-567)")]
    [InlineData("((028)) 3812-3456")]
    [InlineData("()0901234567")]
    [InlineData("+0901234567")]
    [InlineData("0901+234567")]
    [InlineData("-0901234567")]
    [InlineData("0901234567-")]
    [InlineData("090123456")]
    [InlineData("090123456789")]
    [InlineData("090abc1234")]
    [InlineData("０９０１２３４５６７")]
    public void Edge01_InvalidVietnamPhones_AreRejected(string raw)
    {
        Assert.False(ValidationHelpers.IsValidVietnamPhone(raw, required: true));
        Assert.False(ValidationHelpers.IsValidVietnamPhone(raw, required: false));
    }

    [Fact]
    public void Edge01_NormalizePhone_NeverCorruptsPlus84ZeroPrefixToDoubleZero()
    {
        Assert.NotEqual("00901234567", ValidationHelpers.NormalizePhone("+84 0901 234 567"));
        Assert.True(ValidationHelpers.IsValidVietnamPhone(null, required: false));
        Assert.True(ValidationHelpers.IsValidVietnamPhone("   ", required: false));
        Assert.False(ValidationHelpers.IsValidVietnamPhone("   ", required: true));
    }

    [Theory]
    [InlineData("2026-01", "2026-01")]
    [InlineData("2026-12", "2026-12")]
    [InlineData(" 2026-05 ", "2026-05")]
    [InlineData("2000-01", "2000-01")]
    [InlineData("2100-12", "2100-12")]
    public void Edge07_TryParseYearMonth_AcceptsStrictValidInputs(string input, string expected)
    {
        Assert.True(ValidationHelpers.TryParseYearMonth(input, out var start, out var end, out var normalized));
        Assert.Equal(expected, normalized);
        Assert.Equal(1, start.Day);
        Assert.Equal(DateTime.DaysInMonth(start.Year, start.Month), end.Day);
    }

    [Theory]
    [InlineData("2026-+1")]
    [InlineData("2026- 5")]
    [InlineData("2026-00")]
    [InlineData("2026-13")]
    [InlineData("1999-12")]
    [InlineData("2101-01")]
    [InlineData("+202-01")]
    [InlineData("2026-1")]
    [InlineData("２０２６-０１")]
    public void Edge07_TryParseYearMonth_RejectsMalformedInputs(string input)
    {
        Assert.False(ValidationHelpers.TryParseYearMonth(input, out _, out _, out _));
    }

    [Fact]
    public void Edge08_GenerateNextCode_HandlesLargeNumbersAndOverflowCleanly()
    {
        Assert.Equal("SP001", ValidationHelpers.GenerateNextCode("SP", [], 3));
        Assert.Equal("SP002", ValidationHelpers.GenerateNextCode("SP", ["DEMO_SP01"], 3));
        Assert.Equal("SP2147483648", ValidationHelpers.GenerateNextCode("SP", ["SP2147483647"], 3));
        Assert.Throws<InvalidOperationException>(() =>
            ValidationHelpers.GenerateNextCode("SP", ["SP999999999999999999"], 3));
        Assert.Throws<InvalidOperationException>(() =>
            ValidationHelpers.GenerateNextCode("SP", [$"SP{long.MaxValue}"], 3, maxLength: 30));
    }

    [SqlServerFact]
    public async Task Edge01_SupplierService_RejectsMalformedAndDoubleZeroPhones_AcceptsValidFormats()
    {
        await using var fixture = await TestDatabase.CreateAsync();
        var service = new SupplierService(fixture.OpenContext(), fixture.Actor(UserRole.Manager), fixture.Clock);

        foreach (var bad in new[] { "+84 0901 234 567", "00901234567", "+++(0901)-234-567)))" })
        {
            var rejected = await service.CreateAsync(new CreateSupplierRequest { Name = "NCC lỗi", Phone = bad });
            Assert.Equal(ServiceErrorCode.ValidationError, rejected.ErrorCode);
        }

        var mobile = await service.CreateAsync(new CreateSupplierRequest { Name = "NCC di động", Phone = "+84 901 234 567" });
        Assert.True(mobile.Succeeded, mobile.Message);
        Assert.Equal("0901234567", mobile.Data!.Phone);

        var landline = await service.CreateAsync(new CreateSupplierRequest { Name = "NCC cố định", Phone = "(028) 3812-3456" });
        Assert.True(landline.Succeeded, landline.Message);
        Assert.Equal("02838123456", landline.Data!.Phone);
    }

    [SqlServerFact]
    public async Task Edge05_SellingPriceCap_IsEnforcedAcrossProductProductTypeAndPurchase()
    {
        await using var fixture = await TestDatabase.CreateAsync();
        var typeService = new ProductTypeService(fixture.OpenContext(), fixture.Actor(UserRole.Manager), fixture.Clock);
        var highType = await typeService.CreateAsync(new CreateProductTypeRequest
        {
            Name = "Loại biên độ cao",
            UnitId = "DVT_TEST",
            ProfitRate = 0.50m
        });
        Assert.True(highType.Succeeded, highType.Message);

        // Product CreateAsync rejects selling price > MaxMoney (80e15 * 1.5 = 120e15 > MaxMoney)
        var overflowCreate = await fixture.Products().CreateAsync(new CreateProductRequest
        {
            Name = "SP vượt trần",
            ProductTypeId = highType.Data!.Id,
            PurchasePrice = 80_000_000_000_000_000m
        });
        Assert.Equal(ServiceErrorCode.ValidationError, overflowCreate.ErrorCode);

        // Valid large purchase price near MaxMoney / 2 succeeds (50e15 * 1.5 = 75e15 <= MaxMoney)
        var validLarge = await fixture.Products().CreateAsync(new CreateProductRequest
        {
            Name = "SP hợp lệ lớn",
            ProductTypeId = highType.Data.Id,
            PurchasePrice = 50_000_000_000_000_000m
        });
        Assert.True(validLarge.Succeeded, validLarge.Message);
        Assert.Equal(75_000_000_000_000_000m, validLarge.Data!.SellingPrice);

        // Product UpdateAsync rejects raising PurchasePrice past selling price cap
        var overflowUpdate = await fixture.Products().UpdateAsync(validLarge.Data.Id, new UpdateProductRequest
        {
            Name = "SP hợp lệ lớn",
            ProductTypeId = highType.Data.Id,
            PurchasePrice = 70_000_000_000_000_000m
        });
        Assert.Equal(ServiceErrorCode.ValidationError, overflowUpdate.ErrorCode);

        // ProductType UpdateAsync rejects raising ProfitRate if any existing product would exceed MaxMoney (50e15 * 2.1 = 105e15)
        var overflowTypeUpdate = await typeService.UpdateAsync(highType.Data.Id, new UpdateProductTypeRequest
        {
            Name = "Loại biên độ cao",
            UnitId = "DVT_TEST",
            ProfitRate = 1.10m
        });
        Assert.Equal(ServiceErrorCode.ValidationError, overflowTypeUpdate.ErrorCode);

        // Purchase CreateAsync rejects UnitPrice * (1 + ProfitRate) > MaxMoney
        var overflowPurchase = await fixture.Purchases().CreateAsync(new CreatePurchaseReceiptRequest
        {
            VoucherCode = ValidationHelpers.CreateVoucherCode("PM"),
            SupplierId = TestDatabase.SupplierCode,
            Lines = [new() { ProductId = validLarge.Data.Id, Quantity = 1m, UnitPrice = 80_000_000_000_000_000m }]
        });
        Assert.Equal(ServiceErrorCode.ValidationError, overflowPurchase.ErrorCode);

        // Purchase created when ProfitRate allows it, then ProfitRate increases on a zero-priced product -> Approve must reject!
        var zeroType = await typeService.CreateAsync(new CreateProductTypeRequest
        {
            Name = "Loại tăng sau lập phiếu",
            UnitId = "DVT_TEST",
            ProfitRate = 0.50m
        });
        Assert.True(zeroType.Succeeded, zeroType.Message);
        var zeroProduct = await fixture.Products().CreateAsync(new CreateProductRequest
        {
            Name = "SP chờ nhập",
            ProductTypeId = zeroType.Data!.Id,
            PurchasePrice = 0m
        });
        Assert.True(zeroProduct.Succeeded, zeroProduct.Message);

        var pendingCode = ValidationHelpers.CreateVoucherCode("PM");
        var pending = await fixture.Purchases().CreateAsync(new CreatePurchaseReceiptRequest
        {
            VoucherCode = pendingCode,
            SupplierId = TestDatabase.SupplierCode,
            Lines = [new() { ProductId = zeroProduct.Data!.Id, Quantity = 1m, UnitPrice = 60_000_000_000_000_000m }]
        });
        Assert.True(pending.Succeeded, pending.Message);

        // Product still has DonGiaMua = 0 so raising ProfitRate to 0.90 is valid on catalog
        var raisedRate = await typeService.UpdateAsync(zeroType.Data.Id, new UpdateProductTypeRequest
        {
            Name = "Loại tăng sau lập phiếu",
            UnitId = "DVT_TEST",
            ProfitRate = 0.90m
        });
        Assert.True(raisedRate.Succeeded, raisedRate.Message);

        // Approving pending purchase (60e15 * 1.9 = 114e15 > MaxMoney) must fail validation and keep pending!
        var approved = await fixture.Purchases(UserRole.Manager).ApproveAsync(pendingCode);
        Assert.Equal(ServiceErrorCode.ValidationError, approved.ErrorCode);
        var db = fixture.OpenContext();
        Assert.Equal("Chờ duyệt", await db.PhieuMuaHangs.Where(x => x.SoPhieuMua == pendingCode).Select(x => x.TrangThaiXuLy).SingleAsync());
        Assert.Equal(0m, await db.SanPhams.Where(x => x.MaSP == zeroProduct.Data.Id).Select(x => x.SoLuongTon).SingleAsync());
    }

    [SqlServerFact]
    public async Task Edge08_ConcurrentCatalogCreates_HaveZeroCollisionsZeroDeadlocks_AndDuplicateNamesStillConflict()
    {
        await using var fixture = await TestDatabase.CreateAsync();
        const int workers = 6;

        // 1. Concurrent distinct Unit creates
        var unitResults = await RunInParallel(workers, i =>
            new UnitService(fixture.OpenContext(), fixture.Actor(UserRole.Manager), fixture.Clock)
                .CreateAsync(new CreateUnitRequest { Name = $"ĐVT song song {i}", AllowDecimal = i % 2 == 0 }));
        Assert.All(unitResults, r => Assert.True(r.Succeeded, r.Message));
        Assert.Equal(workers, unitResults.Select(r => r.Data!.Id).Distinct(StringComparer.OrdinalIgnoreCase).Count());

        // 2. Concurrent distinct ProductType creates
        var typeResults = await RunInParallel(workers, i =>
            new ProductTypeService(fixture.OpenContext(), fixture.Actor(UserRole.Manager), fixture.Clock)
                .CreateAsync(new CreateProductTypeRequest { Name = $"Loại song song {i}", UnitId = "DVT_TEST", ProfitRate = 0.10m }));
        Assert.All(typeResults, r => Assert.True(r.Succeeded, r.Message));
        Assert.Equal(workers, typeResults.Select(r => r.Data!.Id).Distinct(StringComparer.OrdinalIgnoreCase).Count());

        // 3. Concurrent distinct Product creates
        var productResults = await RunInParallel(workers, i =>
            fixture.Products().CreateAsync(new CreateProductRequest { Name = $"SP song song {i}", ProductTypeId = "LSP_TEST", PurchasePrice = 100m }));
        Assert.All(productResults, r => Assert.True(r.Succeeded, r.Message));
        Assert.Equal(workers, productResults.Select(r => r.Data!.Id).Distinct(StringComparer.OrdinalIgnoreCase).Count());

        // 4. Concurrent distinct Supplier creates
        var supplierResults = await RunInParallel(workers, i =>
            new SupplierService(fixture.OpenContext(), fixture.Actor(UserRole.Manager), fixture.Clock)
                .CreateAsync(new CreateSupplierRequest { Name = $"NCC song song {i}", Phone = $"090123456{i}" }));
        Assert.All(supplierResults, r => Assert.True(r.Succeeded, r.Message));
        Assert.Equal(workers, supplierResults.Select(r => r.Data!.Id).Distinct(StringComparer.OrdinalIgnoreCase).Count());

        // 5. Concurrent duplicate-name Unit creates -> exactly 1 succeeds, others Conflict
        var dupUnitResults = await RunInParallel(4, _ =>
            new UnitService(fixture.OpenContext(), fixture.Actor(UserRole.Manager), fixture.Clock)
                .CreateAsync(new CreateUnitRequest { Name = "ĐVT trùng tên", AllowDecimal = false }));
        Assert.Single(dupUnitResults, r => r.Succeeded);
        Assert.Equal(3, dupUnitResults.Count(r => r.ErrorCode == ServiceErrorCode.Conflict));

        // 6. Concurrent duplicate-name ProductType creates -> exactly 1 succeeds, others Conflict
        var dupTypeResults = await RunInParallel(4, _ =>
            new ProductTypeService(fixture.OpenContext(), fixture.Actor(UserRole.Manager), fixture.Clock)
                .CreateAsync(new CreateProductTypeRequest { Name = "Loại trùng tên", UnitId = "DVT_TEST", ProfitRate = 0.10m }));
        Assert.Single(dupTypeResults, r => r.Succeeded);
        Assert.Equal(3, dupTypeResults.Count(r => r.ErrorCode == ServiceErrorCode.Conflict));

        // 7. Concurrent duplicate-name Product and Supplier creates -> exactly 1 succeeds, others Conflict
        var dupProductResults = await RunInParallel(4, _ => fixture.Products().CreateAsync(
            new CreateProductRequest { Name = "SP trùng tên", ProductTypeId = "LSP_TEST", PurchasePrice = 100m }));
        Assert.Single(dupProductResults, r => r.Succeeded);
        Assert.Equal(3, dupProductResults.Count(r => r.ErrorCode == ServiceErrorCode.Conflict));
        var dupSupplierResults = await RunInParallel(4, _ =>
            new SupplierService(fixture.OpenContext(), fixture.Actor(UserRole.Manager), fixture.Clock)
                .CreateAsync(new CreateSupplierRequest { Name = "NCC trùng tên" }));
        Assert.Single(dupSupplierResults, r => r.Succeeded);
        Assert.Equal(3, dupSupplierResults.Count(r => r.ErrorCode == ServiceErrorCode.Conflict));
    }

    [SqlServerFact]
    public async Task Edge09_PurchaseReject_NormalizesCrLfBeforeLengthCheckAndPersistence()
    {
        await using var fixture = await TestDatabase.CreateAsync();
        var code1 = ValidationHelpers.CreateVoucherCode("PM");
        Assert.True((await fixture.Purchases().CreateAsync(new CreatePurchaseReceiptRequest
        {
            VoucherCode = code1,
            SupplierId = TestDatabase.SupplierCode,
            Lines = [new() { ProductId = TestDatabase.ProductCode, Quantity = 1m, UnitPrice = 100m }]
        })).Succeeded);

        // 256 normalized chars -> rejected
        var tooLong = new string('A', 250) + "\r\n\r\n" + new string('B', 4); // 256 after \r\n -> \n
        var rejectedTooLong = await fixture.Purchases(UserRole.Manager).RejectAsync(code1, new RejectPurchaseRequest { Reason = tooLong });
        Assert.Equal(ServiceErrorCode.ValidationError, rejectedTooLong.ErrorCode);

        // Whitespace with CRLF only -> rejected
        var rejectedBlank = await fixture.Purchases(UserRole.Manager).RejectAsync(code1, new RejectPurchaseRequest { Reason = "  \r\n\t\r\n  " });
        Assert.Equal(ServiceErrorCode.ValidationError, rejectedBlank.ErrorCode);

        // 255 normalized chars with 4 interior CRLFs (259 wire chars) -> accepted and stored normalized
        var exact255 = new string('A', 241) + "\r\n\r\n\r\n\r\n" + new string('B', 10);
        Assert.Equal(259, exact255.Length);
        var accepted = await fixture.Purchases(UserRole.Manager).RejectAsync(code1, new RejectPurchaseRequest { Reason = exact255 });
        Assert.True(accepted.Succeeded, accepted.Message);
        Assert.Equal(255, accepted.Data!.RejectReason!.Length);
        Assert.DoesNotContain("\r", accepted.Data.RejectReason);
        var stored = await fixture.OpenContext().PhieuMuaHangs.AsNoTracking()
            .Where(x => x.SoPhieuMua == code1).Select(x => x.LyDoXuLy).SingleAsync();
        Assert.Equal(accepted.Data.RejectReason, stored);
    }

    [SqlServerFact]
    public async Task Probe01_SubCentUserMoneyInputsRejected_TrailingZerosAndComputedRoundingPreserved()
    {
        await using var fixture = await TestDatabase.CreateAsync();

        // Product PurchasePrice: 100.004 and 100.005 rejected; 100.000 accepted
        Assert.Equal(ServiceErrorCode.ValidationError, (await fixture.Products().CreateAsync(new CreateProductRequest
        {
            Name = "SP lẻ xu", ProductTypeId = "LSP_TEST", PurchasePrice = 100.004m
        })).ErrorCode);
        Assert.Equal(ServiceErrorCode.ValidationError, (await fixture.Products().CreateAsync(new CreateProductRequest
        {
            Name = "SP lẻ xu 5", ProductTypeId = "LSP_TEST", PurchasePrice = 100.005m
        })).ErrorCode);
        var validProd = await fixture.Products().CreateAsync(new CreateProductRequest
        {
            Name = "SP số 0 dư", ProductTypeId = "LSP_TEST", PurchasePrice = 100.000m
        });
        Assert.True(validProd.Succeeded, validProd.Message);
        Assert.Equal(100.00m, validProd.Data!.PurchasePrice);

        // Purchase UnitPrice: 100.004 / 100.005 rejected; 100.010 accepted; computed LineTotal rounds normally
        foreach (var badPrice in new[] { 100.004m, 100.005m })
        {
            var badPurchase = await fixture.Purchases().CreateAsync(new CreatePurchaseReceiptRequest
            {
                VoucherCode = ValidationHelpers.CreateVoucherCode("PM"),
                SupplierId = TestDatabase.SupplierCode,
                Lines = [new() { ProductId = TestDatabase.DecimalProductCode, Quantity = 1m, UnitPrice = badPrice }]
            });
            Assert.Equal(ServiceErrorCode.ValidationError, badPurchase.ErrorCode);
        }

        var goodPurchaseCode = ValidationHelpers.CreateVoucherCode("PM");
        var goodPurchase = await fixture.Purchases().CreateAsync(new CreatePurchaseReceiptRequest
        {
            VoucherCode = goodPurchaseCode,
            SupplierId = TestDatabase.SupplierCode,
            Lines = [new() { ProductId = TestDatabase.DecimalProductCode, Quantity = 1.255m, UnitPrice = 100.010m }]
        });
        Assert.True(goodPurchase.Succeeded, goodPurchase.Message);
        Assert.Equal(100.01m, goodPurchase.Data!.Lines.Single().UnitPrice);
        Assert.Equal(125.51m, goodPurchase.Data.TotalAmount); // 1.255 * 100.01 = 125.51255 -> 125.51

        // Approve purchase for sale test (receive 5 units at 100.00m -> selling price 110.00m)
        await fixture.ReceiveAsync(5m, 100.00m, TestDatabase.ProductCode);

        // Sale ReceivedAmount: 110.004 and 110.005 rejected for both BankTransfer and Cash
        foreach (var method in new[] { PaymentMethod.BankTransfer, PaymentMethod.Cash })
        {
            foreach (var badReceived in new[] { 110.004m, 110.005m })
            {
                var badSale = await fixture.Sales().CreateAsync(new CreateSaleReceiptRequest
                {
                    VoucherCode = ValidationHelpers.CreateVoucherCode("PB"),
                    PaymentMethod = method,
                    ReceivedAmount = badReceived,
                    Lines = [new() { ProductId = TestDatabase.ProductCode, Quantity = 1m }]
                });
                Assert.Equal(ServiceErrorCode.ValidationError, badSale.ErrorCode);
            }
        }

        // Sale BankTransfer with exact 110.000m (trailing zero) succeeds
        var exactSale = await fixture.Sales().CreateAsync(new CreateSaleReceiptRequest
        {
            VoucherCode = ValidationHelpers.CreateVoucherCode("PB"),
            PaymentMethod = PaymentMethod.BankTransfer,
            ReceivedAmount = 110.000m,
            Lines = [new() { ProductId = TestDatabase.ProductCode, Quantity = 1m }]
        });
        Assert.True(exactSale.Succeeded, exactSale.Message);
        Assert.Equal(110.00m, exactSale.Data!.ReceivedAmount);
        Assert.Equal(0m, exactSale.Data.ChangeAmount);
    }

    [SqlServerFact]
    public async Task Probe03_StockLookup_AcceptsValidUnusedUnitAndRejectsUnknownUnit()
    {
        await using var factory = await AuthWebFactory.CreateAsync();
        var unitService = new UnitService(factory.Database.OpenContext(), factory.Database.Actor(UserRole.Manager), factory.Database.Clock);
        var unused = await unitService.CreateAsync(new CreateUnitRequest { Name = "Carat chưa dùng", AllowDecimal = true });
        Assert.True(unused.Succeeded, unused.Message);

        using var client = factory.CreateBrowser();
        AuthHttp.AssertHomeRedirect(await AuthHttp.LoginAsync(client, "BAN_TEST"));

        var validResponse = await client.GetAsync("/stock-lookup?unitId=" + Uri.EscapeDataString(unused.Data!.Id));
        Assert.Equal(HttpStatusCode.OK, validResponse.StatusCode);
        var validHtml = WebUtility.HtmlDecode(await validResponse.Content.ReadAsStringAsync());
        Assert.DoesNotContain("Đơn vị tính không hợp lệ", validHtml);
        Assert.Contains("0 kết quả", validHtml);
        Assert.Contains($"value=\"{unused.Data.Id}\"", validHtml);

        var invalidResponse = await client.GetAsync("/stock-lookup?unitId=DVT_KHONG_TON_TAI");
        Assert.Equal(HttpStatusCode.OK, invalidResponse.StatusCode);
        var invalidHtml = WebUtility.HtmlDecode(await invalidResponse.Content.ReadAsStringAsync());
        Assert.Contains("Đơn vị tính không hợp lệ", invalidHtml);
    }

    [SqlServerFact]
    public async Task Edge14_InventoryAsOf_RestrictsSalesRoleAndKeepsClosedPeriodProductSetConsistent()
    {
        await using var factory = await AuthWebFactory.CreateAsync();
        await factory.Database.ReceiveAsync(4m, 100m);

        // Anonymous -> 401
        using var anonymous = factory.CreateBrowser();
        var unauth = await anonymous.GetAsync("/api/v1/inventory/as-of?date=2026-12-21");
        Assert.Equal(HttpStatusCode.Unauthorized, unauth.StatusCode);
        Assert.Null(unauth.Headers.Location);

        // SalesStaff -> 403 on as-of, but 200 on current stock lookup
        using var sales = factory.CreateBrowser();
        AuthHttp.AssertHomeRedirect(await AuthHttp.LoginAsync(sales, "BAN_TEST"));
        var salesAsOf = await sales.GetAsync("/api/v1/inventory/as-of?date=2026-12-21");
        Assert.Equal(HttpStatusCode.Forbidden, salesAsOf.StatusCode);
        Assert.Null(salesAsOf.Headers.Location);
        var salesStock = await sales.GetAsync("/api/v1/inventory/stock");
        Assert.Equal(HttpStatusCode.OK, salesStock.StatusCode);

        // Close 2026-12, move clock to 2027-01, create a new product SP_AFTER_CLOSE
        using var manager = factory.CreateBrowser();
        AuthHttp.AssertHomeRedirect(await AuthHttp.LoginAsync(manager, "QL_TEST"));
        var token = await AuthHttp.ApiTokenAsync(manager);
        var close = await AuthHttp.PostJsonAsync(manager, "/api/v1/accounting-periods/2026/12/status",
            new ChangePeriodStatusRequest { Year = 2026, Month = 12, TargetStatus = "Đã chốt" }, token);
        Assert.Equal(HttpStatusCode.OK, close.StatusCode);

        factory.Database.Clock.Today = new DateOnly(2027, 1, 15);
        factory.Database.Clock.UtcNow = new DateTime(2027, 1, 15, 8, 0, 0, DateTimeKind.Utc);
        var newProduct = await factory.Database.Products().CreateAsync(new CreateProductRequest
        {
            Name = "SP sau chốt kỳ", ProductTypeId = "LSP_TEST", PurchasePrice = 50m
        });
        Assert.True(newProduct.Succeeded, newProduct.Message);

        // Both Manager and Warehouse can read /api/v1/inventory/as-of, and BOTH 2026-12-31 and 2026-12-30 omit post-close product!
        using var warehouse = factory.CreateBrowser();
        AuthHttp.AssertHomeRedirect(await AuthHttp.LoginAsync(warehouse, "KHO_TEST"));
        foreach (var client in new[] { manager, warehouse })
        {
            foreach (var date in new[] { "2026-12-31", "2026-12-30" })
            {
                var response = await client.GetAsync("/api/v1/inventory/as-of?date=" + date);
                Assert.Equal(HttpStatusCode.OK, response.StatusCode);
                var payload = await response.Content.ReadFromJsonAsync<JsonElement>();
                var codes = payload.GetProperty("data").EnumerateArray()
                    .Select(item => item.GetProperty("productCode").GetString()).ToArray();
                Assert.Contains(TestDatabase.ProductCode, codes);
                Assert.DoesNotContain(newProduct.Data!.Code, codes);
            }
        }
    }

    private static async Task<T[]> RunInParallel<T>(int count, Func<int, Task<T>> action)
    {
        var start = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var tasks = Enumerable.Range(0, count).Select(index => Task.Run(async () =>
        {
            await start.Task;
            return await action(index);
        })).ToArray();
        start.SetResult();
        return await Task.WhenAll(tasks);
    }
}
