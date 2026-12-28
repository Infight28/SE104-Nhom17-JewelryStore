using JewelryStore.Tests.TestSupport;
using JewelryStore.Web.Models.DTOs.Common;
using JewelryStore.Web.Models.DTOs.Services;
using JewelryStore.Web.Models.DTOs.Transactions;
using JewelryStore.Web.Models.Entities;
using JewelryStore.Web.Models.Enums;
using JewelryStore.Web.Services.Common;
using JewelryStore.Web.Services.Implementations;
using JewelryStore.Web.Services.Reports;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace JewelryStore.Tests.Services;

public sealed class AccountingPeriodIntegrationTests
{
    internal static AccountingPeriodService Periods(TestDatabase f, UserRole role = UserRole.Manager) =>
        new(f.OpenContext(), f.Actor(role), f.Clock);

    internal static CreateSaleReceiptRequest Sale(decimal quantity = 1m) => new()
    {
        VoucherCode = ValidationHelpers.CreateVoucherCode("PB"), CustomerName = "Khách thử",
        PaymentMethod = PaymentMethod.Cash, ReceivedAmount = 1_000m,
        Lines = [new() { ProductId = TestDatabase.ProductCode, Quantity = quantity }]
    };

    [SqlServerFact]
    public async Task Close_WritesInventoryAndBothRevenueGroups_ThenLockPreservesThem()
    {
        await using var f = await TestDatabase.CreateAsync();
        await f.ReceiveAsync(10m, 100m);
        Assert.True((await f.Sales().CreateAsync(Sale(2m))).Succeeded);
        await ReportTestData.AddServiceOrderAsync(f, "DV_PERIOD", new DateTime(2026, 12, 19),
            ("TT_PERIOD_1", new DateTime(2026, 12, 20, 9, 0, 0), 30m),
            ("TT_PERIOD_2", new DateTime(2026, 12, 21, 9, 0, 0), 20m));
        var closed = await Periods(f).ChangeStatusAsync(new() { Year = 2026, Month = 12, TargetStatus = "Đã chốt" });
        Assert.True(closed.Succeeded, closed.Message);
        Assert.Equal("QL_TEST", closed.Data!.ClosedBy);
        Assert.Equal(BackendRules.VietnamNow(f.Clock), closed.Data.ClosedAt);
        Assert.Null(closed.Data.LockedAt);
        var check = f.OpenContext();
        var inventory = await check.BaoCaoTonKhoThangs.SingleAsync(x => x.MaSP == TestDatabase.ProductCode);
        Assert.Equal(0m, inventory.TonDau);
        Assert.Equal(10m, inventory.SoLuongMua);
        Assert.Equal(2m, inventory.SoLuongBan);
        Assert.Equal(8m, inventory.TonCuoi);
        var days = await check.BaoCaoDoanhThuNgays.OrderBy(x => x.Ngay).ToListAsync();
        Assert.Equal(2, days.Count);
        Assert.Equal(0, days[0].SoGiaoDichBan);
        Assert.Equal(1, days[0].SoGiaoDichDV);
        Assert.Equal(30m, days[0].TongDoanhThuNgay);
        Assert.Equal(1, days[1].SoGiaoDichBan);
        Assert.Equal(1, days[1].SoGiaoDichDV);
        Assert.Equal(220m, days[1].DoanhThuBan);
        Assert.Equal(20m, days[1].DoanhThuDV);
        Assert.Equal(240m, days[1].TongDoanhThuNgay);
        Assert.Equal(ServiceErrorCode.Conflict, (await f.Sales().CreateAsync(Sale())).ErrorCode);

        f.Clock.UtcNow = f.Clock.UtcNow.AddMinutes(1);
        var locked = await Periods(f).ChangeStatusAsync(new() { Year = 2026, Month = 12, TargetStatus = "Đã khóa" });
        Assert.True(locked.Succeeded, locked.Message);
        Assert.Equal(closed.Data.ClosedAt, locked.Data!.ClosedAt);
        Assert.Equal(closed.Data.ClosedBy, locked.Data.ClosedBy);
        Assert.Equal(BackendRules.VietnamNow(f.Clock), locked.Data.LockedAt);
        Assert.Equal(2, await check.BaoCaoDoanhThuNgays.CountAsync());
        Assert.Equal(270m, await check.BaoCaoDoanhThuNgays.SumAsync(x => x.TongDoanhThuNgay));
        var serviceReport = await new ServiceRevenueReportService(f.OpenContext(), f.Actor(UserRole.Manager), f.Clock)
            .GetMonthlyReportAsync("2026-12");
        Assert.True(serviceReport.Data!.IsSnapshot);
        Assert.Equal(50m, serviceReport.Data.TotalCollectedRevenue);
    }

    [SqlServerFact]
    public async Task CloseNextMonth_CarriesPreviousClosing_AndRejectsClosingEarlierPeriodAfterward()
    {
        await using var f = await TestDatabase.CreateAsync();
        f.Clock.Today = new(2026, 11, 21);
        f.Clock.UtcNow = new(2026, 11, 21, 8, 0, 0, DateTimeKind.Utc);
        await f.ReceiveAsync(10m, 100m);
        Assert.True((await f.Sales().CreateAsync(Sale(2m))).Succeeded);
        Assert.True((await Periods(f).ChangeStatusAsync(new() { Year = 2026, Month = 11, TargetStatus = "Đã chốt" })).Succeeded);

        f.Clock.Today = new(2026, 12, 21);
        f.Clock.UtcNow = new(2026, 12, 21, 8, 0, 0, DateTimeKind.Utc);
        await f.ReceiveAsync(2m, 100m);
        Assert.True((await f.Sales().CreateAsync(Sale())).Succeeded);
        var closed = await Periods(f).ChangeStatusAsync(new() { Year = 2026, Month = 12, TargetStatus = "Đã chốt" });
        Assert.True(closed.Succeeded, closed.Message);
        var snapshot = await f.OpenContext().BaoCaoTonKhoThangs.SingleAsync(x => x.MaKy == closed.Data!.PeriodId && x.MaSP == TestDatabase.ProductCode);
        Assert.Equal(8m, snapshot.TonDau);
        Assert.Equal(2m, snapshot.SoLuongMua);
        Assert.Equal(1m, snapshot.SoLuongBan);
        Assert.Equal(9m, snapshot.TonCuoi);
        Assert.Equal(ServiceErrorCode.Conflict,
            (await Periods(f).ChangeStatusAsync(new() { Year = 2026, Month = 10, TargetStatus = "Đã chốt" })).ErrorCode);
        Assert.Equal(2, await f.OpenContext().KyKeToans.CountAsync());
    }

    [SqlServerFact]
    public async Task StateAndPermissionRules_RejectInvalidTransitionsWithoutWrites()
    {
        await using var f = await TestDatabase.CreateAsync();
        Assert.Equal(ServiceErrorCode.Forbidden,
            (await Periods(f, UserRole.WarehouseStaff).ChangeStatusAsync(new() { Year = 2026, Month = 12, TargetStatus = "Đã chốt" })).ErrorCode);
        Assert.Equal(ServiceErrorCode.Conflict,
            (await Periods(f).ChangeStatusAsync(new() { Year = 2026, Month = 12, TargetStatus = "Đã khóa" })).ErrorCode);
        Assert.Equal(ServiceErrorCode.ValidationError,
            (await Periods(f).ChangeStatusAsync(new() { Year = 2027, Month = 1, TargetStatus = "Đã chốt" })).ErrorCode);
        Assert.Equal(ServiceErrorCode.ValidationError,
            (await Periods(f).ChangeStatusAsync(new() { Year = 2026, Month = 13, TargetStatus = "Đã chốt" })).ErrorCode);
        Assert.Equal(0, await f.OpenContext().KyKeToans.CountAsync());
        var closed = await Periods(f).ChangeStatusAsync(new() { Year = 2026, Month = 12, TargetStatus = "Đã chốt" });
        Assert.True(closed.Succeeded, closed.Message);
        Assert.Equal(ServiceErrorCode.Conflict,
            (await Periods(f).ChangeStatusAsync(new() { Year = 2026, Month = 12, TargetStatus = "Đã chốt" })).ErrorCode);
        Assert.Equal(ServiceErrorCode.ValidationError,
            (await Periods(f).ChangeStatusAsync(new() { Year = 2026, Month = 12, TargetStatus = "Mở", Reason = "Không được mở lại" })).ErrorCode);
        f.Clock.UtcNow = f.Clock.UtcNow.AddMinutes(-1);
        Assert.Equal(ServiceErrorCode.ValidationError,
            (await Periods(f).ChangeStatusAsync(new() { Year = 2026, Month = 12, TargetStatus = "Đã khóa" })).ErrorCode);
        Assert.Equal("Đã chốt", (await f.OpenContext().KyKeToans.SingleAsync()).TrangThai);
        Assert.Equal(0, await f.OpenContext().BaoCaoDoanhThuNgays.CountAsync());
    }

    [SqlServerFact]
    public async Task InvalidLedger_RollsBackPeriodAndEverySnapshot()
    {
        await using var f = await TestDatabase.CreateAsync();
        // Fixture sai nghiệp vụ nhưng hợp lệ FK/CHECK: bán 1 khi sổ giao dịch chưa có nhập.
        var db = f.OpenContext();
        db.PhieuBanHangs.Add(new PhieuBanHang
        {
            SoPhieuBan = "PB_BAD_LEDGER", NgayLap = BackendRules.VietnamNow(f.Clock), MaNV_Lap = "BAN_TEST",
            PhuongThucThanhToan = "Tiền mặt", TongTien = 100m, SoTienNhan = 100m,
            ChiTiets = [new CtPhieuBanHang { SoPhieuBan = "PB_BAD_LEDGER", SoDong = 1,
                MaSP = TestDatabase.ProductCode, SoLuong = 1m, DonGiaBan = 100m }]
        });
        await db.SaveChangesAsync();
        var result = await Periods(f).ChangeStatusAsync(new() { Year = 2026, Month = 12, TargetStatus = "Đã chốt" });
        Assert.Equal(ServiceErrorCode.ValidationError, result.ErrorCode);
        Assert.Equal(0, await db.KyKeToans.CountAsync());
        Assert.Equal(0, await db.BaoCaoTonKhoThangs.CountAsync());
        Assert.Equal(0, await db.BaoCaoDoanhThuNgays.CountAsync());
    }

    [SqlServerFact]
    public async Task ConcurrentCloses_CreateOnePeriodAndOneSnapshotPerProduct()
    {
        await using var f = await TestDatabase.CreateAsync();
        await f.ReceiveAsync(3m);
        var first = Periods(f);
        var second = Periods(f);
        var request = new ChangePeriodStatusRequest { Year = 2026, Month = 12, TargetStatus = "Đã chốt" };
        var results = await Task.WhenAll(first.ChangeStatusAsync(request), second.ChangeStatusAsync(request));
        Assert.Single(results, x => x.Succeeded);
        Assert.Equal(ServiceErrorCode.Conflict, Assert.Single(results, x => !x.Succeeded).ErrorCode);
        var check = f.OpenContext();
        Assert.Equal(1, await check.KyKeToans.CountAsync());
        Assert.Equal(await check.SanPhams.CountAsync(), await check.BaoCaoTonKhoThangs.CountAsync());
        Assert.Equal(3m, (await check.BaoCaoTonKhoThangs.SingleAsync(x => x.MaSP == TestDatabase.ProductCode)).TonCuoi);
    }

    [SqlServerFact]
    public async Task CloseRacingWithSale_StoresExactlyCommittedMovementsAndRevenue()
    {
        await using var f = await TestDatabase.CreateAsync();
        await f.ReceiveAsync(3m, 100m);
        var saleService = f.Sales();
        var periodService = Periods(f);
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var saleTask = Task.Run(async () => { await gate.Task; return await saleService.CreateAsync(Sale()); });
        var closeTask = Task.Run(async () => { await gate.Task; return await periodService.ChangeStatusAsync(new() { Year = 2026, Month = 12, TargetStatus = "Đã chốt" }); });
        gate.SetResult();
        await Task.WhenAll(saleTask, closeTask);
        Assert.True(saleTask.Result.Succeeded || closeTask.Result.Succeeded);
        if (!saleTask.Result.Succeeded)
            Assert.Equal(ServiceErrorCode.Conflict, saleTask.Result.ErrorCode);
        if (!closeTask.Result.Succeeded)
        {
            Assert.Equal(ServiceErrorCode.Conflict, closeTask.Result.ErrorCode);
            Assert.True((await Periods(f).ChangeStatusAsync(new() { Year = 2026, Month = 12, TargetStatus = "Đã chốt" })).Succeeded);
        }
        var check = f.OpenContext();
        var committedSales = await check.PhieuBanHangs.CountAsync();
        Assert.Equal(saleTask.Result.Succeeded ? 1 : 0, committedSales);
        var stock = await check.BaoCaoTonKhoThangs.SingleAsync(x => x.MaSP == TestDatabase.ProductCode);
        Assert.Equal((decimal)committedSales, stock.SoLuongBan);
        Assert.Equal(3m - committedSales, stock.TonCuoi);
        Assert.Equal(stock.TonCuoi, (await check.SanPhams.SingleAsync(x => x.MaSP == TestDatabase.ProductCode)).SoLuongTon);
        Assert.Equal(committedSales, await check.BaoCaoDoanhThuNgays.SumAsync(x => x.SoGiaoDichBan));
        Assert.Equal(110m * committedSales, await check.BaoCaoDoanhThuNgays.SumAsync(x => x.DoanhThuBan));
        Assert.Equal(ServiceErrorCode.Conflict, (await f.Sales().CreateAsync(Sale())).ErrorCode);
    }

    [SqlServerFact]
    public async Task Close_RequiresEveryEarlierMonthWithTransactionsToBeClosedFirst()
    {
        await using var f = await TestDatabase.CreateAsync();
        SetDay(f, new(2026, 8, 21));
        await f.ReceiveAsync(10m, 100m);
        SetDay(f, new(2026, 9, 21));
        Assert.True((await f.Sales().CreateAsync(Sale(2m))).Succeeded);
        // Tháng 10 không có giao dịch nên không bắt buộc chốt.
        await ReportTestData.AddServiceOrderAsync(f, "DV_NOV", new DateTime(2026, 11, 20),
            ("TT_NOV", new DateTime(2026, 11, 30, 23, 59, 59), 30m));
        SetDay(f, new(2026, 12, 21));

        foreach (var month in new[] { 8, 9, 11 })
        {
            var skipped = await Periods(f).ChangeStatusAsync(new() { Year = 2026, Month = 12, TargetStatus = "Đã chốt" });
            Assert.Equal(ServiceErrorCode.Conflict, skipped.ErrorCode);
            Assert.Contains($"{month:00}/2026", skipped.Message);
            var closed = await Periods(f).ChangeStatusAsync(new() { Year = 2026, Month = month, TargetStatus = "Đã chốt" });
            Assert.True(closed.Succeeded, closed.Message);
        }
        var last = await Periods(f).ChangeStatusAsync(new() { Year = 2026, Month = 12, TargetStatus = "Đã chốt" });
        Assert.True(last.Succeeded, last.Message);
        Assert.Equal(4, await f.OpenContext().KyKeToans.CountAsync());
    }

    [SqlServerFact]
    public async Task Close_WaitsUntilPendingPurchasesOfTheMonthAreApprovedOrRejected()
    {
        await using var f = await TestDatabase.CreateAsync();
        SetDay(f, new(2026, 11, 21));
        var db = f.OpenContext();
        db.PhieuMuaHangs.Add(PendingPurchase("PM_NOV_1", new(2026, 11, 21, 9, 0, 0)));
        db.PhieuMuaHangs.Add(PendingPurchase("PM_NOV_2", new(2026, 11, 30, 23, 59, 59)));
        // Phiếu chờ của tháng sau không chặn tháng đang chốt.
        db.PhieuMuaHangs.Add(PendingPurchase("PM_DEC", new(2026, 12, 1)));
        await db.SaveChangesAsync();
        SetDay(f, new(2026, 12, 2));

        foreach (var code in new[] { "PM_NOV_1", "PM_NOV_2" })
        {
            var blocked = await Periods(f).ChangeStatusAsync(new() { Year = 2026, Month = 11, TargetStatus = "Đã chốt" });
            Assert.Equal(ServiceErrorCode.Conflict, blocked.ErrorCode);
            Assert.Contains(code, blocked.Message);
            Assert.Equal(0, await f.OpenContext().KyKeToans.CountAsync());
            var manager = f.Purchases(UserRole.Manager);
            var processed = code == "PM_NOV_1" ? await manager.ApproveAsync(code) : await manager.RejectAsync(code, new() { Reason = "Sai gia" });
            Assert.True(processed.Succeeded, processed.Message);
        }
        var closed = await Periods(f).ChangeStatusAsync(new() { Year = 2026, Month = 11, TargetStatus = "Đã chốt" });
        Assert.True(closed.Succeeded, closed.Message);
    }

    private static PhieuMuaHang PendingPurchase(string code, DateTime at) => new()
    {
        SoPhieuMua = code, NgayLap = at, MaNCC = "NCC_TEST", MaNV_Lap = "KHO_TEST",
        ChiTiets = [new() { SoDong = 1, MaSP = TestDatabase.ProductCode, SoLuong = 1m, DonGiaMua = 100m }]
    };

    [SqlServerFact]
    public async Task Close_IsNotBlockedByMonthsAlreadySkippedBeforeTheLastClosedPeriod()
    {
        await using var f = await TestDatabase.CreateAsync();
        SetDay(f, new(2026, 11, 21));
        await f.ReceiveAsync(10m, 100m);
        var db = f.OpenContext();
        db.PhieuKiemKes.Add(new PhieuKiemKe { SoPhieuKK = "KK_OLD_STUCK", NgayKiemKe = new(2026, 11, 21), MaNV_KiemKe = "KHO_TEST" });
        db.PhieuMuaHangs.Add(PendingPurchase("PM_OLD_STUCK", new(2026, 11, 21, 9, 0, 0)));
        // Dữ liệu có từ trước: tháng 12 đã chốt, tháng 11 bị bỏ qua và không còn chốt được.
        db.KyKeToans.Add(new KyKeToan { Nam = 2026, Thang = 12, TrangThai = "Đã chốt", MaNV_Chot = "QL_TEST", NgayChot = new(2026, 12, 31) });
        await db.SaveChangesAsync();
        SetDay(f, new(2027, 1, 21));
        var closed = await Periods(f).ChangeStatusAsync(new() { Year = 2027, Month = 1, TargetStatus = "Đã chốt" });
        Assert.True(closed.Succeeded, closed.Message);
    }

    private static void SetDay(TestDatabase f, DateOnly day)
    {
        f.Clock.Today = day;
        f.Clock.UtcNow = day.ToDateTime(new TimeOnly(8, 0), DateTimeKind.Utc);
    }
}

internal static class ReportTestData
{
    internal static async Task AddServiceOrderAsync(TestDatabase f, string orderCode, DateTime createdAt,
        params (string Code, DateTime Date, decimal Amount)[] receipts)
    {
        var db = f.OpenContext();
        const string serviceCode = "DV_REPORT";
        if (!await db.DichVus.AnyAsync(x => x.MaDichVu == serviceCode))
            db.DichVus.Add(new DichVu { MaDichVu = serviceCode, TenDichVu = "Dịch vụ test báo cáo", DonGiaCoBan = 100m });
        var order = new PhieuDichVu
        {
            SoPhieuDV = orderCode, NgayLap = createdAt, TenKhachHang = "Khách báo cáo", SoDienThoai = "0901234567",
            MaNV_Lap = "BAN_TEST", TiLeTraTruocApDung = 0m,
            ChiTiets = [new CtPhieuDichVu { SoPhieuDV = orderCode, SoDong = 1, MaDichVu = serviceCode,
                DonGiaDichVu = 100m, ChiPhiRieng = 0m, SoLuong = 1, TraTruoc = 0m,
                NgayGiaoDuKien = DateOnly.FromDateTime(createdAt).AddDays(5), TinhTrang = "Chưa giao" }]
        };
        order.CacLanThu = receipts.Select(x => new ThuTienDichVu
        {
            MaPhieuThuDV = x.Code, SoPhieuDV = orderCode, NgayThu = x.Date, SoTienThu = x.Amount,
            LoaiThu = "Thu phần còn lại", HinhThucThanhToan = "Tiền mặt", MaNV_Thu = "BAN_TEST"
        }).ToList();
        db.PhieuDichVus.Add(order);
        await db.SaveChangesAsync();
    }
}
