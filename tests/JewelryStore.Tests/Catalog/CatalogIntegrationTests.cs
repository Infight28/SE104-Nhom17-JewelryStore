using System.Globalization;
using JewelryStore.Tests.TestSupport;
using JewelryStore.Web.Models.DTOs.Catalog;
using JewelryStore.Web.Models.DTOs.Common;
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
