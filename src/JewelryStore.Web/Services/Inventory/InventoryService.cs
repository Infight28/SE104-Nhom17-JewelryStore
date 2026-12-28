using System.Data;
using JewelryStore.Web.Data;
using JewelryStore.Web.Models.DTOs.Common;
using JewelryStore.Web.Models.DTOs.Inventory;
using JewelryStore.Web.Models.DTOs.Reports;
using JewelryStore.Web.Services.Common;
using Microsoft.EntityFrameworkCore;

namespace JewelryStore.Web.Services.Inventory;

public interface IInventoryService
{
    Task<IReadOnlyList<ProductStockDto>> SearchStockAsync(StockFilterRequest? filter = null, CancellationToken cancellationToken = default);
    Task<ServiceResult<IReadOnlyList<StockAsOfDateItemDto>>> GetStockAsOfDateAsync(DateOnly date, string? productCode = null, CancellationToken cancellationToken = default);
}

public sealed class InventoryService(ApplicationDbContext db, IClock clock, ICurrentUserAccessor? currentUser = null) : IInventoryService
{
    public async Task<IReadOnlyList<ProductStockDto>> SearchStockAsync(StockFilterRequest? filter = null, CancellationToken cancellationToken = default)
    {
        var query = db.SanPhams.AsNoTracking().Include(x => x.LoaiSanPham).ThenInclude(x => x.DonViTinh).AsQueryable();
        if (!string.IsNullOrWhiteSpace(filter?.Keyword))
        {
            var keyword = filter.Keyword.Trim();
            query = query.Where(x => x.MaSP.Contains(keyword) || x.TenSP.Contains(keyword));
        }
        if (!string.IsNullOrWhiteSpace(filter?.ProductTypeId))
            query = query.Where(x => x.MaLoaiSP == filter.ProductTypeId);
        if (filter?.IsActive is { } active)
            query = query.Where(x => (x.TinhTrang == "Đang kinh doanh") == active);
        if (filter?.StockLevel == "avail") query = query.Where(x => x.SoLuongTon > 0);
        if (filter?.StockLevel == "zero") query = query.Where(x => x.SoLuongTon == 0);
        var products = await query.OrderBy(x => x.MaSP).ToListAsync(cancellationToken);
        return products.Select(x => new ProductStockDto(x.MaSP, x.TenSP, x.MaLoaiSP, x.LoaiSanPham.TenLoaiSP,
            x.LoaiSanPham.DonViTinh.TenDVT, x.LoaiSanPham.DonViTinh.ChoPhepSoLe, x.DonGiaMua,
            ValidationHelpers.CalculateSellingPrice(x.DonGiaMua, x.LoaiSanPham.PhanTramLoiNhuan),
            x.SoLuongTon, x.TinhTrang == "Đang kinh doanh")).ToList();
    }

    public async Task<ServiceResult<IReadOnlyList<StockAsOfDateItemDto>>> GetStockAsOfDateAsync(
        DateOnly date, string? productCode = null, CancellationToken cancellationToken = default)
    {
        if (currentUser is not null)
        {
            var actor = currentUser.GetCurrentUser();
            var access = await BackendRules.ValidateActorAsync(db, actor, cancellationToken);
            if (!access.Succeeded)
                return ServiceResult<IReadOnlyList<StockAsOfDateItemDto>>.Fail(access.ErrorCode, access.Errors.ToArray());
            if (!actor.EffectiveCanViewInventoryReport)
                return ServiceResult<IReadOnlyList<StockAsOfDateItemDto>>.Forbidden("Bạn không có quyền xem tồn kho theo ngày.");
        }

        if (date == default || date > clock.Today || date == DateOnly.MaxValue)
            return ServiceResult<IReadOnlyList<StockAsOfDateItemDto>>.Validation("Ngày tra cứu tồn kho không hợp lệ.");
        var start = new DateOnly(date.Year, date.Month, 1).ToDateTime(TimeOnly.MinValue);
        var endExclusive = date.AddDays(1).ToDateTime(TimeOnly.MinValue);
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        IReadOnlyList<MonthlyInventoryRowDto> rows;
        var period = await db.KyKeToans.AsNoTracking()
            .SingleOrDefaultAsync(x => x.Nam == date.Year && x.Thang == date.Month, cancellationToken);
        if (period is not null && period.TrangThai != "Mở")
        {
            if (endExclusive == start.AddMonths(1))
            {
                rows = await InventoryQueries.ReadSnapshotAsync(db, period.MaKy, cancellationToken);
            }
            else
            {
                var snapshotProductIds = (await db.BaoCaoTonKhoThangs.AsNoTracking()
                    .Where(x => x.MaKy == period.MaKy)
                    .Select(x => x.MaSP)
                    .ToListAsync(cancellationToken))
                    .ToHashSet(StringComparer.OrdinalIgnoreCase);
                rows = (await InventoryQueries.ReadLiveAsync(db, start, endExclusive, cancellationToken))
                    .Where(x => snapshotProductIds.Contains(x.ProductCode))
                    .ToList();
            }
        }
        else
        {
            rows = await InventoryQueries.ReadLiveAsync(db, start, endExclusive, cancellationToken);
        }
        await transaction.CommitAsync(cancellationToken);
        var selected = rows.Where(x => string.IsNullOrWhiteSpace(productCode) || string.Equals(x.ProductCode, productCode, StringComparison.OrdinalIgnoreCase))
            .Select(x => new StockAsOfDateItemDto(x.ProductCode, x.ProductName, x.UnitName, date, x.ClosingQuantity)).ToList();
        return ServiceResult<IReadOnlyList<StockAsOfDateItemDto>>.Ok(selected);
    }
}

internal static class InventoryQueries
{
    internal static async Task<IReadOnlyList<MonthlyInventoryRowDto>> ReadSnapshotAsync(ApplicationDbContext db, long periodId, CancellationToken cancellationToken)
    {
        return await db.BaoCaoTonKhoThangs.AsNoTracking().Where(x => x.MaKy == periodId).OrderBy(x => x.MaSP)
            .Select(x => new MonthlyInventoryRowDto(x.MaSP, x.SanPham.TenSP, x.SanPham.LoaiSanPham.DonViTinh.TenDVT,
                x.TonDau, x.SoLuongMua, x.SoLuongBan, x.TonCuoi)).ToListAsync(cancellationToken);
    }

    internal static async Task<IReadOnlyList<MonthlyInventoryRowDto>> ReadLiveAsync(
        ApplicationDbContext db, DateTime start, DateTime endExclusive, CancellationToken cancellationToken)
    {
        var monthIndex = start.Year * 12 + start.Month;
        var previous = await db.KyKeToans.AsNoTracking()
            .Where(x => x.TrangThai != "Mở" && x.Nam * 12 + x.Thang < monthIndex)
            .OrderByDescending(x => x.Nam).ThenByDescending(x => x.Thang).FirstOrDefaultAsync(cancellationToken);
        var baseline = new Dictionary<string, decimal>();
        var movementStart = DateTime.MinValue;
        if (previous is not null)
        {
            baseline = await db.BaoCaoTonKhoThangs.AsNoTracking().Where(x => x.MaKy == previous.MaKy)
                .ToDictionaryAsync(x => x.MaSP, x => x.TonCuoi, cancellationToken);
            movementStart = new DateTime(previous.Nam, previous.Thang, 1).AddMonths(1);
        }

        // Tồn đầu kỳ đầu bằng 0; nhập chỉ có hiệu lực theo ngày duyệt thành công.
        var purchases = await db.CtPhieuMuaHangs.AsNoTracking()
            .Where(x => x.PhieuMuaHang.TrangThaiXuLy == "Đã duyệt" && x.PhieuMuaHang.NgayXuLy != null &&
                x.PhieuMuaHang.NgayXuLy >= movementStart && x.PhieuMuaHang.NgayXuLy < endExclusive)
            .Select(x => new { x.MaSP, Date = x.PhieuMuaHang.NgayXuLy!.Value, x.SoLuong }).ToListAsync(cancellationToken);
        var sales = await db.CtPhieuBanHangs.AsNoTracking()
            .Where(x => x.PhieuBanHang.NgayLap >= movementStart && x.PhieuBanHang.NgayLap < endExclusive)
            .Select(x => new { x.MaSP, Date = x.PhieuBanHang.NgayLap, x.SoLuong }).ToListAsync(cancellationToken);
        var buyBefore = purchases.Where(x => x.Date < start).GroupBy(x => x.MaSP).ToDictionary(g => g.Key, g => g.Sum(x => x.SoLuong));
        var sellBefore = sales.Where(x => x.Date < start).GroupBy(x => x.MaSP).ToDictionary(g => g.Key, g => g.Sum(x => x.SoLuong));
        var buyDuring = purchases.Where(x => x.Date >= start).GroupBy(x => x.MaSP).ToDictionary(g => g.Key, g => g.Sum(x => x.SoLuong));
        var sellDuring = sales.Where(x => x.Date >= start).GroupBy(x => x.MaSP).ToDictionary(g => g.Key, g => g.Sum(x => x.SoLuong));
        var products = await db.SanPhams.AsNoTracking().Include(x => x.LoaiSanPham).ThenInclude(x => x.DonViTinh)
            .OrderBy(x => x.MaSP).ToListAsync(cancellationToken);
        return products.Select(x =>
        {
            var opening = baseline.GetValueOrDefault(x.MaSP) + buyBefore.GetValueOrDefault(x.MaSP) - sellBefore.GetValueOrDefault(x.MaSP);
            var purchased = buyDuring.GetValueOrDefault(x.MaSP);
            var sold = sellDuring.GetValueOrDefault(x.MaSP);
            return new MonthlyInventoryRowDto(x.MaSP, x.TenSP, x.LoaiSanPham.DonViTinh.TenDVT,
                opening, purchased, sold, opening + purchased - sold);
        }).ToList();
    }
}
