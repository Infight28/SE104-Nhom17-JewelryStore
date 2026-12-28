using JewelryStore.Tests.TestSupport;
using JewelryStore.Web.Data;
using JewelryStore.Web.Models.DTOs.Common;
using JewelryStore.Web.Models.DTOs.Services;
using JewelryStore.Web.Models.Enums;
using JewelryStore.Web.Services.Common;
using JewelryStore.Web.Services.Implementations;
using JewelryStore.Web.Services.Sales;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace JewelryStore.Tests.Services;

public sealed class WriteConflictRollbackIntegrationTests
{
    [SqlServerFact]
    public async Task Sale_wrapped_deadlock_returns_conflict_and_rolls_back_saved_receipt()
    {
        await using var fixture = await TestDatabase.CreateAsync();
        await fixture.ReceiveAsync(3m, 100m);
        await using var db = new FailAfterSaveContext(fixture.ConnectionString);
        var sale = new SaleService(db, new PeriodLockChecker(db), fixture.Actor(UserRole.SalesStaff), fixture.Clock);

        var result = await sale.CreateAsync(AccountingPeriodIntegrationTests.Sale());

        Assert.Equal(ServiceErrorCode.Conflict, result.ErrorCode);
        Assert.Empty(db.ChangeTracker.Entries());
        var check = fixture.OpenContext();
        Assert.Equal(0, await check.PhieuBanHangs.CountAsync());
        Assert.Equal(0, await check.CtPhieuBanHangs.CountAsync());
        Assert.Equal(3m, (await check.SanPhams.SingleAsync(x => x.MaSP == TestDatabase.ProductCode)).SoLuongTon);
    }

    [SqlServerFact]
    public async Task Period_wrapped_deadlock_returns_conflict_and_rolls_back_saved_snapshots()
    {
        await using var fixture = await TestDatabase.CreateAsync();
        await fixture.ReceiveAsync(3m, 100m);
        Assert.True((await fixture.Sales().CreateAsync(AccountingPeriodIntegrationTests.Sale())).Succeeded);
        await using var db = new FailAfterSaveContext(fixture.ConnectionString);
        var periods = new AccountingPeriodService(db, fixture.Actor(UserRole.Manager), fixture.Clock);

        var result = await periods.ChangeStatusAsync(new() { Year = 2026, Month = 12, TargetStatus = "Đã chốt" });

        Assert.Equal(ServiceErrorCode.Conflict, result.ErrorCode);
        Assert.Empty(db.ChangeTracker.Entries());
        var check = fixture.OpenContext();
        Assert.Equal(0, await check.KyKeToans.CountAsync());
        Assert.Equal(0, await check.BaoCaoTonKhoThangs.CountAsync());
        Assert.Equal(0, await check.BaoCaoDoanhThuNgays.CountAsync());
        Assert.Equal(1, await check.PhieuBanHangs.CountAsync());
        Assert.Equal(2m, (await check.SanPhams.SingleAsync(x => x.MaSP == TestDatabase.ProductCode)).SoLuongTon);
    }

    [SqlServerFact]
    public async Task Stocktake_wrapped_deadlock_returns_conflict_and_rolls_back_saved_receipt()
    {
        await using var fixture = await TestDatabase.CreateAsync();
        await fixture.ReceiveAsync(3m, 100m);
        await using var db = new FailAfterSaveContext(fixture.ConnectionString);
        var stocktakes = new StocktakeService(db, new PeriodLockChecker(db), fixture.Actor(UserRole.WarehouseStaff), fixture.Clock);

        var result = await stocktakes.CreateAsync(new CreateStocktakeRequest
        {
            VoucherCode = ValidationHelpers.CreateVoucherCode("KK"),
            Lines = [new() { ProductId = TestDatabase.ProductCode, ActualQuantity = 3m }]
        });

        Assert.Equal(ServiceErrorCode.Conflict, result.ErrorCode);
        Assert.Empty(db.ChangeTracker.Entries());
        var check = fixture.OpenContext();
        Assert.Equal(0, await check.PhieuKiemKes.CountAsync());
        Assert.Equal(0, await check.CtPhieuKiemKes.CountAsync());
    }

    [SqlServerFact]
    public async Task ServiceCatalog_settings_wrapped_deadlock_returns_conflict_and_rolls_back()
    {
        await using var fixture = await TestDatabase.CreateAsync();
        await using var db = new FailAfterSaveContext(fixture.ConnectionString);
        var catalog = new ServiceCatalogService(db, fixture.Actor(UserRole.Manager), fixture.Clock);

        var result = await catalog.UpdateSettingsAsync(new UpdateServiceSettingsRequest
        {
            MinimumPrepaymentRatio = 0.70m,
            Note = "Kiểm tra rollback khi xung đột ghi"
        });

        Assert.Equal(ServiceErrorCode.Conflict, result.ErrorCode);
        Assert.Empty(db.ChangeTracker.Entries());
        var check = fixture.OpenContext();
        Assert.Equal(0.5m, await check.ThamSos.AsNoTracking().Where(x => x.MaThamSo == 1).Select(x => x.TiLeTraTruoc).SingleAsync());
        Assert.Empty(await check.NhatKyThayDoiQuyDinhs.AsNoTracking().ToListAsync());
    }

    // Real SQL writes run first, then this test-only fault is injected before the service commits.
    // This checks transaction rollback and exception translation, not SQL Server deadlock detection.
    private sealed class FailAfterSaveContext(string connection) : ApplicationDbContext(
        new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlServer(connection).Options)
    {
        public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            await base.SaveChangesAsync(cancellationToken);
            throw SqlExceptionTestData.Wrapped(1205);
        }
    }
}
