using Xunit;
using JewelryStore.Tests.Fakes;
using JewelryStore.Web.Models.DTOs.Services;
using JewelryStore.Web.Services.Implementations;

namespace JewelryStore.Tests;

public sealed class StocktakeAndPeriodTests
{
    private static (
        StocktakeService StocktakeService,
        AccountingPeriodService PeriodService,
        FakeStockLookupProvider StockProvider) CreateSut()
    {
        var stocktakeRepo = new InMemoryStocktakeRepository();
        var stockProvider = new FakeStockLookupProvider();
        var periodRepo = new InMemoryAccountingPeriodRepository();
        var periodService = new AccountingPeriodService(periodRepo, NoopUnitOfWork.Instance);
        var stocktakeService = new StocktakeService(stocktakeRepo, stockProvider, periodService, NoopUnitOfWork.Instance);
        return (stocktakeService, periodService, stockProvider);
    }

    [Fact]
    public async Task CreateStocktake_DiffWithoutReason_FailsPerQD12()
    {
        var (stocktakeService, _, _) = CreateSut();

        var result = await stocktakeService.CreateAsync(TestActors.WarehouseStaff, new CreateStocktakeRequest
        {
            StocktakeDate = new DateOnly(2026, 12, 18),
            Lines =
            [
                new() { ProductId = "SP018", ActualQuantity = 21m, Reason = "" } // System = 22 -> Diff = -1
            ]
        });

        Assert.False(result.Ok);
        Assert.Contains("lý do", result.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task CreateStocktake_DecimalOnIntegerUnit_Fails()
    {
        var (stocktakeService, _, _) = CreateSut();

        var result = await stocktakeService.CreateAsync(TestActors.WarehouseStaff, new CreateStocktakeRequest
        {
            StocktakeDate = new DateOnly(2026, 12, 18),
            Lines =
            [
                new() { ProductId = "SP018", ActualQuantity = 21.5m, Reason = "Lẻ" } // ĐVT: Chiếc (AllowDecimal=false)
            ]
        });

        Assert.False(result.Ok);
        Assert.Contains("nguyên", result.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task CreateAndApproveStocktake_AllowsDecimalOnChi_DoesNotMutateSystemStock()
    {
        var (stocktakeService, _, stockProvider) = CreateSut();

        var created = await stocktakeService.CreateAsync(TestActors.WarehouseStaff, new CreateStocktakeRequest
        {
            StocktakeDate = new DateOnly(2026, 12, 18),
            Note = "Kiểm kê định kỳ giữa tháng",
            Lines =
            [
                new() { ProductId = "SP001", ActualQuantity = 17.25m, Reason = "Hao hụt cân đối" }, // System 17.5
                new() { ProductId = "SP018", ActualQuantity = 22m, Reason = "" }
            ]
        });

        Assert.True(created.Ok);
        Assert.Equal(2, created.Data!.TotalItems);
        Assert.Equal(1, created.Data.DiffCount);
        Assert.Equal(-0.25m, created.Data.Lines[0].Difference);

        var approved = await stocktakeService.ApproveAsync(TestActors.Manager, created.Data.VoucherId);
        Assert.True(approved.Ok);

        // Tồn kho hệ thống không bị tự động thay đổi theo QĐ12
        Assert.Equal(17.5m, stockProvider.Snapshot.First(s => s.ProductId == "SP001").SystemQuantity);
    }

    [Fact]
    public async Task AccountingPeriod_ReopenLockedPeriodRequiresReasonAndPermission()
    {
        var (_, periodService, _) = CreateSut();

        // NV bán hàng không được chốt/khóa kỳ
        var staffAttempt = await periodService.ChangeStatusAsync(TestActors.SalesStaff, new ChangePeriodStatusRequest
        {
            Year = 2026,
            Month = 12,
            TargetStatus = AccountingPeriodStatuses.Closed
        });
        Assert.False(staffAttempt.Ok);

        // Quản lý khóa kỳ
        var lockResult = await periodService.ChangeStatusAsync(TestActors.Manager, new ChangePeriodStatusRequest
        {
            Year = 2026,
            Month = 12,
            TargetStatus = AccountingPeriodStatuses.Locked
        });
        Assert.True(lockResult.Ok);
        Assert.True(await periodService.IsDateLockedAsync(new DateOnly(2026, 12, 18)));

        // Không được đi tắt Đã khóa -> Đã chốt để né bắt buộc lý do
        var lockedToClosed = await periodService.ChangeStatusAsync(TestActors.Manager, new ChangePeriodStatusRequest
        {
            Year = 2026,
            Month = 12,
            TargetStatus = AccountingPeriodStatuses.Closed
        });
        Assert.False(lockedToClosed.Ok);
        Assert.True(await periodService.IsDateLockedAsync(new DateOnly(2026, 12, 18)));

        // Mở lại kỳ đã khóa mà không có lý do -> chặn
        var reopenNoReason = await periodService.ChangeStatusAsync(TestActors.Manager, new ChangePeriodStatusRequest
        {
            Year = 2026,
            Month = 12,
            TargetStatus = AccountingPeriodStatuses.Open,
            Reason = ""
        });
        Assert.False(reopenNoReason.Ok);

        // Mở lại kỳ đã khóa có lý do -> thành công
        var reopenWithReason = await periodService.ChangeStatusAsync(TestActors.Manager, new ChangePeriodStatusRequest
        {
            Year = 2026,
            Month = 12,
            TargetStatus = AccountingPeriodStatuses.Open,
            Reason = "Điều chỉnh sót phiếu dịch vụ ngày 18/12"
        });
        Assert.True(reopenWithReason.Ok);
        Assert.False(await periodService.IsDateLockedAsync(new DateOnly(2026, 12, 18)));
    }
}
