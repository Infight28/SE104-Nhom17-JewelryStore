using System.Globalization;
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

public sealed class ServiceCatalogIntegrationTests
{
    [SqlServerFact]
    public async Task Create_AcceptsExactTwoDecimalsAndTrailingZeros_DefaultsActive_RejectsDuplicateCode()
    {
        await using var fixture = await TestDatabase.CreateAsync();
        var service = Catalog(fixture);
        var created = await service.CreateAsync(new()
        {
            Code = "  DV_TEST  ", Name = "  Làm sạch  ", BasicPrice = 100.020m
        });
        Assert.True(created.Succeeded, created.Message);
        Assert.NotNull(created.Data);
        Assert.Equal("DV_TEST", created.Data.Id);
        Assert.Equal("Làm sạch", created.Data.Name);
        Assert.Equal(100.02m, created.Data.BasicPrice);
        Assert.True(created.Data.IsActive);

        var duplicate = await Catalog(fixture).CreateAsync(new()
        {
            Code = "DV_TEST", Name = "Không được ghi đè", BasicPrice = 0m
        });
        Assert.Equal(ServiceErrorCode.Conflict, duplicate.ErrorCode);
        var stored = await fixture.OpenContext().DichVus.AsNoTracking().SingleAsync();
        Assert.Equal("Làm sạch", stored.TenDichVu);
        Assert.Equal(100.02m, stored.DonGiaCoBan);
    }

    [SqlServerFact]
    public async Task Create_RejectsInvalidAndSubCentPrices_AllowsZeroAndSameDisplayName()
    {
        await using var fixture = await TestDatabase.CreateAsync();
        foreach (var request in new CreateServiceTypeRequest[]
        {
            new() { Code = "DV_BAD", Name = " ", BasicPrice = 1m },
            new() { Code = "DV_BAD", Name = new string('a', 151), BasicPrice = 1m },
            new() { Code = "DV_BAD", Name = "Dịch vụ", BasicPrice = -.004m },
            new() { Code = "DV_BAD", Name = "Dịch vụ", BasicPrice = 100.004m },
            new() { Code = "DV_BAD", Name = "Dịch vụ", BasicPrice = 100.005m },
            new() { Code = "DV_BAD", Name = "Dịch vụ", BasicPrice = 100.015m },
            new() { Code = "DV_BAD", Name = "Dịch vụ", BasicPrice = 100000000000000000m },
            new() { Code = " ", Name = "Dịch vụ", BasicPrice = 1m },
            new() { Code = new string('A', 21), Name = "Dịch vụ", BasicPrice = 1m }
        })
        {
            var rejected = await Catalog(fixture).CreateAsync(request);
            Assert.Equal(ServiceErrorCode.ValidationError, rejected.ErrorCode);
        }
        Assert.Empty(await fixture.OpenContext().DichVus.ToListAsync());
        foreach (var code in new[] { "DV_ZERO", "DV_ZERO2" })
        {
            var created = await Catalog(fixture).CreateAsync(new()
            {
                Code = code, Name = "Dịch vụ cùng tên", BasicPrice = 0m
            });
            Assert.True(created.Succeeded, created.Message);
        }
        Assert.Equal(2, await fixture.OpenContext().DichVus.CountAsync());
    }

    [SqlServerFact]
    public async Task PriceAndRatioChange_PreserveHistoricalSnapshots_AndWriteCanonicalAudit()
    {
        await using var fixture = await TestDatabase.CreateAsync();
        await SeedHistoricalOrderAsync(fixture);
        var price = await Catalog(fixture).UpdateAsync("DV_TEST", new()
        {
            Name = "Tên mới", BasicPrice = 200.02m, IsActive = false
        });
        Assert.True(price.Succeeded, price.Message);
        var ratio = await Catalog(fixture).UpdateSettingsAsync(new()
        {
            MinimumPrepaymentRatio = .7m, Note = "  Theo quy định mới  "
        });
        Assert.True(ratio.Succeeded, ratio.Message);

        var verification = fixture.OpenContext();
        var oldOrder = await verification.PhieuDichVus.AsNoTracking().Include(x => x.ChiTiets).SingleAsync();
        Assert.Equal(.5m, oldOrder.TiLeTraTruocApDung);
        var oldLine = Assert.Single(oldOrder.ChiTiets);
        Assert.Equal(100m, oldLine.DonGiaDichVu);
        Assert.Equal(50m, oldLine.TraTruoc);
        Assert.Equal(50m, await verification.ThuTienDichVus.SumAsync(x => x.SoTienThu));

        var logs = await verification.NhatKyThayDoiQuyDinhs.AsNoTracking().OrderBy(x => x.MaNhatKy).ToListAsync();
        Assert.Equal(2, logs.Count);
        var priceLog = Assert.Single(logs, x => x.LoaiQuyDinh == "DonGiaCoBan");
        Assert.Equal("DV_TEST", priceLog.MaDoiTuong);
        Assert.Equal(100m, Parse(priceLog.GiaTriCu!));
        Assert.Equal(200.02m, Parse(priceLog.GiaTriMoi));
        var ratioLog = Assert.Single(logs, x => x.LoaiQuyDinh == "TiLeTraTruoc");
        Assert.Equal("THAMSO:1", ratioLog.MaDoiTuong);
        Assert.Equal(.5m, Parse(ratioLog.GiaTriCu!));
        Assert.Equal(.7m, Parse(ratioLog.GiaTriMoi));
        Assert.Equal("Theo quy định mới", ratioLog.GhiChu);
        Assert.All(logs, x =>
        {
            Assert.Equal("QL_TEST", x.MaNV_CapNhat);
            Assert.Equal(BackendRules.VietnamNow(fixture.Clock), x.ThoiDiemCapNhat);
        });
        Assert.Equal(.7m, await verification.ThamSos.Select(x => x.TiLeTraTruoc).SingleAsync());
    }

    [SqlServerFact]
    public async Task ReferencedService_CannotBeDeleted_ButCanBeDeactivatedAndSearched()
    {
        await using var fixture = await TestDatabase.CreateAsync();
        await SeedHistoricalOrderAsync(fixture);
        var blocked = await Catalog(fixture).DeleteAsync("DV_TEST");
        Assert.Equal(ServiceErrorCode.Conflict, blocked.ErrorCode);
        var updated = await Catalog(fixture).UpdateAsync("DV_TEST", new()
        {
            Name = "Làm sạch", BasicPrice = 100m, IsActive = false
        });
        Assert.True(updated.Succeeded, updated.Message);
        Assert.NotNull(updated.Data);
        Assert.False(updated.Data.IsActive);
        Assert.True(updated.Data.IsInUse);
        var active = await Catalog(fixture, UserRole.SalesStaff).SearchAsync(new() { IsActive = true });
        Assert.True(active.Succeeded, active.Message);
        Assert.Empty(active.Data!);
        var inactive = await Catalog(fixture, UserRole.SalesStaff).SearchAsync(new()
        {
            Keyword = "DV_TEST", IsActive = false
        });
        Assert.True(inactive.Succeeded, inactive.Message);
        Assert.Single(inactive.Data!);
        Assert.Single(await fixture.OpenContext().PhieuDichVus.ToListAsync());
    }

    [SqlServerFact]
    public async Task UnusedService_CanBeDeleted_WithoutChangingSettings()
    {
        await using var fixture = await TestDatabase.CreateAsync();
        var created = await Catalog(fixture).CreateAsync(new()
        {
            Code = "DV_UNUSED", Name = "Dịch vụ chưa sử dụng", BasicPrice = 0m
        });
        Assert.True(created.Succeeded, created.Message);
        var deleted = await Catalog(fixture).DeleteAsync("DV_UNUSED");
        Assert.True(deleted.Succeeded, deleted.Message);
        Assert.Empty(await fixture.OpenContext().DichVus.ToListAsync());
        Assert.Equal(.5m, await fixture.OpenContext().ThamSos.Select(x => x.TiLeTraTruoc).SingleAsync());
    }

    [SqlServerFact]
    public async Task Settings_DefaultAndBoundaries_AreRatios_WithoutExtraRowsOrNoOpAudit()
    {
        await using var fixture = await TestDatabase.CreateAsync();
        var service = Catalog(fixture);
        var initial = await Catalog(fixture, UserRole.SalesStaff).GetSettingsAsync();
        Assert.True(initial.Succeeded, initial.Message);
        Assert.Equal(.5m, initial.Data!.MinimumPrepaymentRatio);
        foreach (var value in new[] { 0m, 1m, .1234m, .1234m })
        {
            var result = await service.UpdateSettingsAsync(new() { MinimumPrepaymentRatio = value });
            Assert.True(result.Succeeded, result.Message);
            Assert.Equal(value, result.Data!.MinimumPrepaymentRatio);
        }
        var verification = fixture.OpenContext();
        var setting = Assert.Single(await verification.ThamSos.AsNoTracking().ToListAsync());
        Assert.Equal((byte)1, setting.MaThamSo);
        Assert.Equal(.1234m, setting.TiLeTraTruoc);
        Assert.Equal(3, await verification.NhatKyThayDoiQuyDinhs.CountAsync());
    }

    [SqlServerFact]
    public async Task InvalidSettings_DoNotChangeSingletonOrAudit()
    {
        await using var fixture = await TestDatabase.CreateAsync();
        foreach (var value in new[] { -.00001m, 1.00001m, .12345m, 70m })
        {
            var result = await Catalog(fixture).UpdateSettingsAsync(new() { MinimumPrepaymentRatio = value });
            Assert.Equal(ServiceErrorCode.ValidationError, result.ErrorCode);
        }
        var note = await Catalog(fixture).UpdateSettingsAsync(new()
        {
            MinimumPrepaymentRatio = .7m, Note = new string('a', 256)
        });
        Assert.Equal(ServiceErrorCode.ValidationError, note.ErrorCode);
        var verification = fixture.OpenContext();
        Assert.Equal(.5m, await verification.ThamSos.Select(x => x.TiLeTraTruoc).SingleAsync());
        Assert.Empty(await verification.NhatKyThayDoiQuyDinhs.ToListAsync());
    }

    [SqlServerFact]
    public async Task OnlyActiveManagerCanWrite_StaffCanRead()
    {
        await using var fixture = await TestDatabase.CreateAsync();
        await SeedHistoricalOrderAsync(fixture);
        foreach (var role in new[] { UserRole.SalesStaff, UserRole.WarehouseStaff })
        {
            var service = Catalog(fixture, role);
            Assert.True((await service.GetSettingsAsync()).Succeeded);
            Assert.True((await service.GetByIdAsync("DV_TEST")).Succeeded);
            Assert.Equal(ServiceErrorCode.Forbidden, (await service.CreateAsync(new()
            {
                Code = "DV_BAD", Name = "Không được thêm", BasicPrice = 1m
            })).ErrorCode);
            Assert.Equal(ServiceErrorCode.Forbidden, (await service.UpdateAsync("DV_TEST", new()
            {
                Name = "Không được sửa", BasicPrice = 0m
            })).ErrorCode);
            Assert.Equal(ServiceErrorCode.Forbidden, (await service.DeleteAsync("DV_TEST")).ErrorCode);
            Assert.Equal(ServiceErrorCode.Forbidden,
                (await service.UpdateSettingsAsync(new() { MinimumPrepaymentRatio = 0m })).ErrorCode);
        }
        await fixture.OpenContext().NguoiDungs.Where(x => x.MaNV == "QL_TEST")
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.TinhTrang, "Đã nghỉ việc"));
        var inactive = await Catalog(fixture).UpdateSettingsAsync(new() { MinimumPrepaymentRatio = 0m });
        Assert.Equal(ServiceErrorCode.Forbidden, inactive.ErrorCode);
        Assert.Equal(.5m, await fixture.OpenContext().ThamSos.Select(x => x.TiLeTraTruoc).SingleAsync());
    }

    [SqlServerFact]
    public async Task ConcurrentSettingChanges_AuditRealPreviousValue_WithoutLostUpdates()
    {
        await using var fixture = await TestDatabase.CreateAsync();
        var results = await Task.WhenAll(
            Catalog(fixture).UpdateSettingsAsync(new() { MinimumPrepaymentRatio = .6m }),
            Catalog(fixture).UpdateSettingsAsync(new() { MinimumPrepaymentRatio = .7m }));
        Assert.All(results, result => Assert.True(result.Succeeded, result.Message));
        var verification = fixture.OpenContext();
        var logs = await verification.NhatKyThayDoiQuyDinhs.AsNoTracking().OrderBy(x => x.MaNhatKy).ToListAsync();
        Assert.Equal(2, logs.Count);
        Assert.Equal(.5m, Parse(logs[0].GiaTriCu!));
        Assert.Equal(Parse(logs[0].GiaTriMoi), Parse(logs[1].GiaTriCu!));
        Assert.Equal(Parse(logs[1].GiaTriMoi), await verification.ThamSos.Select(x => x.TiLeTraTruoc).SingleAsync());
    }

    private static ServiceCatalogService Catalog(TestDatabase fixture, UserRole role = UserRole.Manager) =>
        new(fixture.OpenContext(), fixture.Actor(role), fixture.Clock);

    private static decimal Parse(string value) => decimal.Parse(value, CultureInfo.InvariantCulture);

    private static async Task SeedHistoricalOrderAsync(TestDatabase fixture)
    {
        var setup = fixture.OpenContext();
        setup.DichVus.Add(new DichVu { MaDichVu = "DV_TEST", TenDichVu = "Làm sạch", DonGiaCoBan = 100m });
        setup.PhieuDichVus.Add(new PhieuDichVu
        {
            SoPhieuDV = "DV_ORDER_TEST", NgayLap = BackendRules.VietnamNow(fixture.Clock),
            TenKhachHang = "Khách test", SoDienThoai = "0901234567", MaNV_Lap = "BAN_TEST", TiLeTraTruocApDung = .5m,
            ChiTiets =
            [
                new CtPhieuDichVu
                {
                    SoDong = 1, MaDichVu = "DV_TEST", DonGiaDichVu = 100m, SoLuong = 1,
                    TraTruoc = 50m, NgayGiaoDuKien = fixture.Clock.Today
                }
            ],
            CacLanThu =
            [
                new ThuTienDichVu
                {
                    MaPhieuThuDV = "TDV_TEST", NgayThu = BackendRules.VietnamNow(fixture.Clock),
                    SoTienThu = 50m, LoaiThu = "Thu trả trước", HinhThucThanhToan = "Tiền mặt", MaNV_Thu = "BAN_TEST"
                }
            ]
        });
        await setup.SaveChangesAsync();
    }
}
