using System.Globalization;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using JewelryStore.Tests.Auth;
using JewelryStore.Tests.TestSupport;
using JewelryStore.Web.Controllers;
using JewelryStore.Web.Models.DTOs.Common;
using JewelryStore.Web.Models.DTOs.Services;
using JewelryStore.Web.Models.DTOs.Transactions;
using JewelryStore.Web.Models.Entities;
using JewelryStore.Web.Models.Enums;
using JewelryStore.Web.Models.ViewModels;
using JewelryStore.Web.Services.Common;
using JewelryStore.Web.Services.Contracts;
using JewelryStore.Web.Services.Implementations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace JewelryStore.Tests.Services;

public sealed class ServicesReportsBugFixRegressionTests
{
    private const string ServiceCode = "DV_REG_TEST";

    [SqlServerFact]
    public async Task Edge03_ConcurrentSaleAndReverseOrderStocktake_NeverThrowsUnhandledDeadlock()
    {
        await using var fixture = await TestDatabase.CreateAsync();
        await fixture.ReceiveAsync(50m, 100m, TestDatabase.ProductCode);
        await fixture.ReceiveAsync(50m, 100m, TestDatabase.DecimalProductCode);

        const int workersPerSide = 3;
        const int rounds = 8;

        for (var round = 0; round < rounds; round++)
        {
            var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

            var saleTasks = Enumerable.Range(0, workersPerSide).Select(_ => Task.Run(async () =>
            {
                await gate.Task;
                return await fixture.Sales().CreateAsync(new CreateSaleReceiptRequest
                {
                    VoucherCode = ValidationHelpers.CreateVoucherCode("PB"),
                    CustomerName = "Khách song song",
                    PaymentMethod = PaymentMethod.Cash,
                    ReceivedAmount = 500m,
                    Lines =
                    [
                        new() { ProductId = TestDatabase.ProductCode, Quantity = 1m },
                        new() { ProductId = TestDatabase.DecimalProductCode, Quantity = 1m }
                    ]
                });
            })).ToArray();

            var stocktakeTasks = Enumerable.Range(0, workersPerSide).Select(_ => Task.Run(async () =>
            {
                await gate.Task;
                var db = fixture.OpenContext();
                var service = new StocktakeService(db, new PeriodLockChecker(db), fixture.Actor(UserRole.WarehouseStaff), fixture.Clock);
                return await service.CreateAsync(new CreateStocktakeRequest
                {
                    VoucherCode = ValidationHelpers.CreateVoucherCode("KK"),
                    Lines =
                    [
                        new() { ProductId = TestDatabase.DecimalProductCode, ActualQuantity = 0m, Reason = "Kiểm kê song song" },
                        new() { ProductId = TestDatabase.ProductCode, ActualQuantity = 0m, Reason = "Kiểm kê song song" }
                    ]
                });
            })).ToArray();

            gate.SetResult();
            var saleResults = await Task.WhenAll(saleTasks);
            var stocktakeResults = await Task.WhenAll(stocktakeTasks);

            Assert.All(saleResults, r => Assert.True(r.Succeeded || r.ErrorCode == ServiceErrorCode.Conflict, r.Message));
            Assert.All(stocktakeResults, r => Assert.True(r.Succeeded || r.ErrorCode == ServiceErrorCode.Conflict, r.Message));
        }

        var check = fixture.OpenContext();
        var committedSales = await check.PhieuBanHangs.CountAsync();
        Assert.True(committedSales > 0);
        Assert.Equal(50m - committedSales, (await check.SanPhams.AsNoTracking().SingleAsync(x => x.MaSP == TestDatabase.ProductCode)).SoLuongTon);
        Assert.Equal(50m - committedSales, (await check.SanPhams.AsNoTracking().SingleAsync(x => x.MaSP == TestDatabase.DecimalProductCode)).SoLuongTon);
        Assert.True(await check.PhieuKiemKes.CountAsync() > 0);
    }

    [SqlServerFact]
    public async Task Edge06_RevertServiceLine_RequiresActiveSalesStaffEvenIfStaleFlagExistsInDb()
    {
        await using var factory = await AuthWebFactory.CreateAsync();
        await SeedServiceAsync(factory.Database, 0.50m);

        var db = factory.Database.OpenContext();
        // Force stale CoQuyenChuyenNguoc = true onto non-sales roles directly in DB to verify defense in depth.
        await db.NguoiDungs.Where(x => x.MaNV == "KHO_TEST" || x.MaNV == "QL_TEST")
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.CoQuyenChuyenNguoc, true));

        var orderService = new ServiceOrderService(db, new PeriodLockChecker(db), factory.Database.Actor(UserRole.SalesStaff), factory.Database.Clock);
        var created = await orderService.CreateAsync(new CreateServiceOrderRequest
        {
            VoucherCode = "DV_EDGE06",
            InitialPaymentCode = "TD_EDGE06",
            CustomerName = "Khách phân quyền",
            CustomerPhone = "0901234567",
            PaymentMethod = "Tiền mặt",
            Lines = [new() { ServiceTypeId = ServiceCode, Quantity = 1, ExtraCost = 0m, PrepaidAmount = 50_000m, DeliveryDate = factory.Database.Clock.Today }]
        });
        Assert.True(created.Succeeded, created.Message);
        var lineId = Assert.Single(created.Data!.Lines).LineId;
        Assert.True((await orderService.DeliverLineAsync("DV_EDGE06", lineId, new())).Succeeded);

        // Service layer rejects WarehouseStaff and Manager even when DB flag is true.
        foreach (var (role, userId) in new[] { (UserRole.WarehouseStaff, "KHO_TEST"), (UserRole.Manager, "QL_TEST") })
        {
            var svcDb = factory.Database.OpenContext();
            var svc = new ServiceOrderService(svcDb, new PeriodLockChecker(svcDb), factory.Database.Actor(role, userId), factory.Database.Clock);
            var blocked = await svc.RevertLineStatusAsync("DV_EDGE06", lineId, new() { Reason = "Thử vượt quyền" });
            Assert.Equal(ServiceErrorCode.Forbidden, blocked.ErrorCode);
        }

        // MVC Details hides the revert form and MVC/API POST revert return Forbidden/AccessDenied for non-sales roles.
        foreach (var account in new[] { "KHO_TEST", "QL_TEST" })
        {
            using var client = await LoginAsync(factory, account);
            var detailsHtml = WebUtility.HtmlDecode(await client.GetStringAsync("/service-vouchers/DV_EDGE06/details"));
            Assert.DoesNotContain("Chuyển về Chưa giao</button>", detailsHtml);

            var mvcRevert = await AuthHttp.PostFormAsync(client, $"/service-vouchers/DV_EDGE06/lines/{lineId}/revert",
                new Dictionary<string, string> { ["reason"] = "Thử vượt quyền" }, "/Account/ChangePassword");
            AssertDenied(mvcRevert);

            var apiToken = await AuthHttp.ApiTokenAsync(client);
            var apiRevert = await AuthHttp.PostJsonAsync(client, $"/api/v1/service-orders/DV_EDGE06/lines/{lineId}/revert",
                new RevertServiceLineRequest { Reason = "Thử vượt quyền" }, apiToken);
            Assert.Equal(HttpStatusCode.Forbidden, apiRevert.StatusCode);
        }

        Assert.Equal("Đã giao", await factory.Database.OpenContext().CtPhieuDichVus.AsNoTracking()
            .Where(x => x.MaChiTiet == lineId).Select(x => x.TinhTrang).SingleAsync());

        // Active SalesStaff with CoQuyenChuyenNguoc = true is allowed.
        await db.NguoiDungs.Where(x => x.MaNV == "BAN_TEST")
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.CoQuyenChuyenNguoc, true));
        using var sales = await LoginAsync(factory, "BAN_TEST");
        var salesDetails = WebUtility.HtmlDecode(await sales.GetStringAsync("/service-vouchers/DV_EDGE06/details"));
        Assert.Contains("Chuyển về Chưa giao</button>", salesDetails);
        AuthHttp.AssertRedirect(await AuthHttp.PostFormAsync(sales, $"/service-vouchers/DV_EDGE06/lines/{lineId}/revert",
            new Dictionary<string, string> { ["reason"] = "Bán hàng chuyển ngược hợp lệ" }, "/service-vouchers/DV_EDGE06/details"));
        Assert.Equal("Chưa giao", await factory.Database.OpenContext().CtPhieuDichVus.AsNoTracking()
            .Where(x => x.MaChiTiet == lineId).Select(x => x.TinhTrang).SingleAsync());
    }

    [SqlServerFact]
    public async Task Edge09_CrLfAtMaxLength_IsNormalizedAndAcceptedAcrossServicesStocktakesAndSettings()
    {
        await using var factory = await AuthWebFactory.CreateAsync();
        await SeedServiceAsync(factory.Database, 0.50m);
        await factory.Database.ReceiveAsync(5m, 100m);
        var db = factory.Database.OpenContext();
        await db.NguoiDungs.Where(x => x.MaNV == "BAN_TEST")
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.CoQuyenChuyenNguoc, true));

        var crlf500 = new string('A', 486) + "\r\n\r\n\r\n\r\n" + new string('B', 10); // 504 wire -> 500 normalized
        var crlf501 = crlf500 + "X"; // 501 normalized -> must fail
        var crlf255 = new string('C', 241) + "\r\n\r\n\r\n\r\n" + new string('D', 10); // 259 wire -> 255 normalized
        var crlf256 = crlf255 + "X"; // 256 normalized -> must fail
        Assert.Equal(504, crlf500.Length);
        Assert.Equal(259, crlf255.Length);

        var today = factory.Database.Clock.Today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        // 1. Service MVC: Create (500), Collect (255), Deliver (500), Revert (500) + API Payment (255)
        using var sales = await LoginAsync(factory, "BAN_TEST");
        var createFields = new Dictionary<string, string>
        {
            ["Input.VoucherCode"] = "DV_CRLF_UI",
            ["Input.InitialPaymentCode"] = "TD_CRLF_INIT",
            ["Input.VoucherDate"] = today,
            ["Input.CustomerName"] = "Khách CRLF",
            ["Input.CustomerPhone"] = "0901234567",
            ["Input.PaymentMethod"] = "Tiền mặt",
            ["Input.Lines[0].ServiceTypeId"] = ServiceCode,
            ["Input.Lines[0].ExtraCost"] = "0",
            ["Input.Lines[0].Quantity"] = "1",
            ["Input.Lines[0].PrepaidAmount"] = "50000",
            ["Input.Lines[0].DeliveryDate"] = today,
            ["Input.Lines[0].ItemDescription"] = "  " + crlf500 + "  ",
            ["Input.Lines[0].IntakeCondition"] = crlf500,
            ["Input.Lines[0].Note"] = crlf500
        };
        AuthHttp.AssertRedirect(await AuthHttp.PostFormAsync(sales, "/service-vouchers/create", createFields, "/service-vouchers/create"));
        var line = await factory.Database.OpenContext().CtPhieuDichVus.AsNoTracking().SingleAsync(x => x.SoPhieuDV == "DV_CRLF_UI");
        Assert.Equal(500, line.MoTaMonDo!.Length);
        Assert.DoesNotContain("\r", line.MoTaMonDo);
        Assert.Equal(500, line.TinhTrangTiepNhan!.Length);
        Assert.DoesNotContain("\r", line.TinhTrangTiepNhan);
        Assert.Equal(500, line.GhiChu!.Length);
        Assert.DoesNotContain("\r", line.GhiChu);

        // Over-limit 501 on Create must fail cleanly.
        createFields["Input.VoucherCode"] = "DV_CRLF_OVER";
        createFields["Input.InitialPaymentCode"] = "TD_CRLF_OVER";
        createFields["Input.Lines[0].Note"] = crlf501;
        var createOver = await AuthHttp.PostFormAsync(sales, "/service-vouchers/create", createFields, "/service-vouchers/create");
        Assert.Contains("500", await AuthHttp.FormErrorAsync(createOver));

        // MVC Collect with 255 normalized CRLF note succeeds; 256 fails.
        var collectFields = new Dictionary<string, string>
        {
            ["Payment.PaymentCode"] = "TD_CRLF_MVC",
            ["Payment.PaymentDate"] = today,
            ["Payment.Amount"] = "10000",
            ["Payment.PaymentMethod"] = "Tiền mặt",
            ["Payment.Note"] = " " + crlf255 + " "
        };
        AuthHttp.AssertRedirect(await AuthHttp.PostFormAsync(sales, "/service-vouchers/DV_CRLF_UI/collect", collectFields, "/service-vouchers/DV_CRLF_UI/details"));
        var mvcReceipt = await factory.Database.OpenContext().ThuTienDichVus.AsNoTracking().SingleAsync(x => x.MaPhieuThuDV == "TD_CRLF_MVC");
        Assert.Equal(255, mvcReceipt.GhiChu!.Length);
        Assert.DoesNotContain("\r", mvcReceipt.GhiChu);

        collectFields["Payment.PaymentCode"] = "TD_CRLF_OVER";
        collectFields["Payment.Note"] = crlf256;
        var collectOver = await AuthHttp.PostFormAsync(sales, "/service-vouchers/DV_CRLF_UI/collect", collectFields, "/service-vouchers/DV_CRLF_UI/details");
        Assert.Contains("255", await AuthHttp.FormErrorAsync(collectOver));

        // API Collect Payment with 255 normalized CRLF note succeeds.
        var salesToken = await AuthHttp.ApiTokenAsync(sales);
        var apiPay = await AuthHttp.PostJsonAsync(sales, "/api/v1/service-orders/DV_CRLF_UI/payments", new CollectServicePaymentRequest
        {
            PaymentCode = "TD_CRLF_API",
            ServiceVoucherId = "DV_CRLF_UI",
            Amount = 10_000m,
            PaymentMethod = "Chuyển khoản",
            Note = crlf255
        }, salesToken);
        Assert.Equal(HttpStatusCode.Created, apiPay.StatusCode);
        var apiReceipt = await factory.Database.OpenContext().ThuTienDichVus.AsNoTracking().SingleAsync(x => x.MaPhieuThuDV == "TD_CRLF_API");
        Assert.Equal(255, apiReceipt.GhiChu!.Length);
        Assert.DoesNotContain("\r", apiReceipt.GhiChu);

        // MVC Deliver & Revert with 500 normalized CRLF strings succeed and persist normalized LF.
        // Notes are appended, so the line note is cleared first to leave room for a full-length one.
        await factory.Database.OpenContext().CtPhieuDichVus.Where(x => x.MaChiTiet == line.MaChiTiet)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.GhiChu, (string?)null));
        AuthHttp.AssertRedirect(await AuthHttp.PostFormAsync(sales, $"/service-vouchers/DV_CRLF_UI/lines/{line.MaChiTiet}/deliver",
            new Dictionary<string, string> { ["note"] = crlf500 }, "/service-vouchers/DV_CRLF_UI/details"));
        var deliveredLine = await factory.Database.OpenContext().CtPhieuDichVus.AsNoTracking().SingleAsync(x => x.MaChiTiet == line.MaChiTiet);
        Assert.Equal("Đã giao", deliveredLine.TinhTrang);
        Assert.Equal(500, deliveredLine.GhiChu!.Length);
        Assert.DoesNotContain("\r", deliveredLine.GhiChu);

        await factory.Database.OpenContext().CtPhieuDichVus.Where(x => x.MaChiTiet == line.MaChiTiet)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.GhiChu, (string?)null));
        AuthHttp.AssertRedirect(await AuthHttp.PostFormAsync(sales, $"/service-vouchers/DV_CRLF_UI/lines/{line.MaChiTiet}/revert",
            new Dictionary<string, string> { ["reason"] = crlf500, ["note"] = crlf500 }, "/service-vouchers/DV_CRLF_UI/details"));
        var revertedHistory = await factory.Database.OpenContext().LichSuTinhTrangs.AsNoTracking()
            .Where(x => x.MaChiTiet == line.MaChiTiet && x.TinhTrangMoi == "Chưa giao").SingleAsync();
        Assert.Equal(500, revertedHistory.LyDo!.Length);
        Assert.DoesNotContain("\r", revertedHistory.LyDo);

        // 2. Stocktake MVC & API with 255 normalized CRLF note & reason succeed.
        using var kho = await LoginAsync(factory, "KHO_TEST");
        var stocktakeFields = new Dictionary<string, string>
        {
            ["Input.VoucherCode"] = "KK_CRLF_MVC",
            ["Input.StocktakeDate"] = today,
            ["Input.Note"] = crlf255,
            ["Input.Lines[0].ProductId"] = TestDatabase.ProductCode,
            ["Input.Lines[0].ActualQuantity"] = "4",
            ["Input.Lines[0].Reason"] = crlf255
        };
        AuthHttp.AssertRedirect(await AuthHttp.PostFormAsync(kho, "/stocktakes/create", stocktakeFields, "/stocktakes/create"));
        var kkMvc = await factory.Database.OpenContext().PhieuKiemKes.AsNoTracking()
            .Include(x => x.ChiTiets).SingleAsync(x => x.SoPhieuKK == "KK_CRLF_MVC");
        Assert.Equal(255, kkMvc.GhiChu!.Length);
        Assert.DoesNotContain("\r", kkMvc.GhiChu);
        Assert.Equal(255, Assert.Single(kkMvc.ChiTiets).LyDoChenhLech!.Length);
        Assert.DoesNotContain("\r", Assert.Single(kkMvc.ChiTiets).LyDoChenhLech!);

        var khoToken = await AuthHttp.ApiTokenAsync(kho);
        var kkApi = await AuthHttp.PostJsonAsync(kho, "/api/v1/stocktakes", new CreateStocktakeRequest
        {
            VoucherCode = "KK_CRLF_API",
            Note = crlf255,
            Lines = [new() { ProductId = TestDatabase.ProductCode, ActualQuantity = 4m, Reason = crlf255 }]
        }, khoToken);
        Assert.Equal(HttpStatusCode.Created, kkApi.StatusCode);
        var kkApiSaved = await factory.Database.OpenContext().PhieuKiemKes.AsNoTracking()
            .Include(x => x.ChiTiets).SingleAsync(x => x.SoPhieuKK == "KK_CRLF_API");
        Assert.Equal(255, kkApiSaved.GhiChu!.Length);
        Assert.DoesNotContain("\r", kkApiSaved.GhiChu);

        // 3. Settings MVC with 255 normalized CRLF note succeeds; 256 fails.
        using var manager = await LoginAsync(factory, "QL_TEST");
        AuthHttp.AssertRedirect(await AuthHttp.PostFormAsync(manager, "/settings",
            new Dictionary<string, string> { ["percent"] = "60", ["note"] = crlf255 }, "/settings"));
        var audit = await factory.Database.OpenContext().NhatKyThayDoiQuyDinhs.AsNoTracking()
            .SingleAsync(x => x.LoaiQuyDinh == "TiLeTraTruoc");
        Assert.Equal("THAMSO:1", audit.MaDoiTuong);
        Assert.Equal(255, audit.GhiChu!.Length);
        Assert.DoesNotContain("\r", audit.GhiChu);

        var settingsOver = await AuthHttp.PostFormAsync(manager, "/settings",
            new Dictionary<string, string> { ["percent"] = "65", ["note"] = crlf256 }, "/settings");
        Assert.Contains("255", await AuthHttp.FormErrorAsync(settingsOver));
    }

    [SqlServerFact]
    public async Task Probe01_ServiceCatalogOrderAndPayment_RejectSubCentInputsAndPreserveComputedRounding()
    {
        await using var fixture = await TestDatabase.CreateAsync();
        await SeedServiceAsync(fixture, 0.50m, price: 100.01m);

        var catalog = new ServiceCatalogService(fixture.OpenContext(), fixture.Actor(UserRole.Manager), fixture.Clock);
        Assert.Equal(ServiceErrorCode.ValidationError,
            (await catalog.CreateAsync(new() { Code = "DV_SUB1", Name = "Lẻ xu", BasicPrice = 100.004m })).ErrorCode);
        Assert.Equal(ServiceErrorCode.ValidationError,
            (await catalog.UpdateAsync(ServiceCode, new() { Name = "Lẻ xu", BasicPrice = 100.005m, IsActive = true })).ErrorCode);
        Assert.True((await catalog.CreateAsync(new() { Code = "DV_EXACT", Name = "Chẵn xu", BasicPrice = 100.000m })).Succeeded);

        var db = fixture.OpenContext();
        var orders = new ServiceOrderService(db, new PeriodLockChecker(db), fixture.Actor(UserRole.SalesStaff), fixture.Clock);
        foreach (var (extra, prepaid) in new[] { (100.004m, 100.01m), (0.005m, 50.01m), (0m, 50.014m), (0m, 50.015m) })
        {
            var rejected = await orders.CreateAsync(new CreateServiceOrderRequest
            {
                VoucherCode = ValidationHelpers.CreateVoucherCode("DV"),
                InitialPaymentCode = ValidationHelpers.CreateVoucherCode("TD"),
                CustomerName = "Khách lẻ xu",
                CustomerPhone = "0901234567",
                PaymentMethod = "Tiền mặt",
                Lines = [new() { ServiceTypeId = ServiceCode, Quantity = 1, ExtraCost = extra, PrepaidAmount = prepaid, DeliveryDate = fixture.Clock.Today }]
            });
            Assert.Equal(ServiceErrorCode.ValidationError, rejected.ErrorCode);
        }

        // Valid order with calculated MinPrepaid ceiling rounding (0.5 * 100.01 = 50.005 -> 50.01).
        var validCode = ValidationHelpers.CreateVoucherCode("DV");
        var validOrder = await orders.CreateAsync(new CreateServiceOrderRequest
        {
            VoucherCode = validCode,
            InitialPaymentCode = ValidationHelpers.CreateVoucherCode("TD"),
            CustomerName = "Khách hợp lệ",
            CustomerPhone = "0901234567",
            PaymentMethod = "Tiền mặt",
            Lines = [new() { ServiceTypeId = ServiceCode, Quantity = 1, ExtraCost = 0.000m, PrepaidAmount = 50.010m, DeliveryDate = fixture.Clock.Today }]
        });
        Assert.True(validOrder.Succeeded, validOrder.Message);

        var payDb = fixture.OpenContext();
        var payments = new ServicePaymentService(payDb, new PeriodLockChecker(payDb), fixture.Actor(UserRole.SalesStaff), fixture.Clock);
        foreach (var badAmount in new[] { 50.004m, 0.005m, 10.001m })
        {
            var badPay = await payments.CollectPaymentAsync(new CollectServicePaymentRequest
            {
                PaymentCode = ValidationHelpers.CreateVoucherCode("TD"),
                ServiceVoucherId = validCode,
                Amount = badAmount,
                PaymentMethod = "Tiền mặt"
            });
            Assert.Equal(ServiceErrorCode.ValidationError, badPay.ErrorCode);
        }
        var okPay = await payments.CollectPaymentAsync(new CollectServicePaymentRequest
        {
            PaymentCode = ValidationHelpers.CreateVoucherCode("TD"),
            ServiceVoucherId = validCode,
            Amount = 10.000m,
            PaymentMethod = "Tiền mặt"
        });
        Assert.True(okPay.Succeeded, okPay.Message);
        Assert.Equal(10.00m, okPay.Data!.Amount);
    }

    [SqlServerFact]
    public async Task Probe02_SaveSettingsController_HandlesWrappedWriteConflictWithoutHttp500()
    {
        await using var fixture = await TestDatabase.CreateAsync();
        var db = fixture.OpenContext();
        var controller = new ReportPagesController(
            db,
            fixture.Actor(UserRole.Manager),
            new AccountingPeriodService(db, fixture.Actor(UserRole.Manager), fixture.Clock),
            new ConflictThrowingCatalogService(),
            fixture.Clock,
            NullLogger<ReportPagesController>.Instance);

        var actionResult = await controller.SaveSettings("60", "Ghi chú thử", CancellationToken.None);

        var view = Assert.IsType<ViewResult>(actionResult);
        Assert.Equal("Settings", view.ViewName);
        var model = Assert.IsType<ServiceRulePage>(view.Model);
        Assert.True(model.HasSettings);
        Assert.False(controller.ModelState.IsValid);
        var errors = controller.ModelState.Values.SelectMany(x => x.Errors).Select(x => x.ErrorMessage).ToArray();
        Assert.Contains(errors, e => e.Contains("đang được cập nhật", StringComparison.Ordinal));
    }

    [SqlServerFact]
    public async Task Edge12_ServiceAndStocktakeListPages_ReturnVietnameseDateErrorsAndPreserveValidDate()
    {
        await using var factory = await AuthWebFactory.CreateAsync();
        using var sales = await LoginAsync(factory, "BAN_TEST");
        using var kho = await LoginAsync(factory, "KHO_TEST");

        // Services Index: both dates invalid -> clean Vietnamese errors, zero English binding messages.
        var svcBothBad = await sales.GetAsync("/service-vouchers?FromDate=not-a-date&ToDate=2026-02-30");
        var svcBothErrors = await AuthHttp.FormErrorAsync(svcBothBad);
        Assert.Contains("Từ ngày không hợp lệ.", svcBothErrors);
        Assert.Contains("Đến ngày không hợp lệ.", svcBothErrors);
        Assert.DoesNotContain("is not valid for", svcBothErrors, StringComparison.OrdinalIgnoreCase);

        // Services StatusBoard: valid FromDate preserved while invalid ToDate shows Vietnamese error.
        var svcPartial = await sales.GetAsync("/service-vouchers/status?FromDate=2026-12-20&ToDate=2026-02-30");
        var svcPartialHtml = WebUtility.HtmlDecode(await svcPartial.Content.ReadAsStringAsync());
        Assert.Contains("Đến ngày không hợp lệ.", svcPartialHtml);
        Assert.DoesNotContain("is not valid for", svcPartialHtml, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("name=\"FromDate\" min=\"2000-01-01\" max=\"2100-12-31\" value=\"2026-12-20\"", svcPartialHtml);

        // Stocktakes Index: both invalid -> Vietnamese errors, zero English.
        var kkBothBad = await kho.GetAsync("/stocktakes?fromDate=invalid-date&toDate=2026-02-30");
        var kkBothErrors = await AuthHttp.FormErrorAsync(kkBothBad);
        Assert.Contains("Từ ngày không hợp lệ.", kkBothErrors);
        Assert.Contains("Đến ngày không hợp lệ.", kkBothErrors);
        Assert.DoesNotContain("is not valid for", kkBothErrors, StringComparison.OrdinalIgnoreCase);

        // Stocktakes Index: valid fromDate preserved while invalid toDate shows Vietnamese error.
        var kkPartial = await kho.GetAsync("/stocktakes?fromDate=2026-12-20&toDate=bad");
        var kkPartialHtml = WebUtility.HtmlDecode(await kkPartial.Content.ReadAsStringAsync());
        Assert.Contains("Đến ngày không hợp lệ.", kkPartialHtml);
        Assert.DoesNotContain("is not valid for", kkPartialHtml, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("value=\"2026-12-20\"", kkPartialHtml);
    }

    [SqlServerFact]
    public async Task Edge13_FullEmployeeNamesAndStocktakeClosedPeriodNotice_RenderCorrectly()
    {
        await using var factory = await AuthWebFactory.CreateAsync();
        await SeedServiceAsync(factory.Database, 0.50m);
        await factory.Database.ReceiveAsync(10m, 100m);

        using var kho = await LoginAsync(factory, "KHO_TEST");
        using var manager = await LoginAsync(factory, "QL_TEST");
        using var sales = await LoginAsync(factory, "BAN_TEST");
        var today = factory.Database.Clock.Today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        // 1. Confirmed stocktake shows "Họ tên (Mã NV)" on Index and Details.
        AuthHttp.AssertRedirect(await AuthHttp.PostFormAsync(kho, "/stocktakes/create", new Dictionary<string, string>
        {
            ["Input.VoucherCode"] = "KK_NAME_CONFIRMED",
            ["Input.StocktakeDate"] = today,
            ["Input.Lines[0].ProductId"] = TestDatabase.ProductCode,
            ["Input.Lines[0].ActualQuantity"] = "10"
        }, "/stocktakes/create"));
        AuthHttp.AssertRedirect(await AuthHttp.PostFormAsync(manager, "/stocktakes/KK_NAME_CONFIRMED/confirm",
            new Dictionary<string, string>(), "/stocktakes/KK_NAME_CONFIRMED/details"));

        var kkIndexHtml = WebUtility.HtmlDecode(await manager.GetStringAsync("/stocktakes"));
        Assert.Contains("HTTP KHO_TEST (KHO_TEST)", kkIndexHtml);
        Assert.Contains("HTTP QL_TEST (QL_TEST)", kkIndexHtml);

        var kkDetailsHtml = WebUtility.HtmlDecode(await manager.GetStringAsync("/stocktakes/KK_NAME_CONFIRMED/details"));
        Assert.Contains("HTTP KHO_TEST (KHO_TEST)", kkDetailsHtml);
        Assert.Contains("HTTP QL_TEST (QL_TEST)", kkDetailsHtml);
        Assert.DoesNotContain("không thể xác nhận phiếu kiểm kê này", kkDetailsHtml);

        // 2. Service status history displays "Họ tên (Mã NV)".
        var svcDb = factory.Database.OpenContext();
        var orders = new ServiceOrderService(svcDb, new PeriodLockChecker(svcDb), factory.Database.Actor(UserRole.SalesStaff), factory.Database.Clock);
        var created = await orders.CreateAsync(new CreateServiceOrderRequest
        {
            VoucherCode = "DV_NAME_HIST",
            InitialPaymentCode = "TD_NAME_HIST",
            CustomerName = "Khách lịch sử",
            CustomerPhone = "0901234567",
            PaymentMethod = "Tiền mặt",
            Lines = [new() { ServiceTypeId = ServiceCode, Quantity = 1, ExtraCost = 0m, PrepaidAmount = 50_000m, DeliveryDate = factory.Database.Clock.Today }]
        });
        Assert.True(created.Succeeded, created.Message);
        var lineId = Assert.Single(created.Data!.Lines).LineId;
        Assert.True((await orders.DeliverLineAsync("DV_NAME_HIST", lineId, new())).Succeeded);

        var svcDetailsHtml = WebUtility.HtmlDecode(await sales.GetStringAsync("/service-vouchers/DV_NAME_HIST/details"));
        Assert.Contains("<td>HTTP BAN_TEST (BAN_TEST)</td>", svcDetailsHtml);

        // 3. Pending stocktake in closed period displays explicit Vietnamese closed-period notice; Period page shows "Họ tên (Mã NV)".
        AuthHttp.AssertRedirect(await AuthHttp.PostFormAsync(kho, "/stocktakes/create", new Dictionary<string, string>
        {
            ["Input.VoucherCode"] = "KK_PENDING_CLOSED",
            ["Input.StocktakeDate"] = today,
            ["Input.Lines[0].ProductId"] = TestDatabase.ProductCode,
            ["Input.Lines[0].ActualQuantity"] = "10"
        }, "/stocktakes/create"));
        var db = factory.Database.OpenContext();
        db.KyKeToans.Add(new KyKeToan
        {
            Nam = 2026,
            Thang = 12,
            TrangThai = "Đã chốt",
            MaNV_Chot = "QL_TEST",
            NgayChot = BackendRules.VietnamNow(factory.Database.Clock)
        });
        await db.SaveChangesAsync();

        var blockedKkHtml = WebUtility.HtmlDecode(await manager.GetStringAsync("/stocktakes/KK_PENDING_CLOSED/details"));
        Assert.DoesNotContain("Xác nhận kiểm kê</button>", blockedKkHtml);
        Assert.Contains("Kỳ kế toán của phiếu hoặc kỳ hiện tại đã chốt hoặc khóa nên không thể xác nhận phiếu kiểm kê này.", blockedKkHtml);

        var periodHtml = WebUtility.HtmlDecode(await manager.GetStringAsync("/reports/period?yearMonth=2026-12"));
        Assert.Contains("HTTP QL_TEST (QL_TEST)", periodHtml);
    }

    [SqlServerFact]
    public async Task New03_ServiceOrderAndPaymentApi_RejectOmittedRequiredFieldsAndAcceptExplicitZeroValues()
    {
        await using var factory = await AuthWebFactory.CreateAsync();
        await SeedServiceAsync(factory.Database, 0m);
        using var sales = await LoginAsync(factory, "BAN_TEST");
        var today = factory.Database.Clock.Today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        var omittedOrderBodies = new[]
        {
            // Missing quantity, extraCost, prepaidAmount, paymentMethod
            $$"""{"voucherCode":"DV_OMIT_ALL","customerName":"A","customerPhone":"0901234567","lines":[{"serviceTypeId":"{{ServiceCode}}","deliveryDate":"{{today}}"}]}""",
            // Missing quantity
            $$"""{"voucherCode":"DV_OMIT_QTY","customerName":"A","customerPhone":"0901234567","paymentMethod":"Tiền mặt","lines":[{"serviceTypeId":"{{ServiceCode}}","extraCost":0,"prepaidAmount":0,"deliveryDate":"{{today}}"}]}""",
            // Missing extraCost
            $$"""{"voucherCode":"DV_OMIT_EXTRA","customerName":"A","customerPhone":"0901234567","paymentMethod":"Tiền mặt","lines":[{"serviceTypeId":"{{ServiceCode}}","quantity":1,"prepaidAmount":0,"deliveryDate":"{{today}}"}]}""",
            // Missing prepaidAmount
            $$"""{"voucherCode":"DV_OMIT_PRE","customerName":"A","customerPhone":"0901234567","paymentMethod":"Tiền mặt","lines":[{"serviceTypeId":"{{ServiceCode}}","quantity":1,"extraCost":0,"deliveryDate":"{{today}}"}]}""",
            // Missing paymentMethod
            $$"""{"voucherCode":"DV_OMIT_PAY","customerName":"A","customerPhone":"0901234567","lines":[{"serviceTypeId":"{{ServiceCode}}","quantity":1,"extraCost":0,"prepaidAmount":0,"deliveryDate":"{{today}}"}]}"""
        };

        foreach (var body in omittedOrderBodies)
        {
            var (status, text) = await SendJsonAsync(sales, HttpMethod.Post, "/api/v1/service-orders", body);
            Assert.Equal(HttpStatusCode.BadRequest, status);
            var json = JsonDocument.Parse(text).RootElement;
            Assert.False(json.GetProperty("succeeded").GetBoolean());
            Assert.StartsWith("Dữ liệu gửi lên", json.GetProperty("message").GetString());
        }

        // Explicit zero values with TiLeTraTruoc = 0 succeed.
        var validOrderBody = $$"""{"voucherCode":"DV_EXPLICIT_OK","customerName":"A","customerPhone":"0901234567","paymentMethod":"Tiền mặt","lines":[{"serviceTypeId":"{{ServiceCode}}","quantity":1,"extraCost":0,"prepaidAmount":0,"deliveryDate":"{{today}}"}]}""";
        var (createdStatus, _) = await SendJsonAsync(sales, HttpMethod.Post, "/api/v1/service-orders", validOrderBody);
        Assert.Equal(HttpStatusCode.Created, createdStatus);

        // Payment API rejects omitted paymentMethod or omitted amount.
        foreach (var badPayBody in new[]
        {
            """{"paymentCode":"TD_OMIT_METHOD","amount":50000}""",
            """{"paymentCode":"TD_OMIT_AMT","paymentMethod":"Tiền mặt"}"""
        })
        {
            var (status, text) = await SendJsonAsync(sales, HttpMethod.Post, "/api/v1/service-orders/DV_EXPLICIT_OK/payments", badPayBody);
            Assert.Equal(HttpStatusCode.BadRequest, status);
            Assert.False(JsonDocument.Parse(text).RootElement.GetProperty("succeeded").GetBoolean());
        }

        // Explicit paymentMethod + amount succeeds.
        var (paidStatus, _) = await SendJsonAsync(sales, HttpMethod.Post, "/api/v1/service-orders/DV_EXPLICIT_OK/payments",
            """{"paymentCode":"TD_EXPLICIT_OK","amount":50000,"paymentMethod":"Chuyển khoản"}""");
        Assert.Equal(HttpStatusCode.Created, paidStatus);
    }

    [SqlServerFact]
    public async Task ReportPages_InvalidYearMonth_RendersEmptyMonthInputWithoutEchoingBadValue()
    {
        await using var factory = await AuthWebFactory.CreateAsync();
        using var manager = await LoginAsync(factory, "QL_TEST");

        foreach (var route in new[] { "/reports/revenue", "/reports/period" })
        {
            var badResponse = await manager.GetAsync(route + "?yearMonth=bad");
            Assert.Equal(HttpStatusCode.OK, badResponse.StatusCode);
            var badHtml = await badResponse.Content.ReadAsStringAsync();
            var badInput = Regex.Match(badHtml, @"<input\b[^>]*\bid=""year-month""[^>]*>", RegexOptions.IgnoreCase);
            Assert.True(badInput.Success, route);
            var badValue = Regex.Match(badInput.Value, @"\bvalue=""([^""]*)""", RegexOptions.IgnoreCase);
            Assert.True(!badValue.Success || badValue.Groups[1].Value.Length == 0, badInput.Value);
            Assert.DoesNotContain("value=\"bad\"", badInput.Value);

            var validResponse = await manager.GetAsync(route + "?yearMonth=2026-12");
            Assert.Equal(HttpStatusCode.OK, validResponse.StatusCode);
            var validHtml = await validResponse.Content.ReadAsStringAsync();
            var validInput = Regex.Match(validHtml, @"<input\b[^>]*\bid=""year-month""[^>]*>", RegexOptions.IgnoreCase);
            Assert.True(validInput.Success, route);
            Assert.Contains("value=\"2026-12\"", validInput.Value);
        }
    }

    private static async Task SeedServiceAsync(TestDatabase database, decimal ratio, decimal price = 100_000m)
    {
        var db = database.OpenContext();
        if (!await db.DichVus.AnyAsync(x => x.MaDichVu == ServiceCode))
            db.DichVus.Add(new DichVu { MaDichVu = ServiceCode, TenDichVu = "Dịch vụ kiểm thử", DonGiaCoBan = price, TinhTrang = "Đang hoạt động" });
        await db.SaveChangesAsync();
        await db.ThamSos.Where(x => x.MaThamSo == 1).ExecuteUpdateAsync(s => s.SetProperty(x => x.TiLeTraTruoc, ratio));
    }

    private static async Task<HttpClient> LoginAsync(AuthWebFactory factory, string username)
    {
        var client = factory.CreateBrowser();
        AuthHttp.AssertHomeRedirect(await AuthHttp.LoginAsync(client, username));
        return client;
    }

    private static async Task<(HttpStatusCode Status, string Body)> SendJsonAsync(HttpClient client, HttpMethod method, string path, string json)
    {
        using var request = new HttpRequestMessage(method, path);
        request.Content = new StringContent(json, Encoding.UTF8, "application/json");
        request.Headers.Add("X-CSRF-TOKEN", await AuthHttp.ApiTokenAsync(client));
        var response = await client.SendAsync(request);
        return (response.StatusCode, await response.Content.ReadAsStringAsync());
    }

    private static void AssertDenied(HttpResponseMessage response)
    {
        Assert.True(
            response.StatusCode == HttpStatusCode.Forbidden ||
            (response.StatusCode == HttpStatusCode.Redirect &&
             (response.Headers.Location?.OriginalString.Contains("AccessDenied", StringComparison.OrdinalIgnoreCase) ?? false)),
            $"Expected access denied, got {response.StatusCode}.");
    }

    private sealed class ConflictThrowingCatalogService : IServiceCatalogService
    {
        public Task<ServiceResult<IReadOnlyList<ServiceTypeDto>>> SearchAsync(ServiceTypeFilterRequest? filter = null, CancellationToken ct = default) =>
            Task.FromResult(ServiceResult<IReadOnlyList<ServiceTypeDto>>.Ok([]));
        public Task<ServiceResult<ServiceTypeDto>> GetByIdAsync(string id, CancellationToken ct = default) =>
            Task.FromResult(ServiceResult<ServiceTypeDto>.NotFound("Không tìm thấy."));
        public Task<ServiceResult<ServiceTypeDto>> CreateAsync(CreateServiceTypeRequest request, CancellationToken ct = default) =>
            throw SqlExceptionTestData.Wrapped(1205);
        public Task<ServiceResult<ServiceTypeDto>> UpdateAsync(string id, UpdateServiceTypeRequest request, CancellationToken ct = default) =>
            throw SqlExceptionTestData.Wrapped(1205);
        public Task<ServiceResult> DeleteAsync(string id, CancellationToken ct = default) =>
            throw SqlExceptionTestData.Wrapped(1205);
        public Task<ServiceResult<ServiceSettingsDto>> GetSettingsAsync(CancellationToken ct = default) =>
            Task.FromResult(ServiceResult<ServiceSettingsDto>.Ok(new ServiceSettingsDto(0.5m)));
        public Task<ServiceResult<ServiceSettingsDto>> UpdateSettingsAsync(UpdateServiceSettingsRequest request, CancellationToken ct = default) =>
            throw SqlExceptionTestData.Wrapped(1205);
    }
}
