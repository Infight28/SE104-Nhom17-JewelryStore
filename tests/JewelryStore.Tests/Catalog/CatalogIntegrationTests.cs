using System.Globalization;
using JewelryStore.Tests.TestSupport;
using JewelryStore.Web.Models.DTOs.Catalog;
using JewelryStore.Web.Models.DTOs.Common;
using JewelryStore.Web.Models.DTOs.Transactions;
using JewelryStore.Web.Models.Entities;
using JewelryStore.Web.Models.Enums;
using JewelryStore.Web.Services.Catalog;
using JewelryStore.Web.Services.Common;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace JewelryStore.Tests.Catalog;

public sealed class CatalogIntegrationTests
{
    [SqlServerFact]
    public async Task NewProduct_AllowsZeroPrice_AndStartsWithZeroStock()
    {
        await using var fixture = await TestDatabase.CreateAsync();

        var result = await fixture.Products().CreateAsync(new CreateProductRequest
        {
            Name = "  Sản phẩm mới  ",
            ProductTypeId = "LSP_TEST",
            PurchasePrice = 0m
        });

        Assert.True(result.Succeeded, result.Message);
        Assert.NotNull(result.Data);
        var stored = await fixture.OpenContext().SanPhams.AsNoTracking()
            .SingleAsync(x => x.MaSP == result.Data.Id);
        Assert.Equal("Sản phẩm mới", stored.TenSP);
        Assert.Equal(0m, stored.DonGiaMua);
        Assert.Equal(0m, stored.SoLuongTon);
        Assert.Equal("Đang kinh doanh", stored.TinhTrang);
    }

    [SqlServerFact]
    public async Task ProfitRateChange_UsesRatio_AndWritesCanonicalAudit()
    {
        await using var fixture = await TestDatabase.CreateAsync();
        await fixture.ReceiveAsync(2m, 100.01m);
        var service = new ProductTypeService(
            fixture.OpenContext(), fixture.Actor(UserRole.Manager), fixture.Clock);

        var result = await service.UpdateAsync("LSP_TEST", new UpdateProductTypeRequest
        {
            Name = "Nhẫn test",
            UnitId = "DVT_TEST",
            ProfitRate = .15m
        });

        Assert.True(result.Succeeded, result.Message);
        var verification = fixture.OpenContext();
        var audit = await verification.NhatKyThayDoiQuyDinhs.AsNoTracking().SingleAsync();
        Assert.Equal("PhanTramLoiNhuan", audit.LoaiQuyDinh);
        Assert.Equal("LSP_TEST", audit.MaDoiTuong);
        Assert.Equal(.10m, decimal.Parse(audit.GiaTriCu!, CultureInfo.InvariantCulture));
        Assert.Equal(.15m, decimal.Parse(audit.GiaTriMoi, CultureInfo.InvariantCulture));
        Assert.Equal("QL_TEST", audit.MaNV_CapNhat);
        Assert.Equal(BackendRules.VietnamNow(fixture.Clock), audit.ThoiDiemCapNhat);
        Assert.Equal(.15m, await verification.LoaiSanPhams
            .Where(x => x.MaLoaiSP == "LSP_TEST").Select(x => x.PhanTramLoiNhuan).SingleAsync());

        var product = await fixture.Products().GetByIdAsync(TestDatabase.ProductCode);
        Assert.True(product.Succeeded, product.Message);
        Assert.NotNull(product.Data);
        Assert.Equal(115.01m, product.Data.SellingPrice);
        Assert.Equal(100.01m, product.Data.PurchasePrice);
    }

    [SqlServerFact]
    public async Task FractionalStocktakeHistory_PreventsChangingUnitRule_EvenWhenCurrentStockIsZero()
    {
        await using var fixture = await TestDatabase.CreateAsync();
        await AddStocktakeAsync(fixture, TestDatabase.DecimalProductCode, .5m);
        var service = new UnitService(
            fixture.OpenContext(), fixture.Actor(UserRole.Manager), fixture.Clock);

        var result = await service.UpdateAsync("DVT_LE", new UpdateUnitRequest
        {
            Name = "Chỉ",
            AllowDecimal = false
        });

        Assert.False(result.Succeeded);
        Assert.Equal(ServiceErrorCode.Conflict, result.ErrorCode);
        var verification = fixture.OpenContext();
        Assert.True(await verification.DonViTinhs.Where(x => x.MaDVT == "DVT_LE")
            .Select(x => x.ChoPhepSoLe).SingleAsync());
        Assert.Equal(0m, await verification.SanPhams
            .Where(x => x.MaSP == TestDatabase.DecimalProductCode)
            .Select(x => x.SoLuongTon).SingleAsync());
    }

    [SqlServerFact]
    public async Task StocktakeReference_PreventsPhysicalProductDeletion()
    {
        await using var fixture = await TestDatabase.CreateAsync();
        await AddStocktakeAsync(fixture, TestDatabase.ProductCode, 0m);

        var result = await fixture.Products().DeleteAsync(TestDatabase.ProductCode);

        Assert.False(result.Succeeded);
        Assert.Equal(ServiceErrorCode.Conflict, result.ErrorCode);
        var verification = fixture.OpenContext();
        Assert.True(await verification.SanPhams.AnyAsync(x => x.MaSP == TestDatabase.ProductCode));
        Assert.True(await verification.CtPhieuKiemKes.AnyAsync(x => x.MaSP == TestDatabase.ProductCode));
    }

    [SqlServerFact]
    public async Task ClosedReportReference_PreventsPhysicalProductDeletion()
    {
        await using var fixture = await TestDatabase.CreateAsync();
        var setup = fixture.OpenContext();
        var period = new KyKeToan
        {
            Thang = fixture.Clock.Today.Month,
            Nam = fixture.Clock.Today.Year,
            TrangThai = "Đã chốt",
            NgayChot = BackendRules.VietnamNow(fixture.Clock),
            MaNV_Chot = "QL_TEST"
        };
        setup.BaoCaoTonKhoThangs.Add(new BaoCaoTonKhoThang
        {
            KyKeToan = period,
            MaSP = TestDatabase.ProductCode,
            TonDau = 0m,
            SoLuongMua = 0m,
            SoLuongBan = 0m,
            TonCuoi = 0m
        });
        await setup.SaveChangesAsync();

        var result = await fixture.Products().DeleteAsync(TestDatabase.ProductCode);

        Assert.False(result.Succeeded);
        Assert.Equal(ServiceErrorCode.Conflict, result.ErrorCode);
        var verification = fixture.OpenContext();
        Assert.True(await verification.SanPhams.AnyAsync(x => x.MaSP == TestDatabase.ProductCode));
        Assert.True(await verification.BaoCaoTonKhoThangs.AnyAsync(x => x.MaSP == TestDatabase.ProductCode));
    }

    [SqlServerFact]
    public async Task Supplier_AllowsMissingOptionalPhone_ButRejectsLetters()
    {
        await using var fixture = await TestDatabase.CreateAsync();
        var service = new SupplierService(
            fixture.OpenContext(), fixture.Actor(UserRole.Manager), fixture.Clock);

        var created = await service.CreateAsync(new CreateSupplierRequest { Name = "  NCC mới  " });
        Assert.True(created.Succeeded, created.Message);
        Assert.NotNull(created.Data);
        Assert.Equal("NCC mới", created.Data.Name);
        Assert.Null(created.Data.Phone);

        var rejected = await service.UpdateAsync(created.Data.Id, new UpdateSupplierRequest
        {
            Name = "Tên không được lưu",
            Phone = "090abc1234"
        });
        Assert.False(rejected.Succeeded);
        Assert.Equal(ServiceErrorCode.ValidationError, rejected.ErrorCode);
        var stored = await fixture.OpenContext().NhaCungCaps.AsNoTracking()
            .SingleAsync(x => x.MaNCC == created.Data.Id);
        Assert.Equal("NCC mới", stored.TenNCC);
        Assert.Null(stored.SoDienThoai);
    }

    [SqlServerFact]
    public async Task ProductDuplicateName_IsRejectedOnCreateAndRename_ButLegacyDuplicatesStayEditable()
    {
        await using var fixture = await TestDatabase.CreateAsync();
        async Task<ServiceResult<ProductDto>> Create(string name) => await fixture.Products().CreateAsync(
            new CreateProductRequest { Name = name, ProductTypeId = "LSP_TEST", PurchasePrice = 100m });
        async Task<ServiceResult<ProductDto>> Update(string id, string name, bool active = true) => await fixture.Products().UpdateAsync(id,
            new UpdateProductRequest { Name = name, ProductTypeId = "LSP_TEST", PurchasePrice = 100m, IsActive = active });

        var first = await Create("Nhẫn trơn");
        var second = await Create("Nhẫn đính đá");
        Assert.True(first.Succeeded, first.Message);
        Assert.True(second.Succeeded, second.Message);
        var count = await fixture.OpenContext().SanPhams.CountAsync();

        // Kể cả khi sản phẩm cũ đã ngừng kinh doanh.
        Assert.True((await Update(first.Data!.Id, "Nhẫn trơn", active: false)).Succeeded);
        var duplicate = await Create("  NHẪN TRƠN ");
        Assert.Equal(ServiceErrorCode.Conflict, duplicate.ErrorCode);
        Assert.Contains("Tên sản phẩm đã tồn tại.", duplicate.Errors);
        Assert.Equal(count, await fixture.OpenContext().SanPhams.CountAsync());
        Assert.Equal(ServiceErrorCode.Conflict, (await Update(second.Data!.Id, "nhẫn trơn")).ErrorCode);
        Assert.Equal("Nhẫn đính đá", (await fixture.OpenContext().SanPhams.AsNoTracking().SingleAsync(x => x.MaSP == second.Data.Id)).TenSP);
        Assert.True((await Update(first.Data.Id, "NHẪN TRƠN")).Succeeded);

        await fixture.OpenContext().SanPhams.Where(x => x.MaSP == second.Data.Id)
            .ExecuteUpdateAsync(set => set.SetProperty(x => x.TenSP, "Nhẫn trơn"));
        Assert.True((await Update(second.Data.Id, "Nhẫn trơn", active: false)).Succeeded);
    }

    [SqlServerFact]
    public async Task SupplierDuplicateName_IsRejectedOnCreateAndRename_ButLegacyDuplicatesStayEditable()
    {
        await using var fixture = await TestDatabase.CreateAsync();
        SupplierService Service() => new(fixture.OpenContext(), fixture.Actor(UserRole.Manager), fixture.Clock);

        var first = await Service().CreateAsync(new CreateSupplierRequest { Name = "Công ty Vàng A" });
        var second = await Service().CreateAsync(new CreateSupplierRequest { Name = "Công ty Vàng B" });
        Assert.True(first.Succeeded, first.Message);
        Assert.True(second.Succeeded, second.Message);

        var duplicate = await Service().CreateAsync(new CreateSupplierRequest { Name = " CÔNG TY VÀNG A " });
        Assert.Equal(ServiceErrorCode.Conflict, duplicate.ErrorCode);
        Assert.Contains("Tên nhà cung cấp đã tồn tại.", duplicate.Errors);
        var renamed = await Service().UpdateAsync(second.Data!.Id, new UpdateSupplierRequest { Name = "công ty vàng a", Address = "Không lưu", IsActive = true });
        Assert.Equal(ServiceErrorCode.Conflict, renamed.ErrorCode);
        Assert.Null((await fixture.OpenContext().NhaCungCaps.AsNoTracking().SingleAsync(x => x.MaNCC == second.Data.Id)).DiaChi);
        Assert.True((await Service().UpdateAsync(first.Data!.Id, new UpdateSupplierRequest { Name = "CÔNG TY VÀNG A", IsActive = true })).Succeeded);

        await fixture.OpenContext().NhaCungCaps.Where(x => x.MaNCC == second.Data.Id)
            .ExecuteUpdateAsync(set => set.SetProperty(x => x.TenNCC, "Công ty Vàng A"));
        Assert.True((await Service().UpdateAsync(second.Data.Id, new UpdateSupplierRequest { Name = "Công ty Vàng A", IsActive = false })).Succeeded);
    }

    [SqlServerFact]
    public async Task Bug07_PendingAndRejectedPurchases_DoNotLockProductPurchasePrice_ApprovedDoes()
    {
        await using var fixture = await TestDatabase.CreateAsync();

        var pendingCode = ValidationHelpers.CreateVoucherCode("PM");
        var pending = await fixture.Purchases().CreateAsync(new CreatePurchaseReceiptRequest
        {
            VoucherCode = pendingCode,
            SupplierId = TestDatabase.SupplierCode,
            Lines = [new() { ProductId = TestDatabase.ProductCode, Quantity = 2m, UnitPrice = 100m }]
        });
        Assert.True(pending.Succeeded, pending.Message);

        Assert.False(await fixture.Products().IsPurchasePriceLockedAsync(TestDatabase.ProductCode));
        var updateWhilePending = await fixture.Products().UpdateAsync(TestDatabase.ProductCode, new UpdateProductRequest
        {
            Name = "Nhẫn test",
            ProductTypeId = "LSP_TEST",
            PurchasePrice = 150m,
            IsActive = true
        });
        Assert.True(updateWhilePending.Succeeded, updateWhilePending.Message);
        Assert.Equal(150m, updateWhilePending.Data!.PurchasePrice);

        var rejected = await fixture.Purchases(UserRole.Manager)
            .RejectAsync(pendingCode, new RejectPurchaseRequest { Reason = "Từ chối kiểm thử" });
        Assert.True(rejected.Succeeded, rejected.Message);

        Assert.False(await fixture.Products().IsPurchasePriceLockedAsync(TestDatabase.ProductCode));
        var updateAfterReject = await fixture.Products().UpdateAsync(TestDatabase.ProductCode, new UpdateProductRequest
        {
            Name = "Nhẫn test",
            ProductTypeId = "LSP_TEST",
            PurchasePrice = 200m,
            IsActive = true
        });
        Assert.True(updateAfterReject.Succeeded, updateAfterReject.Message);
        Assert.Equal(200m, updateAfterReject.Data!.PurchasePrice);

        await fixture.ReceiveAsync(2m, 250m);
        Assert.True(await fixture.Products().IsPurchasePriceLockedAsync(TestDatabase.ProductCode));
        var blockedAfterApprove = await fixture.Products().UpdateAsync(TestDatabase.ProductCode, new UpdateProductRequest
        {
            Name = "Nhẫn test",
            ProductTypeId = "LSP_TEST",
            PurchasePrice = 300m,
            IsActive = true
        });
        Assert.Equal(ServiceErrorCode.Conflict, blockedAfterApprove.ErrorCode);
    }

    [SqlServerFact]
    public async Task Edge04_ZeroClosedPeriodSnapshot_AllowsPriceAndUnitEdits_ButNonZeroSnapshotLocksAndAllSnapshotsBlockDelete()
    {
        await using var fixture = await TestDatabase.CreateAsync();
        var setup = fixture.OpenContext();
        var period = new KyKeToan
        {
            Thang = 11,
            Nam = 2026,
            TrangThai = "Đã chốt",
            NgayChot = BackendRules.VietnamNow(fixture.Clock),
            MaNV_Chot = "QL_TEST"
        };
        setup.BaoCaoTonKhoThangs.AddRange(
            new BaoCaoTonKhoThang
            {
                KyKeToan = period,
                MaSP = TestDatabase.ProductCode,
                TonDau = 0m,
                SoLuongMua = 0m,
                SoLuongBan = 0m,
                TonCuoi = 0m
            },
            new BaoCaoTonKhoThang
            {
                KyKeToan = period,
                MaSP = TestDatabase.DecimalProductCode,
                TonDau = 0m,
                SoLuongMua = 2m,
                SoLuongBan = 1m,
                TonCuoi = 1m
            });
        await setup.SaveChangesAsync();

        // Physical delete is still blocked by FK snapshot even for (0,0,0,0).
        Assert.Equal(ServiceErrorCode.Conflict, (await fixture.Products().DeleteAsync(TestDatabase.ProductCode)).ErrorCode);

        // Zero-only snapshot does NOT lock price, unit rule, or product type unit.
        Assert.False(await fixture.Products().IsPurchasePriceLockedAsync(TestDatabase.ProductCode));
        var priceEdit = await fixture.Products().UpdateAsync(TestDatabase.ProductCode, new UpdateProductRequest
        {
            Name = "Nhẫn test",
            ProductTypeId = "LSP_TEST",
            PurchasePrice = 120m,
            IsActive = true
        });
        Assert.True(priceEdit.Succeeded, priceEdit.Message);

        var unitService = new UnitService(fixture.OpenContext(), fixture.Actor(UserRole.Manager), fixture.Clock);
        var unitEdit = await unitService.UpdateAsync("DVT_TEST", new UpdateUnitRequest
        {
            Name = "Chiếc",
            AllowDecimal = true
        });
        Assert.True(unitEdit.Succeeded, unitEdit.Message);

        var typeService = new ProductTypeService(fixture.OpenContext(), fixture.Actor(UserRole.Manager), fixture.Clock);
        var typeEdit = await typeService.UpdateAsync("LSP_TEST", new UpdateProductTypeRequest
        {
            Name = "Nhẫn test",
            UnitId = "DVT_LE",
            ProfitRate = .10m
        });
        Assert.True(typeEdit.Succeeded, typeEdit.Message);

        // Non-zero snapshot locks price, unit rule, and product type unit.
        Assert.True(await fixture.Products().IsPurchasePriceLockedAsync(TestDatabase.DecimalProductCode));
        Assert.Equal(ServiceErrorCode.Conflict, (await fixture.Products().UpdateAsync(TestDatabase.DecimalProductCode, new UpdateProductRequest
        {
            Name = "Vàng test",
            ProductTypeId = "LSP_LE",
            PurchasePrice = 999m,
            IsActive = true
        })).ErrorCode);
        Assert.Equal(ServiceErrorCode.Conflict, (await unitService.UpdateAsync("DVT_LE", new UpdateUnitRequest
        {
            Name = "Chỉ",
            AllowDecimal = false
        })).ErrorCode);
        Assert.Equal(ServiceErrorCode.Conflict, (await typeService.UpdateAsync("LSP_LE", new UpdateProductTypeRequest
        {
            Name = "Vàng test",
            UnitId = "DVT_TEST",
            ProfitRate = .10m
        })).ErrorCode);
    }

    [SqlServerFact]
    public async Task Bug04_UnitAndProductTypeUpdates_WriteAuditLogsForChangedRules()
    {
        await using var fixture = await TestDatabase.CreateAsync();
        var unitService = new UnitService(fixture.OpenContext(), fixture.Actor(UserRole.Manager), fixture.Clock);
        var unitResult = await unitService.UpdateAsync("DVT_TEST", new UpdateUnitRequest
        {
            Name = "Chiếc mới",
            AllowDecimal = true
        });
        Assert.True(unitResult.Succeeded, unitResult.Message);

        // No-op update must not write duplicate audit rows.
        var noOpUnit = await unitService.UpdateAsync("DVT_TEST", new UpdateUnitRequest
        {
            Name = "Chiếc mới",
            AllowDecimal = true
        });
        Assert.True(noOpUnit.Succeeded, noOpUnit.Message);

        var typeService = new ProductTypeService(fixture.OpenContext(), fixture.Actor(UserRole.Manager), fixture.Clock);
        var typeResult = await typeService.UpdateAsync("LSP_TEST", new UpdateProductTypeRequest
        {
            Name = "Nhẫn cao cấp",
            UnitId = "DVT_LE",
            ProfitRate = .10m
        });
        Assert.True(typeResult.Succeeded, typeResult.Message);

        var logs = await fixture.OpenContext().NhatKyThayDoiQuyDinhs.AsNoTracking()
            .OrderBy(x => x.MaNhatKy).ToListAsync();
        Assert.Equal(4, logs.Count);
        Assert.Contains(logs, x => x.LoaiQuyDinh == "TenDVT" && x.MaDoiTuong == "DVT_TEST" && x.GiaTriCu == "Chiếc" && x.GiaTriMoi == "Chiếc mới" && x.MaNV_CapNhat == "QL_TEST");
        Assert.Contains(logs, x => x.LoaiQuyDinh == "ChoPhepSoLe" && x.MaDoiTuong == "DVT_TEST" && x.GiaTriCu == "false" && x.GiaTriMoi == "true" && x.MaNV_CapNhat == "QL_TEST");
        Assert.Contains(logs, x => x.LoaiQuyDinh == "TenLoaiSP" && x.MaDoiTuong == "LSP_TEST" && x.GiaTriCu == "Nhẫn test" && x.GiaTriMoi == "Nhẫn cao cấp" && x.MaNV_CapNhat == "QL_TEST");
        Assert.Contains(logs, x => x.LoaiQuyDinh == "MaDVT" && x.MaDoiTuong == "LSP_TEST" && x.GiaTriCu == "DVT_TEST" && x.GiaTriMoi == "DVT_LE" && x.MaNV_CapNhat == "QL_TEST");
    }

    private static async Task AddStocktakeAsync(TestDatabase fixture, string productCode, decimal quantity)
    {
        var setup = fixture.OpenContext();
        setup.PhieuKiemKes.Add(new PhieuKiemKe
        {
            SoPhieuKK = "KK_TEST",
            NgayKiemKe = BackendRules.VietnamNow(fixture.Clock),
            MaNV_KiemKe = "KHO_TEST",
            ChiTiets =
            [
                new CtPhieuKiemKe
                {
                    MaSP = productCode,
                    TonHeThong = quantity,
                    TonThucTe = quantity
                }
            ]
        });
        await setup.SaveChangesAsync();
    }
}
