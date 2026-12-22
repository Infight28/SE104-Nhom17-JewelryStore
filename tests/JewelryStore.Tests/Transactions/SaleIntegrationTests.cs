using JewelryStore.Tests.TestSupport;
using JewelryStore.Web.Models.DTOs.Common;
using JewelryStore.Web.Models.DTOs.Transactions;
using JewelryStore.Web.Models.Entities;
using JewelryStore.Web.Models.Enums;
using JewelryStore.Web.Services.Common;
using JewelryStore.Web.Services.Inventory;
using JewelryStore.Web.Services.Reports;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace JewelryStore.Tests.Transactions;

public sealed class SaleIntegrationTests
{
    private static CreateSaleReceiptRequest Request(decimal quantity = 1m, string? product = null, string? code = null) => new()
    {
        VoucherCode = code ?? ValidationHelpers.CreateVoucherCode("PB"), CustomerName = "Khách thử",
        PaymentMethod = PaymentMethod.Cash, ReceivedAmount = 1_000m,
        Lines = [new() { ProductId = product ?? TestDatabase.ProductCode, Quantity = quantity }]
    };

    private static async Task<ServiceResult<SaleReceiptDto>[]> InParallel(
        Func<Task<ServiceResult<SaleReceiptDto>>> first, Func<Task<ServiceResult<SaleReceiptDto>>> second)
    {
        var start = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var a = Task.Run(async () => { await start.Task; return await first(); });
        var b = Task.Run(async () => { await start.Task; return await second(); });
        start.SetResult();
        return await Task.WhenAll(a, b);
    }

    [SqlServerFact]
    public async Task Save_PaysAndDecreasesStock_ReportsImmediately_AndKeepsHistoricalPrice()
    {
        await using var f = await TestDatabase.CreateAsync();
        await f.ReceiveAsync(5m);
        var request = Request(2m);
        request.ReceivedAmount = 250m;
        var result = await f.Sales().CreateAsync(request);
        Assert.True(result.Succeeded, result.Message);
        Assert.Equal(220.02m, result.Data!.TotalAmount);
        Assert.Equal(29.98m, result.Data.ChangeAmount);
        Assert.Equal(110.01m, Assert.Single(result.Data.Lines).UnitPrice);

        var check = f.OpenContext();
        Assert.Equal(3m, (await check.SanPhams.AsNoTracking().SingleAsync(x => x.MaSP == TestDatabase.ProductCode)).SoLuongTon);
        var saved = await check.PhieuBanHangs.AsNoTracking().SingleAsync();
        Assert.Equal(BackendRules.VietnamNow(f.Clock), saved.NgayLap);
        Assert.Equal("Tiền mặt", saved.PhuongThucThanhToan);
        var reports = new SalesInventoryReportService(f.OpenContext(), f.Actor(UserRole.Manager), f.Clock);
        var revenue = await reports.GetMonthlySalesRevenueReportAsync("2026-12");
        Assert.True(revenue.Succeeded, revenue.Message);
        Assert.Equal(1, revenue.Data!.SalesReceiptCount);
        Assert.Equal(220.02m, revenue.Data.TotalSalesRevenue);
        var inventory = await reports.GetMonthlyInventoryReportAsync("2026-12");
        var stock = Assert.Single(inventory.Data!.Rows.Where(x => x.ProductCode == TestDatabase.ProductCode));
        Assert.Equal(0m, stock.OpeningQuantity);
        Assert.Equal(5m, stock.PurchasedQuantity);
        Assert.Equal(2m, stock.SoldQuantity);
        Assert.Equal(3m, stock.ClosingQuantity);

        await f.ReceiveAsync(1m, 200m);
        var history = await f.Sales().GetByIdAsync(request.VoucherCode);
        Assert.Equal(220.02m, history.Data!.TotalAmount);
        Assert.Equal(110.01m, Assert.Single(history.Data.Lines).UnitPrice);
    }

    [SqlServerFact]
    public async Task SameVoucherCode_ConcurrentAndRepeatedRequests_HaveOneStockEffect()
    {
        await using var f = await TestDatabase.CreateAsync();
        await f.ReceiveAsync(4m);
        var request = Request(2m);
        var first = f.Sales();
        var second = f.Sales();
        var results = await InParallel(() => first.CreateAsync(request), () => second.CreateAsync(request));
        Assert.Single(results.Where(x => x.Succeeded));
        Assert.Equal(ServiceErrorCode.Conflict, Assert.Single(results.Where(x => !x.Succeeded)).ErrorCode);
        var repeated = await f.Sales().CreateAsync(request);
        Assert.Equal(ServiceErrorCode.Conflict, repeated.ErrorCode);
        var check = f.OpenContext();
        Assert.Equal(1, await check.PhieuBanHangs.CountAsync());
        Assert.Equal(1, await check.CtPhieuBanHangs.CountAsync());
        Assert.Equal(2m, (await check.SanPhams.AsNoTracking().SingleAsync(x => x.MaSP == TestDatabase.ProductCode)).SoLuongTon);
    }

    [SqlServerFact]
    public async Task ConcurrentSales_LastItem_CannotOversell()
    {
        await using var f = await TestDatabase.CreateAsync();
        await f.ReceiveAsync(1m);
        var first = f.Sales();
        var second = f.Sales();
        var results = await InParallel(() => first.CreateAsync(Request()), () => second.CreateAsync(Request()));
        Assert.Single(results.Where(x => x.Succeeded));
        Assert.Equal(ServiceErrorCode.Conflict, Assert.Single(results.Where(x => !x.Succeeded)).ErrorCode);
        var check = f.OpenContext();
        Assert.Equal(1, await check.PhieuBanHangs.CountAsync());
        Assert.Equal(0m, (await check.SanPhams.AsNoTracking().SingleAsync(x => x.MaSP == TestDatabase.ProductCode)).SoLuongTon);
    }

    [SqlServerFact]
    public async Task Quantities_RespectUnitAndPrecision_AndAggregateRepeatedProducts()
    {
        await using var f = await TestDatabase.CreateAsync();
        await f.ReceiveAsync(5m);
        await f.ReceiveAsync(5m, product: TestDatabase.DecimalProductCode);
        Assert.Equal(ServiceErrorCode.ValidationError, (await f.Sales().CreateAsync(Request(1.5m))).ErrorCode);
        Assert.Equal(ServiceErrorCode.ValidationError,
            (await f.Sales().CreateAsync(Request(1.0001m, TestDatabase.DecimalProductCode))).ErrorCode);
        var splitFraction = Request(.5m);
        splitFraction.Lines.Add(new() { ProductId = TestDatabase.ProductCode, Quantity = .5m });
        Assert.Equal(ServiceErrorCode.ValidationError, (await f.Sales().CreateAsync(splitFraction)).ErrorCode);

        var shortage = Request(3m);
        shortage.Lines.Add(new() { ProductId = TestDatabase.ProductCode, Quantity = 3m });
        Assert.Equal(ServiceErrorCode.Conflict, (await f.Sales().CreateAsync(shortage)).ErrorCode);
        var aggregate = Request(2m);
        aggregate.Lines.Add(new() { ProductId = TestDatabase.ProductCode, Quantity = 1m });
        var aggregateResult = await f.Sales().CreateAsync(aggregate);
        Assert.True(aggregateResult.Succeeded, aggregateResult.Message);
        Assert.Equal(2, aggregateResult.Data!.Lines.Count);
        Assert.Equal(2m, aggregateResult.Data.Lines[0].Quantity);
        Assert.Equal(1m, aggregateResult.Data.Lines[1].Quantity);
        Assert.Equal(3m, aggregateResult.Data.Lines.Sum(x => x.Quantity));

        var fractionalResult = await f.Sales().CreateAsync(Request(1.250m, TestDatabase.DecimalProductCode));
        Assert.True(fractionalResult.Succeeded, fractionalResult.Message);
        Assert.Equal(137.51m, fractionalResult.Data!.TotalAmount);

        // Giá bán 0.01: từng dòng 0.5 phải làm tròn 0.005 lên 0.01, tổng phiếu là 0.02.
        await f.ReceiveAsync(1m, .01m, TestDatabase.DecimalProductCode);
        var roundedLines = Request(.5m, TestDatabase.DecimalProductCode);
        roundedLines.Lines.Add(new() { ProductId = TestDatabase.DecimalProductCode, Quantity = .5m });
        roundedLines.PaymentMethod = PaymentMethod.BankTransfer;
        roundedLines.ReceivedAmount = .02m;
        var roundedResult = await f.Sales().CreateAsync(roundedLines);
        Assert.True(roundedResult.Succeeded, roundedResult.Message);
        Assert.Equal(.02m, roundedResult.Data!.TotalAmount);
        Assert.Equal(2, roundedResult.Data.Lines.Count);
        Assert.All(roundedResult.Data.Lines, line => Assert.Equal(.01m, line.LineTotal));
        var check = f.OpenContext();
        var storedLines = await check.CtPhieuBanHangs.AsNoTracking()
            .Where(x => x.SoPhieuBan == roundedLines.VoucherCode).OrderBy(x => x.SoDong).ToListAsync();
        Assert.Equal(new[] { 1, 2 }, storedLines.Select(x => x.SoDong).ToArray());
        Assert.All(storedLines, line => Assert.Equal(.5m, line.SoLuong));
        Assert.Equal(2m, (await check.SanPhams.AsNoTracking().SingleAsync(x => x.MaSP == TestDatabase.ProductCode)).SoLuongTon);
        Assert.Equal(3.750m, (await check.SanPhams.AsNoTracking().SingleAsync(x => x.MaSP == TestDatabase.DecimalProductCode)).SoLuongTon);
    }

    [SqlServerFact]
    public async Task InvalidPaymentOrShortSecondProduct_DoesNotWritePartialReceiptOrStock()
    {
        await using var f = await TestDatabase.CreateAsync();
        await f.ReceiveAsync(2m);
        var invalidMethod = Request();
        invalidMethod.PaymentMethod = (PaymentMethod)99;
        Assert.Equal(ServiceErrorCode.ValidationError, (await f.Sales().CreateAsync(invalidMethod)).ErrorCode);
        var underpaid = Request();
        underpaid.ReceivedAmount = 100m;
        Assert.Equal(ServiceErrorCode.ValidationError, (await f.Sales().CreateAsync(underpaid)).ErrorCode);
        var transfer = Request();
        transfer.PaymentMethod = PaymentMethod.BankTransfer;
        Assert.Equal(ServiceErrorCode.ValidationError, (await f.Sales().CreateAsync(transfer)).ErrorCode);
        var twoProducts = Request();
        twoProducts.Lines.Add(new() { ProductId = TestDatabase.DecimalProductCode, Quantity = 1m });
        Assert.Equal(ServiceErrorCode.Conflict, (await f.Sales().CreateAsync(twoProducts)).ErrorCode);
        var check = f.OpenContext();
        Assert.Equal(0, await check.PhieuBanHangs.CountAsync());
        Assert.Equal(0, await check.CtPhieuBanHangs.CountAsync());
        Assert.Equal(2m, (await check.SanPhams.AsNoTracking().SingleAsync(x => x.MaSP == TestDatabase.ProductCode)).SoLuongTon);
        transfer.ReceivedAmount = 110.01m;
        var accepted = await f.Sales().CreateAsync(transfer);
        Assert.True(accepted.Succeeded, accepted.Message);
        Assert.Equal(0m, accepted.Data!.ChangeAmount);
    }

    [SqlServerFact]
    public async Task ClosedAndLockedPeriods_BlockSalesWithoutChangingStock()
    {
        await using var f = await TestDatabase.CreateAsync();
        await f.ReceiveAsync(2m);
        var check = f.OpenContext();
        var period = new KyKeToan
        {
            Nam = 2026, Thang = 12, TrangThai = "Đã chốt", MaNV_Chot = "QL_TEST",
            NgayChot = BackendRules.VietnamNow(f.Clock)
        };
        check.KyKeToans.Add(period);
        await check.SaveChangesAsync();
        Assert.Equal(ServiceErrorCode.Conflict, (await f.Sales().CreateAsync(Request())).ErrorCode);
        period.TrangThai = "Đã khóa";
        period.NgayKhoa = period.NgayChot;
        await check.SaveChangesAsync();
        Assert.Equal(ServiceErrorCode.Conflict, (await f.Sales().CreateAsync(Request())).ErrorCode);
        Assert.Equal(0, await check.PhieuBanHangs.CountAsync());
        Assert.Equal(2m, (await check.SanPhams.AsNoTracking().SingleAsync(x => x.MaSP == TestDatabase.ProductCode)).SoLuongTon);
    }

    [SqlServerFact]
    public async Task ClosedReports_ReadFixedRows_AndNextPeriodStartsFromFixedClosing()
    {
        await using var f = await TestDatabase.CreateAsync();
        var db = f.OpenContext();
        var period = new KyKeToan
        {
            Nam = 2026, Thang = 11, TrangThai = "Đã chốt", MaNV_Chot = "QL_TEST",
            NgayChot = new DateTime(2026, 12, 1)
        };
        db.KyKeToans.Add(period);
        await db.SaveChangesAsync();
        // Fixture của một kỳ đã chốt: báo cáo phải dùng các dòng cố định này.
        db.BaoCaoTonKhoThangs.Add(new BaoCaoTonKhoThang
        {
            MaKy = period.MaKy, MaSP = TestDatabase.ProductCode,
            TonDau = 0m, SoLuongMua = 10m, SoLuongBan = 4m, TonCuoi = 6m
        });
        db.BaoCaoDoanhThuNgays.Add(new BaoCaoDoanhThuNgay
        {
            MaKy = period.MaKy, Ngay = new DateOnly(2026, 11, 30),
            SoGiaoDichBan = 2, DoanhThuBan = 440.04m, SoGiaoDichDV = 0,
            DoanhThuDV = 0m, TongDoanhThuNgay = 440.04m
        });
        await db.SaveChangesAsync();
        var reports = new SalesInventoryReportService(f.OpenContext(), f.Actor(UserRole.Manager), f.Clock);
        var inventory = await reports.GetMonthlyInventoryReportAsync("2026-11");
        Assert.True(inventory.Succeeded, inventory.Message);
        Assert.True(inventory.Data!.IsSnapshot);
        Assert.Equal(6m, Assert.Single(inventory.Data.Rows).ClosingQuantity);
        var revenue = await reports.GetMonthlySalesRevenueReportAsync("2026-11");
        Assert.True(revenue.Data!.IsSnapshot);
        Assert.Equal(2, revenue.Data.SalesReceiptCount);
        Assert.Equal(440.04m, revenue.Data.TotalSalesRevenue);
        var next = await reports.GetMonthlyInventoryReportAsync("2026-12");
        Assert.Equal(6m, Assert.Single(next.Data!.Rows.Where(x => x.ProductCode == TestDatabase.ProductCode)).OpeningQuantity);
        var asOf = await new InventoryService(f.OpenContext(), f.Clock)
            .GetStockAsOfDateAsync(new DateOnly(2026, 11, 30), TestDatabase.ProductCode);
        Assert.Equal(6m, Assert.Single(asOf.Data!).StockQuantity);
    }
}
