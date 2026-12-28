using JewelryStore.Tests.TestSupport;
using JewelryStore.Web.Models.DTOs.Common;
using JewelryStore.Web.Models.Entities;
using JewelryStore.Web.Models.Enums;
using JewelryStore.Web.Services.Common;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace JewelryStore.Tests.Services;

public sealed class ServicePaymentIntegrationTests
{
    [SqlServerFact]
    public async Task LaterCollections_PreserveInitialPrepayment_AndStopAtActualBalance()
    {
        await using var f = await TestDatabase.CreateAsync();
        await ServiceTestData.SeedAsync(f);
        var created = await ServiceTestData.Orders(f).CreateAsync(ServiceTestData.OrderRequest(f));
        Assert.True(created.Succeeded, created.Message);
        var code = created.Data!.VoucherId;
        var collected = await ServiceTestData.Payments(f).CollectPaymentAsync(ServiceTestData.PaymentRequest(code, 20m));
        Assert.True(collected.Succeeded, collected.Message);
        Assert.Equal("Thu phần còn lại", collected.Data!.PaymentKind);
        var refreshed = await ServiceTestData.Orders(f).GetByIdAsync(code);
        Assert.Equal(50.01m, refreshed.Data!.TotalPrepaid);
        Assert.Equal(50m, refreshed.Data.InitialRemainingAmount);
        Assert.Equal(70.01m, refreshed.Data.TotalCollected);
        Assert.Equal(30m, refreshed.Data.TotalRemaining);
        Assert.Equal(ServiceErrorCode.Conflict,
            (await ServiceTestData.Payments(f).CollectPaymentAsync(ServiceTestData.PaymentRequest(code, 30.01m))).ErrorCode);
        Assert.True((await ServiceTestData.Payments(f).CollectPaymentAsync(ServiceTestData.PaymentRequest(code, 30m))).Succeeded);
        Assert.Equal(ServiceErrorCode.Conflict,
            (await ServiceTestData.Payments(f).CollectPaymentAsync(ServiceTestData.PaymentRequest(code, .01m))).ErrorCode);
        var db = f.OpenContext();
        Assert.Equal(3, await db.ThuTienDichVus.CountAsync());
        Assert.Equal(100.01m, await db.ThuTienDichVus.SumAsync(x => x.SoTienThu));
        Assert.Equal(50.01m, (await db.CtPhieuDichVus.SingleAsync()).TraTruoc);
        var receipts = await ServiceTestData.Payments(f).GetByServiceVoucherIdAsync(code);
        Assert.Equal(3, receipts.Data!.Count);
    }

    [SqlServerFact]
    public async Task ConcurrentCollections_CannotExceedRemainingAmount_AndDuplicateCodeIsIdempotent()
    {
        await using var f = await TestDatabase.CreateAsync();
        await ServiceTestData.SeedAsync(f);
        var created = await ServiceTestData.Orders(f).CreateAsync(ServiceTestData.OrderRequest(f));
        Assert.True(created.Succeeded, created.Message);
        var code = created.Data!.VoucherId;
        var first = ServiceTestData.Payments(f);
        var second = ServiceTestData.Payments(f);
        var results = await ServiceTestData.Together(
            () => first.CollectPaymentAsync(ServiceTestData.PaymentRequest(code, 40m)),
            () => second.CollectPaymentAsync(ServiceTestData.PaymentRequest(code, 40m)));
        Assert.Single(results, x => x.Succeeded);
        Assert.Equal(ServiceErrorCode.Conflict, Assert.Single(results, x => !x.Succeeded).ErrorCode);
        var repeated = ServiceTestData.PaymentRequest(code, 10m);
        var third = ServiceTestData.Payments(f);
        var fourth = ServiceTestData.Payments(f);
        var duplicate = await ServiceTestData.Together(() => third.CollectPaymentAsync(repeated), () => fourth.CollectPaymentAsync(repeated));
        Assert.Single(duplicate, x => x.Succeeded);
        Assert.Equal(ServiceErrorCode.Conflict, Assert.Single(duplicate, x => !x.Succeeded).ErrorCode);
        var check = f.OpenContext();
        Assert.Equal(3, await check.ThuTienDichVus.CountAsync());
        Assert.Equal(100.01m, await check.ThuTienDichVus.SumAsync(x => x.SoTienThu));
    }

    [SqlServerFact]
    public async Task InvalidPaymentsAndRoles_LeaveOriginalReceiptUntouched()
    {
        await using var f = await TestDatabase.CreateAsync();
        await ServiceTestData.SeedAsync(f);
        var created = await ServiceTestData.Orders(f).CreateAsync(ServiceTestData.OrderRequest(f));
        Assert.True(created.Succeeded, created.Message);
        var code = created.Data!.VoucherId;
        foreach (var amount in new[] { 0m, -1m, .004m, .005m, 50.004m, 50.005m, decimal.MaxValue })
            Assert.Equal(ServiceErrorCode.ValidationError,
                (await ServiceTestData.Payments(f).CollectPaymentAsync(ServiceTestData.PaymentRequest(code, amount))).ErrorCode);
        var invalidMethod = ServiceTestData.PaymentRequest(code, 1m);
        invalidMethod.PaymentMethod = "Khác";
        Assert.Equal(ServiceErrorCode.ValidationError, (await ServiceTestData.Payments(f).CollectPaymentAsync(invalidMethod)).ErrorCode);
        var backdated = ServiceTestData.PaymentRequest(code, 1m);
        backdated.PaymentDate = f.Clock.Today.AddDays(-1);
        Assert.Equal(ServiceErrorCode.ValidationError, (await ServiceTestData.Payments(f).CollectPaymentAsync(backdated)).ErrorCode);
        foreach (var role in new[] { UserRole.Manager, UserRole.WarehouseStaff })
            Assert.Equal(ServiceErrorCode.Forbidden,
                (await ServiceTestData.Payments(f, role).CollectPaymentAsync(ServiceTestData.PaymentRequest(code, 1m))).ErrorCode);
        f.Clock.UtcNow = f.Clock.UtcNow.AddDays(-1);
        f.Clock.Today = f.Clock.Today.AddDays(-1);
        Assert.Equal(ServiceErrorCode.ValidationError,
            (await ServiceTestData.Payments(f).CollectPaymentAsync(ServiceTestData.PaymentRequest(code, 1m))).ErrorCode);
        Assert.Equal(1, await f.OpenContext().ThuTienDichVus.CountAsync());
    }

    [SqlServerFact]
    public async Task InactiveService_RejectsNewOrders_ButExistingOrderCanCollectAndDeliver()
    {
        await using var f = await TestDatabase.CreateAsync();
        await ServiceTestData.SeedAsync(f);
        var created = await ServiceTestData.Orders(f).CreateAsync(ServiceTestData.OrderRequest(f));
        Assert.True(created.Succeeded, created.Message);
        var check = f.OpenContext();
        await check.DichVus.Where(x => x.MaDichVu == ServiceTestData.TypeCode).ExecuteUpdateAsync(set => set.SetProperty(x => x.TinhTrang, "Ngừng hoạt động"));
        Assert.Equal(ServiceErrorCode.ValidationError, (await ServiceTestData.Orders(f).CreateAsync(ServiceTestData.OrderRequest(f))).ErrorCode);
        var code = created.Data!.VoucherId;
        var paid = await ServiceTestData.Payments(f).CollectPaymentAsync(ServiceTestData.PaymentRequest(code, 50m));
        Assert.True(paid.Succeeded, paid.Message);
        var delivered = await ServiceTestData.Orders(f).DeliverLineAsync(code, Assert.Single(created.Data.Lines).LineId, new());
        Assert.True(delivered.Succeeded, delivered.Message);
        Assert.Equal("Hoàn thành", delivered.Data!.ProgressStatus);
        Assert.Equal(0m, delivered.Data.TotalRemaining);
    }

    [SqlServerFact]
    public async Task NextOpenPeriod_CanCollectAndDeliverEarlierOrder_WithoutChangingClosedRevenue()
    {
        await using var f = await TestDatabase.CreateAsync();
        await ServiceTestData.SeedAsync(f);
        var created = await ServiceTestData.Orders(f).CreateAsync(ServiceTestData.OrderRequest(f));
        Assert.True(created.Succeeded, created.Message);
        var code = created.Data!.VoucherId;
        var check = f.OpenContext();
        var period = new KyKeToan
        {
            Nam = 2026, Thang = 12, TrangThai = "Đã chốt", MaNV_Chot = "QL_TEST",
            NgayChot = BackendRules.VietnamNow(f.Clock)
        };
        check.KyKeToans.Add(period);
        await check.SaveChangesAsync();
        check.BaoCaoDoanhThuNgays.Add(new BaoCaoDoanhThuNgay
        {
            MaKy = period.MaKy, Ngay = f.Clock.Today, SoGiaoDichDV = 1, DoanhThuDV = 50.01m,
            SoGiaoDichBan = 0, DoanhThuBan = 0, TongDoanhThuNgay = 50.01m
        });
        await check.SaveChangesAsync();
        Assert.Equal(ServiceErrorCode.Conflict,
            (await ServiceTestData.Payments(f).CollectPaymentAsync(ServiceTestData.PaymentRequest(code, 50m))).ErrorCode);
        Assert.Equal(ServiceErrorCode.Conflict,
            (await ServiceTestData.Orders(f).DeliverLineAsync(code, Assert.Single(created.Data.Lines).LineId, new())).ErrorCode);
        Assert.Equal(ServiceErrorCode.Conflict,
            (await ServiceTestData.Orders(f).CreateAsync(ServiceTestData.OrderRequest(f))).ErrorCode);
        f.Clock.Today = new DateOnly(2027, 1, 2);
        f.Clock.UtcNow = new DateTime(2027, 1, 2, 8, 0, 0, DateTimeKind.Utc);
        var collected = await ServiceTestData.Payments(f).CollectPaymentAsync(ServiceTestData.PaymentRequest(code, 50m));
        Assert.True(collected.Succeeded, collected.Message);
        Assert.Equal(new DateOnly(2027, 1, 2), collected.Data!.PaymentDate);
        var delivered = await ServiceTestData.Orders(f).DeliverLineAsync(code, Assert.Single(created.Data.Lines).LineId, new());
        Assert.True(delivered.Succeeded, delivered.Message);
        Assert.Equal("Hoàn thành", delivered.Data!.ProgressStatus);
        Assert.Equal(0m, delivered.Data.TotalRemaining);
        Assert.Equal(50.01m, (await check.BaoCaoDoanhThuNgays.AsNoTracking().SingleAsync()).DoanhThuDV);
        Assert.Equal(50.01m, (await check.CtPhieuDichVus.AsNoTracking().SingleAsync()).TraTruoc);
        Assert.Equal(created.Data.CreatedAt, delivered.Data.CreatedAt);
    }
}
