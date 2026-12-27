using JewelryStore.Tests.TestSupport;
using JewelryStore.Web.Models.DTOs.Common;
using JewelryStore.Web.Models.DTOs.Transactions;
using JewelryStore.Web.Models.Entities;
using JewelryStore.Web.Models.Enums;
using JewelryStore.Web.Services.Common;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace JewelryStore.Tests.Transactions;

public sealed class PurchaseIntegrationTests
{
    [SqlServerFact]
    public async Task PendingHasNoStockEffect_ApprovalAppliesRoundedPriceExactlyOnce()
    {
        await using var fixture = await TestDatabase.CreateAsync();
        var request = Purchase(quantity: 2m, price: 100.015m);
        var created = await fixture.Purchases().CreateAsync(request);
        Assert.True(created.Succeeded, created.Message);
        Assert.Equal("Chờ duyệt", created.Data!.Status);
        Assert.Equal(100.02m, created.Data.Lines.Single().UnitPrice);
        Assert.Equal(200.04m, created.Data.TotalAmount);
        await AssertProductAsync(fixture, TestDatabase.ProductCode, 0m, 0m);

        var approved = await fixture.Purchases(UserRole.Manager).ApproveAsync(request.VoucherCode);
        Assert.True(approved.Succeeded, approved.Message);
        Assert.Equal("Đã duyệt", approved.Data!.Status);
        Assert.Equal("QL_TEST", approved.Data.ProcessedBy);
        Assert.NotNull(approved.Data.ProcessedAt);
        await AssertProductAsync(fixture, TestDatabase.ProductCode, 2m, 100.02m);

        var repeated = await fixture.Purchases(UserRole.Manager).ApproveAsync(request.VoucherCode);
        Assert.Equal(ServiceErrorCode.Conflict, repeated.ErrorCode);
        var edited = await fixture.Purchases().UpdateAsync(request.VoucherCode,
            new UpdatePurchaseReceiptRequest { SupplierId = TestDatabase.SupplierCode, Lines = [Line(3m, 150m)] });
        Assert.Equal(ServiceErrorCode.Conflict, edited.ErrorCode);
        await AssertProductAsync(fixture, TestDatabase.ProductCode, 2m, 100.02m);
    }

    [SqlServerFact]
    public async Task OnlyOwnerEditsPending_RejectRequiresReasonAndDoesNotChangeStockOrPrice()
    {
        await using var fixture = await TestDatabase.CreateAsync();
        var request = Purchase();
        var created = await fixture.Purchases().CreateAsync(request);
        Assert.True(created.Succeeded, created.Message);
        var update = new UpdatePurchaseReceiptRequest
        {
            SupplierId = TestDatabase.SupplierCode,
            Lines = [Line(3m, 200.005m)]
        };
        var otherOwner = await fixture.Purchases(UserRole.WarehouseStaff, "KHO2_TEST")
            .UpdateAsync(request.VoucherCode, update);
        Assert.Equal(ServiceErrorCode.Forbidden, otherOwner.ErrorCode);
        var managerEdit = await fixture.Purchases(UserRole.Manager).UpdateAsync(request.VoucherCode, update);
        Assert.Equal(ServiceErrorCode.Forbidden, managerEdit.ErrorCode);
        var ownerEdit = await fixture.Purchases().UpdateAsync(request.VoucherCode, update);
        Assert.True(ownerEdit.Succeeded, ownerEdit.Message);
        Assert.Equal(created.Data!.ReceiptDate, ownerEdit.Data!.ReceiptDate);
        Assert.Equal(600.03m, ownerEdit.Data.TotalAmount);
        await AssertProductAsync(fixture, TestDatabase.ProductCode, 0m, 0m);

        var emptyReason = await fixture.Purchases(UserRole.Manager)
            .RejectAsync(request.VoucherCode, new RejectPurchaseRequest { Reason = " \t " });
        Assert.Equal(ServiceErrorCode.ValidationError, emptyReason.ErrorCode);
        var rejected = await fixture.Purchases(UserRole.Manager)
            .RejectAsync(request.VoucherCode, new RejectPurchaseRequest { Reason = "Sai đơn giá" });
        Assert.True(rejected.Succeeded, rejected.Message);
        Assert.Equal("Từ chối", rejected.Data!.Status);
        Assert.Equal("Sai đơn giá", rejected.Data.RejectReason);
        var afterReject = await fixture.Purchases().UpdateAsync(request.VoucherCode, update);
        Assert.Equal(ServiceErrorCode.Conflict, afterReject.ErrorCode);
        await AssertProductAsync(fixture, TestDatabase.ProductCode, 0m, 0m);
    }

    [SqlServerFact]
    public async Task TwoConcurrentApprovals_OnlyOneSucceedsAndStockChangesOnce()
    {
        await using var fixture = await TestDatabase.CreateAsync();
        var request = Purchase(quantity: 4m, price: 120m);
        Assert.True((await fixture.Purchases().CreateAsync(request)).Succeeded);
        var firstService = fixture.Purchases(UserRole.Manager);
        var secondService = fixture.Purchases(UserRole.Manager);
        var start = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        async Task<ServiceResult<PurchaseReceiptDto>> RunFirst()
        {
            await start.Task;
            return await firstService.ApproveAsync(request.VoucherCode);
        }
        async Task<ServiceResult<PurchaseReceiptDto>> RunSecond()
        {
            await start.Task;
            return await secondService.ApproveAsync(request.VoucherCode);
        }
        var first = RunFirst();
        var second = RunSecond();
        start.SetResult();
        var results = await Task.WhenAll(first, second);
        Assert.Single(results.Where(r => r.Succeeded));
        Assert.Single(results.Where(r => r.ErrorCode == ServiceErrorCode.Conflict));
        await AssertProductAsync(fixture, TestDatabase.ProductCode, 4m, 120m);
    }

    [SqlServerFact]
    public async Task ApprovalRechecksSupplierAndAllProducts_ValidationFailureLeavesEverythingPending()
    {
        await using var fixture = await TestDatabase.CreateAsync();
        var request = Purchase();
        request.Lines.Add(Line(1.25m, 250m, TestDatabase.DecimalProductCode));
        Assert.True((await fixture.Purchases().CreateAsync(request)).Succeeded);

        var db = fixture.OpenContext();
        await db.NhaCungCaps.Where(s => s.MaNCC == TestDatabase.SupplierCode)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.TinhTrang, "Ngừng hợp tác"));
        var inactiveSupplier = await fixture.Purchases(UserRole.Manager).ApproveAsync(request.VoucherCode);
        Assert.Equal(ServiceErrorCode.ValidationError, inactiveSupplier.ErrorCode);
        await db.NhaCungCaps.Where(s => s.MaNCC == TestDatabase.SupplierCode)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.TinhTrang, "Đang hợp tác"));
        await db.SanPhams.Where(p => p.MaSP == TestDatabase.DecimalProductCode)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.TinhTrang, "Ngừng kinh doanh"));

        var inactiveProduct = await fixture.Purchases(UserRole.Manager).ApproveAsync(request.VoucherCode);
        Assert.Equal(ServiceErrorCode.ValidationError, inactiveProduct.ErrorCode);
        var receipt = await db.PhieuMuaHangs.AsNoTracking().SingleAsync(r => r.SoPhieuMua == request.VoucherCode);
        Assert.Equal("Chờ duyệt", receipt.TrangThaiXuLy);
        Assert.Null(receipt.MaNV_XuLy);
        Assert.Null(receipt.NgayXuLy);
        await AssertProductAsync(fixture, TestDatabase.ProductCode, 0m, 0m);
        await AssertProductAsync(fixture, TestDatabase.DecimalProductCode, 0m, 0m);
    }

    [SqlServerFact]
    public async Task ClosedPeriodBlocksCreateEditAndApproval_BackdatedAndFutureCreationAreRejected()
    {
        await using var fixture = await TestDatabase.CreateAsync();
        var backdated = Purchase();
        backdated.ReceiptDate = fixture.Clock.Today.AddDays(-1);
        Assert.Equal(ServiceErrorCode.ValidationError, (await fixture.Purchases().CreateAsync(backdated)).ErrorCode);
        var future = Purchase();
        future.ReceiptDate = fixture.Clock.Today.AddDays(1);
        Assert.Equal(ServiceErrorCode.ValidationError, (await fixture.Purchases().CreateAsync(future)).ErrorCode);

        var request = Purchase();
        Assert.True((await fixture.Purchases().CreateAsync(request)).Succeeded);
        var db = fixture.OpenContext();
        db.KyKeToans.Add(new KyKeToan
        {
            Thang = 12, Nam = 2026, TrangThai = "Đã chốt",
            MaNV_Chot = "QL_TEST", NgayChot = BackendRules.VietnamNow(fixture.Clock)
        });
        await db.SaveChangesAsync();

        Assert.Equal(ServiceErrorCode.Conflict, (await fixture.Purchases().CreateAsync(Purchase())).ErrorCode);
        var edit = await fixture.Purchases().UpdateAsync(request.VoucherCode,
            new UpdatePurchaseReceiptRequest { SupplierId = TestDatabase.SupplierCode, Lines = [Line(2m, 150m)] });
        Assert.Equal(ServiceErrorCode.Conflict, edit.ErrorCode);
        Assert.Equal(ServiceErrorCode.Conflict,
            (await fixture.Purchases(UserRole.Manager).ApproveAsync(request.VoucherCode)).ErrorCode);
        Assert.Equal(1, await db.PhieuMuaHangs.CountAsync());
        await AssertProductAsync(fixture, TestDatabase.ProductCode, 0m, 0m);
    }

    [SqlServerFact]
    public async Task InvalidLinesAreRejectedWithoutWritingAnyVoucher()
    {
        await using var fixture = await TestDatabase.CreateAsync();
        var badLines = new List<List<PurchaseReceiptLineRequest>>
        {
            new List<PurchaseReceiptLineRequest>(),
            new List<PurchaseReceiptLineRequest> { Line(0m, 100m) },
            new List<PurchaseReceiptLineRequest> { Line(.5m, 100m) },
            new List<PurchaseReceiptLineRequest> { Line(1m, .004m) },
            new List<PurchaseReceiptLineRequest> { Line(1m, 100m), Line(2m, 100m) },
            new List<PurchaseReceiptLineRequest> { Line(1m, 100m), Line(1.0001m, 100m, TestDatabase.DecimalProductCode) }
        };
        foreach (var lines in badLines)
        {
            var request = Purchase();
            request.Lines = lines;
            var result = await fixture.Purchases().CreateAsync(request);
            Assert.Equal(ServiceErrorCode.ValidationError, result.ErrorCode);
        }
        var db = fixture.OpenContext();
        Assert.Equal(0, await db.PhieuMuaHangs.CountAsync());
        Assert.Equal(0, await db.CtPhieuMuaHangs.CountAsync());
        await AssertProductAsync(fixture, TestDatabase.ProductCode, 0m, 0m);
    }

    [SqlServerFact]
    public async Task ReusingCreateCodeReturnsConflict_AndDoesNotCreateDuplicateDetails()
    {
        await using var fixture = await TestDatabase.CreateAsync();
        var request = Purchase();
        Assert.True((await fixture.Purchases().CreateAsync(request)).Succeeded);
        var repeated = await fixture.Purchases().CreateAsync(request);
        Assert.Equal(ServiceErrorCode.Conflict, repeated.ErrorCode);
        var db = fixture.OpenContext();
        Assert.Equal(1, await db.PhieuMuaHangs.CountAsync());
        Assert.Equal(1, await db.CtPhieuMuaHangs.CountAsync());
        await AssertProductAsync(fixture, TestDatabase.ProductCode, 0m, 0m);
    }

    [SqlServerFact]
    public async Task CreatorCannotApproveOwnVoucher_AfterChangingToManagerRole()
    {
        await using var fixture = await TestDatabase.CreateAsync();
        var request = Purchase();
        Assert.True((await fixture.Purchases().CreateAsync(request)).Succeeded);
        var db = fixture.OpenContext();
        await db.NguoiDungs.Where(u => u.MaNV == "KHO_TEST")
            .ExecuteUpdateAsync(s => s.SetProperty(u => u.VaiTro, "QuanLy"));
        var result = await fixture.Purchases(UserRole.Manager, "KHO_TEST").ApproveAsync(request.VoucherCode);
        Assert.Equal(ServiceErrorCode.Forbidden, result.ErrorCode);
        Assert.Equal("Chờ duyệt", (await db.PhieuMuaHangs.AsNoTracking().SingleAsync()).TrangThaiXuLy);
        await AssertProductAsync(fixture, TestDatabase.ProductCode, 0m, 0m);
    }

    [SqlServerFact]
    public async Task Search_ExcludesNextDayMidnight_AndNormalizesPhoneAndSupplierCode()
    {
        await using var fixture = await TestDatabase.CreateAsync();
        var db = fixture.OpenContext();
        await db.NhaCungCaps.Where(s => s.MaNCC == TestDatabase.SupplierCode)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.SoDienThoai, "0901234567"));

        var req = Purchase();
        Assert.True((await fixture.Purchases().CreateAsync(req)).Succeeded);

        // Đặt NgayLap đúng 00:00:00 ngày hôm sau (22/12/2026) để kiểm tra biên DATETIME2(0) của ToDate = 21/12/2026.
        await db.PhieuMuaHangs.Where(r => r.SoPhieuMua == req.VoucherCode)
            .ExecuteUpdateAsync(s => s.SetProperty(r => r.NgayLap, new DateTime(2026, 12, 22, 0, 0, 0)));

        var beforeNextDay = await fixture.Purchases().SearchAsync(new PurchaseFilterRequest
        {
            ToDate = new DateOnly(2026, 12, 21)
        });
        Assert.True(beforeNextDay.Succeeded, beforeNextDay.Message);
        Assert.Empty(beforeNextDay.Data!);

        var byFormattedPhone = await fixture.Purchases().SearchAsync(new PurchaseFilterRequest
        {
            Keyword = "+84 901 234 567"
        });
        Assert.True(byFormattedPhone.Succeeded, byFormattedPhone.Message);
        Assert.Single(byFormattedPhone.Data!);

        var bySupplierCode = await fixture.Purchases().SearchAsync(new PurchaseFilterRequest
        {
            Keyword = TestDatabase.SupplierCode
        });
        Assert.True(bySupplierCode.Succeeded, bySupplierCode.Message);
        Assert.Single(bySupplierCode.Data!);
    }

    private static CreatePurchaseReceiptRequest Purchase(decimal quantity = 1m, decimal price = 100m) => new()
    {
        VoucherCode = ValidationHelpers.CreateVoucherCode("PM"),
        SupplierId = TestDatabase.SupplierCode,
        Lines = [Line(quantity, price)]
    };

    private static PurchaseReceiptLineRequest Line(decimal quantity, decimal price, string? product = null) => new()
    {
        ProductId = product ?? TestDatabase.ProductCode,
        Quantity = quantity,
        UnitPrice = price
    };

    private static async Task AssertProductAsync(TestDatabase fixture, string code, decimal quantity, decimal price)
    {
        var product = await fixture.OpenContext().SanPhams.AsNoTracking().SingleAsync(p => p.MaSP == code);
        Assert.Equal(quantity, product.SoLuongTon);
        Assert.Equal(price, product.DonGiaMua);
    }
}
