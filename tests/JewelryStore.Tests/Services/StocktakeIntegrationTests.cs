using JewelryStore.Tests.TestSupport;
using JewelryStore.Web.Models.DTOs.Common;
using JewelryStore.Web.Models.DTOs.Services;
using JewelryStore.Web.Models.Entities;
using JewelryStore.Web.Models.Enums;
using JewelryStore.Web.Services.Common;
using JewelryStore.Web.Services.Implementations;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace JewelryStore.Tests.Services;

public sealed class StocktakeIntegrationTests
{
    private static StocktakeService Service(TestDatabase f, UserRole role = UserRole.WarehouseStaff, string? user = null)
    {
        var db = f.OpenContext();
        return new(db, new PeriodLockChecker(db), f.Actor(role, user), f.Clock);
    }

    private static CreateStocktakeRequest Request(decimal actual = 0m, string? reason = null, string? product = null) => new()
    {
        VoucherCode = ValidationHelpers.CreateVoucherCode("KK"),
        Lines = [new() { ProductId = product ?? TestDatabase.ProductCode, ActualQuantity = actual, Reason = reason }]
    };

    [SqlServerFact]
    public async Task CreateAndConfirm_PreserveSnapshot_AndNeverAdjustStock()
    {
        await using var f = await TestDatabase.CreateAsync();
        await f.ReceiveAsync(10m);
        var request = Request(9m, "Thiếu một chiếc khi đối chiếu");
        var created = await Service(f).CreateAsync(request);
        Assert.True(created.Succeeded, created.Message);
        Assert.Equal("Chờ xác nhận", created.Data!.ConfirmationStatus);
        var line = Assert.Single(created.Data.Lines);
        Assert.Equal(10m, line.SystemQuantity);
        Assert.Equal(9m, line.ActualQuantity);
        Assert.Equal(-1m, line.Difference);
        Assert.Equal(10m, (await f.OpenContext().SanPhams.SingleAsync(x => x.MaSP == TestDatabase.ProductCode)).SoLuongTon);

        await f.ReceiveAsync(2m);
        var confirmed = await Service(f, UserRole.Manager).ConfirmAsync(request.VoucherCode);
        Assert.True(confirmed.Succeeded, confirmed.Message);
        Assert.Equal("Đã xác nhận", confirmed.Data!.ConfirmationStatus);
        Assert.Equal("QL_TEST", confirmed.Data.ConfirmedBy);
        Assert.Equal(BackendRules.VietnamNow(f.Clock), confirmed.Data.ConfirmedAt);
        Assert.Equal(10m, Assert.Single(confirmed.Data.Lines).SystemQuantity);
        Assert.Equal(12m, (await f.OpenContext().SanPhams.SingleAsync(x => x.MaSP == TestDatabase.ProductCode)).SoLuongTon);
        Assert.Equal(ServiceErrorCode.Conflict, (await Service(f, UserRole.Manager).ConfirmAsync(request.VoucherCode)).ErrorCode);
        Assert.Equal(ServiceErrorCode.Conflict, (await Service(f).CreateAsync(request)).ErrorCode);
        Assert.Equal(1, await f.OpenContext().PhieuKiemKes.CountAsync());
        Assert.Equal(1, await f.OpenContext().CtPhieuKiemKes.CountAsync());
    }

    [SqlServerFact]
    public async Task InvalidQuantitiesReasonsAndDuplicateProducts_LeaveNoPartialVoucher()
    {
        await using var f = await TestDatabase.CreateAsync();
        var duplicate = Request();
        duplicate.Lines.Add(new() { ProductId = TestDatabase.ProductCode, ActualQuantity = 0m });
        var requests = new[] { Request(-1m, "Lỗi"), Request(.5m, "Lẻ chiếc"),
            Request(.0001m, "Quá độ chính xác", TestDatabase.DecimalProductCode), Request(1m, " \t\r\n"), duplicate };
        foreach (var request in requests)
            Assert.Equal(ServiceErrorCode.ValidationError, (await Service(f).CreateAsync(request)).ErrorCode);
        var check = f.OpenContext();
        Assert.Equal(0, await check.PhieuKiemKes.CountAsync());
        Assert.Equal(0, await check.CtPhieuKiemKes.CountAsync());
        Assert.All(await check.SanPhams.ToListAsync(), x => Assert.Equal(0m, x.SoLuongTon));
        var zero = await Service(f).CreateAsync(Request());
        Assert.True(zero.Succeeded, zero.Message);
        Assert.Null(Assert.Single(zero.Data!.Lines).Reason);
        var fractional = await Service(f).CreateAsync(Request(.125m, "Cân thực tế", TestDatabase.DecimalProductCode));
        Assert.True(fractional.Succeeded, fractional.Message);
        Assert.Equal(.125m, Assert.Single(fractional.Data!.Lines).Difference);
    }

    [SqlServerFact]
    public async Task DatesAndRoleBoundaries_AreCheckedAgainstCurrentDatabaseUser()
    {
        await using var f = await TestDatabase.CreateAsync();
        foreach (var day in new[] { f.Clock.Today.AddDays(-1), f.Clock.Today.AddDays(1) })
        {
            var request = Request(); request.StocktakeDate = day;
            Assert.Equal(ServiceErrorCode.ValidationError, (await Service(f).CreateAsync(request)).ErrorCode);
        }
        Assert.Equal(ServiceErrorCode.Forbidden, (await Service(f, UserRole.Manager).CreateAsync(Request())).ErrorCode);
        Assert.Equal(ServiceErrorCode.Forbidden, (await Service(f, UserRole.SalesStaff).CreateAsync(Request())).ErrorCode);
        var requestOk = Request();
        Assert.True((await Service(f).CreateAsync(requestOk)).Succeeded);
        Assert.Equal(ServiceErrorCode.Forbidden, (await Service(f).ConfirmAsync(requestOk.VoucherCode)).ErrorCode);

        // Người kiểm kê đổi sang vai trò quản lý vẫn không được tự xác nhận.
        await f.OpenContext().NguoiDungs.Where(x => x.MaNV == "KHO_TEST").ExecuteUpdateAsync(s => s.SetProperty(x => x.VaiTro, "QuanLy"));
        Assert.Equal(ServiceErrorCode.Forbidden, (await Service(f, UserRole.Manager, "KHO_TEST").ConfirmAsync(requestOk.VoucherCode)).ErrorCode);
        Assert.Equal(ServiceErrorCode.Forbidden, (await Service(f).CreateAsync(Request())).ErrorCode);
        Assert.Equal("Chờ xác nhận", (await f.OpenContext().PhieuKiemKes.SingleAsync()).TrangThaiXacNhan);
    }

    [SqlServerFact]
    public async Task ClosedPeriod_BlocksNewCountAndConfirmation()
    {
        await using var f = await TestDatabase.CreateAsync();
        var request = Request();
        Assert.True((await Service(f).CreateAsync(request)).Succeeded);
        // Service không còn chốt kỳ có phiếu chờ; ghi thẳng để giả lập dữ liệu đã chốt từ trước.
        var db = f.OpenContext();
        db.KyKeToans.Add(new KyKeToan { Nam = 2026, Thang = 12, TrangThai = "Đã chốt", MaNV_Chot = "QL_TEST", NgayChot = BackendRules.VietnamNow(f.Clock) });
        await db.SaveChangesAsync();
        Assert.Equal(ServiceErrorCode.Conflict, (await Service(f).CreateAsync(Request())).ErrorCode);
        Assert.Equal(ServiceErrorCode.Conflict, (await Service(f, UserRole.Manager).ConfirmAsync(request.VoucherCode)).ErrorCode);
        Assert.Equal("Chờ xác nhận", (await f.OpenContext().PhieuKiemKes.SingleAsync()).TrangThaiXacNhan);
        Assert.Equal(1, await f.OpenContext().PhieuKiemKes.CountAsync());
    }

    [SqlServerFact]
    public async Task PendingCount_BlocksPeriodCloseUntilConfirmed()
    {
        await using var f = await TestDatabase.CreateAsync();
        f.Clock.Today = new(2026, 11, 30);
        f.Clock.UtcNow = new(2026, 11, 30, 8, 0, 0, DateTimeKind.Utc);
        var request = Request();
        Assert.True((await Service(f).CreateAsync(request)).Succeeded);
        f.Clock.Today = new(2026, 12, 1);
        f.Clock.UtcNow = new(2026, 12, 1, 8, 0, 0, DateTimeKind.Utc);
        foreach (var month in new[] { 11, 12 })
        {
            var blocked = await AccountingPeriodIntegrationTests.Periods(f)
                .ChangeStatusAsync(new() { Year = 2026, Month = month, TargetStatus = "Đã chốt" });
            Assert.Equal(ServiceErrorCode.Conflict, blocked.ErrorCode);
            Assert.Contains(request.VoucherCode, blocked.Message);
        }
        Assert.Equal(0, await f.OpenContext().KyKeToans.CountAsync());

        var confirmed = await Service(f, UserRole.Manager).ConfirmAsync(request.VoucherCode);
        Assert.True(confirmed.Succeeded, confirmed.Message);
        var closed = await AccountingPeriodIntegrationTests.Periods(f)
            .ChangeStatusAsync(new() { Year = 2026, Month = 11, TargetStatus = "Đã chốt" });
        Assert.True(closed.Succeeded, closed.Message);
    }

    [SqlServerFact]
    public async Task ConcurrentConfirm_RecordsExactlyOneConfirmation()
    {
        await using var f = await TestDatabase.CreateAsync();
        var request = Request();
        Assert.True((await Service(f).CreateAsync(request)).Succeeded);
        var first = Service(f, UserRole.Manager);
        var second = Service(f, UserRole.Manager);
        var results = await Task.WhenAll(first.ConfirmAsync(request.VoucherCode), second.ConfirmAsync(request.VoucherCode));
        Assert.Single(results, x => x.Succeeded);
        Assert.Equal(ServiceErrorCode.Conflict, Assert.Single(results, x => !x.Succeeded).ErrorCode);
        var saved = await f.OpenContext().PhieuKiemKes.SingleAsync();
        Assert.Equal("Đã xác nhận", saved.TrangThaiXacNhan);
        Assert.Equal("QL_TEST", saved.MaNV_XacNhan);
        Assert.Equal(1, await f.OpenContext().CtPhieuKiemKes.CountAsync());
    }

    [SqlServerFact]
    public async Task SearchDateRange_ExcludesMidnightOfFollowingDay()
    {
        await using var f = await TestDatabase.CreateAsync();
        f.Clock.Today = new(2026, 12, 20);
        f.Clock.UtcNow = new(2026, 12, 20, 16, 59, 59, DateTimeKind.Utc);
        var beforeMidnight = Request();
        Assert.True((await Service(f).CreateAsync(beforeMidnight)).Succeeded);
        f.Clock.Today = new(2026, 12, 21);
        f.Clock.UtcNow = f.Clock.UtcNow.AddSeconds(1);
        Assert.True((await Service(f).CreateAsync(Request())).Succeeded);
        var filtered = await Service(f).SearchAsync(new() { FromDate = new(2026, 12, 20), ToDate = new(2026, 12, 20) });
        Assert.True(filtered.Succeeded, filtered.Message);
        Assert.Equal(beforeMidnight.VoucherCode, Assert.Single(filtered.Data!).VoucherCode);
        var max = await Service(f).SearchAsync(new() { ToDate = DateOnly.MaxValue });
        Assert.True(max.Succeeded, max.Message);
        Assert.Equal(2, max.Data!.Count);
    }
}
