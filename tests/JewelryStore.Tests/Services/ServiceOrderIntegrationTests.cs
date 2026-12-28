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

internal static class ServiceTestData
{
    internal const string TypeCode = "DV_TEST";

    internal static async Task SeedAsync(TestDatabase fixture, decimal price = 100.01m, decimal ratio = .5m)
    {
        var db = fixture.OpenContext();
        db.DichVus.Add(new DichVu { MaDichVu = TypeCode, TenDichVu = "Sửa nhẫn thử", DonGiaCoBan = price });
        var settings = await db.ThamSos.SingleAsync(x => x.MaThamSo == 1);
        settings.TiLeTraTruoc = ratio;
        await db.SaveChangesAsync();
    }

    internal static ServiceOrderService Orders(TestDatabase fixture, UserRole role = UserRole.SalesStaff, string? userId = null)
    {
        var db = fixture.OpenContext();
        return new ServiceOrderService(db, new PeriodLockChecker(db), fixture.Actor(role, userId), fixture.Clock);
    }

    internal static ServicePaymentService Payments(TestDatabase fixture, UserRole role = UserRole.SalesStaff)
    {
        var db = fixture.OpenContext();
        return new ServicePaymentService(db, new PeriodLockChecker(db), fixture.Actor(role), fixture.Clock);
    }

    internal static CreateServiceOrderRequest OrderRequest(TestDatabase fixture, decimal prepaid = 50.01m) => new()
    {
        VoucherCode = ValidationHelpers.CreateVoucherCode("DV"), InitialPaymentCode = ValidationHelpers.CreateVoucherCode("TD"),
        CustomerName = "Khách dịch vụ", CustomerPhone = "0901234567", PaymentMethod = "Tiền mặt",
        Lines = [new() { ServiceTypeId = TypeCode, Quantity = 1, PrepaidAmount = prepaid, DeliveryDate = fixture.Clock.Today.AddDays(2) }]
    };

    internal static CollectServicePaymentRequest PaymentRequest(string orderCode, decimal amount) => new()
    {
        PaymentCode = ValidationHelpers.CreateVoucherCode("TD"), ServiceVoucherId = orderCode, Amount = amount,
        PaymentMethod = "Chuyển khoản"
    };

    internal static async Task<ServiceResult<T>[]> Together<T>(Func<Task<ServiceResult<T>>> first, Func<Task<ServiceResult<T>>> second)
    {
        var signal = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var one = Task.Run(async () => { await signal.Task; return await first(); });
        var two = Task.Run(async () => { await signal.Task; return await second(); });
        signal.SetResult();
        return await Task.WhenAll(one, two);
    }
}

public sealed class ServiceOrderIntegrationTests
{
    [SqlServerFact]
    public async Task Create_SavesCanonicalOrderAndSingleActualReceipt_WithRoundedPricesAndCustodyDetails()
    {
        await using var f = await TestDatabase.CreateAsync();
        await ServiceTestData.SeedAsync(f);
        var request = ServiceTestData.OrderRequest(f);
        request.CustomerPhone = "+84 901 234 567";
        request.Lines[0].ExtraCost = .010m;
        request.Lines[0].ItemDescription = "Nhẫn vàng khắc A";
        request.Lines[0].IntakeCondition = "Xước nhẹ mặt trong";
        var result = await ServiceTestData.Orders(f).CreateAsync(request);
        Assert.True(result.Succeeded, result.Message);
        var order = result.Data!;
        Assert.Equal(100.02m, order.TotalAmount);
        Assert.Equal(50.01m, order.TotalPrepaid);
        Assert.Equal(50.01m, order.TotalCollected);
        Assert.Equal(50.01m, order.InitialRemainingAmount);
        Assert.Equal(.5m, order.AppliedPrepayRatio);
        Assert.Equal("Chưa hoàn thành", order.ProgressStatus);
        Assert.Equal("0901234567", order.CustomerPhone);
        var line = Assert.Single(order.Lines);
        Assert.Equal(.01m, line.ExtraCost);
        Assert.Equal("Nhẫn vàng khắc A", line.ItemDescription);
        Assert.Equal("Xước nhẹ mặt trong", line.IntakeCondition);
        Assert.Equal("Chưa giao", line.LineStatus);
        Assert.Empty(line.History);
        var check = f.OpenContext();
        Assert.Equal(1, await check.PhieuDichVus.CountAsync());
        Assert.Equal(1, await check.CtPhieuDichVus.CountAsync());
        var receipt = await check.ThuTienDichVus.AsNoTracking().SingleAsync();
        Assert.Equal(request.InitialPaymentCode, receipt.MaPhieuThuDV);
        Assert.Equal("Thu trả trước", receipt.LoaiThu);
        Assert.Equal(order.TotalPrepaid, receipt.SoTienThu);
        Assert.Equal(BackendRules.VietnamNow(f.Clock), receipt.NgayThu);
        Assert.Equal(receipt.NgayThu, order.CreatedAt);
        Assert.Equal(0m, (await check.SanPhams.AsNoTracking().SingleAsync(x => x.MaSP == TestDatabase.ProductCode)).SoLuongTon);
    }

    [SqlServerFact]
    public async Task RatioAndPrices_AreSnapshotted_AndMinimumIsRoundedUpToCent()
    {
        await using var f = await TestDatabase.CreateAsync();
        await ServiceTestData.SeedAsync(f);
        var insufficient = ServiceTestData.OrderRequest(f, 50m);
        Assert.Equal(ServiceErrorCode.ValidationError, (await ServiceTestData.Orders(f).CreateAsync(insufficient)).ErrorCode);
        var first = await ServiceTestData.Orders(f).CreateAsync(ServiceTestData.OrderRequest(f));
        Assert.True(first.Succeeded, first.Message);
        var check = f.OpenContext();
        await check.ThamSos.Where(x => x.MaThamSo == 1).ExecuteUpdateAsync(set => set.SetProperty(x => x.TiLeTraTruoc, .7m));
        await check.DichVus.Where(x => x.MaDichVu == ServiceTestData.TypeCode).ExecuteUpdateAsync(set => set.SetProperty(x => x.DonGiaCoBan, 200.01m));
        var tooLow = ServiceTestData.OrderRequest(f, 140m);
        Assert.Equal(ServiceErrorCode.ValidationError, (await ServiceTestData.Orders(f).CreateAsync(tooLow)).ErrorCode);
        var second = await ServiceTestData.Orders(f).CreateAsync(ServiceTestData.OrderRequest(f, 140.01m));
        Assert.True(second.Succeeded, second.Message);
        Assert.Equal(.7m, second.Data!.AppliedPrepayRatio);
        Assert.Equal(200.01m, second.Data.TotalAmount);
        var historical = await ServiceTestData.Orders(f).GetByIdAsync(first.Data!.VoucherId);
        Assert.Equal(.5m, historical.Data!.AppliedPrepayRatio);
        Assert.Equal(100.01m, historical.Data.TotalAmount);
        Assert.Equal(50.01m, historical.Data.TotalPrepaid);
        Assert.Equal(2, await check.PhieuDichVus.CountAsync());
        Assert.Equal(2, await check.ThuTienDichVus.CountAsync());
    }

    [SqlServerFact]
    public async Task ZeroPrepayment_IsAllowedByCurrentRatio_WithoutCreatingZeroReceipt()
    {
        await using var f = await TestDatabase.CreateAsync();
        await ServiceTestData.SeedAsync(f, ratio: 0m);
        var request = ServiceTestData.OrderRequest(f, 0m);
        request.InitialPaymentCode = null;
        request.Lines[0].Quantity = 2;
        var result = await ServiceTestData.Orders(f).CreateAsync(request);
        Assert.True(result.Succeeded, result.Message);
        Assert.Equal(200.02m, result.Data!.TotalAmount);
        Assert.Equal(0m, result.Data.TotalCollected);
        Assert.Equal(200.02m, result.Data.TotalRemaining);
        var db = f.OpenContext();
        Assert.Equal(0, await db.ThuTienDichVus.CountAsync());
        var saved = await db.CtPhieuDichVus.SingleAsync();
        Assert.Null(saved.MoTaMonDo);
        Assert.Null(saved.TinhTrangTiepNhan);
    }

    [SqlServerFact]
    public async Task InvalidInput_LeavesNoOrderDetailOrPayment()
    {
        await using var f = await TestDatabase.CreateAsync();
        await ServiceTestData.SeedAsync(f);
        Action<CreateServiceOrderRequest>[] invalid =
        [
            r => r.CustomerName = " \t\r\n ", r => r.CustomerPhone = "abc0901234567",
            r => r.Lines = [], r => r.Lines[0].Quantity = 0,
            r => r.Lines[0].ExtraCost = -.001m, r => r.Lines[0].ExtraCost = .004m, r => r.Lines[0].ExtraCost = .005m,
            r => r.Lines[0].PrepaidAmount = -1m, r => r.Lines[0].PrepaidAmount = 50.014m, r => r.Lines[0].PrepaidAmount = 50.015m,
            r => r.Lines[0].PrepaidAmount = 100.02m, r => r.Lines[0].DeliveryDate = f.Clock.Today.AddDays(-1),
            r => r.Lines[0].ItemDescription = "Có món đồ nhưng thiếu tình trạng",
            r => { r.Lines[0].ItemDescription = "Nhẫn"; r.Lines[0].IntakeCondition = "Tốt"; r.Lines[0].Quantity = 2; },
            r => r.Lines[0].ServiceTypeId = "KHONG_TON_TAI", r => r.InitialPaymentCode = null,
            r => r.PaymentMethod = "Khác", r => r.VoucherDate = f.Clock.Today.AddDays(-1),
            r => r.Lines[0].ExtraCost = decimal.MaxValue, r => r.CustomerName = new string('A', 101)
        ];
        foreach (var change in invalid)
        {
            var request = ServiceTestData.OrderRequest(f);
            change(request);
            var result = await ServiceTestData.Orders(f).CreateAsync(request);
            Assert.Equal(ServiceErrorCode.ValidationError, result.ErrorCode);
        }
        var db = f.OpenContext();
        Assert.Equal(0, await db.PhieuDichVus.CountAsync());
        Assert.Equal(0, await db.CtPhieuDichVus.CountAsync());
        Assert.Equal(0, await db.ThuTienDichVus.CountAsync());
    }

    [SqlServerFact]
    public async Task Create_RequiresSalesRoleAndActiveMatchingDatabaseUser()
    {
        await using var f = await TestDatabase.CreateAsync();
        await ServiceTestData.SeedAsync(f);
        foreach (var role in new[] { UserRole.Manager, UserRole.WarehouseStaff })
            Assert.Equal(ServiceErrorCode.Forbidden, (await ServiceTestData.Orders(f, role).CreateAsync(ServiceTestData.OrderRequest(f))).ErrorCode);
        Assert.Equal(ServiceErrorCode.Forbidden,
            (await ServiceTestData.Orders(f, UserRole.SalesStaff, "QL_TEST").CreateAsync(ServiceTestData.OrderRequest(f))).ErrorCode);
        var db = f.OpenContext();
        await db.NguoiDungs.Where(x => x.MaNV == "BAN_TEST").ExecuteUpdateAsync(set => set.SetProperty(x => x.TinhTrang, "Đã nghỉ việc"));
        Assert.Equal(ServiceErrorCode.Forbidden, (await ServiceTestData.Orders(f).CreateAsync(ServiceTestData.OrderRequest(f))).ErrorCode);
        Assert.Equal(0, await db.PhieuDichVus.CountAsync());
    }

    [SqlServerFact]
    public async Task RepeatedAndConcurrentCreate_RecordsOrderAndPrepaymentOnlyOnce()
    {
        await using var f = await TestDatabase.CreateAsync();
        await ServiceTestData.SeedAsync(f);
        var request = ServiceTestData.OrderRequest(f);
        var first = ServiceTestData.Orders(f);
        var second = ServiceTestData.Orders(f);
        var results = await ServiceTestData.Together(() => first.CreateAsync(request), () => second.CreateAsync(request));
        Assert.Single(results, x => x.Succeeded);
        Assert.Equal(ServiceErrorCode.Conflict, Assert.Single(results, x => !x.Succeeded).ErrorCode);
        Assert.Equal(ServiceErrorCode.Conflict, (await ServiceTestData.Orders(f).CreateAsync(request)).ErrorCode);
        var another = ServiceTestData.OrderRequest(f);
        another.InitialPaymentCode = request.InitialPaymentCode;
        Assert.Equal(ServiceErrorCode.Conflict, (await ServiceTestData.Orders(f).CreateAsync(another)).ErrorCode);
        var db = f.OpenContext();
        Assert.Equal(1, await db.PhieuDichVus.CountAsync());
        Assert.Equal(1, await db.CtPhieuDichVus.CountAsync());
        Assert.Equal(1, await db.ThuTienDichVus.CountAsync());
    }

    [SqlServerFact]
    public async Task DeliveryAndReversal_UseActualPermissionAndAppendHistory_WithoutRequiringFullPayment()
    {
        await using var f = await TestDatabase.CreateAsync();
        await ServiceTestData.SeedAsync(f);
        var request = ServiceTestData.OrderRequest(f);
        request.Lines.Add(new() { ServiceTypeId = ServiceTestData.TypeCode, Quantity = 1, PrepaidAmount = 50.01m, DeliveryDate = f.Clock.Today.AddDays(2) });
        var created = await ServiceTestData.Orders(f).CreateAsync(request);
        Assert.True(created.Succeeded, created.Message);
        var first = created.Data!.Lines[0].LineId;
        var second = created.Data.Lines[1].LineId;
        Assert.Equal(ServiceErrorCode.Forbidden,
            (await ServiceTestData.Orders(f, UserRole.Manager).DeliverLineAsync(request.VoucherCode, first, new())).ErrorCode);
        var deliveredFirst = await ServiceTestData.Orders(f).DeliverLineAsync(request.VoucherCode, first, new() { Note = "Đã giao món thứ nhất" });
        Assert.True(deliveredFirst.Succeeded, deliveredFirst.Message);
        Assert.Equal("Chưa hoàn thành", deliveredFirst.Data!.ProgressStatus);
        var deliveredSecond = await ServiceTestData.Orders(f).DeliverLineAsync(request.VoucherCode, second, new());
        Assert.True(deliveredSecond.Succeeded, deliveredSecond.Message);
        Assert.Equal("Hoàn thành", deliveredSecond.Data!.ProgressStatus);
        Assert.Equal(100m, deliveredSecond.Data.TotalRemaining);
        Assert.Equal(ServiceErrorCode.Conflict, (await ServiceTestData.Orders(f).DeliverLineAsync(request.VoucherCode, first, new())).ErrorCode);
        foreach (var role in new[] { UserRole.SalesStaff, UserRole.Manager })
            Assert.Equal(ServiceErrorCode.Forbidden,
                (await ServiceTestData.Orders(f, role).RevertLineStatusAsync(request.VoucherCode, first, new() { Reason = "Giao nhầm" })).ErrorCode);
        var check = f.OpenContext();
        await check.NguoiDungs.Where(x => x.MaNV == "BAN_TEST").ExecuteUpdateAsync(set => set.SetProperty(x => x.CoQuyenChuyenNguoc, true));
        Assert.Equal(ServiceErrorCode.ValidationError,
            (await ServiceTestData.Orders(f).RevertLineStatusAsync(request.VoucherCode, first, new() { Reason = " \t " })).ErrorCode);
        var reversed = await ServiceTestData.Orders(f).RevertLineStatusAsync(request.VoucherCode, first, new() { Reason = "Giao nhầm trạng thái" });
        Assert.True(reversed.Succeeded, reversed.Message);
        Assert.Equal("Chưa hoàn thành", reversed.Data!.ProgressStatus);
        Assert.Equal(3, await check.LichSuTinhTrangs.CountAsync());
        var history = reversed.Data.Lines.Single(x => x.LineId == first).History;
        Assert.Equal(2, history.Count);
        Assert.Equal("Chưa giao", history[0].OldStatus);
        Assert.Equal("Đã giao", history[0].NewStatus);
        Assert.Equal("Giao nhầm trạng thái", history[1].Reason);
        Assert.Equal("BAN_TEST", history[1].EmployeeId);
        Assert.Equal("BAN_TEST", history[1].EmployeeName);
        Assert.Equal(2, await check.CtPhieuDichVus.CountAsync());
        Assert.Equal(1, await check.ThuTienDichVus.CountAsync());
    }

    [SqlServerFact]
    public async Task ConcurrentDelivery_WritesExactlyOneStatusHistory()
    {
        await using var f = await TestDatabase.CreateAsync();
        await ServiceTestData.SeedAsync(f);
        var result = await ServiceTestData.Orders(f).CreateAsync(ServiceTestData.OrderRequest(f));
        Assert.True(result.Succeeded, result.Message);
        var code = result.Data!.VoucherId;
        var lineId = Assert.Single(result.Data.Lines).LineId;
        var first = ServiceTestData.Orders(f);
        var second = ServiceTestData.Orders(f);
        var outcomes = await ServiceTestData.Together(() => first.DeliverLineAsync(code, lineId, new()), () => second.DeliverLineAsync(code, lineId, new()));
        Assert.Single(outcomes, x => x.Succeeded);
        Assert.Equal(ServiceErrorCode.Conflict, Assert.Single(outcomes, x => !x.Succeeded).ErrorCode);
        Assert.Equal(1, await f.OpenContext().LichSuTinhTrangs.CountAsync());
    }

    [SqlServerFact]
    public async Task FailedReceiptInsert_RollsBackOrderAndDetails()
    {
        await using var f = await TestDatabase.CreateAsync();
        await ServiceTestData.SeedAsync(f);
        // Chỉ tạo lỗi cưỡng bức trong Database test riêng để kiểm tra rollback sau khi đã ghi đầu phiếu.
        await f.OpenContext().Database.ExecuteSqlRawAsync(
            "ALTER TABLE [THUTIENDICHVU] ADD CONSTRAINT [CK_TEST_REJECT_RECEIPT] CHECK ([SoTienThu] <= 0)");
        await Assert.ThrowsAsync<DbUpdateException>(() => ServiceTestData.Orders(f).CreateAsync(ServiceTestData.OrderRequest(f)));
        var fresh = f.OpenContext();
        Assert.Equal(0, await fresh.PhieuDichVus.CountAsync());
        Assert.Equal(0, await fresh.CtPhieuDichVus.CountAsync());
        Assert.Equal(0, await fresh.ThuTienDichVus.CountAsync());
    }

    [SqlServerFact]
    public async Task FailedHistoryInsert_RollsBackChangedLineStatus()
    {
        await using var f = await TestDatabase.CreateAsync();
        await ServiceTestData.SeedAsync(f);
        var created = await ServiceTestData.Orders(f).CreateAsync(ServiceTestData.OrderRequest(f));
        Assert.True(created.Succeeded, created.Message);
        var lineId = Assert.Single(created.Data!.Lines).LineId;
        await f.OpenContext().Database.ExecuteSqlRawAsync(
            "ALTER TABLE [LICHSUTINHTRANG] ADD CONSTRAINT [CK_TEST_REJECT_HISTORY] CHECK ([MaChiTiet] < 0)");
        await Assert.ThrowsAsync<DbUpdateException>(() =>
            ServiceTestData.Orders(f).DeliverLineAsync(created.Data.VoucherId, lineId, new()));
        var fresh = f.OpenContext();
        Assert.Equal("Chưa giao", (await fresh.CtPhieuDichVus.SingleAsync()).TinhTrang);
        Assert.Equal(0, await fresh.LichSuTinhTrangs.CountAsync());
        Assert.Equal(1, await fresh.ThuTienDichVus.CountAsync());
    }

    [SqlServerFact]
    public async Task Search_FindsCustomerPhoneAndName_AndValidatesDateRange()
    {
        await using var f = await TestDatabase.CreateAsync();
        await ServiceTestData.SeedAsync(f);
        Assert.True((await ServiceTestData.Orders(f).CreateAsync(ServiceTestData.OrderRequest(f))).Succeeded);
        foreach (var term in new[] { "Khách dịch vụ", "0901234567", "+84901234567", "+84 901 234 567", "0901 234 567", "090.123.4567", "234 567" })
        {
            var result = await ServiceTestData.Orders(f).SearchAsync(new() { Query = term });
            Assert.True(result.Succeeded, result.Message);
            Assert.Single(result.Data!);
        }
        // Không có chữ số thì không được khớp mọi số điện thoại; mã phiếu sai không được khớp nhầm theo phần số.
        foreach (var term in new[] { "( )", "0901 234 568", "DV_0901234567" })
            Assert.Empty((await ServiceTestData.Orders(f).SearchAsync(new() { Query = term })).Data!);
        var invalid = await ServiceTestData.Orders(f).SearchAsync(new() { FromDate = f.Clock.Today, ToDate = f.Clock.Today.AddDays(-1) });
        Assert.Equal(ServiceErrorCode.ValidationError, invalid.ErrorCode);
    }

    [SqlServerFact]
    public async Task Search_ToDateExcludesNextMidnight_AndAcceptsMaximumDateWithoutOverflow()
    {
        await using var f = await TestDatabase.CreateAsync();
        await ServiceTestData.SeedAsync(f);
        var day = f.Clock.Today;
        var first = await ServiceTestData.Orders(f).CreateAsync(ServiceTestData.OrderRequest(f));
        Assert.True(first.Succeeded, first.Message);
        f.Clock.Today = day.AddDays(1);
        // Giờ UTC+7 tương ứng đúng 00:00:00 ngày hôm sau.
        f.Clock.UtcNow = day.ToDateTime(new TimeOnly(17, 0), DateTimeKind.Utc);
        var midnight = await ServiceTestData.Orders(f).CreateAsync(ServiceTestData.OrderRequest(f));
        Assert.True(midnight.Succeeded, midnight.Message);
        Assert.Equal(f.Clock.Today.ToDateTime(TimeOnly.MinValue), midnight.Data!.CreatedAt);
        var bounded = await ServiceTestData.Orders(f).SearchAsync(new() { FromDate = day, ToDate = day });
        Assert.True(bounded.Succeeded, bounded.Message);
        Assert.Equal(first.Data!.VoucherId, Assert.Single(bounded.Data!).VoucherId);
        var unbounded = await ServiceTestData.Orders(f).SearchAsync(new() { ToDate = DateOnly.MaxValue });
        Assert.True(unbounded.Succeeded, unbounded.Message);
        Assert.Equal(2, unbounded.Data!.Count);
    }
}
